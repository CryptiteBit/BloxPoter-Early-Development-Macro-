using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using BloxPoter.Models;

namespace BloxPoter.Services
{
    public static class LogService
    {
        public static ObservableCollection<LogEntry> Entries { get; } = new();
        private static string? _logFilePath;

        public static string LogFilePath => _logFilePath ?? "";

        public static void Initialize(string logFilePath)
        {
            _logFilePath = logFilePath;
            try
            {
                var dir = Path.GetDirectoryName(logFilePath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            }
            catch { }
        }

        public static void Log(LogLevel level, string message)
        {
            var entry = new LogEntry { Timestamp = DateTime.Now, Level = level, Message = message };

            void Add()
            {
                Entries.Insert(0, entry);
                while (Entries.Count > 500) Entries.RemoveAt(Entries.Count - 1);
            }

            var app = Application.Current;
            if (app == null)
            {
                Add();
            }
            else if (app.Dispatcher.CheckAccess())
            {
                Add();
            }
            else
            {
                app.Dispatcher.Invoke(Add);
            }

            try
            {
                if (!string.IsNullOrEmpty(_logFilePath))
                {
                    File.AppendAllText(_logFilePath,
                        $"[{entry.Timestamp:yyyy-MM-dd HH:mm:ss}] [{level}] {message}{Environment.NewLine}");
                }
            }
            catch { }
        }

        public static void Info(string message) => Log(LogLevel.Info, message);
        public static void Warn(string message) => Log(LogLevel.Warn, message);
        public static void Error(string message) => Log(LogLevel.Error, message);

        public static void Clear()
        {
            Entries.Clear();
            try
            {
                if (!string.IsNullOrEmpty(_logFilePath) && File.Exists(_logFilePath))
                {
                    File.WriteAllText(_logFilePath, "");
                }
            }
            catch { }
        }
    }
}
