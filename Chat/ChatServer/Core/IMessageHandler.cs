using ChatServer.Protocol;

namespace ChatServer.Core;

public interface IMessageHandler
{
    string Type { get; }
    void Handle(Envelope envelope, ClientSession sender);
}