using System.Media;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Speech.Synthesis;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using static AI_Arduino_Robot.SystemPrompt;

namespace AI_Arduino_Robot
{
    class Program
    {
        private static readonly HttpClient _client = new() { Timeout = TimeSpan.FromMinutes(2) };
        private static string? _ApiKey;
        private static readonly string _ConfigFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AI_Config.Json");
        private static SoundPlayer? _Player;
        public static AI_Config? _AiConfig;
        public static List<ChatMessage>? Messages;

        static async Task Main(string[] args)
        {
            await SetupAsync();

            while (true)
            {
                Console.Write("\nPrompt: ");
                string? UserPrompt = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(UserPrompt)) continue;

                if (_AiConfig!.IsTTSEnabled)
                {
                    _Player?.Stop();
                    _Player?.Dispose();
                }

                AddMessage("user", $"[{DateTime.Now}] {UserPrompt}");

                var ChatRequest = new
                {
                    messages = Messages,
                    model = "openai/gpt-oss-120b",
                    stream = true
                };

                using HttpResponseMessage ChatResponse = await _client.SendAsync(
                    new HttpRequestMessage(HttpMethod.Post, "https://api.groq.com/openai/v1/chat/completions")
                    {
                        Content = JsonContent.Create(ChatRequest)
                    },
                    HttpCompletionOption.ResponseHeadersRead
                );
                if (!ChatResponse.IsSuccessStatusCode)
                {
                    Console.WriteLine(ChatResponse.StatusCode);
                    Console.WriteLine(ChatResponse.Content.Headers);
                    Console.Clear();
                    continue;
                }
                using Stream stream = await ChatResponse.Content.ReadAsStreamAsync();
                using StreamReader reader = new(stream);

                string FullReasoning = "";
                string FullResponse = "";
                bool IsFinishedReasoning = false;

                while (true)
                {
                    string? JsonLine = await reader.ReadLineAsync();
                    if (JsonLine == "data: [DONE]")
                    {
                        break;
                    }
                    if (string.IsNullOrWhiteSpace(JsonLine))
                    {
                        continue;
                    }
                    using JsonDocument doc = JsonDocument.Parse(JsonLine.Substring(6).Trim());
                    StreamChunk? chunk = doc.RootElement.GetProperty("choices")[0].GetProperty("delta").Deserialize<StreamChunk>();
                    if (!string.IsNullOrWhiteSpace(chunk?.Reasoning))
                    {
                        FullReasoning += chunk.Reasoning;
                        Console.ForegroundColor = ConsoleColor.Blue;
                        Console.Write(chunk.Reasoning);
                    }
                    if (!string.IsNullOrWhiteSpace(chunk?.Content))
                    {
                        if (string.IsNullOrWhiteSpace(chunk?.Reasoning) && string.IsNullOrWhiteSpace(chunk?.Channel) && !IsFinishedReasoning)
                        {
                            IsFinishedReasoning = true;
                            Console.WriteLine("\n\n");
                        }
                        FullResponse += chunk?.Content;
                        Console.ForegroundColor = ConsoleColor.White;
                        Console.Write(chunk?.Content);
                    }
                }
                AddMessage("assistant", $"Reasoning:{FullReasoning} | Response:{FullResponse}");

                if (_AiConfig!.IsTTSEnabled)
                {
                    using (SpeechSynthesizer synth = new SpeechSynthesizer())
                    {
                        synth.SelectVoice("Microsoft Naayf");

                        synth.SetOutputToWaveFile("AI_TTS.wav");
                        synth.Speak(FullResponse);

                        synth.SetOutputToNull();
                    }
                    _Player = new SoundPlayer("AI_TTS.wav");
                    _Player.Play();
                }
                

                if (Messages != null)
                {
                    await SaveMessagesAsync(_ConfigFilePath);
                }
                
            }
        }

        private static void AddMessage(string role, string Message)
        {
            Messages?.Add(new ChatMessage { Role = role, Content = Message });
        }

        private static async Task SaveMessagesAsync(string filePath)
        {
            _AiConfig!.Messages = Messages;
            string JsonContent = JsonSerializer.Serialize(_AiConfig);
            await File.WriteAllTextAsync(filePath, JsonContent);
        }

        private static async Task<List<ChatMessage>> GetMessagesAsync(string filePath)
        {
            List<ChatMessage> messages = new List<ChatMessage>();
            if (File.Exists(filePath))
            {
                string JsonContent = await File.ReadAllTextAsync(filePath);
                if (!string.IsNullOrWhiteSpace(JsonContent))
                {
                    JsonDocument Doc = JsonDocument.Parse(JsonContent);
                    messages = Doc.RootElement.GetProperty("messages").Deserialize<List<ChatMessage>>() ?? new List<ChatMessage>();
                }
            }
            else
            {
                Console.WriteLine("Error: the config file doesn't exist");
            }
            return messages;
        }

        private static async Task SetupAsync()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.ForegroundColor = ConsoleColor.White;

            SetupAPIKeyAsync();

            await SetupConfigAsync();

            Messages = await GetMessagesAsync(_ConfigFilePath);
            AddMessage("system", SystemInstructions);
        }

        private static void SetupAPIKeyAsync()
        {
            _ApiKey = Environment.GetEnvironmentVariable("GROQ_API_KEY");
            if (string.IsNullOrWhiteSpace(_ApiKey))
            {
                Console.WriteLine("GROQ_API_KEY is not set!");
                Console.ReadKey();
                return;
            }
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _ApiKey);
        }

        private static async Task SetupConfigAsync()
        {
            string? ConfigJson = await File.ReadAllTextAsync(_ConfigFilePath);
            if (!string.IsNullOrEmpty(ConfigJson))
            {
                _AiConfig = JsonSerializer.Deserialize<AI_Config>(ConfigJson);
                ConfigJson = null;
            }
            else
            {
                return;
            }
        }
    }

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

        [JsonPropertyName("messages")]
        public List<ChatMessage>? Messages { get; set; }
    }

    public class ChatMessage
    {
        [JsonPropertyName("role")]
        public string Role { get; set; } = string.Empty;

        [JsonPropertyName("content")]
        public string Content { get; set; } = string.Empty;
    }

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
}