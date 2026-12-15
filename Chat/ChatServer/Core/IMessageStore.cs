using ChatServer.Protocol;

namespace ChatServer.Core;

public interface IMessageStore
{
    IReadOnlyList<ChatMessageDto> GetAll();
    void Add(ChatMessageDto message);
    bool Edit(string id, string newText);
    bool Delete(string id);
}