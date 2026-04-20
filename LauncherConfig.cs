using System;
using System.IO;
using System.Text.Json;

namespace DeadlockLauncher
{
    public class LauncherConfig
    {
        public string GameExePath { get; set; } = "";
        public string LaunchArgs  { get; set; } = "";
        public string Language    { get; set; } = "";

        private static string ConfigPath =>
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "DeadlockLauncher", "config.json");

        public static LauncherConfig Load()
        {
            try
            {
                if (File.Exists(ConfigPath))
                    return JsonSerializer.Deserialize<LauncherConfig>(
                               File.ReadAllText(ConfigPath)) ?? new LauncherConfig();
            }
            catch { }
            return new LauncherConfig();
        }

        public void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath)!);
            File.WriteAllText(ConfigPath,
                JsonSerializer.Serialize(this,
                    new JsonSerializerOptions { WriteIndented = true }));
        }
    }
}
