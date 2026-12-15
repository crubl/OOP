using ChatServer.Protocol;

namespace ChatServer.Core.Handlers;

public class DeleteHandler : IMessageHandler
{
    private readonly IMessageStore _store;
    private readonly IClientNotifier _notifier;
    public DeleteHandler(IMessageStore store, IClientNotifier notifier) { _store = store; _notifier = notifier; }
    public string Type => MessageTypes.Delete;

    public void Handle(Envelope env, ClientSession sender)
    {
        if (sender.Username == null || env.Id == null) return;
        var msg = _store.GetAll().FirstOrDefault(m => m.Id == env.Id);
        if (msg == null) return;
        if (msg.Sender != sender.Username || msg.SessionId != sender.SessionId) return;

        _store.Delete(env.Id);
        _notifier.SendToAll(ProtocolJson.Serialize(new Envelope { Type = MessageTypes.Delete, Id = env.Id }));
    }
}