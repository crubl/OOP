using ChatServer.Protocol;

namespace ChatServer.Core.Handlers;

public class JoinHandler : IMessageHandler
{
    private readonly UserRegistry _users;
    private readonly IMessageStore _store;
    private readonly IClientNotifier _notifier;

    public JoinHandler(UserRegistry users, IMessageStore store, IClientNotifier notifier)
    { _users = users; _store = store; _notifier = notifier; }

    public string Type => MessageTypes.Join;

    public void Handle(Envelope env, ClientSession sender)
    {
        var name = env.Username ?? "";
        if (!_users.TryRegister(name, sender, out var error))
        {
            sender.Send(ProtocolJson.Serialize(new Envelope { Type = MessageTypes.JoinError, Reason = error }));
            return;
        }

        sender.Send(ProtocolJson.Serialize(new Envelope
        {
            Type = MessageTypes.JoinOk,
            Username = name,
            SessionId = sender.SessionId
        }));

        sender.Send(ProtocolJson.Serialize(new Envelope { Type = MessageTypes.History, Messages = _store.GetAll().ToList() }));

        _notifier.SendToAll(ProtocolJson.Serialize(new Envelope { Type = MessageTypes.Users, List = _users.GetUsernames() }));
        _notifier.SendToAll(ProtocolJson.Serialize(new Envelope
        {
            Type = MessageTypes.System,
            Text = $"{name} присоединился к чату",
            Time = DateTime.Now.ToString("HH:mm:ss")
        }));
    }
}