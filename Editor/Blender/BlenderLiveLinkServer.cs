using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace StuMillman.Toolkit.Editor.Blender
{
    /// <summary>
    /// Reads newline-separated messages from local Blender instances on background threads.
    /// Only accepts connections from this computer.
    /// </summary>
    class BlenderLiveLinkServer : IDisposable
    {
        readonly TcpListener _listener;
        readonly ConcurrentDictionary<int, TcpClient> _clients = new();
        int _nextId;
        volatile bool _disposed;

        /// <summary>Messages by client id. A null line means that client disconnected.</summary>
        public readonly ConcurrentQueue<(int client, string line)> Received = new();

        public int ClientCount => _clients.Count;

        /// <exception cref="SocketException">The port is already in use.</exception>
        public BlenderLiveLinkServer(int port)
        {
            _listener = new TcpListener(IPAddress.Loopback, port);
            _listener.Start();
            StartThread(Accept);
        }

        public void SendToAll(string line)
        {
            var bytes = Encoding.UTF8.GetBytes(line + "\n");
            foreach (var client in _clients.Values)
            {
                try { client.GetStream().Write(bytes, 0, bytes.Length); }
                catch (Exception e) when (IsDisconnect(e)) { }
            }
        }

        public void Disconnect(int id)
        {
            if (_clients.TryRemove(id, out var client))
                client.Close();
        }

        public void Dispose()
        {
            _disposed = true;
            _listener.Stop();
            foreach (var id in _clients.Keys)
                Disconnect(id);
        }

        void Accept()
        {
            while (!_disposed)
            {
                try
                {
                    var client = _listener.AcceptTcpClient();
                    client.SendTimeout = 1000;
                    var id = Interlocked.Increment(ref _nextId);
                    _clients[id] = client;
                    if (_disposed) Disconnect(id);
                    else StartThread(() => Read(id, client));
                }
                catch (Exception e) when (IsDisconnect(e))
                {
                    return; // Listener stopped
                }
            }
        }

        void Read(int id, TcpClient client)
        {
            try
            {
                using var reader = new StreamReader(client.GetStream(), Encoding.UTF8);
                while (reader.ReadLine() is { } line)
                    Received.Enqueue((id, line));
            }
            catch (Exception e) when (IsDisconnect(e)) { }
            finally
            {
                Disconnect(id);
                Received.Enqueue((id, null));
            }
        }

        static bool IsDisconnect(Exception e) =>
            e is IOException or SocketException or ObjectDisposedException or InvalidOperationException;

        static void StartThread(ThreadStart run) =>
            new Thread(run) { IsBackground = true, Name = "Toolkit Blender Live Link" }.Start();
    }
}
