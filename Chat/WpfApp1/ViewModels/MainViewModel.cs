using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using WpfApp1.Networking;
using ChatServer.Protocol;

namespace WpfApp1.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private readonly IChatTransport _transport;
    private string _myUsername = "";
    private string _mySessionId = "";
    private string _host = "127.0.0.1";
    private string _port = "5000";
    private string _username = "";
    private string _messageText = "";
    private string _status = "Не подключено";
    private bool _isConnected;

    public ObservableCollection<MessageVm> Messages { get; } = new();
    public ObservableCollection<string> Users { get; } = new();
    public ICommand ConnectCommand { get; }
    public ICommand DisconnectCommand { get; }
    public ICommand SendCommand { get; }
    public ICommand EditCommand { get; }
    public ICommand DeleteCommand { get; }

    public MainViewModel() : this(new ChatClient()) { }

    public MainViewModel(IChatTransport transport)
    {
        _transport = transport;
        _transport.MessageReceived += OnMessageReceived;
        _transport.Error += msg => Application.Current.Dispatcher.Invoke(() => Status = msg);
        _transport.Disconnected += OnDisconnected;
        ConnectCommand = new RelayCommand(async _ => await ConnectAsync(), _ => !IsConnected);
        DisconnectCommand = new RelayCommand(async _ => await DisconnectAsync(), _ => IsConnected);
        SendCommand = new RelayCommand(async _ => await SendAsync(), _ => IsConnected && !string.IsNullOrWhiteSpace(MessageText));
        EditCommand = new RelayCommand(async p => await EditAsync(p as MessageVm));
        DeleteCommand = new RelayCommand(async p => await DeleteAsync(p as MessageVm));
    }

    public string Host { get => _host; set { _host = value; OnPropertyChanged(); } }
    public string Port { get => _port; set { _port = value; OnPropertyChanged(); } }
    public string Username { get => _username; set { _username = value; OnPropertyChanged(); } }
    public string MessageText { get => _messageText; set { _messageText = value; OnPropertyChanged(); ((RelayCommand)SendCommand).RaiseCanExecuteChanged(); } }
    public string Status { get => _status; set { _status = value; OnPropertyChanged(); } }

    public bool IsConnected
    {
        get => _isConnected;
        set
        {
            _isConnected = value;
            OnPropertyChanged();
            ((RelayCommand)ConnectCommand).RaiseCanExecuteChanged();
            ((RelayCommand)DisconnectCommand).RaiseCanExecuteChanged();
            ((RelayCommand)SendCommand).RaiseCanExecuteChanged();
        }
    }

    private async Task ConnectAsync()
    {
        if (!int.TryParse(Port, out var port))
        {
            Status = "Некорректный порт";
            return;
        }
        if (string.IsNullOrWhiteSpace(Username))
        {
            Status = "Введите имя";
            return;
        }

        Status = "Подключение...";
        try
        {
            await _transport.ConnectAsync(Host, port, Username);
            IsConnected = true;
            Status = "Подключено";
        }
        catch (Exception ex)
        {
            Status = $"Ошибка: {ex.Message}";
            IsConnected = false;
        }
    }

    private async Task DisconnectAsync()
    {
        await _transport.DisconnectAsync();
        IsConnected = false;
        Status = "Отключено";
        Messages.Clear();
        Users.Clear();
    }

    private async Task SendAsync()
    {
        var text = MessageText?.Trim();
        if (string.IsNullOrEmpty(text)) return;
        MessageText = "";
        try
        {
            await _transport.SendAsync(new Envelope { Type = MessageTypes.Chat, Text = text });
        }
        catch (Exception ex)
        {
            Status = $"Ошибка отправки: {ex.Message}";
        }
    }

    private async Task EditAsync(MessageVm? msg)
    {
        if (msg == null || !msg.CanEdit) return;
        
        var dialog = new Views.EditDialog(msg.Text) { Owner = Application.Current.MainWindow };
        if (dialog.ShowDialog() != true) return;
        var newText = dialog.ResultText?.Trim();
        if (string.IsNullOrEmpty(newText)) return;
        try
        {
            await _transport.SendAsync(new Envelope { Type = MessageTypes.Edit, Id = msg.Id, NewText = newText });
        }
        catch (Exception ex)
        {
            Status = $"Ошибка редактирования: {ex.Message}";
        }
    }

    private async Task DeleteAsync(MessageVm? msg)
    {
        if (msg == null || !msg.CanEdit) return;
        var result = MessageBox.Show("Удалить сообщение?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result != MessageBoxResult.Yes) return;
        try
        {
            await _transport.SendAsync(new Envelope { Type = MessageTypes.Delete, Id = msg.Id });
        }
        catch (Exception ex)
        {
            Status = $"Ошибка удаления: {ex.Message}";
        }
    }

    private void OnMessageReceived(Envelope env)
    {
        Application.Current.Dispatcher.Invoke(() => HandleEnvelope(env));
    }

    private void HandleEnvelope(Envelope env)
    {
        switch (env.Type)
        {
            case MessageTypes.JoinOk:
                _myUsername = env.Username ?? "";
                _mySessionId = env.SessionId ?? "";
                break;

            case MessageTypes.History:
                Messages.Clear();
                if (env.Messages != null)
                {
                    foreach (var m in env.Messages)
                    {
                        Messages.Add(new MessageVm
                        {
                            Id = m.Id,
                            Sender = m.Sender,
                            Text = m.Text,
                            Time = m.Time,
                            IsMine = m.Sender == _myUsername,
                            IsSystem = false,
                            IsFromHistory = true,
                            CanEdit = m.SessionId != null && m.SessionId == _mySessionId && m.Sender == _myUsername
                        });
                    }
                }
                break;

            case MessageTypes.Chat:
                Messages.Add(new MessageVm
                {
                    Id = env.Id ?? "",
                    Sender = env.Sender ?? "",
                    Text = env.Text ?? "",
                    Time = env.Time ?? "",
                    IsMine = env.Sender == _myUsername,
                    IsSystem = false,
                    IsFromHistory = false,
                    CanEdit = env.Sender == _myUsername
                });
                break;

            case MessageTypes.Edit:
                {
                    var m = Messages.FirstOrDefault(x => x.Id == env.Id);
                    if (m != null) m.Text = env.NewText ?? m.Text;
                }
                break;

            case MessageTypes.Delete:
                {
                    var m = Messages.FirstOrDefault(x => x.Id == env.Id);
                    if (m != null) Messages.Remove(m);
                }
                break;

            case MessageTypes.System:
                Messages.Add(new MessageVm
                {
                    Id = Guid.NewGuid().ToString("N"),
                    Sender = "",
                    Text = env.Text ?? "",
                    Time = env.Time ?? "",
                    IsMine = false,
                    IsSystem = true,
                    IsFromHistory = false,
                    CanEdit = false
                });
                break;

            case MessageTypes.Users:
                Users.Clear();
                if (env.List != null)
                    foreach (var u in env.List) Users.Add(u);
                break;

            case MessageTypes.JoinError:
                Status = $"Ошибка входа: {env.Reason}";
                break;
        }
    }

    private void OnDisconnected()
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            IsConnected = false;
            Status = "Соединение потеряно";
        });
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}