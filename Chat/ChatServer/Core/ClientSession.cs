using System.Net.Sockets;
using System.Text;

namespace ChatServer.Core;

public class ClientSession
{
    public string ConnectionId { get; } = Guid.NewGuid().ToString("N");
    public string? Username { get; set; }
    public string SessionId { get; } = Guid.NewGuid().ToString("N");
    private readonly TcpClient _client;
    private readonly StreamWriter _writer;
    private readonly StreamReader _reader;
    private readonly object _writeLock = new();
    public bool IsConnected { get; private set; } = true;

    public ClientSession(TcpClient client)
    {
        _client = client;
        var stream = client.GetStream();
        _reader = new StreamReader(stream, new UTF8Encoding(false));
        _writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };
    }

    public string? ReadLine() => _reader.ReadLine();

    // virtual — чтобы FakeSession в тестах мог перекрыть
    public virtual void Send(string json)
    {
        lock (_writeLock)
        {
            if (!IsConnected) return;
            try { _writer.WriteLine(json); }
            catch { Close(); }
        }
    }

    public void Close()
    {
        if (!IsConnected) return;
        IsConnected = false;
        try { _client.Close(); } catch { }
    }
}