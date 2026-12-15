using ChatServer.Core;
using ChatServer.Protocol;

namespace ChatServer.Tests;

public class InMemoryStore : IMessageStore
{
    public List<ChatMessageDto> Messages { get; } = new();
    public IReadOnlyList<ChatMessageDto> GetAll() => Messages.ToList();
    public void Add(ChatMessageDto m) => Messages.Add(m);
    public bool Edit(string id, string newText)
    {
        var m = Messages.FirstOrDefault(x => x.Id == id);
        if (m == null) return false;
        m.Text = newText; return true;
    }
    public bool Delete(string id) => Messages.RemoveAll(x => x.Id == id) > 0;
}

public class FakeNotifier : IClientNotifier
{
    public List<string> Sent { get; } = new();
    public void SendToAll(string json) => Sent.Add(json);
    public void SendTo(string id, string json) => Sent.Add(json);
    public IEnumerable<string> GetAllConnectionIds() => Array.Empty<string>();
    public bool IsConnected(string id) => true;
}

public class FakeSession : ClientSession
{
    public List<string> Received { get; } = new();
    public FakeSession() : base(CreateDummyTcpClient()) { }
    public override void Send(string json) => Received.Add(json);
    private static System.Net.Sockets.TcpClient CreateDummyTcpClient()
    {
        var l = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        l.Start();
        var c = new System.Net.Sockets.TcpClient();
        var port = ((System.Net.IPEndPoint)l.LocalEndpoint).Port;
        c.Connect(System.Net.IPAddress.Loopback, port);
        l.Stop();
        return c;
    }
}