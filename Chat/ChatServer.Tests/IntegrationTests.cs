using System.Net.Sockets;
using System.Text;
using ChatServer.Protocol;
using Xunit;

namespace ChatServer.Tests;

public class IntegrationTests
{
    private static int FreePort()
    {
        var l = new TcpListener(System.Net.IPAddress.Loopback, 0);
        l.Start();
        var p = ((System.Net.IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return p;
    }

    private static (TcpClient, StreamWriter, StreamReader) Connect(int port)
    {
        var c = new TcpClient();
        c.Connect("127.0.0.1", port);
        var s = c.GetStream();
        return (c, new StreamWriter(s, new UTF8Encoding(false)) { AutoFlush = true },
                   new StreamReader(s, new UTF8Encoding(false)));
    }

    [Fact]
    public void FullFlow_TwoClients()
    {
        var port = FreePort();
        var server = new ChatServer(port, new InMemoryStore());
        server.Start();
        try
        {
            var (c1, w1, r1) = Connect(port);
            var (c2, w2, r2) = Connect(port);

            w1.WriteLine(ProtocolJson.Serialize(new Envelope { Type = MessageTypes.Join, Username = "Alice" }));
            Assert.Contains("join_ok", r1.ReadLine());
            r1.ReadLine(); r1.ReadLine(); r1.ReadLine(); // history, users, system

            w2.WriteLine(ProtocolJson.Serialize(new Envelope { Type = MessageTypes.Join, Username = "Bob" }));
            r2.ReadLine(); r2.ReadLine(); r2.ReadLine(); r2.ReadLine();

            w1.WriteLine(ProtocolJson.Serialize(new Envelope { Type = MessageTypes.Chat, Text = "hello Bob" }));

            bool gotChat = false;
            var deadline = DateTime.Now.AddSeconds(3);
            while (DateTime.Now < deadline)
            {
                var line = r2.ReadLine();
                if (line == null) break;
                if (line.Contains("hello Bob")) { gotChat = true; break; }
            }
            Assert.True(gotChat);

            c2.Close();
            Thread.Sleep(200);
            Assert.Single(server.GetUsernamesForTest());

            c1.Close();
        }
        finally { server.Stop(); }
    }
}