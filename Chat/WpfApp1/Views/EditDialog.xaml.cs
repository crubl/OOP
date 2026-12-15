using System.Windows;

namespace WpfApp1.Views;

public partial class EditDialog : Window
{
    public string? ResultText { get; private set; }

    public EditDialog(string initialText)
    {
        InitializeComponent();
        TextBox.Text = initialText;
        TextBox.SelectAll();
        TextBox.Focus();
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        ResultText = TextBox.Text;
        DialogResult = true;
    }
}