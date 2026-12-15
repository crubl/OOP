namespace ChatServer.Core;

public interface IClientNotifier
{
    void SendToAll(string json);
    void SendTo(string connectionId, string json);
    IEnumerable<string> GetAllConnectionIds();
    bool IsConnected(string connectionId);
}