using ChaparCilnet.Models;
using ChaparCilnet.Network;
using NAudio.Wave;
using System.Text.Json;

namespace ChaparCilnet.UI
{
    public class MessageMenuService
    {
        private readonly TcpClientHandler _client;
        private readonly string _username;

        public MessageMenuService(TcpClientHandler client, string username)
        {
            _client = client;
            _username = username;
        }

        public async Task<string?> ShowUserListAsync(List<UserDto> users)
        {
            Console.ForegroundColor = ConsoleColor.DarkYellow;
            Console.WriteLine("\n\t\t\tUsers List");
            Console.ResetColor();

            for (int i = 0; i < users.Count; i++)
            {
                string status = users[i].Status == "online" ? "On" : "Off";
                string unread = users[i].UnreadCount > 0 ? $"({users[i].UnreadCount})" : "";
                Console.WriteLine($"{i + 1}  {status}  {users[i].Username}  {unread}"); 
            }

            Console.WriteLine();
            Console.WriteLine("Touch keyboard -> Back Home page");
            Console.Write("Input (Users number): ");

            string input = Console.ReadLine()!;
            if (int.TryParse(input, out int index) && index >= 1 && index <= users.Count)
            {
                return users[index - 1].Username;
            }
            return null;
        }

        public async Task ShowMessageMenuAsync(string toUser)
        {
            Console.Clear();

            while (true)
            {
                Console.WriteLine($"\n{toUser}");
                Console.WriteLine("1 -> Read messages");
                Console.WriteLine("2 -> Send message");
                Console.WriteLine("Touch keyboard -> Back Home page");
                Console.Write("Input: ");

                var key = Console.ReadKey(true);

                if (key.Key == ConsoleKey.D1 || key.Key == ConsoleKey.NumPad1)
                    await ReadMessagesAsync(toUser);
                else if (key.Key == ConsoleKey.D2 || key.Key == ConsoleKey.NumPad2)
                    await SendMessageMenuAsync(toUser);
                else
                    break;
            }
        }

        private async Task ReadMessagesAsync(string toUser)
        {
            await _client.SendAsync(new { Type = "showmessages", ToUsername = toUser });

            string jsonResponse = await _client.ReceiveAsync();

            if (string.IsNullOrEmpty(jsonResponse) || !jsonResponse.Trim().StartsWith("["))
            {
                Console.WriteLine("Message not found.");
                Console.WriteLine("Touch keyboard -> Back");
                Console.ReadKey(true);
                return;
            }

            var messages = JsonSerializer.Deserialize<List<MessageDto>>(jsonResponse);
            if (messages == null || messages.Count == 0)
            {
                Console.WriteLine("No messages.");
                Console.WriteLine("Touch keyboard -> Back");
                Console.ReadKey(true);
                return;
            }

            Console.WriteLine($"\n{toUser}");

            foreach (var msg in messages)
            {
                string sender = msg.FromUsername == _username ? "You" : toUser;
                string time = DateTime.Now.ToString("HH:mm");

                if (msg.Type == "text")
                {
                    Console.WriteLine($"{time} - {sender}: {msg.TextContent}");
                }
                else if (msg.Type == "voice")
                {
                    Console.WriteLine($"[{time}] {sender}: Voice ({msg.VoiceDurationSec} sec) - Playing...");
                    if (msg.VoiceContent != null && msg.VoiceContent.Length > 0)
                    {
                        await PlayVoiceAsync(msg.VoiceContent);
                    }
                }
                else if (msg.Type == "file")
                {
                    string name = string.IsNullOrEmpty(msg.FileName)
                        ? Path.GetFileName(msg.FilePath ?? "file")
                        : msg.FileName;
                    Console.WriteLine($"[{time}] {sender}: File - {name}");
                    Console.WriteLine($"         Path: {msg.FilePath}");
                }
            }

            Console.WriteLine();
            Console.WriteLine("1 -> Reply");
            Console.WriteLine("Touch keyboard -> Back");
            var key = Console.ReadKey(true);

            if (key.Key == ConsoleKey.D1 || key.Key == ConsoleKey.NumPad1)
                await SendTextAsync(toUser);
        }

        private async Task SendMessageMenuAsync(string toUser)
        {
            Console.Clear();
            Console.WriteLine("\nMessage Type");
            Console.WriteLine("1 -> Text");
            Console.WriteLine("2 -> Voice recording");
            Console.WriteLine("3 -> File");
            Console.WriteLine("Touch keyboard -> Back");
            Console.Write("Input: ");

            var key = Console.ReadKey(true);
            Console.WriteLine();

            if (key.Key == ConsoleKey.D1 || key.Key == ConsoleKey.NumPad1)
                await SendTextAsync(toUser);
            else if (key.Key == ConsoleKey.D2 || key.Key == ConsoleKey.NumPad2)
                await SendVoiceAsync(toUser);
            else if (key.Key == ConsoleKey.D3 || key.Key == ConsoleKey.NumPad3)
                await SendFileAsync(toUser);
        }

        private async Task SendTextAsync(string toUser)
        {
            Console.Write("Message: ");
            string text = Console.ReadLine()!;
            if (string.IsNullOrWhiteSpace(text)) return;

            await _client.SendAsync(new
            {
                Type = "message",
                MessageType = "text",
                FromUsername = _username,
                ToUsername = toUser,
                TextContent = text
            });

            Console.WriteLine("Sent!");
            Console.WriteLine("Touch keyboard -> Back");
            Console.ReadKey(true);
        }

        private async Task SendVoiceAsync(string toUser)
        {
            Console.WriteLine("Tab -> Start recording | Esc -> Stop and send");
            Console.ReadKey(true);

            using var waveIn = new WaveInEvent();
            waveIn.WaveFormat = new WaveFormat(44100, 1);
            var buffer = new List<byte>();
            var startTime = DateTime.Now;

            waveIn.DataAvailable += (s, a) =>
            {
                buffer.AddRange(a.Buffer.Take(a.BytesRecorded));
            };

            waveIn.StartRecording();
            Console.WriteLine("Recording... (Esc -> stop)");

            while (Console.ReadKey(true).Key != ConsoleKey.Escape) { }

            waveIn.StopRecording();

            byte[] wavBytes;
            using (var ms = new MemoryStream())
            {
                using (var writer = new WaveFileWriter(ms, waveIn.WaveFormat))
                {
                    writer.Write(buffer.ToArray(), 0, buffer.Count);
                }
                wavBytes = ms.ToArray();
            }

            int durationSec = (int)(DateTime.Now - startTime).TotalSeconds;
            Console.WriteLine($"{durationSec} sec recorded | {DateTime.Now:dd.MM.yyyy HH:mm}");
            Console.WriteLine("Enter -> Send | Any key -> Cancel");

            var key = Console.ReadKey(true); 
            if (key.Key != ConsoleKey.Enter) return;

            await _client.SendAsync(new
            {
                Type = "message",
                MessageType = "voice",
                FromUsername = _username,
                ToUsername = toUser,
                VoiceContent = wavBytes,
                VoiceDurationSec = durationSec
            });

            Console.WriteLine("Voice sent!");
            Console.WriteLine("Touch keyboard -> Back");
            Console.ReadKey(true);
        }

        private async Task SendFileAsync(string toUser)
        {
            Console.Clear();
            Console.Write("File Path: ");
            string path = Console.ReadLine()!.Trim();

            if (string.IsNullOrWhiteSpace(path))
            {
                Console.WriteLine("Path cannot be empty!");
                Console.ReadKey(true);
                return;
            }

            path = path.Trim('"');

            if (!File.Exists(path))
            {
                Console.WriteLine($"File not found: {path}");
                Console.ReadKey(true);
                return;
            }

            var fileInfo = new FileInfo(path);
            long maxBytes = 15 * 1024 * 1024;
            if (fileInfo.Length > maxBytes)
            {
                Console.WriteLine($"File too large: {fileInfo.Length / 1024 / 1024}MB (limit: 15MB)");
                Console.ReadKey(true);
                return;
            }

            string fileName = Path.GetFileName(path);
            long fileSizeKb = fileInfo.Length / 1024;
            Console.WriteLine($"File: {fileName} ({fileSizeKb} KB)");
            Console.WriteLine("Enter -> Send | Any key -> Cancel");

            if (Console.ReadKey(true).Key != ConsoleKey.Enter) return;

            await _client.SendAsync(new
            {
                Type = "message",
                MessageType = "file",
                FromUsername = _username,
                ToUsername = toUser,
                FilePath = path,
                FileName = fileName
            });

            Console.WriteLine($"{fileName} sent!");
            Console.WriteLine("Touch keyboard -> Back");
            Console.ReadKey(true);
        }

        private async Task PlayVoiceAsync(byte[] voiceData)
        {
            try
            {
                using var ms = new MemoryStream(voiceData);
                using var waveOut = new WaveOutEvent();
                using var reader = new WaveFileReader(ms);
                waveOut.Init(reader);
                waveOut.Play();
                while (waveOut.PlaybackState == PlaybackState.Playing)
                    await Task.Delay(300);
            }
            catch
            {
                Console.WriteLine("Audio could not be played.");
            }
        }
    }
}