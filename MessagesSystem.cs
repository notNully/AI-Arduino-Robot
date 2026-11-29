using System.Net.Http.Json;
using System.Text.Json;
using static AI_Arduino_Robot.Program;

namespace AI_Arduino_Robot;

class MessagesSystem
{
    public static List<ChatMessage>? Messages;

    public static void AddMessage(string role, string Message)
    {
        Messages?.Add(new ChatMessage { Role = role, Content = Message });
    }

    public static async Task SaveMessagesAsync(string filePath)
    {
        if (_AiConfig!.SaveMessages)
        {
            string JsonContent = JsonSerializer.Serialize(Messages);
            await File.WriteAllTextAsync(filePath, JsonContent);
        }
    }

    public static async Task<List<ChatMessage>> GetMessagesAsync(string filePath)
    {
        List<ChatMessage> messages = new List<ChatMessage>();
        if (File.Exists(filePath))
        {
            string JsonContent;
            if (!string.IsNullOrWhiteSpace(await File.ReadAllTextAsync(filePath)))
            {
                JsonContent = await File.ReadAllTextAsync(filePath);
                messages = JsonSerializer.Deserialize<List<ChatMessage>>(JsonContent) ?? new List<ChatMessage>();
            }
            else
            {
                JsonContent = JsonSerializer.Serialize(messages);
                File.WriteAllText(_MemoryFilePath, JsonContent);
            }
        }
        else
        {
            Console.WriteLine("Warning: didn't find the 'AI_Memory.json', creating one");
            string JsonContent = JsonSerializer.Serialize(messages);
            await File.AppendAllTextAsync(_MemoryFilePath, JsonContent);
        }
        return messages;
    }
}
