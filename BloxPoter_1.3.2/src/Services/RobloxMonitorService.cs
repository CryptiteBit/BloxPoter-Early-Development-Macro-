using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Threading;

namespace BloxPoter.Services
{
    public class RobloxMonitorService
    {
        public bool IsRunning { get; private set; }
        public string CurrentPlaceId { get; private set; } = "";
        public string AccountHint { get; private set; } = "unknown";
        public DateTime LastChecked { get; private set; }

        private readonly DispatcherTimer _timer;
        private string _lastNotifiedPlaceId = "";

        public System.Collections.Generic.List<string> SupportedPlaceIds { get; set; } = new();

        public event Action? StateChanged;

        public RobloxMonitorService()
        {
            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
            _timer.Tick += (s, e) => Check();
        }

        public void Start()
        {
            Check();
            _timer.Start();
        }

        public void Stop() => _timer.Stop();

        public void Check()
        {
            LastChecked = DateTime.Now;

            try
            {
                var procs = Process.GetProcessesByName("RobloxPlayerBeta");
                IsRunning = procs.Length > 0;
            }
            catch
            {
                IsRunning = false;
            }

            if (!IsRunning)
            {
                CurrentPlaceId = "";
                AccountHint = "not running";
                StateChanged?.Invoke();
                return;
            }

            try
            {
                var logsDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Roblox", "logs");

                if (Directory.Exists(logsDir))
                {
                    var latest = new DirectoryInfo(logsDir)
                        .GetFiles("*.log")
                        .OrderByDescending(f => f.LastWriteTimeUtc)
                        .FirstOrDefault();

                    if (latest != null)
                    {
                        string text;
                        using (var fs = new FileStream(latest.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                        using (var reader = new StreamReader(fs))
                        {
                            text = reader.ReadToEnd();
                        }

                        var placeMatch = Regex.Match(text, @"placeId[=:\s""]+(\d+)", RegexOptions.IgnoreCase);
                        if (placeMatch.Success)
                        {
                            CurrentPlaceId = placeMatch.Groups[1].Value;
                        }

                        var userMatch = Regex.Match(text, @"userid[=:\s""]+(\d+)", RegexOptions.IgnoreCase);
                        AccountHint = userMatch.Success ? $"account id {userMatch.Groups[1].Value}" : "unknown (not exposed in logs)";
                    }
                }
            }
            catch (Exception ex)
            {
                LogService.Warn($"Could not read Roblox logs: {ex.Message}");
            }

            if (!string.IsNullOrEmpty(CurrentPlaceId) &&
                SupportedPlaceIds.Count > 0 &&
                !SupportedPlaceIds.Contains(CurrentPlaceId) &&
                CurrentPlaceId != _lastNotifiedPlaceId)
            {
                _lastNotifiedPlaceId = CurrentPlaceId;
                LogService.Warn($"Detected unsupported place id {CurrentPlaceId}");
                NotificationService.Show("BloxPoter", "This doesn't look like a supported game. Check the Player tab.");
            }

            StateChanged?.Invoke();
        }
    }
}
