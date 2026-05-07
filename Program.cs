using ChaparCilnet.Models;
using ChaparCilnet.Network;
using ChaparCilnet.Services;
using ChaparCilnet.UI;
using NAudio.Wave;
using System.Text.Json;

namespace ChaparCilnet
{
    public class Program
    {
        static async Task Main(string[] args)
        {
            TcpClientHandler client = new TcpClientHandler();
            client.Connect("127.0.0.1", 5000);

            AuthClientService auth = new AuthClientService(client);
            string username = await auth.LoginAsync();

            if (string.IsNullOrEmpty(username))
            {
                Console.WriteLine("Login failed. Exiting...");
                return;
            }

    
            client.StartListening(json =>
            {
                try
                {
                    using var doc = JsonDocument.Parse(json);
                    var root = doc.RootElement;

                    if (!root.TryGetProperty("Type", out var typeProp))
                    {
                        return;
                    }
                    
                    string type = typeProp.GetString()?.ToLower() ?? "";

                    if (type == "message")
                    {
                        var msg = JsonSerializer.Deserialize<MessageDto>(json);
                        if (msg == null) return;

                        string time = DateTime.Now.ToString("HH:mm");
                        Console.WriteLine();

                        if (msg.Type == "text")
                        {
                            Console.ForegroundColor = ConsoleColor.Cyan;
                            Console.WriteLine($"[{time}] {msg.FromUsername}: {msg.TextContent}");
                            Console.ResetColor();
                        }
                        else if (msg.Type == "voice")
                        {
                            Console.ForegroundColor = ConsoleColor.Green;
                            Console.WriteLine($"{time} {msg.FromUsername}: Voice ({msg.VoiceDurationSec} sec) - Playing...");
                            Console.ResetColor();
                            if (msg.VoiceContent != null && msg.VoiceContent.Length > 0)
                            {
                                _ = PlayVoiceAsync(msg.VoiceContent);
                            }
                        }
                        else if (msg.Type == "file")
                        {
                            string name = string.IsNullOrEmpty(msg.FileName)
                                ? Path.GetFileName(msg.FilePath ?? "file")
                                : msg.FileName;
                            Console.ForegroundColor = ConsoleColor.Yellow;
                            Console.WriteLine($"{time} {msg.FromUsername}: File - {name}");
                            Console.WriteLine($"         Path: {msg.FilePath}");
                            Console.ResetColor();
                        }
                    }
                }
                catch { }
            });

            Menu menu = new Menu();

            while (true)
            {
                menu.ShowMenu();
                int choice = menu.GetChoice();

                if (choice == 1)
                {
                    await client.SendAsync(new { Type = "showusers" });
                    string jsonResponse = await client.ReceiveAsync();

                    var users = JsonSerializer.Deserialize<List<UserDto>>(jsonResponse);
                    if (users == null || users.Count == 0)
                    {
                        Console.WriteLine("No users found.");
                        continue;
                    }

                    Console.ForegroundColor = ConsoleColor.DarkYellow;
                    Console.WriteLine("\n\t\t\tUsers List");
                    Console.ResetColor();

                    for (int i = 0; i < users.Count; i++)
                    {
                        string status = users[i].Status == "online" ? "On" : "Off";
                        string unread = users[i].UnreadCount > 0 ? $"({users[i].UnreadCount})" : "";
                        Console.WriteLine($"{i + 1}  {status}  {users[i].Username}  {unread}");
                    }

                    Console.WriteLine("\nPress any key -> Back");
                    Console.ReadKey(true);
                }
                else if (choice == 2)
                {
                    await client.SendAsync(new { Type = "showusers" });
                    string jsonResponse = await client.ReceiveAsync();

                    var users = JsonSerializer.Deserialize<List<UserDto>>(jsonResponse);
                    if (users == null || users.Count == 0)
                    {
                        Console.WriteLine("No users found.");
                        continue;
                    }

                    var messageMenu = new MessageMenuService(client, username);
                    string? toUser = await messageMenu.ShowUserListAsync(users);

                    if (string.IsNullOrEmpty(toUser)) continue;

                    await messageMenu.ShowMessageMenuAsync(toUser);
                }
                else if (choice == 3)
                {
                    await client.SendAsync(new { Type = "showhistory" });
                    string jsonResponse = await client.ReceiveAsync();

                    if (string.IsNullOrEmpty(jsonResponse) || jsonResponse.Trim() == "[]")
                    {
                        Console.WriteLine("No history found.");
                        Console.WriteLine("Press any key -> Back");
                        Console.ReadKey(true);
                        continue;
                    }

                    var histories = JsonSerializer.Deserialize<List<FileHistoryDto>>(jsonResponse);
                    if (histories != null && histories.Count > 0)
                    {
                        Console.ForegroundColor = ConsoleColor.DarkYellow;
                        Console.WriteLine("\n\t\t\tFile History");
                        Console.ResetColor();

                        foreach (var h in histories)
                        {
                            Console.WriteLine($"{h.CreatedAt:dd.MM.yyyy HH:mm}  {h.FileName}");
                            Console.WriteLine($"   Path: {h.FilePath}");
                        }
                    }

                    Console.WriteLine("\nPress any key -> Back");
                    Console.ReadKey(true);
                }
                else if (choice == 0)
                {
                    Console.WriteLine("Exiting...");
                    break;
                }
            }
        }

        static async Task PlayVoiceAsync(byte[] voiceData)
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
