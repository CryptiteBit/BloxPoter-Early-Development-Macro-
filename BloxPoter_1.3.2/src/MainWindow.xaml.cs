using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using BloxPoter.Models;
using BloxPoter.Services;

namespace BloxPoter
{
    public partial class MainWindow : Window
    {
        // Fill this in with your real Discord invite link.
        private const string DiscordInviteUrl = "https://discord.gg/YOUR-INVITE-HERE";

        public ObservableCollection<ActionItem> Actions { get; } = new();
        public ObservableCollection<ActionItem> QuickActions { get; } = new();
        public ObservableCollection<ActionItem> AllKeyActions { get; } = new();
        public ObservableCollection<ActionItem> MouseActions { get; } = new();
        public ObservableCollection<LogEntry> LogEntries => LogService.Entries;

        private readonly MacroEngine _engine;
        private readonly GlobalHotkeyService _hotkeys = new();
        private readonly RobloxMonitorService _playerMonitor = new();

        private static readonly uint[] FunctionKeyVk =
        {
            0x70, 0x71, 0x72, 0x73, 0x74, 0x75, 0x76, 0x77, 0x78, 0x79, 0x7A, 0x7B
        };

        private static readonly string[] KeyboardRows =
        {
            "1234567890",
            "QWERTYUIOP",
            "ASDFGHJKL",
            "ZXCVBNM"
        };

        public MainWindow()
        {
            InitializeComponent();
            DataContext = this;

            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            LogService.Initialize(Path.Combine(baseDir, "logs", "bloxpoter.log"));
            SettingsService.Initialize(Path.Combine(baseDir, "settings.json"));
            NotificationService.Initialize(Path.Combine(baseDir, "Assets", "logo.ico"));
            ConfigService.EnsureFolder();

            LogService.Info("BloxPoter started.");

            SeedActions();
            BuildKeyboardGrid();

            _engine = new MacroEngine(Actions);
            _engine.StatusChanged += status =>
            {
                Dispatcher.Invoke(() =>
                {
                    RunStatusText.Text = status;
                    LogService.Info($"Macro status: {status}");
                });
            };

            _playerMonitor.SupportedPlaceIds = SettingsService.Current.SupportedPlaceIds;
            _playerMonitor.StateChanged += () => Dispatcher.Invoke(RefreshPlayerUi);

            Loaded += (s, e) =>
            {
                SafeInit("hotkeys", () =>
                {
                    _hotkeys.Attach(this);
                    _hotkeys.StartRequested += () => Dispatcher.Invoke(_engine.Start);
                    _hotkeys.StopRequested += () => Dispatcher.Invoke(_engine.Stop);
                    ApplyHotkeys();
                });

                SafeInit("settings", ApplySettingsToUi);
                SafeInit("player monitor", () => _playerMonitor.Start());
                SafeInit("place id list", RefreshPlaceIdList);
                SafeInit("configs list", RefreshConfigsListInternal);

                SafeInit("version history", () =>
                {
                    CurrentVersionText.Text = $"current version: {VersionHistory.CurrentVersion}";
                    VersionHistoryControl.ItemsSource = VersionHistory.Entries;
                });

                SafeInit("tools list", RefreshToolsListInternal);
            };

            Closed += (s, e) =>
            {
                _hotkeys.Detach();
                _playerMonitor.Stop();
                NotificationService.Shutdown();
                LogService.Info("BloxPoter closed.");
            };
        }

        private void SafeInit(string name, Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                LogService.Error($"Startup step '{name}' failed and was skipped: {ex.Message}");
            }
        }

        private void SeedActions()
        {
            var quickDefaults = new (char key, bool enabled, double interval, double jitter)[]
            {
                ('z', true, 2.0, 0.15),
                ('x', true, 3.0, 0.15),
                ('c', false, 5.0, 0.20),
                ('v', false, 8.0, 0.25),
                ('f', false, 1.0, 0.10),
                ('q', false, 6.0, 0.20),
                ('r', false, 10.0, 0.30),
                ('t', false, 12.0, 0.30),
                ('y', false, 15.0, 0.30),
            };

            var byChar = new System.Collections.Generic.Dictionary<char, ActionItem>();

            foreach (var row in KeyboardRows)
            {
                foreach (var ch in row)
                {
                    var lower = char.ToLowerInvariant(ch);
                    var item = new ActionItem
                    {
                        Name = ch.ToString(),
                        Kind = ActionKind.Key,
                        KeyChar = lower,
                        Enabled = false,
                        Interval = 2.0,
                        Jitter = 0.15,
                        Count = 10,
                        IsQuickKey = false
                    };
                    byChar[lower] = item;
                    AllKeyActions.Add(item);
                    Actions.Add(item);
                }
            }

            foreach (var (key, enabled, interval, jitter) in quickDefaults)
            {
                if (byChar.TryGetValue(key, out var existing))
                {
                    existing.IsQuickKey = true;
                    existing.Enabled = enabled;
                    existing.Interval = interval;
                    existing.Jitter = jitter;
                    existing.Name = key.ToString().ToUpperInvariant();
                    QuickActions.Add(existing);
                }
            }

            var left = new ActionItem { Name = "Left click", Kind = ActionKind.MouseLeft, Enabled = false, Interval = 1.5, Jitter = 0.10, Count = 10 };
            var right = new ActionItem { Name = "Right click", Kind = ActionKind.MouseRight, Enabled = false, Interval = 4.0, Jitter = 0.20, Count = 10 };
            MouseActions.Add(left);
            MouseActions.Add(right);
            Actions.Add(left);
            Actions.Add(right);
        }

        private void BuildKeyboardGrid()
        {
            KeyboardGrid.Children.Clear();

            foreach (var row in KeyboardRows)
            {
                var rowPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };

                foreach (var ch in row)
                {
                    var lower = char.ToLowerInvariant(ch);
                    var action = AllKeyActions[FindIndexByChar(lower)];

                    var toggle = new ToggleButton
                    {
                        Content = ch.ToString(),
                        Style = (Style)FindResource("KeyToggleButton"),
                        DataContext = action
                    };
                    toggle.SetBinding(ToggleButton.IsCheckedProperty, new System.Windows.Data.Binding("Enabled") { Mode = System.Windows.Data.BindingMode.TwoWay });
                    toggle.Click += (s, e) => ShowKeyDetail(action);

                    rowPanel.Children.Add(toggle);
                }

                KeyboardGrid.Children.Add(rowPanel);
            }

            var detailBorder = new Border
            {
                Background = (Brush)FindResource("CardBrush"),
                BorderBrush = (Brush)FindResource("BorderBrush2"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(16),
                Margin = new Thickness(0, 16, 0, 0)
            };

            _keyDetailPanel = new StackPanel();
            _keyDetailTitle = new TextBlock { Style = (Style)FindResource("ActionTitleText"), Text = "select a key above" };
            _keyDetailPanel.Children.Add(_keyDetailTitle);

            var sliderRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };

            _intervalSlider = BuildSlider("interval (s)", 0.1, 30, sliderRow);
            _jitterSlider = BuildSlider("jitter (s)", 0, 3, sliderRow);
            _countSlider = BuildSlider("count", 1, 200, sliderRow);

            _keyDetailPanel.Children.Add(sliderRow);
            detailBorder.Child = _keyDetailPanel;
            KeyboardGrid.Children.Add(detailBorder);
        }

        private StackPanel _keyDetailPanel = null!;
        private TextBlock _keyDetailTitle = null!;
        private Slider _intervalSlider = null!;
        private Slider _jitterSlider = null!;
        private Slider _countSlider = null!;

        private Slider BuildSlider(string label, double min, double max, StackPanel parent)
        {
            var wrap = new StackPanel { Width = 190, Margin = new Thickness(0, 0, 24, 0) };
            wrap.Children.Add(new TextBlock { Text = label, Style = (Style)FindResource("LabelText") });
            var slider = new Slider { Minimum = min, Maximum = max, Style = (Style)FindResource("ModernSlider") };
            wrap.Children.Add(slider);
            parent.Children.Add(wrap);
            return slider;
        }

        private void ShowKeyDetail(ActionItem action)
        {
            _keyDetailTitle.Text = $"editing: {action.Name}";
            _intervalSlider.SetBinding(Slider.ValueProperty, new System.Windows.Data.Binding("Interval") { Source = action, Mode = System.Windows.Data.BindingMode.TwoWay });
            _jitterSlider.SetBinding(Slider.ValueProperty, new System.Windows.Data.Binding("Jitter") { Source = action, Mode = System.Windows.Data.BindingMode.TwoWay });
            _countSlider.SetBinding(Slider.ValueProperty, new System.Windows.Data.Binding("Count") { Source = action, Mode = System.Windows.Data.BindingMode.TwoWay });
        }

        private int FindIndexByChar(char c)
        {
            for (int i = 0; i < AllKeyActions.Count; i++)
            {
                if (AllKeyActions[i].KeyChar == c) return i;
            }
            return -1;
        }

        private void ApplyHotkeys()
        {
            int startIdx = StartHotkeyCombo.SelectedIndex;
            int stopIdx = StopHotkeyCombo.SelectedIndex;
            if (startIdx < 0 || stopIdx < 0) return;
            try
            {
                _hotkeys.Register(FunctionKeyVk[startIdx], FunctionKeyVk[stopIdx]);
            }
            catch (Exception ex)
            {
                LogService.Error($"Could not register hotkeys: {ex.Message}");
            }
        }

        private void Hotkey_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded) ApplyHotkeys();
        }

        private void Start_Click(object sender, RoutedEventArgs e) => _engine.Start();
        private void Stop_Click(object sender, RoutedEventArgs e) => _engine.Stop();

        private void SaveConfig_Click(object sender, RoutedEventArgs e)
        {
            string start = (StartHotkeyCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "F6";
            string stop = (StopHotkeyCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "F7";
            try
            {
                ConfigService.Save(Actions, start, stop);
                LogService.Info("Config saved.");
                RefreshConfigsListInternal();
            }
            catch (Exception ex)
            {
                LogService.Error($"Save config failed: {ex.Message}");
            }
        }

        private void LoadConfig_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var config = ConfigService.Load();
                if (config == null) return;
                ApplyLoadedConfig(config);
                LogService.Info("Config loaded.");
            }
            catch (Exception ex)
            {
                LogService.Error($"Load config failed: {ex.Message}");
            }
        }

        private void ApplyLoadedConfig(SavedConfig config)
        {
            ConfigService.ApplyTo(Actions, config);
            for (int i = 0; i < 12; i++)
            {
                if ($"F{i + 1}" == config.StartHotkey) StartHotkeyCombo.SelectedIndex = i;
                if ($"F{i + 1}" == config.StopHotkey) StopHotkeyCombo.SelectedIndex = i;
            }
            ApplyHotkeys();
        }

        // ---------- HOME ----------

        private void Discord_Click(object sender, RoutedEventArgs e)
        {
            if (DiscordInviteUrl.Contains("YOUR-INVITE-HERE"))
            {
                MessageBox.Show("Add your real Discord invite link to DiscordInviteUrl in MainWindow.xaml.cs.",
                    "BloxPoter", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            try
            {
                Process.Start(new ProcessStartInfo(DiscordInviteUrl) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                LogService.Error($"Could not open Discord link: {ex.Message}");
            }
        }

        // ---------- PLAYER ----------

        private void RefreshPlayerUi()
        {
            PlayerRunningText.Text = _playerMonitor.IsRunning ? "running" : "not running";
            PlayerRunningText.Foreground = _playerMonitor.IsRunning
                ? (Brush)FindResource("AccentBrush")
                : (Brush)FindResource("DimTextBrush");

            PlayerPlaceText.Text = string.IsNullOrEmpty(_playerMonitor.CurrentPlaceId) ? "-" : _playerMonitor.CurrentPlaceId;
            PlayerAccountText.Text = _playerMonitor.AccountHint;
            PlayerLastCheckedText.Text = _playerMonitor.LastChecked.ToString("HH:mm:ss");
        }

        private void RefreshPlayer_Click(object sender, RoutedEventArgs e)
        {
            _playerMonitor.Check();
        }

        private void RefreshPlaceIdList()
        {
            PlaceIdList.ItemsSource = null;
            PlaceIdList.ItemsSource = SettingsService.Current.SupportedPlaceIds;
        }

        private void AddPlaceId_Click(object sender, RoutedEventArgs e)
        {
            var text = NewPlaceIdBox.Text.Trim();
            if (string.IsNullOrEmpty(text) || !text.All(char.IsDigit)) return;
            if (!SettingsService.Current.SupportedPlaceIds.Contains(text))
            {
                SettingsService.Current.SupportedPlaceIds.Add(text);
                SettingsService.Save();
                _playerMonitor.SupportedPlaceIds = SettingsService.Current.SupportedPlaceIds;
                RefreshPlaceIdList();
                LogService.Info($"Added supported place id {text}");
            }
            NewPlaceIdBox.Text = "";
        }

        private void RemovePlaceId_Click(object sender, RoutedEventArgs e)
        {
            if (PlaceIdList.SelectedItem is string selected)
            {
                SettingsService.Current.SupportedPlaceIds.Remove(selected);
                SettingsService.Save();
                _playerMonitor.SupportedPlaceIds = SettingsService.Current.SupportedPlaceIds;
                RefreshPlaceIdList();
                LogService.Info($"Removed supported place id {selected}");
            }
        }

        // ---------- LOGS ----------

        private void ClearLogs_Click(object sender, RoutedEventArgs e) => LogService.Clear();
        private void ClearLogsSettings_Click(object sender, RoutedEventArgs e)
        {
            LogService.Clear();
            LogService.Info("Logs cleared from Settings.");
        }

        private void OpenLogFile_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (File.Exists(LogService.LogFilePath))
                {
                    Process.Start(new ProcessStartInfo("notepad.exe", LogService.LogFilePath) { UseShellExecute = true });
                }
            }
            catch (Exception ex)
            {
                LogService.Error($"Could not open log file: {ex.Message}");
            }
        }

        // ---------- TOOLS ----------

        private static string ToolsFolder => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tools");

        private void RefreshToolsListInternal()
        {
            try
            {
                Directory.CreateDirectory(ToolsFolder);
                var files = Directory.GetFiles(ToolsFolder, "*.bat")
                    .Select(Path.GetFileName)
                    .Where(n => n != null)
                    .Select(n => n!)
                    .OrderBy(n => n)
                    .ToList();
                ToolsListControl.ItemsSource = files;
            }
            catch (Exception ex)
            {
                LogService.Error($"Could not list tools: {ex.Message}");
            }
        }

        private void RefreshTools_Click(object sender, RoutedEventArgs e) => RefreshToolsListInternal();

        private void OpenToolsFolder_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Directory.CreateDirectory(ToolsFolder);
                Process.Start(new ProcessStartInfo("explorer.exe", ToolsFolder) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                LogService.Error($"Could not open tools folder: {ex.Message}");
            }
        }

        private void RunTool_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not string fileName) return;
            var path = Path.Combine(ToolsFolder, fileName);
            if (!File.Exists(path)) return;

            var result = MessageBox.Show($"Run {fileName}?", "BloxPoter", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result != MessageBoxResult.Yes) return;

            try
            {
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
                LogService.Info($"Ran tool: {fileName}");
            }
            catch (Exception ex)
            {
                LogService.Error($"Could not run {fileName}: {ex.Message}");
            }
        }

        // ---------- SETTINGS ----------

        private void ApplySettingsToUi()
        {
            AlwaysOnTopCheck.IsChecked = SettingsService.Current.AlwaysOnTop;
            Topmost = SettingsService.Current.AlwaysOnTop;
            ApplyAccentColor(SettingsService.Current.AccentColor, save: false);
        }

        private void AlwaysOnTop_Changed(object sender, RoutedEventArgs e)
        {
            bool value = AlwaysOnTopCheck.IsChecked == true;
            Topmost = value;
            SettingsService.Current.AlwaysOnTop = value;
            SettingsService.Save();
        }

        private void AccentColor_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn) return;
            string name = btn.Content?.ToString() ?? "red";
            ApplyAccentColor(name, save: true);
        }

        private void ApplyAccentColor(string name, bool save)
        {
            Color accent = name.ToLowerInvariant() switch
            {
                "cyan" => (Color)ColorConverter.ConvertFromString("#39F5C8")!,
                "purple" => (Color)ColorConverter.ConvertFromString("#B23AF5")!,
                _ => (Color)ColorConverter.ConvertFromString("#E2233B")!
            };

            TrySetBrushColor("AccentBrush", accent);
            TrySetBrushColor("AccentDarkBrush", ScaleColor(accent, 0.55));
            TrySetBrushColor("AccentSoftBrush", ScaleColor(accent, 0.25));

            if (save)
            {
                SettingsService.Current.AccentColor = name.ToLowerInvariant();
                SettingsService.Save();
                LogService.Info($"Accent color changed to {name}.");
            }
        }

        private void TrySetBrushColor(string resourceKey, Color color)
        {
            try
            {
                if (Application.Current.Resources[resourceKey] is SolidColorBrush brush)
                {
                    if (brush.IsFrozen)
                    {
                        // Should not happen after the App.xaml.cs startup fix, but if it ever
                        // does again, replace rather than crash instead of mutating in place.
                        Application.Current.Resources[resourceKey] = new SolidColorBrush(color);
                    }
                    else
                    {
                        brush.Color = color;
                    }
                }
            }
            catch (Exception ex)
            {
                LogService.Error($"Could not update {resourceKey}: {ex.Message}");
            }
        }

        private static Color ScaleColor(Color c, double factor)
        {
            byte r = (byte)Math.Min(255, c.R * factor);
            byte g = (byte)Math.Min(255, c.G * factor);
            byte b = (byte)Math.Min(255, c.B * factor);
            return Color.FromArgb(255, r, g, b);
        }

        private void ClearCache_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var cacheDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "cache");
                if (Directory.Exists(cacheDir))
                {
                    Directory.Delete(cacheDir, true);
                }
                Directory.CreateDirectory(cacheDir);
                LogService.Info("Cache folder cleared.");
                MessageBox.Show("Cache cleared.", "BloxPoter", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                LogService.Error($"Could not clear cache: {ex.Message}");
            }
        }

        private void ClearConfigs_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Delete all saved config presets? This cannot be undone.",
                "BloxPoter", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result != MessageBoxResult.Yes) return;

            foreach (var file in ConfigService.ListConfigs())
            {
                ConfigService.DeleteConfig(file);
            }
            RefreshConfigsListInternal();
            LogService.Info("All saved configs cleared.");
        }

        // ---------- CONFIGS ----------

        private void RefreshConfigsListInternal()
        {
            ConfigsListControl.ItemsSource = null;
            ConfigsListControl.ItemsSource = ConfigService.ListConfigs();
        }

        private void RefreshConfigsList_Click(object sender, RoutedEventArgs e) => RefreshConfigsListInternal();

        private void LoadQuickConfig_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not string fileName) return;
            var config = ConfigService.LoadQuick(fileName);
            if (config == null) return;
            ApplyLoadedConfig(config);
            LogService.Info($"Loaded config {fileName}.");
        }

        private void DeleteQuickConfig_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not string fileName) return;
            ConfigService.DeleteConfig(fileName);
            RefreshConfigsListInternal();
            LogService.Info($"Deleted config {fileName}.");
        }
    }
}
