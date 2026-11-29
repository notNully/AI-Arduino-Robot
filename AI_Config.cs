using System.Text.Json.Serialization;

namespace AI_Arduino_Robot;

public class AI_Config
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "سطاح";

    [JsonPropertyName("model")]
    public string Model { get; set; } = "openai/gpt-oss-120b";

    [JsonPropertyName("tts")]
    public bool IsTTSEnabled { get; set; } = true;

    [JsonPropertyName("streaming")]
    public bool Streaming { get; set; } = true;

    [JsonPropertyName("showthinking")]
    public bool ShowThinking { get; set; } = true;

    [JsonPropertyName("savemessages")]
    public bool SaveMessages { get; set; } = true;
}
