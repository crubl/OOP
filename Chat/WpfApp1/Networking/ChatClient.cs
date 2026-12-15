using System.IO;
using System.Net.Sockets;
using System.Text;
using ChatServer.Protocol;

namespace WpfApp1.Networking;

public class ChatClient : IChatTransport
{
    private TcpClient? _client;
    private StreamReader? _reader;
    private StreamWriter? _writer;
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private CancellationTokenSource? _readCts;
    private volatile bool _connected;

    public event Action<Envelope>? MessageReceived;
    public event Action<string>? Error;
    public event Action? Disconnected;

    public async Task ConnectAsync(string host, int port, string username, CancellationToken ct = default)
    {
        if (_connected) throw new InvalidOperationException("Уже подключено");

        _client = new TcpClient();
        try
        {
            await _client.ConnectAsync(host, port, ct);
        }
        catch (Exception ex)
        {
            _client.Dispose();
            _client = null;
            throw new InvalidOperationException($"Не удалось подключиться к {host}:{port}: {ex.Message}", ex);
        }

        var stream = _client.GetStream();
        _reader = new StreamReader(stream, new UTF8Encoding(false));
        _writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };

        await SendAsync(new Envelope { Type = MessageTypes.Join, Username = username }, ct);

        string? firstLine;
        try
        {
            firstLine = await _reader.ReadLineAsync(ct);
        }
        catch (Exception ex)
        {
            CloseInternal();
            throw new InvalidOperationException($"Ошибка чтения ответа сервера: {ex.Message}", ex);
        }

        if (firstLine == null)
        {
            CloseInternal();
            throw new InvalidOperationException("Сервер закрыл соединение");
        }

        Envelope? response;
        try { response = ProtocolJson.Deserialize<Envelope>(firstLine); }
        catch { response = null; }

        if (response == null || response.Type == MessageTypes.JoinError)
        {
            var reason = response?.Reason ?? "Не удалось войти";
            CloseInternal();
            throw new InvalidOperationException(reason);
        }

        if (response.Type != MessageTypes.JoinOk)
        {
            CloseInternal();
            throw new InvalidOperationException($"Неожиданный ответ сервера: {response.Type}");
        }

        _connected = true;

        MessageReceived?.Invoke(response);

        _readCts = new CancellationTokenSource();
        _ = Task.Run(() => ReadLoopAsync(_readCts.Token));
    }

    private async Task ReadLoopAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested && _reader != null)
            {
                var line = await _reader.ReadLineAsync(ct);
                if (line == null) break;

                Envelope? env;
                try { env = ProtocolJson.Deserialize<Envelope>(line); }
                catch { continue; }
                if (env == null) continue;

                MessageReceived?.Invoke(env);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            if (_connected) Error?.Invoke($"Ошибка чтения: {ex.Message}");
        }
        finally
        {
            var wasConnected = _connected;
            CloseInternal();
            if (wasConnected) Disconnected?.Invoke();
        }
    }

    public async Task SendAsync(Envelope envelope, CancellationToken ct = default)
    {
        if (_writer == null) throw new InvalidOperationException("Нет соединения");
        var json = ProtocolJson.Serialize(envelope);

        await _writeLock.WaitAsync(ct);
        try
        {
            await _writer.WriteLineAsync(json.AsMemory(), ct);
            await _writer.FlushAsync(ct);
        }
        catch (Exception ex)
        {
            Error?.Invoke($"Ошибка отправки: {ex.Message}");
            throw;
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public Task DisconnectAsync()
    {
        _connected = false;
        try { _readCts?.Cancel(); } catch { }
        CloseInternal();
        return Task.CompletedTask;
    }

    private void CloseInternal()
    {
        _connected = false;
        try { _readCts?.Cancel(); } catch { }
        try { _readCts?.Dispose(); } catch { }
        _readCts = null;
        try { _reader?.Dispose(); } catch { }
        try { _writer?.Dispose(); } catch { }
        try { _client?.Close(); } catch { }
        _client = null;
        _reader = null;
        _writer = null;
    }

    public void Dispose()
    {
        DisconnectAsync().GetAwaiter().GetResult();
        _writeLock.Dispose();
    }
}