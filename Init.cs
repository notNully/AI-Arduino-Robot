using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using static AI_Arduino_Robot.MessagesSystem;
using static AI_Arduino_Robot.Program;
using static AI_Arduino_Robot.SystemPrompt;

namespace AI_Arduino_Robot;

static class Init
{
    public static async Task SetupAsync()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.ForegroundColor = ConsoleColor.White;

        SetupAPIKeyAsync();

        await SetupConfigAsync();

        await SetupMessagesAsync();
    }

    public static async Task SetupMessagesAsync()
    {
        Messages = await GetMessagesAsync(_MemoryFilePath);
        if (Messages.Count <= 0)
        {
            AddMessage("system", SystemInstructions);
        }
        else
        {
            Messages[0] = new ChatMessage { Role = "system", Content = SystemInstructions };
        }
    }

    public static void SetupAPIKeyAsync()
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

    public static async Task SetupConfigAsync()
    {
        
        if (File.Exists(_ConfigFilePath))
        {
            string? ConfigJson;
            if (!string.IsNullOrEmpty(await File.ReadAllTextAsync(_ConfigFilePath)))
            {
                ConfigJson = await File.ReadAllTextAsync(_ConfigFilePath);
                try
                {
                    _AiConfig = JsonSerializer.Deserialize<AI_Config>(ConfigJson);
                }
                catch (JsonException ex)
                {
                    Console.WriteLine($"Error: the ai config is typed wrong\nFULL ERROR:\n");
                    Console.WriteLine($"{ex}");
                    Console.WriteLine($"{ex.Message}");
                    Console.ReadLine();
                    Environment.Exit(0);
                }
                ConfigJson = null;
            }
            else
            {
                ConfigJson = JsonSerializer.Serialize(_AiConfig);
                File.WriteAllText(_ConfigFilePath, ConfigJson);
            }
        }
        else
        {
            Console.WriteLine("Warning: didn't find the 'AI_Config.json', creating one");
            _AiConfig = new AI_Config { Name = "سطاح", Model = "openai/gpt-oss-120b", IsTTSEnabled = true, Streaming = true, ShowThinking = true, SaveMessages = true };
            string ConfigJson = JsonSerializer.Serialize(_AiConfig);
            await File.AppendAllTextAsync(_ConfigFilePath, ConfigJson);
        }
    }
}
