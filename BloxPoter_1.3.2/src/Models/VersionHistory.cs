using System.Collections.Generic;

namespace BloxPoter.Models
{
    public class VersionEntry
    {
        public string Version { get; set; } = "";
        public string Date { get; set; } = "";
        public List<string> Changes { get; set; } = new();
    }

    public static class VersionHistory
    {
        public static List<VersionEntry> Entries { get; } = new()
        {
            new VersionEntry
            {
                Version = "1.3.2",
                Date = "2026-07-13",
                Changes = new()
                {
                    "Fixed the real root cause: brush replacement was running AFTER base.OnStartup(e), which already created windows using the old frozen brush",
                    "Startup is now split into isolated steps (hotkeys, settings, player monitor, configs, tools) so one failure can't crash the whole window",
                    "Accent color changes now fail safe instead of crashing if a brush is ever frozen again"
                }
            },
            new VersionEntry
            {
                Version = "1.3.1",
                Date = "2026-07-13",
                Changes = new()
                {
                    "Fixed accent color brushes being frozen (read-only) at runtime",
                    "Installer now uses a version marker instead of file timestamps to detect stale builds"
                }
            },
            new VersionEntry
            {
                Version = "1.3.0",
                Date = "2026-07-13",
                Changes = new()
                {
                    "Added Home, Player, Logs, Settings, Configs tabs",
                    "Added full keyboard grid and mouse click actions",
                    "Added crash handler with a custom error console",
                    "Added Updates tab (this one)",
                    "Installer wizard: fixed a freeze caused by re-reading full build output every tick",
                    "Installer wizard: broader troubleshooting detection (disk space, network, file locks, SDK version)"
                }
            },
            new VersionEntry
            {
                Version = "1.2.0",
                Date = "2026-07-12",
                Changes = new()
                {
                    "Rewrote from Python/Tkinter to a native WPF app",
                    "Added splash screen and setup wizard",
                    "Added UAC elevation and Windows Defender troubleshooting guidance"
                }
            },
            new VersionEntry
            {
                Version = "1.0.0",
                Date = "2026-07-12",
                Changes = new()
                {
                    "Initial release: configurable key/mouse timing macro"
                }
            }
        };

        public const string CurrentVersion = "1.3.2";
    }
}
