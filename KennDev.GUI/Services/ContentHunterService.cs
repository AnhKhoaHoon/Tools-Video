using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;

namespace KennDev.VideoTools.Services
{
    /// <summary>
    /// 🎯 Content Hunter - Module Săn Mồi Video Tự Động
    /// Scrape video viral từ Douyin, Bilibili, TikTok mà KHÔNG cần API key
    /// </summary>
    public class ContentHunterService
    {
        private readonly HttpClient _httpClient;
        private readonly string _basePath;
        private readonly string _ytDlpPath;

        public event EventHandler<string>? LogMessage;
        public event EventHandler<double>? ProgressChanged;

        // User-Agents để giả lập trình duyệt
        private static readonly string[] UserAgents = new[]
        {
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36",
            "Mozilla/5.0 (iPhone; CPU iPhone OS 16_6 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/16.6 Mobile/15E148 Safari/604.1",
            "Mozilla/5.0 (Linux; Android 13; SM-S918B) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Mobile Safari/537.36"
        };

        public ContentHunterService(string basePath)
        {
            _basePath = basePath;
            _ytDlpPath = "yt-dlp"; // Assume in PATH

            var handler = new HttpClientHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
                AllowAutoRedirect = true
            };

            _httpClient = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(30)
            };

            // Default headers
            _httpClient.DefaultRequestHeaders.Add("Accept", "text/html,application/xhtml+xml,application/xml;q=0.9,image/webp,*/*;q=0.8");
            _httpClient.DefaultRequestHeaders.Add("Accept-Language", "zh-CN,zh;q=0.9,en;q=0.8,vi;q=0.7");
            _httpClient.DefaultRequestHeaders.Add("Cache-Control", "no-cache");
        }

        #region 🔍 BILIBILI HUNTER (Dễ nhất, ổn định nhất)

        /// <summary>
        /// Tìm video từ Bilibili theo từ khóa
        /// </summary>
        public async Task<List<HuntedVideo>> HuntBilibiliAsync(string keyword, HuntOptions? options = null)
        {
            options ??= new HuntOptions();
            var videos = new List<HuntedVideo>();

            LogMessage?.Invoke(this, $"[Bilibili] 🔍 Đang săn video: \"{keyword}\"...");

            try
            {
                // Bilibili search API (public, no auth needed)
                var encodedKeyword = HttpUtility.UrlEncode(keyword);
                var searchUrl = $"https://api.bilibili.com/x/web-interface/search/type?search_type=video&keyword={encodedKeyword}&order=click&page=1&page_size=50";

                _httpClient.DefaultRequestHeaders.Remove("User-Agent");
                _httpClient.DefaultRequestHeaders.Add("User-Agent", UserAgents[0]);
                _httpClient.DefaultRequestHeaders.Remove("Referer");
                _httpClient.DefaultRequestHeaders.Add("Referer", "https://search.bilibili.com/");

                var response = await _httpClient.GetStringAsync(searchUrl);
                var json = JsonDocument.Parse(response);

                if (json.RootElement.TryGetProperty("data", out var data) &&
                    data.TryGetProperty("result", out var results))
                {
                    foreach (var item in results.EnumerateArray())
                    {
                        try
                        {
                            var viewCount = GetLongValue(item, "play");
                            
                            // Lọc theo lượt xem tối thiểu
                            if (viewCount < options.MinViews) continue;

                            var video = new HuntedVideo
                            {
                                Platform = "Bilibili",
                                VideoId = GetStringValue(item, "bvid"),
                                Title = CleanHtmlTags(GetStringValue(item, "title")),
                                Author = GetStringValue(item, "author"),
                                ViewCount = viewCount,
                                LikeCount = GetLongValue(item, "like"),
                                Duration = ParseDuration(GetStringValue(item, "duration")),
                                ThumbnailUrl = "https:" + GetStringValue(item, "pic"),
                                VideoUrl = $"https://www.bilibili.com/video/{GetStringValue(item, "bvid")}",
                                PublishTime = DateTimeOffset.FromUnixTimeSeconds(GetLongValue(item, "pubdate")).DateTime,
                                Description = CleanHtmlTags(GetStringValue(item, "description")),
                                Tags = GetStringValue(item, "tag")?.Split(',').ToList() ?? new List<string>()
                            };

                            // Tính điểm viral
                            video.ViralScore = CalculateViralScore(video);
                            videos.Add(video);
                        }
                        catch { /* Skip invalid entries */ }
                    }
                }

                LogMessage?.Invoke(this, $"[Bilibili] ✓ Tìm thấy {videos.Count} video (>= {options.MinViews:N0} views)");
            }
            catch (Exception ex)
            {
                LogMessage?.Invoke(this, $"[Bilibili] ❌ Lỗi: {ex.Message}");
            }

            // Sắp xếp theo điểm viral
            return videos.OrderByDescending(v => v.ViralScore).Take(options.MaxResults).ToList();
        }

        /// <summary>
        /// Lấy trending/hot videos từ Bilibili
        /// </summary>
        public async Task<List<HuntedVideo>> GetBilibiliTrendingAsync(string? category = null)
        {
            var videos = new List<HuntedVideo>();
            LogMessage?.Invoke(this, "[Bilibili] 🔥 Đang lấy video trending...");

            try
            {
                // Bilibili popular/ranking API
                var url = "https://api.bilibili.com/x/web-interface/ranking/v2?rid=0&type=all";

                _httpClient.DefaultRequestHeaders.Remove("User-Agent");
                _httpClient.DefaultRequestHeaders.Add("User-Agent", UserAgents[0]);

                var response = await _httpClient.GetStringAsync(url);
                var json = JsonDocument.Parse(response);

                if (json.RootElement.TryGetProperty("data", out var data) &&
                    data.TryGetProperty("list", out var list))
                {
                    foreach (var item in list.EnumerateArray())
                    {
                        try
                        {
                            var stat = item.GetProperty("stat");
                            var owner = item.GetProperty("owner");

                            var video = new HuntedVideo
                            {
                                Platform = "Bilibili",
                                VideoId = GetStringValue(item, "bvid"),
                                Title = GetStringValue(item, "title"),
                                Author = GetStringValue(owner, "name"),
                                ViewCount = GetLongValue(stat, "view"),
                                LikeCount = GetLongValue(stat, "like"),
                                Duration = TimeSpan.FromSeconds(GetLongValue(item, "duration")),
                                ThumbnailUrl = GetStringValue(item, "pic"),
                                VideoUrl = $"https://www.bilibili.com/video/{GetStringValue(item, "bvid")}",
                                Description = GetStringValue(item, "desc")
                            };

                            video.ViralScore = CalculateViralScore(video);
                            videos.Add(video);
                        }
                        catch { }
                    }
                }

                LogMessage?.Invoke(this, $"[Bilibili] ✓ Lấy được {videos.Count} video trending");
            }
            catch (Exception ex)
            {
                LogMessage?.Invoke(this, $"[Bilibili] ❌ Lỗi: {ex.Message}");
            }

            return videos;
        }

        #endregion

        #region 🎵 DOUYIN HUNTER (TikTok Trung Quốc)

        /// <summary>
        /// Tìm video từ Douyin theo từ khóa (sử dụng yt-dlp)
        /// </summary>
        public async Task<List<HuntedVideo>> HuntDouyinAsync(string keyword, HuntOptions? options = null)
        {
            options ??= new HuntOptions();
            var videos = new List<HuntedVideo>();

            LogMessage?.Invoke(this, $"[Douyin] 🔍 Đang săn video: \"{keyword}\"...");

            try
            {
                // Sử dụng yt-dlp để search Douyin (bypass anti-bot)
                var searchUrl = $"https://www.douyin.com/search/{HttpUtility.UrlEncode(keyword)}";
                
                // yt-dlp can extract from search pages with --flat-playlist
                var args = $"--flat-playlist --dump-json \"{searchUrl}\" --max-downloads 50 --no-warnings";

                var result = await RunYtDlpAsync(args);
                
                // Parse each JSON line (one per video)
                var lines = result.Split('\n', StringSplitOptions.RemoveEmptyEntries);
                foreach (var line in lines)
                {
                    try
                    {
                        if (!line.TrimStart().StartsWith("{")) continue;
                        
                        var json = JsonDocument.Parse(line);
                        var root = json.RootElement;

                        var viewCount = GetLongValue(root, "view_count");
                        if (viewCount < options.MinViews) continue;

                        var video = new HuntedVideo
                        {
                            Platform = "Douyin",
                            VideoId = GetStringValue(root, "id"),
                            Title = GetStringValue(root, "title") ?? GetStringValue(root, "description"),
                            Author = GetStringValue(root, "uploader"),
                            ViewCount = viewCount,
                            LikeCount = GetLongValue(root, "like_count"),
                            Duration = TimeSpan.FromSeconds(GetDoubleValue(root, "duration")),
                            ThumbnailUrl = GetStringValue(root, "thumbnail"),
                            VideoUrl = GetStringValue(root, "webpage_url") ?? GetStringValue(root, "url"),
                            Description = GetStringValue(root, "description")
                        };

                        video.ViralScore = CalculateViralScore(video);
                        videos.Add(video);
                    }
                    catch { }
                }

                LogMessage?.Invoke(this, $"[Douyin] ✓ Tìm thấy {videos.Count} video");
            }
            catch (Exception ex)
            {
                LogMessage?.Invoke(this, $"[Douyin] ⚠️ Lỗi yt-dlp: {ex.Message}");
                
                // Fallback: Thử scrape trực tiếp
                videos = await HuntDouyinDirectAsync(keyword, options);
            }

            return videos.OrderByDescending(v => v.ViralScore).Take(options.MaxResults).ToList();
        }

        /// <summary>
        /// Scrape Douyin trực tiếp (fallback)
        /// </summary>
        private async Task<List<HuntedVideo>> HuntDouyinDirectAsync(string keyword, HuntOptions options)
        {
            var videos = new List<HuntedVideo>();
            LogMessage?.Invoke(this, "[Douyin] 🔄 Thử phương pháp scrape trực tiếp...");

            try
            {
                // Douyin web search API (có thể thay đổi)
                var encodedKeyword = HttpUtility.UrlEncode(keyword);
                var searchUrl = $"https://www.douyin.com/aweme/v1/web/search/item/?keyword={encodedKeyword}&count=20&offset=0";

                _httpClient.DefaultRequestHeaders.Remove("User-Agent");
                _httpClient.DefaultRequestHeaders.Add("User-Agent", UserAgents[1]); // Mobile UA

                var response = await _httpClient.GetStringAsync(searchUrl);
                
                // Try to parse response
                if (response.Contains("aweme_list") || response.Contains("data"))
                {
                    var json = JsonDocument.Parse(response);
                    // Parse structure varies, handle gracefully
                    LogMessage?.Invoke(this, "[Douyin] ✓ Đã kết nối, đang phân tích...");
                }
            }
            catch (Exception ex)
            {
                LogMessage?.Invoke(this, $"[Douyin] ⚠️ Cần dùng Proxy hoặc VPN cho Douyin: {ex.Message}");
            }

            return videos;
        }

        #endregion

        #region 🎬 TIKTOK HUNTER (Quốc tế)

        /// <summary>
        /// Tìm video từ TikTok theo từ khóa
        /// </summary>
        public async Task<List<HuntedVideo>> HuntTikTokAsync(string keyword, HuntOptions? options = null)
        {
            options ??= new HuntOptions();
            var videos = new List<HuntedVideo>();

            LogMessage?.Invoke(this, $"[TikTok] 🔍 Đang săn video: \"{keyword}\"...");

            try
            {
                // Sử dụng yt-dlp để search TikTok
                var searchQuery = $"ytsearch{options.MaxResults * 2}:site:tiktok.com {keyword}";
                var args = $"--flat-playlist --dump-json \"{searchQuery}\" --no-warnings";

                // Alternative: Direct TikTok search via yt-dlp
                var tiktokSearch = $"https://www.tiktok.com/search?q={HttpUtility.UrlEncode(keyword)}";
                args = $"--flat-playlist --dump-json \"{tiktokSearch}\" --max-downloads 30 --no-warnings";

                var result = await RunYtDlpAsync(args);

                var lines = result.Split('\n', StringSplitOptions.RemoveEmptyEntries);
                foreach (var line in lines)
                {
                    try
                    {
                        if (!line.TrimStart().StartsWith("{")) continue;

                        var json = JsonDocument.Parse(line);
                        var root = json.RootElement;

                        var viewCount = GetLongValue(root, "view_count");
                        if (viewCount < options.MinViews) continue;

                        var video = new HuntedVideo
                        {
                            Platform = "TikTok",
                            VideoId = GetStringValue(root, "id"),
                            Title = GetStringValue(root, "title") ?? GetStringValue(root, "description"),
                            Author = GetStringValue(root, "uploader") ?? GetStringValue(root, "creator"),
                            ViewCount = viewCount,
                            LikeCount = GetLongValue(root, "like_count"),
                            Duration = TimeSpan.FromSeconds(GetDoubleValue(root, "duration")),
                            ThumbnailUrl = GetStringValue(root, "thumbnail"),
                            VideoUrl = GetStringValue(root, "webpage_url"),
                            Description = GetStringValue(root, "description")
                        };

                        video.ViralScore = CalculateViralScore(video);
                        videos.Add(video);
                    }
                    catch { }
                }

                LogMessage?.Invoke(this, $"[TikTok] ✓ Tìm thấy {videos.Count} video");
            }
            catch (Exception ex)
            {
                LogMessage?.Invoke(this, $"[TikTok] ❌ Lỗi: {ex.Message}");
            }

            return videos.OrderByDescending(v => v.ViralScore).Take(options.MaxResults).ToList();
        }

        /// <summary>
        /// Lấy TikTok trending
        /// </summary>
        public async Task<List<HuntedVideo>> GetTikTokTrendingAsync(string region = "VN")
        {
            var videos = new List<HuntedVideo>();
            LogMessage?.Invoke(this, $"[TikTok] 🔥 Đang lấy trending ({region})...");

            try
            {
                // yt-dlp có thể extract trending page
                var trendingUrl = $"https://www.tiktok.com/foryou";
                var args = $"--flat-playlist --dump-json \"{trendingUrl}\" --max-downloads 30 --no-warnings --geo-bypass-country {region}";

                var result = await RunYtDlpAsync(args);

                var lines = result.Split('\n', StringSplitOptions.RemoveEmptyEntries);
                foreach (var line in lines)
                {
                    try
                    {
                        if (!line.TrimStart().StartsWith("{")) continue;

                        var json = JsonDocument.Parse(line);
                        var root = json.RootElement;

                        var video = new HuntedVideo
                        {
                            Platform = "TikTok",
                            VideoId = GetStringValue(root, "id"),
                            Title = GetStringValue(root, "title") ?? GetStringValue(root, "description"),
                            Author = GetStringValue(root, "uploader"),
                            ViewCount = GetLongValue(root, "view_count"),
                            LikeCount = GetLongValue(root, "like_count"),
                            Duration = TimeSpan.FromSeconds(GetDoubleValue(root, "duration")),
                            ThumbnailUrl = GetStringValue(root, "thumbnail"),
                            VideoUrl = GetStringValue(root, "webpage_url")
                        };

                        video.ViralScore = CalculateViralScore(video);
                        videos.Add(video);
                    }
                    catch { }
                }

                LogMessage?.Invoke(this, $"[TikTok] ✓ Lấy được {videos.Count} video trending");
            }
            catch (Exception ex)
            {
                LogMessage?.Invoke(this, $"[TikTok] ❌ Lỗi: {ex.Message}");
            }

            return videos;
        }

        #endregion

        #region 📺 YOUTUBE SHORTS HUNTER

        /// <summary>
        /// Tìm YouTube Shorts theo từ khóa
        /// </summary>
        public async Task<List<HuntedVideo>> HuntYouTubeShortsAsync(string keyword, HuntOptions? options = null)
        {
            options ??= new HuntOptions();
            var videos = new List<HuntedVideo>();

            LogMessage?.Invoke(this, $"[YouTube] 🔍 Đang săn Shorts: \"{keyword}\"...");

            try
            {
                // yt-dlp search với filter cho shorts
                var searchQuery = $"ytsearch{options.MaxResults * 2}:{keyword} #shorts";
                var args = $"--flat-playlist --dump-json \"{searchQuery}\" --no-warnings";

                var result = await RunYtDlpAsync(args);

                var lines = result.Split('\n', StringSplitOptions.RemoveEmptyEntries);
                foreach (var line in lines)
                {
                    try
                    {
                        if (!line.TrimStart().StartsWith("{")) continue;

                        var json = JsonDocument.Parse(line);
                        var root = json.RootElement;

                        // Chỉ lấy video ngắn (Shorts < 60s)
                        var duration = GetDoubleValue(root, "duration");
                        if (duration > 60) continue;

                        var viewCount = GetLongValue(root, "view_count");
                        if (viewCount < options.MinViews) continue;

                        var video = new HuntedVideo
                        {
                            Platform = "YouTube",
                            VideoId = GetStringValue(root, "id"),
                            Title = GetStringValue(root, "title"),
                            Author = GetStringValue(root, "uploader") ?? GetStringValue(root, "channel"),
                            ViewCount = viewCount,
                            LikeCount = GetLongValue(root, "like_count"),
                            Duration = TimeSpan.FromSeconds(duration),
                            ThumbnailUrl = GetStringValue(root, "thumbnail"),
                            VideoUrl = $"https://www.youtube.com/shorts/{GetStringValue(root, "id")}",
                            Description = GetStringValue(root, "description")
                        };

                        video.ViralScore = CalculateViralScore(video);
                        videos.Add(video);
                    }
                    catch { }
                }

                LogMessage?.Invoke(this, $"[YouTube] ✓ Tìm thấy {videos.Count} Shorts");
            }
            catch (Exception ex)
            {
                LogMessage?.Invoke(this, $"[YouTube] ❌ Lỗi: {ex.Message}");
            }

            return videos.OrderByDescending(v => v.ViralScore).Take(options.MaxResults).ToList();
        }

        #endregion

        #region 🌐 MULTI-PLATFORM HUNT

        /// <summary>
        /// Săn video từ TẤT CẢ các nền tảng cùng lúc
        /// </summary>
        public async Task<HuntResult> HuntAllPlatformsAsync(string keyword, HuntOptions? options = null)
        {
            options ??= new HuntOptions();
            var result = new HuntResult
            {
                Keyword = keyword,
                HuntTime = DateTime.Now
            };

            LogMessage?.Invoke(this, $"═══════════════════════════════════════");
            LogMessage?.Invoke(this, $"🎯 BẮT ĐẦU SĂN MỒI: \"{keyword}\"");
            LogMessage?.Invoke(this, $"═══════════════════════════════════════");

            var tasks = new List<Task<List<HuntedVideo>>>();

            // Song song săn tất cả nền tảng
            if (options.Platforms.Contains("Bilibili"))
                tasks.Add(HuntBilibiliAsync(keyword, options));

            if (options.Platforms.Contains("Douyin"))
                tasks.Add(HuntDouyinAsync(keyword, options));

            if (options.Platforms.Contains("TikTok"))
                tasks.Add(HuntTikTokAsync(keyword, options));

            if (options.Platforms.Contains("YouTube"))
                tasks.Add(HuntYouTubeShortsAsync(keyword, options));

            await Task.WhenAll(tasks);

            foreach (var task in tasks)
            {
                result.Videos.AddRange(await task);
            }

            // Sắp xếp tổng hợp theo ViralScore
            result.Videos = result.Videos
                .OrderByDescending(v => v.ViralScore)
                .Take(options.MaxResults)
                .ToList();

            LogMessage?.Invoke(this, $"═══════════════════════════════════════");
            LogMessage?.Invoke(this, $"✅ TỔNG KẾT: {result.Videos.Count} video đã săn được");
            LogMessage?.Invoke(this, $"   - Bilibili: {result.Videos.Count(v => v.Platform == "Bilibili")}");
            LogMessage?.Invoke(this, $"   - Douyin: {result.Videos.Count(v => v.Platform == "Douyin")}");
            LogMessage?.Invoke(this, $"   - TikTok: {result.Videos.Count(v => v.Platform == "TikTok")}");
            LogMessage?.Invoke(this, $"   - YouTube: {result.Videos.Count(v => v.Platform == "YouTube")}");
            LogMessage?.Invoke(this, $"═══════════════════════════════════════");

            return result;
        }

        #endregion

        #region 📊 TREND SPY - Từ khóa đang hot

        /// <summary>
        /// Lấy từ khóa trending từ Bilibili
        /// </summary>
        public async Task<List<TrendingKeyword>> GetBilibiliHotKeywordsAsync()
        {
            var keywords = new List<TrendingKeyword>();
            LogMessage?.Invoke(this, "[TrendSpy] 🔥 Đang lấy từ khóa hot từ Bilibili...");

            try
            {
                // Bilibili hot search API
                var url = "https://api.bilibili.com/x/web-interface/search/square?limit=20";
                
                _httpClient.DefaultRequestHeaders.Remove("User-Agent");
                _httpClient.DefaultRequestHeaders.Add("User-Agent", UserAgents[0]);

                var response = await _httpClient.GetStringAsync(url);
                var json = JsonDocument.Parse(response);

                if (json.RootElement.TryGetProperty("data", out var data) &&
                    data.TryGetProperty("trending", out var trending) &&
                    trending.TryGetProperty("list", out var list))
                {
                    int rank = 1;
                    foreach (var item in list.EnumerateArray())
                    {
                        keywords.Add(new TrendingKeyword
                        {
                            Platform = "Bilibili",
                            Keyword = GetStringValue(item, "keyword") ?? GetStringValue(item, "show_name"),
                            Rank = rank++,
                            HotScore = GetLongValue(item, "heat_score"),
                            IsNew = GetStringValue(item, "icon")?.Contains("new") ?? false
                        });
                    }
                }

                LogMessage?.Invoke(this, $"[TrendSpy] ✓ Lấy được {keywords.Count} từ khóa hot");
            }
            catch (Exception ex)
            {
                LogMessage?.Invoke(this, $"[TrendSpy] ❌ Lỗi: {ex.Message}");
            }

            return keywords;
        }

        /// <summary>
        /// Gợi ý từ khóa cho niche Affiliate Việt Nam
        /// </summary>
        public List<string> GetAffiliateNicheKeywords()
        {
            return new List<string>
            {
                // Đồ gia dụng
                "厨房神器", "厨房小工具", "懒人神器", "收纳神器", "清洁神器",
                // Công nghệ
                "数码好物", "手机配件", "蓝牙耳机", "充电宝", "智能手表",
                // Làm đẹp
                "美妆好物", "护肤品推荐", "化妆技巧", "穿搭分享",
                // Phổ biến
                "好物推荐", "测评", "开箱", "种草", "拔草",
                // Douyin trending tags
                "抖音小店", "抖音电商", "直播带货"
            };
        }

        #endregion

        #region 📥 DOWNLOAD VIDEO

        /// <summary>
        /// Tải video đã săn được về máy
        /// </summary>
        public async Task<string> DownloadVideoAsync(HuntedVideo video, string? outputDir = null)
        {
            outputDir ??= Path.Combine(_basePath, "downloads", video.Platform.ToLower());
            Directory.CreateDirectory(outputDir);

            var safeTitle = SanitizeFileName(video.Title ?? video.VideoId);
            var outputPath = Path.Combine(outputDir, $"{safeTitle}.mp4");

            LogMessage?.Invoke(this, $"[Download] 📥 Đang tải: {video.Title}");

            var args = $"-f \"best[ext=mp4]/best\" -o \"{outputPath}\" \"{video.VideoUrl}\" --no-warnings";
            await RunYtDlpAsync(args);

            if (File.Exists(outputPath))
            {
                video.LocalPath = outputPath;
                LogMessage?.Invoke(this, $"[Download] ✓ Đã tải: {Path.GetFileName(outputPath)}");
            }
            else
            {
                throw new Exception("Không tải được video");
            }

            return outputPath;
        }

        /// <summary>
        /// Tải hàng loạt video
        /// </summary>
        public async Task<List<string>> DownloadBatchAsync(List<HuntedVideo> videos, string? outputDir = null)
        {
            var downloadedPaths = new List<string>();
            int total = videos.Count;
            int current = 0;

            foreach (var video in videos)
            {
                current++;
                ProgressChanged?.Invoke(this, (double)current / total * 100);

                try
                {
                    var path = await DownloadVideoAsync(video, outputDir);
                    downloadedPaths.Add(path);
                }
                catch (Exception ex)
                {
                    LogMessage?.Invoke(this, $"[Download] ⚠️ Bỏ qua video lỗi: {ex.Message}");
                }
            }

            return downloadedPaths;
        }

        #endregion

        #region 🛠️ HELPERS

        private async Task<string> RunYtDlpAsync(string args)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = _ytDlpPath,
                Arguments = args,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8
            };

            using var process = new Process { StartInfo = startInfo };
            var output = new StringBuilder();
            var error = new StringBuilder();

            process.OutputDataReceived += (s, e) => { if (e.Data != null) output.AppendLine(e.Data); };
            process.ErrorDataReceived += (s, e) => { if (e.Data != null) error.AppendLine(e.Data); };

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            await process.WaitForExitAsync();

            if (process.ExitCode != 0 && output.Length == 0)
            {
                throw new Exception(error.ToString());
            }

            return output.ToString();
        }

        private double CalculateViralScore(HuntedVideo video)
        {
            // Công thức tính điểm viral (0-100)
            // Dựa trên: Views, Likes, Engagement Rate, Recency

            double viewScore = Math.Min(video.ViewCount / 100000.0 * 30, 30); // Max 30 điểm
            double likeScore = Math.Min(video.LikeCount / 10000.0 * 20, 20); // Max 20 điểm

            // Engagement rate (likes/views)
            double engagementRate = video.ViewCount > 0 ? (double)video.LikeCount / video.ViewCount : 0;
            double engagementScore = Math.Min(engagementRate * 500, 30); // Max 30 điểm

            // Duration bonus (15-45 giây là ideal cho shorts)
            double durationScore = 0;
            var seconds = video.Duration.TotalSeconds;
            if (seconds >= 15 && seconds <= 45)
                durationScore = 20;
            else if (seconds > 45 && seconds <= 60)
                durationScore = 15;
            else if (seconds > 0 && seconds < 15)
                durationScore = 10;

            return viewScore + likeScore + engagementScore + durationScore;
        }

        private string GetStringValue(JsonElement element, string propertyName)
        {
            if (element.TryGetProperty(propertyName, out var prop))
            {
                return prop.ValueKind == JsonValueKind.String ? prop.GetString() ?? "" : prop.ToString();
            }
            return "";
        }

        private long GetLongValue(JsonElement element, string propertyName)
        {
            if (element.TryGetProperty(propertyName, out var prop))
            {
                if (prop.ValueKind == JsonValueKind.Number)
                    return prop.GetInt64();
                if (prop.ValueKind == JsonValueKind.String && long.TryParse(prop.GetString(), out var val))
                    return val;
            }
            return 0;
        }

        private double GetDoubleValue(JsonElement element, string propertyName)
        {
            if (element.TryGetProperty(propertyName, out var prop))
            {
                if (prop.ValueKind == JsonValueKind.Number)
                    return prop.GetDouble();
                if (prop.ValueKind == JsonValueKind.String && double.TryParse(prop.GetString(), out var val))
                    return val;
            }
            return 0;
        }

        private TimeSpan ParseDuration(string duration)
        {
            if (string.IsNullOrEmpty(duration)) return TimeSpan.Zero;

            // Format: "12:34" or "1:23:45"
            var parts = duration.Split(':');
            if (parts.Length == 2)
                return new TimeSpan(0, int.Parse(parts[0]), int.Parse(parts[1]));
            if (parts.Length == 3)
                return new TimeSpan(int.Parse(parts[0]), int.Parse(parts[1]), int.Parse(parts[2]));
            
            return TimeSpan.Zero;
        }

        private string CleanHtmlTags(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            return Regex.Replace(input, "<.*?>", "");
        }

        private string SanitizeFileName(string fileName)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var sanitized = string.Join("_", fileName.Split(invalid, StringSplitOptions.RemoveEmptyEntries));
            return sanitized.Length > 100 ? sanitized.Substring(0, 100) : sanitized;
        }

        #endregion
    }

    #region 📦 DATA MODELS

    public class HuntedVideo
    {
        public string Platform { get; set; } = "";
        public string VideoId { get; set; } = "";
        public string Title { get; set; } = "";
        public string Author { get; set; } = "";
        public long ViewCount { get; set; }
        public long LikeCount { get; set; }
        public TimeSpan Duration { get; set; }
        public string ThumbnailUrl { get; set; } = "";
        public string VideoUrl { get; set; } = "";
        public string Description { get; set; } = "";
        public DateTime PublishTime { get; set; }
        public List<string> Tags { get; set; } = new();
        public double ViralScore { get; set; }
        public string? LocalPath { get; set; }

        public string FormattedViews => ViewCount switch
        {
            >= 1000000 => $"{ViewCount / 1000000.0:F1}M",
            >= 1000 => $"{ViewCount / 1000.0:F1}K",
            _ => ViewCount.ToString()
        };

        public string FormattedDuration => Duration.TotalHours >= 1 
            ? Duration.ToString(@"h\:mm\:ss") 
            : Duration.ToString(@"m\:ss");
    }

    public class HuntOptions
    {
        public long MinViews { get; set; } = 100000; // Tối thiểu 100k views
        public int MaxResults { get; set; } = 20;
        public List<string> Platforms { get; set; } = new() { "Bilibili", "TikTok", "YouTube" };
        public string? Category { get; set; }
        public int MaxDurationSeconds { get; set; } = 60; // Chỉ lấy Shorts
    }

    public class HuntResult
    {
        public string Keyword { get; set; } = "";
        public DateTime HuntTime { get; set; }
        public List<HuntedVideo> Videos { get; set; } = new();
    }

    public class TrendingKeyword
    {
        public string Platform { get; set; } = "";
        public string Keyword { get; set; } = "";
        public int Rank { get; set; }
        public long HotScore { get; set; }
        public bool IsNew { get; set; }
    }

    #endregion
}
