using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AiArduino
{
    class Program
    {
        private static readonly HttpClient client = new() { Timeout = TimeSpan.FromMinutes(2) };

        static async Task Main(string[] args)
        {
            if (!File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AI_Memory.json")))
            {
                File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AI_Memory.json"));
            }

            //reads the file that has the all of the messages
            string fileJsonMessages = await File.ReadAllTextAsync(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AI_Memory.json"));
            var messages = new List<object>();

            if (messages.Count == 0)
            {
                //system prompt telling the ai what to do and other data
                messages.Add(new { role = "system", content = "your name is zaall or Z for short" });
            }

            // a loop to type command and get response from the ai in ollama
            while (true)
            {
                Console.Write("\nCommand: ");
                string UserSayed = Console.ReadLine();

                messages.Add(new { role = "user", content = $"[{DateTime.Now}] {UserSayed}" });

                var request = new
                {
                    model = "qwen3.5:4b",
                    messages = messages,
                    stream = true,
                    think = false,
                };

                //Send Post Http request message to ai on ollama
                using HttpResponseMessage response = await client.SendAsync(
                    new HttpRequestMessage(HttpMethod.Post, "http://127.0.0.1:11434/api/chat")
                    {
                        Content = JsonContent.Create(request)
                    },
                    HttpCompletionOption.ResponseHeadersRead
                );
                response.EnsureSuccessStatusCode();

                //Creating stream for Streaming
                using Stream stream = await response.Content.ReadAsStreamAsync();
                using StreamReader reader = new(stream);


                string FullThinking = "";
                string FullResponse = "";
                bool FinishedThinking = false;

                while (true)
                {
                    //read Chunk
                    string? Json = await reader.ReadLineAsync();
                    if (!string.IsNullOrWhiteSpace(Json))
                    {
                        //Make Chunk json to AIResponse Class
                        AIResponse? Chunk = JsonSerializer.Deserialize<AIResponse>(Json);
                        Message? ChunkMessage = Chunk?.Message;

                        //if json has thinking then store it in FullThinking and print it
                        //if json has Content then store it in FullResponse and print it

                        if (!string.IsNullOrWhiteSpace(ChunkMessage?.Thinking))
                        {
                            FullThinking += ChunkMessage.Thinking;
                            Console.ForegroundColor = ConsoleColor.Cyan;
                            Console.Write(ChunkMessage?.Thinking);
                        }

                        if (!string.IsNullOrWhiteSpace(ChunkMessage?.Content))
                        {
                            FullResponse += ChunkMessage?.Content;
                            Console.ForegroundColor = ConsoleColor.White;
                            if (string.IsNullOrWhiteSpace(ChunkMessage.Thinking) && !FinishedThinking && request.think == true)
                            {
                                FinishedThinking = true;
                                Console.WriteLine("\n\nZeel");
                            }
                            Console.Write(ChunkMessage?.Content);
                        }

                        //if Ai has finished writing response then stop
                        if (Chunk?.Done == true)
                        {
                            break;
                        }
                    }
                    //if the stream reader ends then stop
                    if (Json == null)
                        break;
                }
                messages.Add(new { role = "Computer", content = $"[{DateTime.Now}] thinking:{FullThinking} Response:{FullResponse}" });
                Console.ResetColor();
                Console.Write("\n");
                string MessagesJson = JsonSerializer.Serialize(messages);
                await File.WriteAllTextAsync(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AI_Memory.json"), MessagesJson);
            }
        }

        public class Message
        {
            [JsonPropertyName("role")]
            public string? Role { get; set; }

            [JsonPropertyName("content")]
            public string? Content { get; set; }

            [JsonPropertyName("thinking")]
            public string? Thinking { get; set; }
        }

        public class AIResponse
        {
            [JsonPropertyName("model")]
            public string? AiModel { get; set; }

            [JsonPropertyName("created_at")]
            public DateTimeOffset? CreatedAt { get; set; }

            [JsonPropertyName("message")]
            public Message? Message { get; set; }

            [JsonPropertyName("done")]
            public bool? Done { get; set; }

            [JsonPropertyName("done_reason")]
            public string? DoneReason { get; set; }

            [JsonPropertyName("total_duration")]
            public long? TotalDuration { get; set; }

            [JsonPropertyName("load_duration")]
            public long? LoadDuration { get; set; }

            [JsonPropertyName("prompt_eval_count")]
            public int? PromptEvalCount { get; set; }

            [JsonPropertyName("prompt_eval_cached_count")]
            public int? PromptEvalCachedCount { get; set; }

            [JsonPropertyName("prompt_eval_duration")]
            public long? PromptEvalDuration { get; set; }

            [JsonPropertyName("eval_count")]
            public int? EvalCount { get; set; }

            [JsonPropertyName("eval_duration")]
            public long? EvalDuration { get; set; }
        }
    }
}