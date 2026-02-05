using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows;

namespace KennDev.VideoTools.Services
{
    /// <summary>
    /// Service quản lý auto-update từ GitHub Releases (hỗ trợ private repo)
    /// </summary>
    public class UpdateService
    {
        private readonly HttpClient _httpClient;
        private readonly AppConfigService _configService;
        private readonly string _repoOwner;
        private readonly string _repoName;
        private readonly string _updateCheckUrl;
        
        public UpdateService()
        {
            _configService = new AppConfigService();
            var settings = _configService.GetSettings();
            
            _repoOwner = settings.GitHub.Owner;
            _repoName = settings.GitHub.RepoName;
            _updateCheckUrl = $"https://api.github.com/repos/{_repoOwner}/{_repoName}/releases/latest";
            
            _httpClient = new HttpClient();
            _httpClient.DefaultRequestHeaders.Add("User-Agent", "KennDev-VideoTools");
            
            // Thêm authentication token cho private repo
            if (!string.IsNullOrEmpty(settings.GitHub.Token) && 
                settings.GitHub.Token != "YOUR_GITHUB_TOKEN_HERE")
            {
                _httpClient.DefaultRequestHeaders.Add("Authorization", $"token {settings.GitHub.Token}");
            }
        }
        
        /// <summary>
        /// Lấy version hiện tại của app
        /// </summary>
        public Version GetCurrentVersion()
        {
            var assembly = Assembly.GetExecutingAssembly();
            var version = assembly.GetName().Version ?? new Version(1, 0, 0);
            return version;
        }
        
        /// <summary>
        /// Kiểm tra update mới từ GitHub
        /// </summary>
        public async Task<UpdateInfo?> CheckForUpdatesAsync()
        {
            try
            {
                var response = await _httpClient.GetStringAsync(_updateCheckUrl);
                var release = JsonSerializer.Deserialize<GitHubRelease>(response);
                
                if (release == null) return null;
                
                // Parse version từ tag_name (ví dụ: "v1.2.0" hoặc "1.2.0")
                var tagVersion = release.TagName.TrimStart('v', 'V');
                if (!Version.TryParse(tagVersion, out var latestVersion))
                    return null;
                
                var currentVersion = GetCurrentVersion();
                
                if (latestVersion > currentVersion)
                {
                    // Tìm file .exe hoặc .zip trong assets
                    var asset = release.Assets?.FirstOrDefault(a => 
                        a.Name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
                        a.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));
                    
                    if (asset != null)
                    {
                        return new UpdateInfo
                        {
                            CurrentVersion = currentVersion.ToString(),
                            LatestVersion = latestVersion.ToString(),
                            ReleaseNotes = release.Body ?? "Không có ghi chú phát hành",
                            DownloadUrl = asset.BrowserDownloadUrl,
                            FileName = asset.Name,
                            FileSize = asset.Size,
                            PublishedAt = release.PublishedAt
                        };
                    }
                }
                
                return null; // Không có update
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error checking for updates: {ex.Message}");
                return null;
            }
        }
        
        /// <summary>
        /// Download update file (hỗ trợ private repo)
        /// </summary>
        public async Task<string?> DownloadUpdateAsync(string downloadUrl, string fileName, IProgress<double>? progress = null)
        {
            try
            {
                var tempPath = Path.Combine(Path.GetTempPath(), "KennDevUpdates");
                Directory.CreateDirectory(tempPath);
                
                var filePath = Path.Combine(tempPath, fileName);
                
                // Tạo request với authentication cho private repo
                using var request = new HttpRequestMessage(HttpMethod.Get, downloadUrl);
                request.Headers.Add("Accept", "application/octet-stream");
                
                using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
                response.EnsureSuccessStatusCode();
                
                var totalBytes = response.Content.Headers.ContentLength ?? -1L;
                var downloadedBytes = 0L;
                
                using var contentStream = await response.Content.ReadAsStreamAsync();
                using var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, 8192, true);
                
                var buffer = new byte[8192];
                int bytesRead;
                
                while ((bytesRead = await contentStream.ReadAsync(buffer, 0, buffer.Length)) > 0)
                {
                    await fileStream.WriteAsync(buffer, 0, bytesRead);
                    downloadedBytes += bytesRead;
                    
                    if (totalBytes > 0 && progress != null)
                    {
                        var percentage = (double)downloadedBytes / totalBytes * 100;
                        progress.Report(percentage);
                    }
                }
                
                return filePath;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error downloading update: {ex.Message}");
                return null;
            }
        }
        
        /// <summary>
        /// Cài đặt update (restart app với updater)
        /// </summary>
        public void InstallUpdate(string updateFilePath)
        {
            try
            {
                if (updateFilePath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                {
                    // Nếu là file .exe, chạy trực tiếp
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = updateFilePath,
                        UseShellExecute = true
                    });
                    
                    // Thoát app hiện tại
                    Application.Current.Shutdown();
                }
                else if (updateFilePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    // Nếu là file .zip, cần tạo updater script
                    CreateAndRunUpdateScript(updateFilePath);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi cài đặt update: {ex.Message}", "Lỗi", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        
        private void CreateAndRunUpdateScript(string zipFilePath)
        {
            try
            {
                var currentExePath = Process.GetCurrentProcess().MainModule?.FileName;
                if (string.IsNullOrEmpty(currentExePath)) return;
                
                var appDirectory = Path.GetDirectoryName(currentExePath);
                var updateScriptPath = Path.Combine(Path.GetTempPath(), "KennDev_Update.bat");
                
                // Tạo batch script để update
                var script = $@"@echo off
echo Đang cập nhật KennDev Video Tools...
timeout /t 2 /nobreak > nul

REM Kill app process
taskkill /F /IM ""{Path.GetFileName(currentExePath)}"" > nul 2>&1

REM Extract zip
powershell -Command ""Expand-Archive -Path '{zipFilePath}' -DestinationPath '{appDirectory}' -Force""

REM Restart app
start """" ""{currentExePath}""

REM Cleanup
del ""{zipFilePath}""
del ""%~f0""
";
                
                File.WriteAllText(updateScriptPath, script);
                
                // Chạy script
                Process.Start(new ProcessStartInfo
                {
                    FileName = updateScriptPath,
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    WindowStyle = ProcessWindowStyle.Hidden
                });
                
                // Thoát app
                Application.Current.Shutdown();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error creating update script: {ex.Message}");
                throw;
            }
        }
    }
    
    // Models
    public class UpdateInfo
    {
        public string CurrentVersion { get; set; } = "";
        public string LatestVersion { get; set; } = "";
        public string ReleaseNotes { get; set; } = "";
        public string DownloadUrl { get; set; } = "";
        public string FileName { get; set; } = "";
        public long FileSize { get; set; }
        public DateTime PublishedAt { get; set; }
    }
    
    public class GitHubRelease
    {
        [JsonPropertyName("tag_name")]
        public string TagName { get; set; } = "";
        
        [JsonPropertyName("name")]
        public string Name { get; set; } = "";
        
        [JsonPropertyName("body")]
        public string? Body { get; set; }
        
        [JsonPropertyName("published_at")]
        public DateTime PublishedAt { get; set; }
        
        [JsonPropertyName("assets")]
        public GitHubAsset[]? Assets { get; set; }
    }
    
    public class GitHubAsset
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = "";
        
        [JsonPropertyName("browser_download_url")]
        public string BrowserDownloadUrl { get; set; } = "";
        
        [JsonPropertyName("size")]
        public long Size { get; set; }
    }
}
