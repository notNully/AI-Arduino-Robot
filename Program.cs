using System.Data;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Media;

namespace AI_Arduino_Robot
{
    class Program
    {
        private static readonly HttpClient client = new() { Timeout = TimeSpan.FromMinutes(2) };
        private static string? apiKey;

        static async Task Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            apiKey = Environment.GetEnvironmentVariable("GROQ_API_KEY");
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                Console.WriteLine("GROQ_API_KEY is not set!");
                Console.ReadKey();
                return;
            }
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

            while (true)
            {
                Console.Write("Prompt:");
                string UserPrompt = Console.ReadLine();

                var ChatRequest = new
                {
                    messages = new[]
                    {
                        new
                        {
                            role = "user",
                            content = UserPrompt

                        }
                    },
                    model = "openai/gpt-oss-120b"
                };

                HttpResponseMessage ChatResponse = await client.PostAsJsonAsync("https://api.groq.com/openai/v1/chat/completions", ChatRequest);
                ChatResponse.EnsureSuccessStatusCode();

                using JsonDocument doc = JsonDocument.Parse(await ChatResponse.Content.ReadAsStringAsync());
                string? content = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
                Console.WriteLine(content);

                var VoiceRequest = new
                {
                    model = "canopylabs/orpheus-v1-english",
                    input = content,
                    voice = "austin",
                    response_format = "wav"
                };
                HttpResponseMessage VoiceResponse = await client.PostAsJsonAsync("https://api.groq.com/openai/v1/audio/speech", VoiceRequest);
                if (!VoiceResponse.IsSuccessStatusCode)
                {
                    string errorDetails = await VoiceResponse.Content.ReadAsStringAsync();
                    Console.WriteLine($"Error {(int)VoiceResponse.StatusCode}: {errorDetails}");
                    return;
                }
                File.WriteAllBytes("output.wav", await VoiceResponse.Content.ReadAsByteArrayAsync());
                
                SoundPlayer player = new SoundPlayer("output.wav");
                player.Play();
            }
        }
    }
}