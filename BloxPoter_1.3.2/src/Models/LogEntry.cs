using System;

namespace BloxPoter.Models
{
    public enum LogLevel
    {
        Info,
        Warn,
        Error
    }

    public class LogEntry
    {
        public DateTime Timestamp { get; set; }
        public LogLevel Level { get; set; }
        public string Message { get; set; } = "";

        public string TimeText => Timestamp.ToString("HH:mm:ss");
        public string LevelText => Level.ToString().ToUpperInvariant();
    }
}
