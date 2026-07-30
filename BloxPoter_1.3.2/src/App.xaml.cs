using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using BloxPoter.Services;

namespace BloxPoter
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            // MakeAccentBrushesMutable MUST run before base.OnStartup(e) -
            // the base call is what creates/shows the StartupUri window (SplashWindow ->
            // MainWindow), so anything after it runs too late to affect first paint.
            try
            {
                MakeAccentBrushesMutable();
            }
            catch (Exception ex)
            {
                TryLog($"MakeAccentBrushesMutable failed: {ex.Message}");
            }

            DispatcherUnhandledException += (s, args) =>
            {
                HandleCrash("Unhandled UI exception", args.Exception);
                args.Handled = true;
            };

            AppDomain.CurrentDomain.UnhandledException += (s, args) =>
            {
                if (args.ExceptionObject is Exception ex)
                {
                    HandleCrash("Unhandled background exception", ex);
                }
            };

            TaskScheduler.UnobservedTaskException += (s, args) =>
            {
                HandleCrash("Unobserved task exception", args.Exception);
                args.SetObserved();
            };

            base.OnStartup(e);
        }

        private void TryLog(string message)
        {
            try { LogService.Error(message); } catch { }
        }

        private void MakeAccentBrushesMutable()
        {
            // Brushes declared in XAML get frozen (read-only) automatically. The Settings tab
            // needs to change these colors at runtime, so replace each with a fresh,
            // code-created brush (never frozen) before any window resolves StaticResource lookups.
            ReplaceBrush("AccentBrush", Color.FromRgb(0xE2, 0x23, 0x3B));
            ReplaceBrush("AccentDarkBrush", Color.FromRgb(0x8C, 0x0F, 0x22));
            ReplaceBrush("AccentSoftBrush", Color.FromRgb(0x3A, 0x14, 0x18));
        }

        private void ReplaceBrush(string key, Color color)
        {
            Resources[key] = new SolidColorBrush(color);
        }

        private void HandleCrash(string title, Exception ex)
        {
            try
            {
                LogService.Error($"{title}: {ex.Message}");
            }
            catch { }

            try
            {
                var console = new CrashConsoleWindow(title, ex);
                console.ShowDialog();
            }
            catch
            {
                MessageBox.Show($"{title}: {ex.Message}", "BloxPoter crashed", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
