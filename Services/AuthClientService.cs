using ChaparCilnet.Models;
using ChaparCilnet.Network;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace ChaparCilnet.Services
{
    public class AuthClientService
    {
        private readonly TcpClientHandler _client;
        public AuthClientService(TcpClientHandler client)
        {
            _client = client;
        }

        public async Task<string> LoginAsync()
        {
            Console.Write("Username: ");
            string username = Console.ReadLine()!;
            Console.Write("Email: ");
            string email = Console.ReadLine()!;

            await _client.SendAsync(
                new
                {
                    Type = "login",
                    Username = username,
                    Email = email
                });

            string otpSentResponse = await _client.ReceiveOnceAsync();
            Console.WriteLine("OTP sent to email...");

            Console.Write("Enter OTP: ");
            string code = Console.ReadLine()!;

            await _client.SendAsync(
                new
                {
                    Type = "otp",
                    Email = email,
                    Code = code
                });

            string otpResult = await _client.ReceiveOnceAsync();

            using var doc = JsonDocument.Parse(otpResult);
            bool success = doc.RootElement.GetProperty("Success").GetBoolean();

            if (success)
            { 
                Console.WriteLine("Login successful");
            }
            else
            {
                Console.WriteLine("OTP incorrect");
                return string.Empty;
            }

            return username;
        }
    }
}
