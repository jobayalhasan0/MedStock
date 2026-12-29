using System.Text.Json;

namespace MediStock
{
    public class UserSettingsData
    {
        public bool DarkMode { get; set; }
    }

    /// <summary>Per-user preferences (dark mode), stored in %AppData%\MediStock\settings.json.</summary>
    public static class UserSettings
    {
        static string FilePath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MediStock", "settings.json"); }
        }

        public static bool LoadDarkMode()
        {
            try
            {
                if (!File.Exists(FilePath)) return false;
                var d = JsonSerializer.Deserialize<UserSettingsData>(File.ReadAllText(FilePath));
                return d != null && d.DarkMode;
            }
            catch { return false; }
        }

        public static void SaveDarkMode(bool dark)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllText(FilePath, JsonSerializer.Serialize(new UserSettingsData { DarkMode = dark }));
            }
            catch { /* a preference that cannot be saved must never crash the app */ }
        }
    }
}
