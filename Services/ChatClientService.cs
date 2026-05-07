using ChaparCilnet.Models;
using ChaparCilnet.Network;
using NAudio.Utils;
using NAudio.Wave;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace ChaparCilnet.Services
{
    public class ChatClientService
    {

        private readonly TcpClientHandler _client;
        private readonly string _username;

        public ChatClientService(TcpClientHandler client, string username)
        {
            _client = client;
            _username = username;
        }

        public async Task StartChatAsync()
        {
            await Task.Factory.StartNew(async () =>
            {
                while (true)
                {
                    Console.Write("Message: ");
                    string text = Console.ReadLine()!;
                    if (text.ToLower() == "exit")
                    {
                        break;
                    }
                    if (string.IsNullOrWhiteSpace(text))
                    {
                        continue;
                    }

                    var message = new
                    {
                        Type = "message",
                        FromUsername = _username,
                        ToUsername = _username,
                        TextContent = text
                    };
                    await _client.SendAsync(message);
                }
            }, TaskCreationOptions.LongRunning);
        }
    }
}
