using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.SleekFinFallback.Helpers;

/// <summary>Payload File Transformation passes to the callback (same contract SleekFin uses).</summary>
public sealed class PatchRequestPayload
{
    [JsonPropertyName("contents")]
    public string? Contents { get; set; }
}
