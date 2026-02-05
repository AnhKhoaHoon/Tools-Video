using System;
using System.IO;
using System.Text.Json;

namespace KennDev.VideoTools.Services
{
    /// <summary>
    /// Service quản lý cấu hình app
    /// </summary>
    public class AppConfigService
    {
        private const string CONFIG_FILE = "appsettings.json";
        private AppSettings? _settings;
        
        public AppSettings GetSettings()
        {
            if (_settings != null) return _settings;
            
            try
            {
                var configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, CONFIG_FILE);
                
                if (File.Exists(configPath))
                {
                    var json = File.ReadAllText(configPath);
                    _settings = JsonSerializer.Deserialize<AppSettings>(json);
                }
            }
            catch
            {
                // Fallback to default settings
            }
            
            _settings ??= new AppSettings();
            return _settings;
        }
    }
    
    public class AppSettings
    {
        public GitHubSettings GitHub { get; set; } = new();
        public UpdateSettings Update { get; set; } = new();
    }
    
    public class GitHubSettings
    {
        public string Token { get; set; } = "";
        public string Owner { get; set; } = "CuongKenn";
        public string RepoName { get; set; } = "Tools-Video";
    }
    
    public class UpdateSettings
    {
        public bool CheckOnStartup { get; set; } = true;
        public int DelaySeconds { get; set; } = 3;
        public bool AutoDownload { get; set; } = false;
    }
}
