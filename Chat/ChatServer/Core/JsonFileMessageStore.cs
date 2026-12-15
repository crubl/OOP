using System.Text.Json;
using ChatServer.Protocol;

namespace ChatServer.Core;

public class JsonFileMessageStore : IMessageStore
{
    private readonly string _path;
    private readonly object _lock = new();
    private List<ChatMessageDto> _messages = new();

    public JsonFileMessageStore(string path)
    {
        _path = path;
        Load();
    }

    private void Load()
    {
        if (!File.Exists(_path)) { _messages = new(); return; }
        try
        {
            var json = File.ReadAllText(_path);
            _messages = JsonSerializer.Deserialize<List<ChatMessageDto>>(json) ?? new();
        }
        catch { _messages = new(); }
    }

    private void Save()
    {
        var json = JsonSerializer.Serialize(_messages, new JsonSerializerOptions { WriteIndented = true });
        var tmp = _path + ".tmp";
        File.WriteAllText(tmp, json);
        File.Move(tmp, _path, overwrite: true);
    }

    public IReadOnlyList<ChatMessageDto> GetAll()
    {
        lock (_lock) return _messages.Select(Clone).ToList();
    }

    public void Add(ChatMessageDto m)
    {
        lock (_lock) { _messages.Add(Clone(m)); Save(); }
    }

    public bool Edit(string id, string newText)
    {
        lock (_lock)
        {
            var m = _messages.FirstOrDefault(x => x.Id == id);
            if (m == null) return false;
            m.Text = newText; Save(); return true;
        }
    }

    public bool Delete(string id)
    {
        lock (_lock)
        {
            var removed = _messages.RemoveAll(x => x.Id == id) > 0;
            if (removed) Save();
            return removed;
        }
    }

    private static ChatMessageDto Clone(ChatMessageDto m) => new()
    {
        Id = m.Id,
        Sender = m.Sender,
        Text = m.Text,
        Time = m.Time,
        SessionId = m.SessionId
    };
}