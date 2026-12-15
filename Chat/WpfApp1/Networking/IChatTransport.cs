using ChatServer.Protocol;

namespace WpfApp1.Networking;

public interface IChatTransport : IDisposable
{
	event Action<Envelope>? MessageReceived;
	event Action<string>? Error;
	event Action? Disconnected;

	Task ConnectAsync(string host, int port, string username, CancellationToken ct = default);
	Task SendAsync(Envelope envelope, CancellationToken ct = default);
	Task DisconnectAsync();
}