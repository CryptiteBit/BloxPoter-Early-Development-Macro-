using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using BloxPoter.Models;
using Microsoft.Win32;

namespace BloxPoter.Services
{
    public class SavedConfig
    {
        public string StartHotkey { get; set; } = "F6";
        public string StopHotkey { get; set; } = "F7";
        public List<SavedAction> Actions { get; set; } = new();
    }

    public class SavedAction
    {
        public string Name { get; set; } = "";
        public bool Enabled { get; set; }
        public double Interval { get; set; }
        public double Jitter { get; set; }
        public int Count { get; set; }
    }

    public static class ConfigService
    {
        public static string ConfigsFolder =>
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "configs");

        public static void EnsureFolder()
        {
            try { Directory.CreateDirectory(ConfigsFolder); } catch { }
        }

        public static List<string> ListConfigs()
        {
            EnsureFolder();
            try
            {
                return Directory.GetFiles(ConfigsFolder, "*.json")
                    .Select(Path.GetFileName)
                    .Where(n => n != null)
                    .Select(n => n!)
                    .OrderBy(n => n)
                    .ToList();
            }
            catch
            {
                return new List<string>();
            }
        }

        public static void DeleteConfig(string fileName)
        {
            try
            {
                var path = Path.Combine(ConfigsFolder, fileName);
                if (File.Exists(path)) File.Delete(path);
            }
            catch { }
        }

        public static void SaveQuick(ObservableCollection<ActionItem> actions, string startHotkey, string stopHotkey, string fileName)
        {
            EnsureFolder();
            var config = BuildConfig(actions, startHotkey, stopHotkey);
            var json = JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(Path.Combine(ConfigsFolder, fileName), json);
        }

        public static SavedConfig? LoadQuick(string fileName)
        {
            var path = Path.Combine(ConfigsFolder, fileName);
            if (!File.Exists(path)) return null;
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<SavedConfig>(json);
        }

        private static SavedConfig BuildConfig(ObservableCollection<ActionItem> actions, string startHotkey, string stopHotkey)
        {
            var config = new SavedConfig { StartHotkey = startHotkey, StopHotkey = stopHotkey };
            foreach (var a in actions)
            {
                config.Actions.Add(new SavedAction
                {
                    Name = a.Name,
                    Enabled = a.Enabled,
                    Interval = a.Interval,
                    Jitter = a.Jitter,
                    Count = a.Count
                });
            }
            return config;
        }

        public static void Save(ObservableCollection<ActionItem> actions, string startHotkey, string stopHotkey)
        {
            var dialog = new SaveFileDialog { Filter = "JSON|*.json", FileName = "bloxpoter_config.json" };
            if (dialog.ShowDialog() != true) return;

            var config = BuildConfig(actions, startHotkey, stopHotkey);
            var json = JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(dialog.FileName, json);
        }

        public static SavedConfig? Load()
        {
            var dialog = new OpenFileDialog { Filter = "JSON|*.json" };
            if (dialog.ShowDialog() != true) return null;

            var json = File.ReadAllText(dialog.FileName);
            return JsonSerializer.Deserialize<SavedConfig>(json);
        }

        public static void ApplyTo(ObservableCollection<ActionItem> actions, SavedConfig config)
        {
            foreach (var saved in config.Actions)
            {
                var match = actions.FirstOrDefault(a => a.Name == saved.Name);
                if (match == null) continue;
                match.Enabled = saved.Enabled;
                match.Interval = saved.Interval;
                match.Jitter = saved.Jitter;
                match.Count = saved.Count;
            }
        }
    }
}
