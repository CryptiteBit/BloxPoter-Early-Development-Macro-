using System;
using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace BloxPoter
{
    public partial class SplashWindow : Window
    {
        private readonly DispatcherTimer _timer;
        private int _progress;
        private readonly string[] _steps = new[]
        {
            "loading configuration...",
            "preparing input engine...",
            "registering hotkeys...",
            "almost there..."
        };

        public SplashWindow()
        {
            InitializeComponent();
            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) };
            _timer.Tick += Timer_Tick;
            _timer.Start();
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            _progress += 5;
            if (_progress > 100) _progress = 100;

            double targetWidth = (this.Width - 60) * (_progress / 100.0);

            var animation = new DoubleAnimation
            {
                To = targetWidth,
                Duration = TimeSpan.FromMilliseconds(150),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            ProgressBar.BeginAnimation(WidthProperty, animation);

            int stepPos = Math.Min(_progress / 25, _steps.Length - 1);
            StatusText.Text = _progress >= 100 ? "ready" : _steps[stepPos];

            if (_progress >= 100)
            {
                _timer.Stop();
                var fadeOut = new DoubleAnimation
                {
                    From = 1,
                    To = 0,
                    Duration = TimeSpan.FromMilliseconds(300)
                };
                fadeOut.Completed += (s, args) =>
                {
                    var main = new MainWindow();
                    main.Show();
                    this.Close();
                };
                this.BeginAnimation(OpacityProperty, fadeOut);
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            _timer.Stop();
            Application.Current.Shutdown();
        }
    }
}
