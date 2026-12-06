use aws_config::{BehaviorVersion, Region, profile::ProfileFileCredentialsProvider};
use aws_runtime::env_config::file::EnvConfigFileKind;
use aws_sdk_cloudwatch::Client;
use clap::Parser;
use dashboard::{get_dashboard_images, get_html};

mod dashboard;

#[tokio::main(flavor = "current_thread")]
async fn main() {
    tracing_subscriber::fmt()
        .with_writer(std::io::stderr)
        .init();

    let args = dashboard::DashboardArgs::parse();

    let mut config_loader =
        aws_config::defaults(BehaviorVersion::latest()).region(Region::new(args.region.clone()));

    if let Some(profile_name) = args.profile_name.clone() {
        config_loader = config_loader.profile_name(profile_name);
    }

    if let Some(creds_path) = args.creds_path {
        let profile_files = aws_runtime::env_config::file::EnvConfigFiles::builder()
            .with_file(EnvConfigFileKind::Credentials, creds_path)
            .build();

        let mut credentials_provider =
            ProfileFileCredentialsProvider::builder().profile_files(profile_files);

        if let Some(profile_name) = args.profile_name {
            credentials_provider = credentials_provider.profile_name(profile_name);
        }

        let credentials_provider = credentials_provider.build();

        config_loader = config_loader.credentials_provider(credentials_provider);
    }

    let config = config_loader.load().await;

    let client = Client::new(&config);

    let dashboard_layout = dashboard::get_dashboard_layout(&args.name, &client)
        .await
        .unwrap();

    let images = get_dashboard_images(&client, dashboard_layout, args.hours)
        .await
        .unwrap();

    let html = get_html(images).unwrap();

    println!("{html}");
}
