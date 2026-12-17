using System;
using System.IO;
using System.Text.Json;

namespace R1KeyboardEmulator.Services
{
    internal sealed class ReaderSettings
    {
        public bool RfidEnabled { get; set; } = true;
        public bool NfcEnabled { get; set; } = true;
        public int RfidPollDelayMs { get; set; } = 5;
        public int NfcPollDelayMs { get; set; } = 12;
        public int RfidRepeatDelayMs { get; set; } = 8000;
        public int NfcRepeatDelayMs { get; set; } = 650;

        public static ReaderSettings CreateDefault() => new();
    }

    internal static class ReaderSettingsStore
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true
        };

        public static string SettingsPath
        {
            get
            {
                string directory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "R1KeyboardEmulator");

                return Path.Combine(directory, "reader-settings.json");
            }
        }

        public static ReaderSettings Load()
        {
            try
            {
                if (!File.Exists(SettingsPath))
                    return ReaderSettings.CreateDefault();

                string json = File.ReadAllText(SettingsPath);
                return JsonSerializer.Deserialize<ReaderSettings>(json) ?? ReaderSettings.CreateDefault();
            }
            catch
            {
                return ReaderSettings.CreateDefault();
            }
        }

        public static void Save(ReaderSettings settings)
        {
            string? directory = Path.GetDirectoryName(SettingsPath);

            if (!string.IsNullOrWhiteSpace(directory))
                Directory.CreateDirectory(directory);

            string json = JsonSerializer.Serialize(settings, JsonOptions);
            File.WriteAllText(SettingsPath, json);
        }
    }
}
