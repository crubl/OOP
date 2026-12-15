using ChatServer.Protocol;

namespace ChatServer.Core.Handlers;

public class ChatHandler : IMessageHandler
{
    private readonly IMessageStore _store;
    private readonly IClientNotifier _notifier;
    public ChatHandler(IMessageStore store, IClientNotifier notifier) { _store = store; _notifier = notifier; }
    public string Type => MessageTypes.Chat;

    public void Handle(Envelope env, ClientSession sender)
    {
        if (sender.Username == null) return;
        var text = env.Text ?? "";
        if (string.IsNullOrWhiteSpace(text)) return;

        var msg = new ChatMessageDto
        {
            Id = Guid.NewGuid().ToString("N"),
            Sender = sender.Username,
            Text = text,
            Time = DateTime.Now.ToString("HH:mm:ss"),
            SessionId = sender.SessionId
        };
        _store.Add(msg);

        _notifier.SendToAll(ProtocolJson.Serialize(new Envelope
        {
            Type = MessageTypes.Chat,
            Id = msg.Id,
            Sender = msg.Sender,
            Text = msg.Text,
            Time = msg.Time
        }));
    }
}