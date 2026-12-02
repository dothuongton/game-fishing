using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace VanCan
{
    internal sealed class LakeConnection : IDisposable
    {
        [Serializable]
        internal sealed class Message
        {
            public string kind;
            public string text;
            public int slot = 0;
            public int map;
            public int state = 0;
            public bool positioned = false;
            public int bank = 0;
            public int depth = 0;
            public Peer[] peers = null;
        }

        [Serializable]
        internal sealed class Peer
        {
            public int slot = 0;
            public int state = 0;
            public bool positioned = false;
            public int bank = 0;
            public int depth = 0;
        }

        private readonly CancellationTokenSource stop = new CancellationTokenSource();
        private readonly TcpClient client = new TcpClient();
        private readonly BlockingCollection<string> outgoing = new BlockingCollection<string>(32);
        internal readonly ConcurrentQueue<string> Incoming = new ConcurrentQueue<string>();
        private volatile bool closed;
        internal bool Closed => closed;

        internal LakeConnection(string host, int port, int map)
        {
            Send(new Message { kind = "join", map = map });
            if (Uri.TryCreate(host, UriKind.Absolute, out Uri endpoint) && endpoint.Scheme == "wss")
                Task.Run(() => RunWebSocket(endpoint));
            else
                Task.Run(() => Run(host, port));
        }

        internal void Send(Message message)
        {
            if (!closed) outgoing.TryAdd(JsonUtility.ToJson(message));
        }

        private async Task RunWebSocket(Uri endpoint)
        {
            using (var socket = new ClientWebSocket())
            {
                try
                {
                    using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(stop.Token))
                    {
                        timeout.CancelAfter(TimeSpan.FromSeconds(12));
                        await socket.ConnectAsync(endpoint, timeout.Token);
                    }

                    Task writer = Task.Run(() => WriteWebSocket(socket));
                    try
                    {
                        var bytes = new byte[8192];
                        while (!closed)
                        {
                            int length = 0;
                            WebSocketReceiveResult result;
                            do
                            {
                                result = await socket.ReceiveAsync(new ArraySegment<byte>(bytes, length, bytes.Length - length), stop.Token);
                                if (result.MessageType != WebSocketMessageType.Text) return;
                                length += result.Count;
                                if (length == bytes.Length && !result.EndOfMessage) return;
                            }
                            while (!result.EndOfMessage);

                            if (Incoming.Count >= 128) return;
                            Incoming.Enqueue(Encoding.UTF8.GetString(bytes, 0, length));
                        }
                    }
                    finally
                    {
                        Dispose();
                        await writer;
                    }
                }
                catch (Exception error) when (error is WebSocketException || error is IOException ||
                    error is OperationCanceledException || error is InvalidOperationException ||
                    error is System.Net.Http.HttpRequestException || error is NotSupportedException)
                {
                    // The game surfaces disconnection on the main thread.
                }
                finally
                {
                    Dispose();
                }
            }
        }

        private async Task WriteWebSocket(ClientWebSocket socket)
        {
            try
            {
                while (!closed)
                {
                    if (!outgoing.TryTake(out string message, 5000, stop.Token))
                        message = "{\"kind\":\"ping\"}";
                    var bytes = new ArraySegment<byte>(Encoding.UTF8.GetBytes(message));
                    await socket.SendAsync(bytes, WebSocketMessageType.Text, true, stop.Token);
                }
            }
            finally
            {
                Dispose();
            }
        }

        private async Task Run(string host, int port)
        {
            try
            {
                Task connection = client.ConnectAsync(host, port);
                if (await Task.WhenAny(connection, Task.Delay(5000)) != connection)
                    return;
                await connection;
                using (NetworkStream stream = client.GetStream())
                using (var reader = new StreamReader(stream, Encoding.UTF8))
                {
                    Task writer = Task.Run(() => Write(stream));
                    try
                    {
                        while (!closed)
                        {
                            string line = await reader.ReadLineAsync();
                            if (line == null || line.Length > 4096 || Incoming.Count >= 128) break;
                            Incoming.Enqueue(line);
                        }
                    }
                    finally
                    {
                        Dispose();
                        await writer;
                    }
                }
            }
            catch (Exception error) when (error is IOException || error is SocketException ||
                error is ObjectDisposedException || error is InvalidOperationException || error is ArgumentException)
            {
                // The game observes the closed connection and returns to local play.
            }
            finally
            {
                Dispose();
            }
        }

        private void Write(NetworkStream stream)
        {
            using (var writer = new StreamWriter(stream, new UTF8Encoding(false), 1024, true))
            {
                writer.AutoFlush = true;
                while (!closed)
                {
                    if (!outgoing.TryTake(out string message, 5000))
                        message = "{\"kind\":\"ping\"}";
                    if (!closed) writer.WriteLine(message);
                }
            }
        }

        public void Dispose()
        {
            closed = true;
            stop.Cancel();
            client.Close();
        }
    }
}
