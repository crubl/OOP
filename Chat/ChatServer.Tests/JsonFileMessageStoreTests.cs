using ChatServer.Core;
using ChatServer.Protocol;
using Xunit;

namespace ChatServer.Tests;

public class JsonFileMessageStoreTests
{
    private static string TempFile() => Path.Combine(Path.GetTempPath(), "chat_" + Guid.NewGuid().ToString("N") + ".json");

    [Fact]
    public void PersistsAcrossReload()
    {
        var path = TempFile();
        try
        {
            var store = new JsonFileMessageStore(path);
            store.Add(new ChatMessageDto { Id = "1", Sender = "A", Text = "hi", Time = "10:00", SessionId = "s" });
            store.Add(new ChatMessageDto { Id = "2", Sender = "A", Text = "bye", Time = "10:01", SessionId = "s" });

            var store2 = new JsonFileMessageStore(path);
            Assert.Equal(2, store2.GetAll().Count);

            store2.Edit("1", "edited");
            store2.Delete("2");

            var store3 = new JsonFileMessageStore(path);
            Assert.Single(store3.GetAll());
            Assert.Equal("edited", store3.GetAll()[0].Text);
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }
}