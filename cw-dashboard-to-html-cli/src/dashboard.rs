use anyhow::Context;
use aws_sdk_cloudwatch::error::DisplayErrorContext;
use aws_sdk_cloudwatch::{operation::get_dashboard::GetDashboardOutput, primitives::Blob};
use base64::{Engine as _, engine::general_purpose::STANDARD};
use clap::Parser;
use std::fmt::Write;
use std::{path::PathBuf, sync::Arc};
use tokio::task::JoinSet;

#[derive(Parser, Debug)]
#[command(long_about = None)]
pub(crate) struct DashboardArgs {
    /// Name of the dashboard
    #[arg(long)]
    pub(crate) name: String,

	/// AWS region
    #[arg(long)]
    pub(crate) region: String,

    #[arg(long)]
    pub(crate) profile_name: Option<String>,

    #[arg(long)]
    pub(crate) creds_path: Option<PathBuf>,

    /// Show the last N hours in every graph (overrides the dashboard's time range)
    #[arg(long)]
    pub(crate) hours: Option<u32>,
}

use serde::{Deserialize, Serialize};
use serde_json::Value;
use tokio::sync::Semaphore;

#[derive(Debug, Deserialize)]
pub struct DashboardBody {
    pub widgets: Vec<Widget>,
}

#[derive(Debug, Deserialize, Serialize)]
pub struct Widget {
    #[serde(rename = "type")]
    pub widget_type: String,
    pub x: u32,
    pub y: u32,
    pub width: u32,
    pub height: u32,
    pub properties: Value,
}

pub(crate) async fn get_dashboard_layout(
    dashboard_name: &str,
    cloudwatch_client: &aws_sdk_cloudwatch::Client,
) -> anyhow::Result<aws_sdk_cloudwatch::operation::get_dashboard::GetDashboardOutput> {
    tracing::info!("Querying cloudwatch dashboard {dashboard_name}");

    let response = cloudwatch_client
        .get_dashboard()
        .dashboard_name(dashboard_name)
        .send()
        .await?;

    Ok(response)
}

pub(crate) async fn get_dashboard_images(
    cloudwatch_client: &aws_sdk_cloudwatch::Client,
    dashboard_output: GetDashboardOutput,
    hours: Option<u32>,
) -> anyhow::Result<Vec<Blob>> {
    if dashboard_output.dashboard_body.is_none() {
        anyhow::bail!("Dashboard is empty");
    }

    let dashboard: DashboardBody = serde_json::from_str(&dashboard_output.dashboard_body.unwrap())?;

    let semaphore = Arc::new(Semaphore::new(10));
    let mut join_set: JoinSet<anyhow::Result<Option<Blob>>> = JoinSet::new();

    for mut widget in dashboard.widgets {
        if let (Some(hours), Some(properties)) = (hours, widget.properties.as_object_mut()) {
            properties.insert("start".to_string(), Value::String(format!("-PT{hours}H")));
            properties.insert("end".to_string(), Value::String("P0D".to_string()));
        }

        let cloudwatch_client = cloudwatch_client.clone();
        let permit = semaphore.clone().acquire_owned().await?;
        let widget_json =
            serde_json::to_string(&widget.properties).context("Failed to serialize")?;

        join_set.spawn(async move {
            let _permit = permit;

            let resp = cloudwatch_client
                .get_metric_widget_image()
                .metric_widget(&widget_json)
                .output_format("png")
                .send()
                .await
                .map_err(|e| anyhow::anyhow!("CloudWatch error: {}", DisplayErrorContext(&e)))?;
            Ok(resp.metric_widget_image)
        });
    }

    let results = join_set.join_all().await;

    let images: Vec<Blob> = results
        .into_iter()
        .filter_map(Result::transpose)
        .collect::<Result<Vec<Blob>, _>>()?;

    Ok(images)
}

pub(crate) fn get_html(images: Vec<Blob>) -> anyhow::Result<String> {
    let mut img_tags = String::new();

    for (idx, blob) in images.iter().enumerate() {
        let encoded = STANDARD.encode(&blob);
        writeln!(
            &mut img_tags,
            r#"    <img src="data:image/png;base64,{}" alt="Image {}" />"#,
            encoded,
            idx + 1
        )?;
    }

    let html = format!(
        r#"<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="UTF-8">
    <title>Embedded Images</title>
</head>
<body>
{}</body>
</html>"#,
        img_tags
    );

    Ok(html)
}
