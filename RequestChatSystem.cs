using System.Net.Http.Json;
using System.Text.Json;
using static AI_Arduino_Robot.Program;

namespace AI_Arduino_Robot;

class RequestChatSystem
{
    public static async Task<(string Reasoning, string Response, bool IsStatusCodeSuccess, string StatusCode)> SendChatRequestWithStreamingAsync(object Request)
    {
        var (reader, stream, httpResponse, IsStatusCodeSuccess, StatusCode) = await PostForStreamAsync(Request);

        if (!IsStatusCodeSuccess)
        {
            return(string.Empty, string.Empty, false, StatusCode);
        }

        var (Reasoning, Response) = await ReadChatCompletionStreamAsync(reader!, stream!, httpResponse!);

        return (Reasoning, Response, true, StatusCode);
    }

    public static async Task<(StreamReader? Reader, Stream? stream, HttpResponseMessage? Response, bool IsStatusCodeSuccess, string StatusCode)> PostForStreamAsync(object Request)
    {
        HttpResponseMessage response = await _client.SendAsync(
            new HttpRequestMessage(HttpMethod.Post, "https://api.groq.com/openai/v1/chat/completions")
            {
                Content = JsonContent.Create(Request)
            },
            HttpCompletionOption.ResponseHeadersRead
        );
        if (!response.IsSuccessStatusCode)
        {
            Console.WriteLine(Request + "\n");
            Console.WriteLine(await response.Content.ReadAsStringAsync());
            Console.WriteLine(response.StatusCode);
            Console.WriteLine(response.Content.Headers);
            response.Dispose();
            return (null, null, null, false, response.StatusCode.ToString());
        }
        Stream stream = await response.Content.ReadAsStreamAsync();
        StreamReader reader = new(stream);

        return(reader, stream, response, true, response.StatusCode.ToString());
    }

    public static async Task<(string Reasoning, string Response)> ReadChatCompletionStreamAsync(StreamReader reader, Stream stream, HttpResponseMessage httpResponse)
    {
        string FullReasoning = "";
        string FullResponse = "";
        bool IsFinishedReasoning = false;

        while (true)
        {
            string? JsonLine = await reader!.ReadLineAsync();
            if (JsonLine == "data: [DONE]")
                break;

            if (string.IsNullOrWhiteSpace(JsonLine))
                continue;

            using JsonDocument doc = JsonDocument.Parse(JsonLine.Substring(6).Trim());
            StreamChunk? chunk = doc.RootElement.GetProperty("choices")[0].GetProperty("delta").Deserialize<StreamChunk>();

            if (!string.IsNullOrWhiteSpace(chunk?.Reasoning))
            {
                FullReasoning += chunk.Reasoning;
                PrintStreamChunk(chunk!.Reasoning, false);
            }
            if (!string.IsNullOrWhiteSpace(chunk?.Content))
            {
                if (string.IsNullOrWhiteSpace(chunk?.Reasoning) && string.IsNullOrWhiteSpace(chunk?.Channel) && !IsFinishedReasoning)
                {
                    IsFinishedReasoning = true; 
                    Console.WriteLine("\n\n");
                }

                FullResponse += chunk?.Content;
                PrintStreamChunk(chunk!.Content, true);
            }
        }

        reader.Dispose();
        stream.Dispose();
        httpResponse.Dispose();

        return (FullReasoning, FullResponse);
    }

    private static void PrintStreamChunk(string content, bool IsResponse)
    {
        if (IsResponse)
        {
            Console.ForegroundColor = ConsoleColor.White;
            Console.Write(content);
        }
        else
        {
            if (_AiConfig!.ShowThinking)
            {
                Console.ForegroundColor = ConsoleColor.Blue;
                Console.Write(content);
            }
        }
    }

    public static async Task<(string Reasoning, string? Response, bool IsStatusCodeSuccess, string StatusCode)> SendChatRequestAsync(object Request, bool PrintContent = true)
    {
        HttpResponseMessage response = await _client.PostAsJsonAsync("https://api.groq.com/openai/v1/chat/completions", Request);
        if (!response.IsSuccessStatusCode)
        {
            Console.WriteLine(Request + "\n");
            Console.WriteLine(await response.Content.ReadAsStringAsync());
            Console.WriteLine(response.StatusCode);
            Console.WriteLine(response.Content.Headers);
            response.Dispose();
            return (string.Empty, string.Empty, false, response.StatusCode.ToString());
        }

        using JsonDocument doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        ChatMessage? Message = doc.RootElement.GetProperty("choices")[0].GetProperty("message").Deserialize<ChatMessage>();

        if (PrintContent)
        {
            if (_AiConfig!.ShowThinking)
            {
                Console.ForegroundColor = ConsoleColor.Blue;
                Console.Write($"{doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("reasoning").ToString()}\n\n");
            }
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine(Message!.Content);
        }

        return (doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("reasoning").ToString(), Message!.Content, true, response.StatusCode.ToString());
    }
}
