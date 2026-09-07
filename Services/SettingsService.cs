using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using GhostOverlay.Windows.Models;

namespace GhostOverlay.Windows.Services
{
    public interface ISettingsService
    {
        LlmConfigModel LoadConfig();
        void SaveConfig(LlmConfigModel config);
    }

    public class SettingsService : ISettingsService
    {
        private readonly string _configFilePath;

        public SettingsService()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string dir = Path.Combine(appData, "GhostOverlay");
            Directory.CreateDirectory(dir);
            _configFilePath = Path.Combine(dir, "config.json");
        }

        public LlmConfigModel LoadConfig()
        {
            try
            {
                if (File.Exists(_configFilePath))
                {
                    string json = File.ReadAllText(_configFilePath);
                    var config = JsonSerializer.Deserialize<LlmConfigModel>(json);
                    if (config != null) return config;
                }
            }
            catch { }

            // Return default
            var defaultConfig = new LlmConfigModel();
            SaveConfig(defaultConfig);
            return defaultConfig;
        }

        public void SaveConfig(LlmConfigModel config)
        {
            try
            {
                string json = JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_configFilePath, json);
            }
            catch { }
        }
    }
}
