using System;
using System.Windows;

namespace BloxPoter
{
    public partial class CrashConsoleWindow : Window
    {
        private readonly string _fullText;

        public CrashConsoleWindow(string title, Exception ex)
        {
            InitializeComponent();

            _fullText =
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {title}\n\n" +
                $"Message:\n{ex.Message}\n\n" +
                $"Type: {ex.GetType().FullName}\n\n" +
                $"Stack trace:\n{ex.StackTrace}\n";

            if (ex.InnerException != null)
            {
                _fullText += $"\nInner exception:\n{ex.InnerException.Message}\n{ex.InnerException.StackTrace}\n";
            }

            ConsoleText.Text = _fullText;
        }

        private void Copy_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Clipboard.SetText(_fullText);
            }
            catch { }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Environment.Exit(1);
        }
    }
}
