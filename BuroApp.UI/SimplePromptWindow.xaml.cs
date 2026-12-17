using System.Windows;

namespace BuroApp.UI;

public partial class SimplePromptWindow : Window
{
    public string ResultText { get; private set; } = "";

    public SimplePromptWindow(string prompt, string title)
    {
        InitializeComponent();
        Title = title;
        PromptText.Text = prompt;
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        ResultText = InputBox.Text;
        DialogResult = true;
    }
}