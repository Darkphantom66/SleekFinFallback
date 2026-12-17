using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.SleekFinFallback.Configuration;

public sealed class PluginConfiguration : BasePluginConfiguration
{
    public const string CustomTheme = "Custom";
    public const string NoTheme = "None";
    public const string DefaultTheme = "Obsidian";

    public static readonly string[] JellyThemes = ["Obsidian", "Solaris", "Nebula", "Ember", "Void", "Phantom"];

    /// <summary>Theme options a new install starts with (JellyThemes CSS variables).</summary>
    public const string DefaultThemeVariables =
        """
        {"--jt-logo":"normal","--jt-logo-banner":"contain","--jt-server-name":"1","--jt-library-labels":"none","--jt-footer":"none","--jt-tv-blur":"none","--jt-tv-glow":"0 0 0 3px var(--jt-accent)","--jt-tv-glow-s":"none","--jt-tv-motion":"0s"}
        """;

    public const string DefaultFallbackCss =
        """
        /* Extra CSS for devices that get the fallback.
           It comes after the theme options, so anything here wins over them. */
        """;

    // The 1.0 default. Installs that never edited it are moved to the new default,
    // because its values now come from the theme options and would override them.
    private const string LegacyDefaultFallbackCss =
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

    private static readonly Regex VariableName = new("^--jt-[a-z0-9-]{1,48}$", RegexOptions.CultureInvariant);

    private string _theme = DefaultTheme;
    private string _customThemeUrl = string.Empty;
    private string? _themeVariables;
    private string? _fallbackCss;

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

    /// <summary>
    /// JSON object of JellyThemes CSS variables set by the switches and sliders on the settings page,
    /// e.g. {"--jt-header-width":"93.4%"}. Setting null restores <see cref="DefaultThemeVariables"/>.
    /// </summary>
    public string? ThemeVariables
    {
        get => _themeVariables ?? DefaultThemeVariables;
        set => _themeVariables = value;
    }

    /// <summary>CSS applied after the theme options. Setting null restores <see cref="DefaultFallbackCss"/>.</summary>
    public string? FallbackCss
    {
        get => _fallbackCss ?? DefaultFallbackCss;
        set => _fallbackCss = value is not null && Squash(value) == Squash(LegacyDefaultFallbackCss) ? null : value;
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

    /// <summary>Turns <see cref="ThemeVariables"/> into a :root block, skipping anything malformed or unsafe.</summary>
    public string BuildThemeVariablesCss()
    {
        Dictionary<string, string>? variables;
        try
        {
            variables = string.IsNullOrWhiteSpace(ThemeVariables)
                ? null
                : JsonSerializer.Deserialize<Dictionary<string, string>>(ThemeVariables);
        }
        catch (JsonException)
        {
            variables = null;
        }

        if (variables is null || variables.Count == 0)
        {
            return string.Empty;
        }

        var css = new StringBuilder(":root {\n");
        int written = 0;
        foreach ((string name, string value) in variables)
        {
            if (VariableName.IsMatch(name) && IsSafeValue(value))
            {
                css.Append("    ").Append(name).Append(": ").Append(value.Trim()).Append(";\n");
                written++;
            }
        }

        return written == 0 ? string.Empty : css.Append("}\n").ToString();
    }

    private static bool IsSafeValue(string? value) =>
        !string.IsNullOrWhiteSpace(value)
        && value.Length <= 400
        && value.IndexOfAny([';', '{', '}', '<', '>', '\\', '\r', '\n']) < 0
        && value.Count(c => c == '"') % 2 == 0;

    private static bool IsSafeUrl(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out Uri? uri)
        && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
        && url.IndexOfAny(['"', '\'', '\\', '(', ')', '<', '>', ' ']) < 0;

    private static string Squash(string text) => Regex.Replace(text, "\\s+", string.Empty);
}
