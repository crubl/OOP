using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace WpfApp1.ViewModels;

public class MessageVm : INotifyPropertyChanged
{
    private string _text = "";
    private bool _isEditing;
    public string Id { get; init; } = "";
    public string Sender { get; init; } = "";
    public string Time { get; init; } = "";
    public bool IsMine { get; init; }
    public bool IsSystem { get; init; }
    public bool IsFromHistory { get; init; }
    public bool CanEdit { get; init; }

    public string Text
    {
        get => _text;
        set { if (_text != value) { _text = value; OnPropertyChanged(); } }
    }

    public bool IsEditing
    {
        get => _isEditing;
        set { if (_isEditing != value) { _isEditing = value; OnPropertyChanged(); } }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}