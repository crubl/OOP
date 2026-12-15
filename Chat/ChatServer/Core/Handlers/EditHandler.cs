using ChatServer.Protocol;

namespace ChatServer.Core.Handlers;

public class EditHandler : IMessageHandler
{
    private readonly IMessageStore _store;
    private readonly IClientNotifier _notifier;
    public EditHandler(IMessageStore store, IClientNotifier notifier) { _store = store; _notifier = notifier; }
    public string Type => MessageTypes.Edit;

    public void Handle(Envelope env, ClientSession sender)
    {
        if (sender.Username == null || env.Id == null) return;
        var msg = _store.GetAll().FirstOrDefault(m => m.Id == env.Id);
        if (msg == null) return;
        if (msg.Sender != sender.Username || msg.SessionId != sender.SessionId) return;

        var newText = env.NewText ?? "";
        if (string.IsNullOrWhiteSpace(newText)) return;

        _store.Edit(env.Id, newText);
        _notifier.SendToAll(ProtocolJson.Serialize(new Envelope
        {
            Type = MessageTypes.Edit,
            Id = env.Id,
            NewText = newText,
            Sender = msg.Sender
        }));
    }
}