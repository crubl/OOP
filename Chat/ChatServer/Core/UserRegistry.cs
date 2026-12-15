namespace ChatServer.Core;

public class UserRegistry
{
    private readonly Dictionary<string, ClientSession> _users = new();
    private readonly object _lock = new();

    public bool TryRegister(string username, ClientSession session, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(username)) { error = "Имя не может быть пустым"; return false; }
        lock (_lock)
        {
            if (_users.ContainsKey(username)) { error = "Имя уже занято"; return false; }
            session.Username = username;
            _users[username] = session;
            return true;
        }
    }

    public void Unregister(ClientSession session)
    {
        if (session.Username == null) return;
        lock (_lock)
        {
            if (_users.TryGetValue(session.Username, out var cur) && cur == session)
                _users.Remove(session.Username);
        }
    }

    public List<string> GetUsernames()
    {
        lock (_lock) return _users.Keys.OrderBy(x => x).ToList();
    }

    public List<ClientSession> GetAllSessions()
    {
        lock (_lock) return _users.Values.ToList();
    }

    public ClientSession? GetByUsername(string username)
    {
        lock (_lock) return _users.TryGetValue(username, out var s) ? s : null;
    }
}