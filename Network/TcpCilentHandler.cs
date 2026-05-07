using System.Net.Sockets;
using System.Text;

namespace ChaparCilnet.Network
{
    public class TcpClientHandler
    {
        private TcpClient _client;
        private NetworkStream _stream;
        private StreamReader _reader;

        private readonly Queue<string> _menuQueue = new Queue<string>();
        private readonly SemaphoreSlim _menuSignal = new SemaphoreSlim(0);
        private Action<string>? _onIncoming;

        public void Connect(string host, int port)
        {
            _client = new TcpClient();
            _client.Connect(host, port);
            _stream = _client.GetStream();
            _reader = new StreamReader(_stream, Encoding.UTF8);
        }

        public async Task SendAsync(object obj)
        {
            string json = System.Text.Json.JsonSerializer.Serialize(obj) + "\n";
            var data = Encoding.UTF8.GetBytes(json);
            await _stream.WriteAsync(data, 0, data.Length);
            await _stream.FlushAsync();
        }

        public async Task<string> ReceiveOnceAsync()
        {
            string? line = await _reader.ReadLineAsync();
            return line ?? string.Empty;
        }

    
        public async Task<string> ReceiveAsync()
        {
            await _menuSignal.WaitAsync();
            lock (_menuQueue)
            {
                return _menuQueue.Dequeue();
            }
        }

        public void StartListening(Action<string> onIncomingMessage)
        {
            _onIncoming = onIncomingMessage;

            _ = Task.Run(async () =>
            {
                while (true)
                {
                    try
                    {
                        string? line = await _reader.ReadLineAsync();
                        if (string.IsNullOrEmpty(line)) break;

                        bool isRealtime = false;
                        try
                        {
                            using var doc = System.Text.Json.JsonDocument.Parse(line);
                            if (doc.RootElement.TryGetProperty("Type", out var t) &&
                                t.GetString()?.ToLower() == "message")
                            {
                                isRealtime = true;
                            }
                        }
                        catch { }

                        if (isRealtime)
                        {
                            _onIncoming?.Invoke(line);
                        }
                        else
                        {
                            lock (_menuQueue)
                            {
                                _menuQueue.Enqueue(line); 
                            }
                            _menuSignal.Release();
                        }
                    }
                    catch { break; }
                }
            });
        }
    }
}
