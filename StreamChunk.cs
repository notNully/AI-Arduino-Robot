using System.Text.Json.Serialization;

namespace AI_Arduino_Robot;

public class StreamChunk
{
    [JsonPropertyName("role")]
    public string? Role { get; set; }

    [JsonPropertyName("content")]
    public string? Content { get; set; }

    [JsonPropertyName("reasoning")]
    public string? Reasoning { get; set; }

    [JsonPropertyName("channel")]
    public string? Channel { get; set; }
}
