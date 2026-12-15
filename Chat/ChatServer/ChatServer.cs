using System.Net;
using System.Net.Sockets;
using ChatServer.Core;
using ChatServer.Core.Handlers;
using ChatServer.Protocol;

namespace ChatServer;

public class ChatServer : IClientNotifier
{
    private readonly int _port;
    private readonly UserRegistry _users = new();
    private readonly IMessageStore _store;
    private readonly MessageRouter _router;
    private readonly Dictionary<string, ClientSession> _sessions = new();
    private readonly object _sessionsLock = new();
    private TcpListener? _listener;
    private volatile bool _running;

    public ChatServer(int port, IMessageStore store)
    {
        _port = port;
        _store = store;
        _router = new MessageRouter(new IMessageHandler[]
        {
            new JoinHandler(_users, _store, this),
            new ChatHandler(_store, this),
            new EditHandler(_store, this),
            new DeleteHandler(_store, this)
        });
    }

    public int Port => _port;
    public List<string> GetUsernamesForTest() => _users.GetUsernames();

    public void Start()
    {
        _listener = new TcpListener(IPAddress.Any, _port);
        _listener.Start();
        _running = true;
        Console.WriteLine($"Сервер запущен на порту {_port}");
        _ = Task.Run(AcceptLoop);
    }

    public void Stop()
    {
        _running = false;
        try { _listener?.Stop(); } catch { }
        List<ClientSession> all;
        lock (_sessionsLock) all = _sessions.Values.ToList();
        foreach (var s in all)
        {
            SendTo(s.ConnectionId, ProtocolJson.Serialize(new Envelope
            {
                Type = MessageTypes.System,
                Text = "Сервер остановлен",
                Time = DateTime.Now.ToString("HH:mm:ss")
            }));
            s.Close();
        }
        Console.WriteLine("Сервер остановлен");
    }

    private async Task AcceptLoop()
    {
        while (_running)
        {
            try
            {
                var tcp = await _listener!.AcceptTcpClientAsync();
                var session = new ClientSession(tcp);
                lock (_sessionsLock) _sessions[session.ConnectionId] = session;
                Console.WriteLine($"Подключение: {session.ConnectionId}");
                _ = Task.Run(() => HandleClient(session));
            }
            catch (ObjectDisposedException) { break; }
            catch (SocketException) { if (!_running) break; }
            catch (Exception ex) { Console.WriteLine("Ошибка accept: " + ex.Message); }
        }
    }

    private void HandleClient(ClientSession session)
    {
        try
        {
            string? line;
            while (_running && (line = session.ReadLine()) != null)
            {
                Envelope? env;
                try { env = ProtocolJson.Deserialize<Envelope>(line); } catch { continue; }
                if (env == null) continue;
                if (env.Type != MessageTypes.Join && session.Username == null) continue;
                try { _router.TryHandle(env, session); }
                catch (Exception ex) { Console.WriteLine("Ошибка handler: " + ex.Message); }
            }
        }
        catch (Exception ex) { Console.WriteLine("Клиент отключился: " + ex.Message); }
        finally
        {
            session.Close();
            lock (_sessionsLock) _sessions.Remove(session.ConnectionId);
            var username = session.Username;
            _users.Unregister(session);
            if (username != null)
            {
                SendToAll(ProtocolJson.Serialize(new Envelope { Type = MessageTypes.Users, List = _users.GetUsernames() }));
                SendToAll(ProtocolJson.Serialize(new Envelope
                {
                    Type = MessageTypes.System,
                    Text = $"{username} покинул чат",
                    Time = DateTime.Now.ToString("HH:mm:ss")
                }));
                Console.WriteLine($"Отключился: {username}");
            }
        }
    }

    public void SendToAll(string json)
    {
        List<ClientSession> list;
        lock (_sessionsLock) list = _sessions.Values.ToList();
        foreach (var s in list) if (s.Username != null) s.Send(json);
    }

    public void SendTo(string connectionId, string json)
    {
        ClientSession? s;
        lock (_sessionsLock) _sessions.TryGetValue(connectionId, out s);
        s?.Send(json);
    }

    public IEnumerable<string> GetAllConnectionIds()
    {
        lock (_sessionsLock) return _sessions.Keys.ToList();
    }

    public bool IsConnected(string connectionId)
    {
        lock (_sessionsLock)
            return _sessions.TryGetValue(connectionId, out var s) && s.IsConnected;
    }
}