using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.CloudWatchDashboard.Configuration;

public class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>Absolute path to the cw-dashboard-to-html-cli binary.</summary>
    public string CliPath { get; set; } = "/usr/local/bin/cw-dashboard-to-html-cli";

    public string DashboardName { get; set; } = string.Empty;

    public string Region { get; set; } = "us-east-1";

    /// <summary>Optional AWS profile name (--profile-name).</summary>
    public string ProfileName { get; set; } = string.Empty;

    /// <summary>Optional path to an AWS credentials file (--creds-path).</summary>
    public string CredsPath { get; set; } = string.Empty;

    public int TimeoutSeconds { get; set; } = 60;

    /// <summary>Time range (past N hours) used when the viewer page first opens.</summary>
    public int DefaultHours { get; set; } = 3;
}
