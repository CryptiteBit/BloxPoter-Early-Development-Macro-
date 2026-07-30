using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace BloxPoter.Services
{
    public class AppSettings
    {
        public bool AlwaysOnTop { get; set; } = false;
        public string AccentColor { get; set; } = "Red";
        public List<string> SupportedPlaceIds { get; set; } = new() { "2753915549" };
    }

    public static class SettingsService
    {
        private static string _path = "";

        public static AppSettings Current { get; private set; } = new();

        public static void Initialize(string path)
        {
            _path = path;
            if (File.Exists(_path))
            {
                try
                {
                    var json = File.ReadAllText(_path);
                    var loaded = JsonSerializer.Deserialize<AppSettings>(json);
                    if (loaded != null) Current = loaded;
                }
                catch { }
            }
        }

        public static void Save()
        {
            try
            {
                var dir = Path.GetDirectoryName(_path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                var json = JsonSerializer.Serialize(Current, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_path, json);
            }
            catch { }
        }
    }
}
