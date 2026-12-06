using Jellyfin.Plugin.CloudWatchDashboard.Configuration;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.CloudWatchDashboard;

public class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
    public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
        : base(applicationPaths, xmlSerializer)
    {
        Instance = this;
    }

    public static Plugin? Instance { get; private set; }

    public override string Name => "CloudWatch Dashboard";

    public override Guid Id => Guid.Parse("abbc31c3-b653-452b-8e8a-7015a55852eb");

    public override string Description => "Renders an AWS CloudWatch dashboard in the Jellyfin admin dashboard.";

    public IEnumerable<PluginPageInfo> GetPages()
    {
        var ns = GetType().Namespace;
        // One page for both viewing and settings: listed in the admin sidebar, and its
        // Name matches the plugin so the Plugins page's settings link opens it too.
        return
        [
            new PluginPageInfo
            {
                Name = Name,
                DisplayName = "CloudWatch",
                EmbeddedResourcePath = $"{ns}.Web.viewPage.html",
                EnableInMainMenu = true,
                MenuIcon = "insights",
            },
        ];
    }
}
