using NAudio.Wave;
using System.Media;
using System.Net.Http.Json;
using System.Reflection;
using System.Speech.Synthesis;
using static AI_Arduino_Robot.Init;
using static AI_Arduino_Robot.MessagesSystem;
using static AI_Arduino_Robot.RequestChatSystem;

namespace AI_Arduino_Robot
{
    class Program
    {
        //todo: make a system to add your own System Prompt with the feature to include variables from the config like the name
        //todo: make a system to give more info to what happend for the ai like just started the program

        public static string? _ApiKey;
        public static readonly HttpClient _client = new() { Timeout = TimeSpan.FromMinutes(2) };
        public static readonly string _ConfigFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AI_Config.Json");
        public static readonly string _MemoryFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AI_Memory.Json");
        public static readonly string _SystemPromptFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AI_System_Prompt.Json");
        public static AI_Config? _AiConfig;

        static async Task Main(string[] args)
        {
            await SetupAsync();

            while (true)
            {
                Console.Write("\nPrompt: ");
                string? UserPrompt = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(UserPrompt)) continue;

                if (_AiConfig!.IsTTSEnabled)
                    AudioPlayer.StopSound();

                AddMessage("user", $"[{DateTime.Now}] {UserPrompt}");

                var Request = new
                {
                    messages = Messages,
                    model = _AiConfig.Model,
                    stream = _AiConfig.Streaming
                };

                var (Reasoning, Response, IsStatusCodeSuccess, StatusCode) = ("", "", true, "");

                if (_AiConfig.Streaming)
                {
                    (Reasoning, Response, IsStatusCodeSuccess, StatusCode) = await SendChatRequestWithStreamingAsync(Request);
                }
                else
                {
                    (Reasoning, Response, IsStatusCodeSuccess, StatusCode) = await SendChatRequestAsync(Request);
                }

                if (!IsStatusCodeSuccess)
                {
                    if (StatusCode == "TooManyRequests")
                    {
                        Console.WriteLine("خطأ برمجي: انتظر قليلن انت ارسلت طلبات كثيره");
                    }
                    AddMessage("assistant", StatusCode);
                    continue;
                }

                AddMessage("assistant", Response!);

                if (_AiConfig!.IsTTSEnabled)
                {
                    SpeakAsync(Response!);
                }
            }
        }

        public static async Task SpeakAsync(string response)
        {
            string safeInput = response.Length > 200 ? response[..200] : response;

            var ttsPayload = new
            {
                model = "canopylabs/orpheus-arabic-saudi",
                input = safeInput,
                voice = "sultan",
                response_format = "wav"
            };

            var request = new HttpRequestMessage(HttpMethod.Post, "https://api.groq.com/openai/v1/audio/speech")
            {
                Content = JsonContent.Create(ttsPayload)
            };

            HttpResponseMessage ttsResponse = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
            ttsResponse.EnsureSuccessStatusCode();

            Stream networkStream = await ttsResponse.Content.ReadAsStreamAsync();

            // 1. Read 44-byte WAV header
            byte[] wavHeader = new byte[44];
            await networkStream.ReadExactlyAsync(wavHeader);

            int sampleRate = BitConverter.ToInt32(wavHeader, 24);
            short channels = BitConverter.ToInt16(wavHeader, 22);
            short bitsPerSample = BitConverter.ToInt16(wavHeader, 34);

            // 2. 2 MB buffer fits an entire 200-char WAV clip with zero Task.Delay throttling
            var waveFormat = new WaveFormat(sampleRate, bitsPerSample, channels);
            var buffer = new BufferedWaveProvider(waveFormat)
            {
                DiscardOnBufferOverflow = false,
                ReadFully = true
            };

            // 3. Parameterless WaveOut uses background event callbacks out of the box
            var waveOut = new WaveOut
            {
                BufferMilliseconds = 30,
                NumberOfBuffers = 2
            };
            waveOut.Init(buffer);
            waveOut.PlaybackStopped += (s, e) => _ = Task.Run(() => waveOut.Dispose());

            // 4. Grab the first 4KB packet and start audio immediately
            byte[] firstChunk = new byte[4096];
            int firstRead = await networkStream.ReadAsync(firstChunk);
            if (firstRead == 0)
            {
                waveOut.Dispose();
                networkStream.Dispose();
                ttsResponse.Dispose();
                request.Dispose();
                return;
            }

            buffer.AddSamples(firstChunk, 0, firstRead);
            waveOut.Play();

            // 5. Dump remaining packets into RAM as fast as they arrive
            _ = Task.Run(async () =>
            {
                byte[] chunk = new byte[4096];
                int bytesRead;
                try
                {
                    while ((bytesRead = await networkStream.ReadAsync(chunk)) > 0)
                    {
                        buffer.AddSamples(chunk, 0, bytesRead);
                    }
                }
                finally
                {
                    buffer.ReadFully = false;
                    networkStream.Dispose();
                    ttsResponse.Dispose();
                    request.Dispose();
                }
            });
        }
    }
}