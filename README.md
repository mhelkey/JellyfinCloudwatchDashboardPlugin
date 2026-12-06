# JellyfinCloudwatchDashboardPlugin
A lightweight Jellyfin plugin to render an AWS Cloudwatch dashboard in the Admin console.

It has two parts:

- **`cw-dashboard-to-html-cli`** (Rust): fetches a CloudWatch dashboard, renders each metric widget to a PNG, and
  prints a self-contained HTML page to stdout.
- **`Jellyfin.Plugin.CloudWatchDashboard`** (.NET): adds a **CloudWatch** page to the Jellyfin admin sidebar that
  runs the CLI on the server and shows the result. Only admins can use it.

Targets Jellyfin **12.4** (.NET 10). For another server version, change `JellyfinVersion` and `TargetFramework`
in the `.csproj`.

## Requirements

- Rust toolchain (for the CLI) and the .NET 10 SDK (for the plugin).
- AWS credentials with `cloudwatch:GetDashboard` and `cloudwatch:GetMetricWidgetImage`.

## Install

Paths below are for a Linux server using the official Jellyfin package (data in `/var/lib/jellyfin`, service user
`jellyfin`). Adjust them for other setups; in Docker the plugin folder is `/config/plugins`, and the CLI and
credentials must be mounted into the container.

1. **Build the CLI** for the server's architecture and install it:
   ```sh
   cd cw-dashboard-to-html-cli && cargo build --release
   sudo install -m 755 target/release/cw-dashboard-to-html-cli /usr/local/bin/
   ```
   To build for an ARM server from an x86 machine, use [`cross`](https://github.com/cross-rs/cross):
   `cross build --release --target aarch64-unknown-linux-gnu`.

2. **Build the plugin** (the DLL works on any architecture):
   ```sh
   dotnet publish Jellyfin.Plugin.CloudWatchDashboard -c Release -o out
   ```

3. **Install the plugin** and restart Jellyfin:
   ```sh
   sudo mkdir -p /var/lib/jellyfin/plugins/CloudWatchDashboard_1.0.0.0
   sudo cp out/Jellyfin.Plugin.CloudWatchDashboard.dll /var/lib/jellyfin/plugins/CloudWatchDashboard_1.0.0.0/
   sudo chown -R jellyfin:jellyfin /var/lib/jellyfin/plugins/CloudWatchDashboard_1.0.0.0
   sudo systemctl restart jellyfin
   ```

4. **Give the `jellyfin` user AWS credentials**, for example:
   ```sh
   sudo install -d -o jellyfin -g jellyfin -m 700 /var/lib/jellyfin/.aws
   sudo install -o jellyfin -g jellyfin -m 600 credentials /var/lib/jellyfin/.aws/credentials
   ```
   Then check that the CLI works as that user:
   ```sh
   sudo -u jellyfin cw-dashboard-to-html-cli --name <dashboard> --region <region> \
     --creds-path /var/lib/jellyfin/.aws/credentials > /dev/null
   ```

5. **Configure it:** in Jellyfin, open *Dashboard → CloudWatch*, expand **Settings**, fill in the CLI path,
   dashboard name and region (plus an optional profile and credentials file), and click Save.

## Usage

Open *Dashboard → CloudWatch*. Use the time bar (1h / 3h / 12h / 1d / 3d / 1w, or a custom number of hours) to
change the range shown in every graph; your last pick is remembered in the browser.

The CLI can also be run on its own:

```sh
cw-dashboard-to-html-cli --name <dashboard> --region <region> \
  [--profile-name <profile>] [--creds-path <credentials file>] [--hours <N>] > dashboard.html
```
