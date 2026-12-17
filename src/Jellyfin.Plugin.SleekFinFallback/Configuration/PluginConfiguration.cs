using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.SleekFinFallback.Configuration;

public sealed class PluginConfiguration : BasePluginConfiguration
{
    public const string CustomTheme = "Custom";
    public const string NoTheme = "None";
    public const string DefaultTheme = "Obsidian";

    public static readonly string[] JellyThemes = ["Obsidian", "Solaris", "Nebula", "Ember", "Void", "Phantom"];

    public const string DefaultFallbackCss =
        """
        /* Applied after the theme, only on devices that get the fallback.
           JellyThemes settings: https://github.com/kingchenc/JellyThemes */
        :root {
            /* Jellyfin logo with the server name next to it */
            --jt-logo: normal;
            --jt-logo-banner: contain;
            --jt-server-name: 1;

            /* Hide "Movies" / "Shows" under the My Media tiles */
            --jt-library-labels: none;

            /* Hide the theme credit footer */
            --jt-footer: none;

            /* Lighter effects for older TVs */
            --jt-tv-blur: none;
            --jt-tv-glow: 0 0 0 3px var(--jt-accent);
            --jt-tv-glow-s: none;
            --jt-tv-motion: 0s;
        }
        """;

    private string _theme = DefaultTheme;
    private string _customThemeUrl = string.Empty;

    public bool Enabled { get; set; } = true;

    /// <summary>One of <see cref="JellyThemes"/>, <see cref="CustomTheme"/> or <see cref="NoTheme"/>.</summary>
    public string Theme
    {
        get => _theme;
        set
        {
            string theme = value?.Trim() ?? string.Empty;
            _theme = Array.IndexOf(JellyThemes, theme) >= 0 || theme == CustomTheme || theme == NoTheme
                ? theme
                : DefaultTheme;
        }
    }

    /// <summary>Stylesheet URL used when <see cref="Theme"/> is <see cref="CustomTheme"/>.</summary>
    public string CustomThemeUrl
    {
        get => _customThemeUrl;
        set => _customThemeUrl = value?.Trim() ?? string.Empty;
    }

    private string? _fallbackCss;

    /// <summary>CSS applied after the theme. Setting null restores <see cref="DefaultFallbackCss"/>.</summary>
    public string? FallbackCss
    {
        get => _fallbackCss ?? DefaultFallbackCss;
        set => _fallbackCss = value;
    }

    public string? ResolveThemeUrl()
    {
        if (Theme == NoTheme)
        {
            return null;
        }

        if (Theme == CustomTheme)
        {
            return IsSafeUrl(CustomThemeUrl) ? CustomThemeUrl : null;
        }

        return $"https://cdn.jsdelivr.net/gh/kingchenc/JellyThemes@master/Themes/{Theme}/{Theme}.css";
    }

    private static bool IsSafeUrl(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out Uri? uri)
        && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
        && url.IndexOfAny(['"', '\'', '\\', '(', ')', '<', '>', ' ']) < 0;
}
