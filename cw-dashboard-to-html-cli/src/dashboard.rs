use std::path::PathBuf;

use clap::Parser;

/// Simple program to greet a person
#[derive(Parser, Debug)]
#[command(long_about = None)]
pub(crate) struct DashboardArgs {
    /// Name of the dashboard
    #[arg(long)]
    pub(crate) name: String,

    #[arg(long)]
    pub(crate) region: String,

    #[arg(long)]
    pub(crate) profile_name: Option<String>,

    #[arg(long)]
    pub(crate) creds_path: Option<PathBuf>,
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
