using ChatServer.Core;
using Xunit;

namespace ChatServer.Tests;

public class UserRegistryTests
{
    [Fact]
    public void TryRegister_EmptyName_Fails()
    {
        var reg = new UserRegistry();
        Assert.False(reg.TryRegister("", new FakeSession(), out var err));
        Assert.NotNull(err);
    }

    [Fact]
    public void TryRegister_Duplicate_Fails()
    {
        var reg = new UserRegistry();
        Assert.True(reg.TryRegister("Alice", new FakeSession(), out _));
        Assert.False(reg.TryRegister("Alice", new FakeSession(), out var err));
        Assert.Contains("занято", err);
    }

    [Fact]
    public void Unregister_FreesName()
    {
        var reg = new UserRegistry();
        var s = new FakeSession();
        reg.TryRegister("Bob", s, out _);
        reg.Unregister(s);
        Assert.True(reg.TryRegister("Bob", new FakeSession(), out _));
    }

    [Fact]
    public void GetUsernames_ReturnsSorted()
    {
        var reg = new UserRegistry();
        reg.TryRegister("Charlie", new FakeSession(), out _);
        reg.TryRegister("Alice", new FakeSession(), out _);
        Assert.Equal(new[] { "Alice", "Charlie" }, reg.GetUsernames());
    }
}