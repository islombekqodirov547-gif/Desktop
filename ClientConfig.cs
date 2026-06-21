using System;
using System.IO;
using Newtonsoft.Json;

namespace StoreSystem.Desktop
{
    /// <summary>
    /// Desktop ilova sozlamasi — server manzili.
    /// Yozish mumkin bo'lgan AppData papkasida saqlanadi:
    ///   %AppData%\StoreSystem\client-config.json
    /// </summary>
    public class ClientConfig
    {
        public string ServerUrl { get; set; } = "http://localhost:5050/";

        private static string Dir => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "StoreSystem");

        private static string FilePath => Path.Combine(Dir, "client-config.json");

        public static ClientConfig Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var cfg = JsonConvert.DeserializeObject<ClientConfig>(File.ReadAllText(FilePath));
                    if (cfg != null && !string.IsNullOrWhiteSpace(cfg.ServerUrl)) return cfg;
                }
            }
            catch { /* buzilgan config — standartga qaytamiz */ }
            return new ClientConfig();
        }

        public void Save()
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(FilePath, JsonConvert.SerializeObject(this, Formatting.Indented));
        }
    }
}
