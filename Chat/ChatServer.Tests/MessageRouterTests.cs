using ChatServer.Core.Handlers;
using ChatServer.Protocol;
using Xunit;

namespace ChatServer.Tests;

public class MessageRouterTests
{
    [Fact]
    public void ChatHandler_AddsToStoreAndBroadcasts()
    {
        var store = new InMemoryStore();
        var notifier = new FakeNotifier();
        var handler = new ChatHandler(store, notifier);
        var session = new FakeSession { Username = "Alice" };

        handler.Handle(new Envelope { Type = MessageTypes.Chat, Text = "hello" }, session);

        Assert.Single(store.Messages);
        Assert.Equal("Alice", store.Messages[0].Sender);
        Assert.Single(notifier.Sent);
        Assert.Contains("hello", notifier.Sent[0]);
    }

    [Fact]
    public void EditHandler_OnlyOwnSession()
    {
        var store = new InMemoryStore();
        var notifier = new FakeNotifier();
        var chat = new ChatHandler(store, notifier);
        var edit = new EditHandler(store, notifier);

        var s1 = new FakeSession { Username = "Alice" };
        chat.Handle(new Envelope { Type = MessageTypes.Chat, Text = "orig" }, s1);
        var id = store.Messages[0].Id;

        edit.Handle(new Envelope { Type = MessageTypes.Edit, Id = id, NewText = "hack" },
            new FakeSession { Username = "Bob" });
        Assert.Equal("orig", store.Messages[0].Text);

        edit.Handle(new Envelope { Type = MessageTypes.Edit, Id = id, NewText = "new" }, s1);
        Assert.Equal("new", store.Messages[0].Text);
    }

    [Fact]
    public void DeleteHandler_OnlyOwnSession()
    {
        var store = new InMemoryStore();
        var notifier = new FakeNotifier();
        var chat = new ChatHandler(store, notifier);
        var del = new DeleteHandler(store, notifier);

        var s1 = new FakeSession { Username = "Alice" };
        chat.Handle(new Envelope { Type = MessageTypes.Chat, Text = "x" }, s1);
        var id = store.Messages[0].Id;

        del.Handle(new Envelope { Type = MessageTypes.Delete, Id = id }, new FakeSession { Username = "Bob" });
        Assert.Single(store.Messages);

        del.Handle(new Envelope { Type = MessageTypes.Delete, Id = id }, s1);
        Assert.Empty(store.Messages);
    }
}