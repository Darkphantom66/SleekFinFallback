using Jellyfin.Plugin.SleekFinFallback.Configuration;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.SleekFinFallback;

public sealed class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
    public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
        : base(applicationPaths, xmlSerializer)
    {
        Instance = this;
    }

    public static Plugin? Instance { get; private set; }

    public override Guid Id => Guid.Parse("6ce64e1a-bc0b-4939-9990-2f6aac0c4041");

    public override string Name => "SleekFin Fallback";

    public override string Description =>
        "Shows a CSS theme instead of SleekFin on devices whose browser can't run SleekFin, such as older LG and Samsung TVs.";

    public IEnumerable<PluginPageInfo> GetPages()
    {
        yield return new PluginPageInfo
        {
            Name = Name,
            EnableInMainMenu = true,
            DisplayName = Name,
            MenuIcon = "tv",
            EmbeddedResourcePath = $"{GetType().Namespace}.Configuration.config.html"
        };
    }
}
