using System.Collections.Specialized;
using System.Windows;
using System.Windows.Input;
using WpfApp1.ViewModels;

namespace WpfApp1.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += OnLoaded;
    }

    private MainViewModel? Vm => DataContext as MainViewModel;

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is MainViewModel oldVm)
            oldVm.Messages.CollectionChanged -= OnMessagesChanged;
        if (e.NewValue is MainViewModel newVm)
            newVm.Messages.CollectionChanged += OnMessagesChanged;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (Vm != null) Vm.Messages.CollectionChanged += OnMessagesChanged;
    }

    private void OnMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Add && MessagesList.Items.Count > 0)
        {
            var last = MessagesList.Items[^1];
            MessagesList.ScrollIntoView(last);
        }
    }

    private void MessageInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && Vm?.SendCommand.CanExecute(null) == true)
        {
            Vm.SendCommand.Execute(null);
            e.Handled = true;
        }
    }
}