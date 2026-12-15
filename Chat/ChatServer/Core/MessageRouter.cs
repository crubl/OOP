using ChatServer.Protocol;

namespace ChatServer.Core;

public class MessageRouter
{
    private readonly Dictionary<string, IMessageHandler> _handlers = new();

    public MessageRouter(IEnumerable<IMessageHandler> handlers)
    {
        foreach (var h in handlers) _handlers[h.Type] = h;
    }

    public bool TryHandle(Envelope envelope, ClientSession sender)
    {
        if (!_handlers.TryGetValue(envelope.Type, out var handler)) return false;
        handler.Handle(envelope, sender);
        return true;
    }
}