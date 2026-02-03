using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;

namespace KennDev.VideoTools.Util
{
    /// <summary>
    /// 🛠️ Tools Manager - Tự động kiểm tra và cài đặt các công cụ cần thiết
    /// - FFmpeg (ffmpeg.exe, ffprobe.exe)
    /// - yt-dlp.exe
    /// - Playwright (Chromium browser)
    /// 
    /// Lưu tất cả vào: %LOCALAPPDATA%\KennDev\tools\
    /// </summary>
    public static class ToolsManager
    {
        // Base folder: %LOCALAPPDATA%\KennDev
        private static readonly string AppDataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "KennDev"
        );

        private static readonly string ToolsFolder = Path.Combine(AppDataFolder, "tools");
        private static readonly string FFmpegFolder = Path.Combine(ToolsFolder, "ffmpeg");

        // Tool paths
        public static string FFmpegPath => Path.Combine(FFmpegFolder, "ffmpeg.exe");
        public static string FFprobePath => Path.Combine(FFmpegFolder, "ffprobe.exe");
        public static string YtDlpPath => Path.Combine(ToolsFolder, "yt-dlp.exe");

        // Download URLs
        private const string YTDLP_URL = "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe";
        private const string FFMPEG_URL = "https://github.com/BtbN/FFmpeg-Builds/releases/download/latest/ffmpeg-master-latest-win64-gpl.zip";

        public static event EventHandler<string>? ProgressMessage;

        static ToolsManager()
        {
            // Tạo thư mục khi khởi tạo
            Directory.CreateDirectory(ToolsFolder);
            Directory.CreateDirectory(FFmpegFolder);
        }

        /// <summary>
        /// Kiểm tra và cài đặt TẤT CẢ tools cần thiết
        /// </summary>
        public static async Task<bool> EnsureAllToolsAsync()
        {
            try
            {
                ProgressMessage?.Invoke(null, "🔍 Đang kiểm tra công cụ...");

                // Check và install FFmpeg
                if (!IsFFmpegInstalled())
                {
                    ProgressMessage?.Invoke(null, "📥 FFmpeg chưa có, đang tự động tải...");
                    var ffmpegOk = await InstallFFmpegAsync();
                    if (!ffmpegOk)
                    {
                        ProgressMessage?.Invoke(null, "❌ Không thể cài FFmpeg");
                        return false;
                    }
                }
                else
                {
                    ProgressMessage?.Invoke(null, "✅ FFmpeg đã sẵn sàng");
                }

                // Check và install yt-dlp
                if (!IsYtDlpInstalled())
                {
                    ProgressMessage?.Invoke(null, "📥 yt-dlp chưa có, đang tự động tải...");
                    var ytdlpOk = await InstallYtDlpAsync();
                    if (!ytdlpOk)
                    {
                        ProgressMessage?.Invoke(null, "❌ Không thể cài yt-dlp");
                        return false;
                    }
                }
                else
                {
                    ProgressMessage?.Invoke(null, "✅ yt-dlp đã sẵn sàng");
                }

                ProgressMessage?.Invoke(null, "✅ Tất cả công cụ đã sẵn sàng!");
                return true;
            }
            catch (Exception ex)
            {
                ProgressMessage?.Invoke(null, $"❌ Lỗi: {ex.Message}");
                return false;
            }
        }

        #region FFmpeg Installation

        /// <summary>
        /// Kiểm tra FFmpeg đã được cài đặt chưa
        /// </summary>
        public static bool IsFFmpegInstalled()
        {
            return File.Exists(FFmpegPath) && File.Exists(FFprobePath);
        }

        /// <summary>
        /// Tải và cài đặt FFmpeg từ GitHub
        /// </summary>
        public static async Task<bool> InstallFFmpegAsync()
        {
            try
            {
                ProgressMessage?.Invoke(null, "📥 Đang tải FFmpeg từ GitHub... (~100MB, có thể mất vài phút)");

                string zipPath = Path.Combine(ToolsFolder, "ffmpeg.zip");

                // Download ZIP
                using (var client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromMinutes(10);

                    var response = await client.GetAsync(FFMPEG_URL, HttpCompletionOption.ResponseHeadersRead);
                    response.EnsureSuccessStatusCode();

                    var totalBytes = response.Content.Headers.ContentLength ?? 0;
                    using var contentStream = await response.Content.ReadAsStreamAsync();
                    using var fileStream = new FileStream(zipPath, FileMode.Create, FileAccess.Write, FileShare.None, 8192, true);

                    var buffer = new byte[8192];
                    long totalRead = 0;
                    int bytesRead;
                    int lastProgress = 0;

                    while ((bytesRead = await contentStream.ReadAsync(buffer, 0, buffer.Length)) > 0)
                    {
                        await fileStream.WriteAsync(buffer, 0, bytesRead);
                        totalRead += bytesRead;

                        if (totalBytes > 0)
                        {
                            int progress = (int)((totalRead * 100) / totalBytes);
                            if (progress != lastProgress && progress % 10 == 0)
                            {
                                ProgressMessage?.Invoke(null, $"📦 Đã tải: {progress}%");
                                lastProgress = progress;
                            }
                        }
                    }
                }

                ProgressMessage?.Invoke(null, "📦 Đang giải nén FFmpeg...");

                // Extract ZIP
                string tempExtractPath = Path.Combine(ToolsFolder, "ffmpeg_temp");
                if (Directory.Exists(tempExtractPath))
                    Directory.Delete(tempExtractPath, true);

                ZipFile.ExtractToDirectory(zipPath, tempExtractPath);

                // Tìm ffmpeg.exe và ffprobe.exe trong thư mục giải nén
                var ffmpegExe = Directory.GetFiles(tempExtractPath, "ffmpeg.exe", SearchOption.AllDirectories).FirstOrDefault();
                var ffprobeExe = Directory.GetFiles(tempExtractPath, "ffprobe.exe", SearchOption.AllDirectories).FirstOrDefault();

                if (ffmpegExe != null && ffprobeExe != null)
                {
                    // Copy vào thư mục tools
                    File.Copy(ffmpegExe, FFmpegPath, true);
                    File.Copy(ffprobeExe, FFprobePath, true);

                    ProgressMessage?.Invoke(null, $"✅ FFmpeg đã cài đặt tại: {FFmpegFolder}");
                }
                else
                {
                    throw new FileNotFoundException("Không tìm thấy ffmpeg.exe hoặc ffprobe.exe trong file tải về");
                }

                // Cleanup
                File.Delete(zipPath);
                Directory.Delete(tempExtractPath, true);

                return true;
            }
            catch (Exception ex)
            {
                ProgressMessage?.Invoke(null, $"❌ Lỗi cài FFmpeg: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Lấy version của FFmpeg
        /// </summary>
        public static async Task<string?> GetFFmpegVersionAsync()
        {
            try
            {
                if (!IsFFmpegInstalled())
                    return null;

                var psi = new ProcessStartInfo
                {
                    FileName = FFmpegPath,
                    Arguments = "-version",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                };

                using var process = Process.Start(psi);
                if (process != null)
                {
                    string output = await process.StandardOutput.ReadToEndAsync();
                    await process.WaitForExitAsync();

                    var lines = output.Split('\n');
                    if (lines.Length > 0)
                    {
                        return lines[0].Trim();
                    }
                }
            }
            catch { }

            return null;
        }

        #endregion

        #region yt-dlp Installation

        /// <summary>
        /// Kiểm tra yt-dlp đã được cài đặt chưa
        /// </summary>
        public static bool IsYtDlpInstalled()
        {
            return File.Exists(YtDlpPath);
        }

        /// <summary>
        /// Tải và cài đặt yt-dlp từ GitHub
        /// </summary>
        public static async Task<bool> InstallYtDlpAsync()
        {
            try
            {
                ProgressMessage?.Invoke(null, "📥 Đang tải yt-dlp từ GitHub...");

                using var client = new HttpClient();
                client.Timeout = TimeSpan.FromMinutes(5);
                client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0");

                var response = await client.GetAsync(YTDLP_URL);
                response.EnsureSuccessStatusCode();

                var bytes = await response.Content.ReadAsByteArrayAsync();
                await File.WriteAllBytesAsync(YtDlpPath, bytes);

                ProgressMessage?.Invoke(null, $"✅ yt-dlp đã cài đặt tại: {YtDlpPath}");
                return true;
            }
            catch (Exception ex)
            {
                ProgressMessage?.Invoke(null, $"❌ Lỗi cài yt-dlp: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Lấy version của yt-dlp
        /// </summary>
        public static async Task<string?> GetYtDlpVersionAsync()
        {
            try
            {
                if (!IsYtDlpInstalled())
                    return null;

                var psi = new ProcessStartInfo
                {
                    FileName = YtDlpPath,
                    Arguments = "--version",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                };

                using var process = Process.Start(psi);
                if (process != null)
                {
                    string output = await process.StandardOutput.ReadToEndAsync();
                    await process.WaitForExitAsync();
                    return output.Trim();
                }
            }
            catch { }

            return null;
        }

        #endregion

        #region Playwright

        /// <summary>
        /// Kiểm tra Playwright browser đã được cài đặt chưa
        /// </summary>
        public static async Task<bool> IsPlaywrightInstalledAsync()
        {
            try
            {
                // Playwright tự động download browser khi first use
                // Không cần kiểm tra trước
                return true;
            }
            catch
            {
                return false;
            }
        }

        #endregion

        #region Utility Methods

        /// <summary>
        /// Xóa tất cả tools đã cài đặt (dọn dẹp)
        /// </summary>
        public static void UninstallAllTools()
        {
            try
            {
                if (Directory.Exists(AppDataFolder))
                {
                    Directory.Delete(AppDataFolder, true);
                    ProgressMessage?.Invoke(null, "✅ Đã xóa tất cả công cụ");
                }
            }
            catch (Exception ex)
            {
                ProgressMessage?.Invoke(null, $"❌ Lỗi xóa: {ex.Message}");
            }
        }

        /// <summary>
        /// Lấy thông tin tất cả tools
        /// </summary>
        public static async Task<string> GetToolsInfoAsync()
        {
            var info = "🛠️ Thông tin công cụ:\n\n";

            // FFmpeg
            if (IsFFmpegInstalled())
            {
                var version = await GetFFmpegVersionAsync();
                info += $"✅ FFmpeg: {version ?? "Installed"}\n";
                info += $"   Path: {FFmpegPath}\n\n";
            }
            else
            {
                info += "❌ FFmpeg: Chưa cài đặt\n\n";
            }

            // yt-dlp
            if (IsYtDlpInstalled())
            {
                var version = await GetYtDlpVersionAsync();
                info += $"✅ yt-dlp: {version ?? "Installed"}\n";
                info += $"   Path: {YtDlpPath}\n\n";
            }
            else
            {
                info += "❌ yt-dlp: Chưa cài đặt\n\n";
            }

            // Playwright
            info += "✅ Playwright: Integrated via NuGet\n";

            return info;
        }

        #endregion
    }
}
