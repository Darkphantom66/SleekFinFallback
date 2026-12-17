using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Jellyfin.Plugin.SleekFinFallback.Configuration;

namespace Jellyfin.Plugin.SleekFinFallback.Helpers;

/// <summary>File Transformation callback for Jellyfin Web's index.html.</summary>
public static class IndexHtmlPatch
{
    private const string ConfigPlaceholder = "__SLEEKFIN_FALLBACK_CONFIG__";
    private const string GuardResource = "Jellyfin.Plugin.SleekFinFallback.Inject.fallback-guard.js";

    // Removes our own script if the page is transformed more than once.
    private static readonly Regex PreviousGuard = new(
        "<script\\b[^>]*\\bdata-sleekfin-fallback-guard\\b[^>]*>[\\s\\S]*?</script>",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex MetaCharset = new(
        "<meta\\b[^>]*\\bcharset\\s*=[^>]*>",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex HeadOpen = new(
        "<head\\b[^>]*>",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Lazy<string> GuardTemplate = new(LoadGuardTemplate);

    public static string IndexHtml(PatchRequestPayload payload)
    {
        string contents = payload?.Contents ?? string.Empty;
        if (contents.Length == 0)
        {
            return contents;
        }

        contents = PreviousGuard.Replace(contents, string.Empty);

        PluginConfiguration? configuration = Plugin.Instance?.Configuration;
        if (configuration is null || !configuration.Enabled)
        {
            return contents;
        }

        string script = $"<script data-sleekfin-fallback-guard>{BuildGuard(configuration)}</script>";

        // As early as possible so it runs before any SleekFin asset, but after <meta charset>
        // so the charset declaration stays within the first 1024 bytes.
        Match anchor = MetaCharset.Match(contents);
        if (!anchor.Success)
        {
            anchor = HeadOpen.Match(contents);
        }

        if (!anchor.Success)
        {
            return contents;
        }

        int insertAt = anchor.Index + anchor.Length;
        return contents.Insert(insertAt, script);
    }

    internal static string BuildGuard(PluginConfiguration configuration)
    {
        var css = new StringBuilder();
        string? themeUrl = configuration.ResolveThemeUrl();
        if (themeUrl is not null)
        {
            css.Append("@import url(\"").Append(themeUrl).Append("\");\n");
        }

        // Order: theme, then the switches/sliders, then the free-form Fallback CSS (wins ties).
        css.Append(configuration.BuildThemeVariablesCss());
        css.Append(configuration.FallbackCss ?? string.Empty);

        // The default encoder escapes <, >, & and quotes, so the JSON can't close the script tag.
        string json = JsonSerializer.Serialize(new Dictionary<string, string> { ["css"] = css.ToString() });
        return GuardTemplate.Value.Replace(ConfigPlaceholder, json, StringComparison.Ordinal);
    }

    private static string LoadGuardTemplate()
    {
        using Stream stream = typeof(IndexHtmlPatch).Assembly.GetManifestResourceStream(GuardResource)
            ?? throw new InvalidOperationException($"Missing embedded resource {GuardResource}.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return Minify(reader.ReadToEnd());
    }

    // Drops comments and indentation to keep the injected script small. The guard is hand-written ES5
    // with no comment markers inside strings or regexes, so this simple pass is safe for it.
    private static string Minify(string source)
    {
        source = Regex.Replace(source, "/\\*[\\s\\S]*?\\*/", string.Empty);
        var lines = source.Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.Length > 0 && !line.StartsWith("//", StringComparison.Ordinal));
        return string.Join("\n", lines);
    }
}
