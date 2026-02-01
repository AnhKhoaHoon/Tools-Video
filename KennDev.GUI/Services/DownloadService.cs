using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace KennDev.VideoTools.Services
{
    /// <summary>
    /// Dịch vụ tải xuống hỗ trợ nhiều platform (YouTube, TikTok, Bilibili, Facebook...)
    /// Sử dụng yt-dlp cho các platform khác ngoài Bilibili
    /// </summary>
    public class DownloadService
    {
        private readonly string _ytDlpPath;
        private readonly BilibiliDownloadService _bilibiliService;
        private readonly string _ffmpegPath;
        private readonly ConcurrentQueue<DownloadTask> _downloadQueue;
        private readonly ConcurrentDictionary<string, DownloadTask> _activeTasks;
        private bool _isProcessingQueue;
        private int _maxConcurrentDownloads = 3;
        private readonly SemaphoreSlim _ytDlpDownloadLock = new SemaphoreSlim(1, 1);

        public event EventHandler<DownloadProgressEventArgs>? ProgressChanged;
        public event EventHandler<DownloadCompletedEventArgs>? DownloadCompleted;
        public event EventHandler<string>? LogMessage;

        public DownloadService(string basePath)
        {
            _ytDlpPath = Path.Combine(basePath, "tools", "yt-dlp.exe");
            _bilibiliService = new BilibiliDownloadService();
            _ffmpegPath = Path.Combine(basePath, "ffmpeg", "ffmpeg.exe");
            _downloadQueue = new ConcurrentQueue<DownloadTask>();
            _activeTasks = new ConcurrentDictionary<string, DownloadTask>();
            
            // Hook events từ BilibiliDownloadService
            _bilibiliService.LogMessage += (s, msg) => LogMessage?.Invoke(this, msg);
        }

        /// <summary>
        /// Đặt số lượng tải xuống đồng thời
        /// </summary>
        public void SetMaxConcurrentDownloads(int max)
        {
            if (max >= 1 && max <= 10)
                _maxConcurrentDownloads = max;
        }

        /// <summary>
        /// Phát hiện platform từ URL
        /// </summary>
        public Platform DetectPlatform(string url)
        {
            url = url.ToLower();
            
            if (url.Contains("bilibili.com") || url.Contains("b23.tv"))
                return Platform.Bilibili;
            if (url.Contains("youtube.com") || url.Contains("youtu.be"))
                return Platform.YouTube;
            if (url.Contains("tiktok.com") || url.Contains("douyin.com"))
                return Platform.TikTok;
            if (url.Contains("facebook.com") || url.Contains("fb.watch"))
                return Platform.Facebook;
            if (url.Contains("instagram.com"))
                return Platform.Instagram;
            if (url.Contains("twitter.com") || url.Contains("x.com"))
                return Platform.Twitter;
            if (url.Contains("vimeo.com"))
                return Platform.Vimeo;
            
            return Platform.Unknown;
        }

        /// <summary>
        /// Thêm tác vụ vào hàng đợi
        /// </summary>
        public string AddToQueue(string url, DownloadOptions options)
        {
            var taskId = Guid.NewGuid().ToString("N")[..8];
            var platform = DetectPlatform(url);
            
            var task = new DownloadTask
            {
                Id = taskId,
                Url = url,
                Platform = platform,
                Options = options,
                Status = DownloadStatus.Queued,
                CreatedAt = DateTime.Now
            };

            _downloadQueue.Enqueue(task);
            LogMessage?.Invoke(this, $"[Queue] Đã thêm: {url} ({platform})");
            
            // Tự động bắt đầu xử lý queue
            if (!_isProcessingQueue)
            {
                _ = ProcessQueueAsync();
            }

            return taskId;
        }

        /// <summary>
        /// Thêm nhiều URL cùng lúc (batch)
        /// </summary>
        public string[] AddBatchToQueue(string[] urls, DownloadOptions options)
        {
            var taskIds = new string[urls.Length];
            for (int i = 0; i < urls.Length; i++)
            {
                taskIds[i] = AddToQueue(urls[i], options);
            }
            return taskIds;
        }

        /// <summary>
        /// Xử lý hàng đợi tải xuống
        /// </summary>
        private async Task ProcessQueueAsync()
        {
            _isProcessingQueue = true;

            while (_downloadQueue.TryDequeue(out var task))
            {
                // Chờ nếu đã đạt giới hạn concurrent
                while (_activeTasks.Count >= _maxConcurrentDownloads)
                {
                    await Task.Delay(500);
                }

                _activeTasks[task.Id] = task;
                _ = ExecuteDownloadAsync(task);
            }

            _isProcessingQueue = false;
        }

        /// <summary>
        /// Thực hiện tải xuống
        /// </summary>
        private async Task ExecuteDownloadAsync(DownloadTask task)
        {
            task.Status = DownloadStatus.Downloading;
            task.StartedAt = DateTime.Now;

            try
            {
                if (task.Platform == Platform.Bilibili)
                {
                    await DownloadWithBBDownAsync(task);
                }
                else
                {
                    await DownloadWithYtDlpAsync(task);
                }

                task.Status = DownloadStatus.Completed;
                task.CompletedAt = DateTime.Now;
                DownloadCompleted?.Invoke(this, new DownloadCompletedEventArgs(task, true, null));
            }
            catch (Exception ex)
            {
                task.Status = DownloadStatus.Failed;
                task.ErrorMessage = ex.Message;
                DownloadCompleted?.Invoke(this, new DownloadCompletedEventArgs(task, false, ex.Message));
            }
            finally
            {
                _activeTasks.TryRemove(task.Id, out _);
            }
        }

        /// <summary>
        /// Tải với BilibiliDownloadService (Bilibili)
        /// </summary>
        private async Task DownloadWithBBDownAsync(DownloadTask task)
        {
            var options = new Models.BilibiliDownloadOptions
            {
                VideoCodec = task.Options.PreferredCodec ?? "hevc",
                DownloadDanmaku = false,
                SkipSubtitle = !task.Options.DownloadSubtitles, // Invert logic
                DownloadCover = task.Options.DownloadThumbnail,
                SkipMux = false
            };

            await _bilibiliService.DownloadAsync(task.Url, task.Options.OutputPath, options, CancellationToken.None);
        }

        /// <summary>
        /// Tải với yt-dlp (YouTube, TikTok, Facebook...)
        /// </summary>
        private async Task DownloadWithYtDlpAsync(DownloadTask task)
        {
            // Kiểm tra và tải yt-dlp nếu chưa có
            await EnsureYtDlpExistsAsync();

            var args = new StringBuilder();
            
            // Output template
            var outputTemplate = Path.Combine(task.Options.OutputPath, "%(title)s.%(ext)s");
            args.Append($"-o \"{outputTemplate}\"");
            
            // Chất lượng video
            switch (task.Options.Quality)
            {
                case VideoQuality.Best:
                    args.Append(" -f \"bestvideo[ext=mp4]+bestaudio[ext=m4a]/best[ext=mp4]/best\"");
                    break;
                case VideoQuality.HD1080:
                    args.Append(" -f \"bestvideo[height<=1080][ext=mp4]+bestaudio[ext=m4a]/best[height<=1080]\"");
                    break;
                case VideoQuality.HD720:
                    args.Append(" -f \"bestvideo[height<=720][ext=mp4]+bestaudio[ext=m4a]/best[height<=720]\"");
                    break;
                case VideoQuality.SD480:
                    args.Append(" -f \"bestvideo[height<=480][ext=mp4]+bestaudio[ext=m4a]/best[height<=480]\"");
                    break;
                case VideoQuality.AudioOnly:
                    args.Append(" -x --audio-format mp3 --audio-quality 0");
                    break;
            }

            // Các tùy chọn khác
            if (task.Options.DownloadSubtitles)
                args.Append(" --write-subs --sub-langs all");
            
            if (task.Options.DownloadThumbnail)
                args.Append(" --write-thumbnail");

            if (!string.IsNullOrEmpty(_ffmpegPath) && File.Exists(_ffmpegPath))
                args.Append($" --ffmpeg-location \"{Path.GetDirectoryName(_ffmpegPath)}\"");

            // Embed metadata
            args.Append(" --embed-metadata");
            
            // URL
            args.Append($" \"{task.Url}\"");

            await RunProcessAsync(_ytDlpPath, args.ToString(), task);
        }

        /// <summary>
        /// Đảm bảo yt-dlp đã được cài đặt
        /// </summary>
        private async Task EnsureYtDlpExistsAsync()
        {
            if (File.Exists(_ytDlpPath))
                return;

            // Sử dụng lock để đảm bảo chỉ 1 thread download yt-dlp
            await _ytDlpDownloadLock.WaitAsync();
            try
            {
                // Check lại sau khi có lock
                if (File.Exists(_ytDlpPath))
                    return;

                LogMessage?.Invoke(this, "[Setup] Đang tải yt-dlp...");
                
                var toolsDir = Path.GetDirectoryName(_ytDlpPath)!;
                Directory.CreateDirectory(toolsDir);

                using var client = new System.Net.Http.HttpClient();
                var downloadUrl = "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe";
                
                var bytes = await client.GetByteArrayAsync(downloadUrl);
                await File.WriteAllBytesAsync(_ytDlpPath, bytes);
                
                LogMessage?.Invoke(this, "[Setup] ✓ Đã tải yt-dlp thành công!");
            }
            finally
            {
                _ytDlpDownloadLock.Release();
            }
        }

        /// <summary>
        /// Chạy process và theo dõi progress
        /// </summary>
        private async Task RunProcessAsync(string fileName, string arguments, DownloadTask task)
        {
            LogMessage?.Invoke(this, $"[Download] {Path.GetFileName(fileName)} {arguments}");

            var startInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            using var process = new Process { StartInfo = startInfo };
            
            process.OutputDataReceived += (s, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                {
                    ParseProgress(e.Data, task);
                    LogMessage?.Invoke(this, e.Data);
                }
            };

            process.ErrorDataReceived += (s, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                {
                    LogMessage?.Invoke(this, $"[Error] {e.Data}");
                }
            };

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            await process.WaitForExitAsync();

            if (process.ExitCode != 0)
            {
                throw new Exception($"Process exited with code {process.ExitCode}");
            }
        }

        /// <summary>
        /// Parse progress từ output
        /// </summary>
        private void ParseProgress(string output, DownloadTask task)
        {
            // yt-dlp format: [download]  45.2% of 100.00MiB at 5.00MiB/s
            var ytdlpMatch = Regex.Match(output, @"(\d+\.?\d*)%\s+of\s+(\S+)\s+at\s+(\S+)");
            if (ytdlpMatch.Success)
            {
                if (double.TryParse(ytdlpMatch.Groups[1].Value, out var percent))
                {
                    task.Progress = percent / 100.0;
                    task.Speed = ytdlpMatch.Groups[3].Value;
                    ProgressChanged?.Invoke(this, new DownloadProgressEventArgs(task));
                }
                return;
            }

            // BBDown format: Video: 50.25%
            var bbdownMatch = Regex.Match(output, @"(\d+\.?\d*)%");
            if (bbdownMatch.Success && double.TryParse(bbdownMatch.Groups[1].Value, out var percent2))
            {
                task.Progress = percent2 / 100.0;
                ProgressChanged?.Invoke(this, new DownloadProgressEventArgs(task));
            }
        }

        /// <summary>
        /// Lấy thông tin video mà không tải
        /// </summary>
        public async Task<VideoInfo?> GetVideoInfoAsync(string url)
        {
            var platform = DetectPlatform(url);
            
            if (platform == Platform.Bilibili)
            {
                // Sử dụng BBDown -info
                return await GetBilibiliInfoAsync(url);
            }
            else
            {
                return await GetYtDlpInfoAsync(url);
            }
        }

        private async Task<VideoInfo?> GetYtDlpInfoAsync(string url)
        {
            await EnsureYtDlpExistsAsync();

            var startInfo = new ProcessStartInfo
            {
                FileName = _ytDlpPath,
                Arguments = $"--dump-json \"{url}\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };

            using var process = new Process { StartInfo = startInfo };
            process.Start();
            var json = await process.StandardOutput.ReadToEndAsync();
            await process.WaitForExitAsync();

            if (process.ExitCode == 0 && !string.IsNullOrEmpty(json))
            {
                try
                {
                    var doc = System.Text.Json.JsonDocument.Parse(json);
                    var root = doc.RootElement;
                    
                    return new VideoInfo
                    {
                        Title = root.GetProperty("title").GetString() ?? "Unknown",
                        Author = root.TryGetProperty("uploader", out var uploader) ? uploader.GetString() : "Unknown",
                        Duration = root.TryGetProperty("duration", out var duration) ? TimeSpan.FromSeconds(duration.GetDouble()) : TimeSpan.Zero,
                        Thumbnail = root.TryGetProperty("thumbnail", out var thumb) ? thumb.GetString() : null,
                        Platform = DetectPlatform(url)
                    };
                }
                catch { }
            }
            return null;
        }

        private async Task<VideoInfo?> GetBilibiliInfoAsync(string url)
        {
            // Tương tự, sử dụng BBDown -info
            return null; // TODO: Implement
        }

        public int QueueCount => _downloadQueue.Count;
        public int ActiveCount => _activeTasks.Count;
        public int MaxConcurrent { get => _maxConcurrentDownloads; set => _maxConcurrentDownloads = value; }
    }

    #region Models

    public enum Platform
    {
        Unknown,
        Bilibili,
        YouTube,
        TikTok,
        Facebook,
        Instagram,
        Twitter,
        Vimeo,
        Douyin
    }

    public enum VideoQuality
    {
        Best,
        HD1080,
        HD720,
        SD480,
        AudioOnly
    }

    public enum DownloadStatus
    {
        Queued,
        Downloading,
        Completed,
        Failed,
        Cancelled
    }

    public class DownloadTask
    {
        public string Id { get; set; } = "";
        public string Url { get; set; } = "";
        public Platform Platform { get; set; }
        public DownloadOptions Options { get; set; } = new();
        public DownloadStatus Status { get; set; }
        public double Progress { get; set; }
        public string? Speed { get; set; }
        public string? Title { get; set; }
        public string? ErrorMessage { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
    }

    public class DownloadOptions
    {
        public string OutputPath { get; set; } = "";
        public VideoQuality Quality { get; set; } = VideoQuality.Best;
        public bool DownloadSubtitles { get; set; }
        public bool DownloadThumbnail { get; set; }
        public string? PreferredCodec { get; set; }
    }

    public class VideoInfo
    {
        public string Title { get; set; } = "";
        public string? Author { get; set; }
        public TimeSpan Duration { get; set; }
        public string? Thumbnail { get; set; }
        public Platform Platform { get; set; }
    }

    public class DownloadProgressEventArgs : EventArgs
    {
        public DownloadTask Task { get; }
        public DownloadProgressEventArgs(DownloadTask task) => Task = task;
    }

    public class DownloadCompletedEventArgs : EventArgs
    {
        public DownloadTask Task { get; }
        public bool Success { get; }
        public string? ErrorMessage { get; }
        public DownloadCompletedEventArgs(DownloadTask task, bool success, string? error)
        {
            Task = task;
            Success = success;
            ErrorMessage = error;
        }
    }

    #endregion
}
