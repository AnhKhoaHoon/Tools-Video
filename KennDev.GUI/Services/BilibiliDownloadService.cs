using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using KennDev.Core;
using KennDev.Core.Entity;
using KennDev.Core.Util;
using KennDev.VideoTools.Models;
using static KennDev.Core.Entity.Entity;
using static KennDev.Core.Logger;
using static KennDev.Core.Util.HTTPUtil;

namespace KennDev.VideoTools.Services
{
    /// <summary>
    /// Service để tải video từ Bilibili sử dụng code từ KennDev.Core
    /// Không cần phụ thuộc vào CLI hay BBDown.exe
    /// </summary>
    public class BilibiliDownloadService
    {
        public event EventHandler<string>? LogMessage;
        public event EventHandler<double>? ProgressChanged;

        public BilibiliDownloadService()
        {
            LogMessage?.Invoke(this, "[✓] Bilibili Download Service đã khởi tạo");
        }

        /// <summary>
        /// Parse AV ID từ URL hoặc input
        /// </summary>
        private async Task<string> GetAvIdAsync(string input)
        {
            var avid = input;
            if (input.StartsWith("http"))
            {
                if (input.Contains("b23.tv"))
                {
                    string tmp = await GetWebLocationAsync(input);
                    if (tmp == input) throw new Exception("Chuyển hướng vô hạn");
                    input = tmp;
                }
                if (input.Contains("video/av"))
                {
                    avid = Regex.Match(input, @"av(\d+)").Groups[1].Value;
                }
                else if (input.ToLower().Contains("video/bv"))
                {
                    var bv = Regex.Match(input, @"BV1(\w+)", RegexOptions.IgnoreCase).Groups[1].Value;
                    avid = BilibiliBvConverter.Decode(bv).ToString();
                }
                else if (input.Contains("/ep"))
                {
                    string epId = Regex.Match(input, @"ep(\d+)").Groups[1].Value;
                    avid = $"ep:{epId}";
                }
                else if (input.Contains("/ss"))
                {
                    string ssId = Regex.Match(input, @"ss(\d+)").Groups[1].Value;
                    string epId = await GetEpIdByBangumiSSIdAsync(ssId);
                    avid = $"ep:{epId}";
                }
            }
            else if (input.ToLower().StartsWith("bv"))
            {
                // BV1vfzfBsEpR -> vfzfBsEpR (bỏ "BV1")
                avid = BilibiliBvConverter.Decode(input[3..]).ToString();
            }
            else if (input.ToLower().StartsWith("av"))
            {
                avid = input.ToLower()[2..];
            }
            else if (input.StartsWith("ep"))
            {
                avid = $"ep:{input[2..]}";
            }
            return avid;
        }

        private async Task<string> GetEpIdByBangumiSSIdAsync(string ssId)
        {
            string api = $"https://api.bilibili.com/pgc/view/web/season?season_id={ssId}";
            string json = await GetWebSourceAsync(api);
            using var jDoc = JsonDocument.Parse(json);
            string epId = jDoc.RootElement.GetProperty("result").GetProperty("episodes").EnumerateArray().First().GetProperty("id").ToString();
            return epId;
        }

        /// <summary>
        /// Lấy thông tin video từ URL Bilibili
        /// </summary>
        public async Task<BilibiliVideoInfo> GetVideoInfoAsync(string url)
        {
            try
            {
                LogMessage?.Invoke(this, $"[Info] Đang phân tích URL: {url}");
                
                // Parse URL để lấy ID
                string id = await GetAvIdAsync(url);
                LogMessage?.Invoke(this, $"[Info] ID: {id}");

                // Fetch video info
                var fetcher = FetcherFactory.CreateFetcher(id, false);
                var vInfo = await fetcher.FetchAsync(id);

                // Convert sang BilibiliVideoInfo
                var videoInfo = new BilibiliVideoInfo
                {
                    Title = vInfo.Title,
                    Description = vInfo.Desc,
                    Author = vInfo.PagesInfo.FirstOrDefault()?.ownerName ?? "Unknown",
                    PublishDate = DateTimeOffset.FromUnixTimeSeconds(vInfo.PubTime).DateTime,
                    Duration = TimeSpan.FromSeconds(vInfo.PagesInfo.Sum(p => p.dur)),
                    ThumbnailUrl = vInfo.Pic,
                    PageCount = vInfo.PagesInfo.Count
                };

                LogMessage?.Invoke(this, $"[✓] Đã lấy thông tin: {videoInfo.Title}");
                return videoInfo;
            }
            catch (Exception ex)
            {
                LogMessage?.Invoke(this, $"[Lỗi] {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Tải video xuống
        /// </summary>
        public async Task DownloadAsync(string url, string savePath, BilibiliDownloadOptions options, CancellationToken cancellationToken = default)
        {
            try
            {
                LogMessage?.Invoke(this, $"[Download] Bắt đầu tải: {url}");
                
                // Parse URL
                string id = await GetAvIdAsync(url);
                
                // Fetch video info
                var fetcher = FetcherFactory.CreateFetcher(id, false);
                var vInfo = await fetcher.FetchAsync(id);

                LogMessage?.Invoke(this, $"[Info] Tiêu đề: {vInfo.Title}");
                LogMessage?.Invoke(this, $"[Info] Số phần: {vInfo.PagesInfo.Count}");

                // Tạo thư mục nếu chưa có
                if (!Directory.Exists(savePath))
                {
                    Directory.CreateDirectory(savePath);
                }

                // Download từng phần
                int totalPages = vInfo.PagesInfo.Count;
                for (int i = 0; i < totalPages; i++)
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        LogMessage?.Invoke(this, "[✗] Đã hủy tải xuống");
                        break;
                    }

                    var page = vInfo.PagesInfo[i];
                    LogMessage?.Invoke(this, $"[{i + 1}/{totalPages}] Đang tải: {page.title}");

                    try
                    {
                        // Parse video để lấy URLs
                        string encoding = options.VideoCodec ?? "hevc";
                        var parseResult = await Parser.ExtractTracksAsync(id, page.aid, page.cid, page.epid, false, false, false, encoding);

                        // Download page
                        await DownloadPageAsync(parseResult, savePath, vInfo.Title, page, options, cancellationToken);

                        // Download subtitles if requested
                        if (options.DownloadSubtitle)
                        {
                            await DownloadSubtitlesAsync(page.aid, page.cid, page.epid, page.index, savePath, cancellationToken);
                        }

                        double progress = (double)(i + 1) / totalPages * 100;
                        ProgressChanged?.Invoke(this, progress);
                    }
                    catch (Exception ex)
                    {
                        LogMessage?.Invoke(this, $"[Lỗi phần {i + 1}] {ex.Message}");
                    }
                }

                LogMessage?.Invoke(this, $"[✓] Hoàn thành tải xuống!");
            }
            catch (Exception ex)
            {
                LogMessage?.Invoke(this, $"[Lỗi] {ex.Message}");
                throw;
            }
        }

        private async Task DownloadPageAsync(ParsedResult parseResult, string savePath, string videoTitle, Page page, BilibiliDownloadOptions options, CancellationToken cancellationToken)
        {
            // Sanitize filename
            string safeTitle = SanitizeFileName($"{videoTitle} - P{page.index} {page.title}");
            string outputPath = Path.Combine(savePath, $"{safeTitle}.mp4");

            try
            {
                // Tạo thư mục tạm cho page
                string tempDir = Path.Combine(savePath, page.aid);
                if (!Directory.Exists(tempDir))
                    Directory.CreateDirectory(tempDir);

                string videoPath = "";
                string audioPath = "";

                // Lấy video track tốt nhất
                Video? selectedVideo = null;
                if (parseResult.VideoTracks.Any())
                {
                    selectedVideo = parseResult.VideoTracks
                        .OrderByDescending(v => v.bandwith)
                        .FirstOrDefault();
                }

                // Lấy audio track tốt nhất
                Audio? selectedAudio = null;
                if (parseResult.AudioTracks.Any())
                {
                    selectedAudio = parseResult.AudioTracks
                        .OrderByDescending(a => a.bandwith)
                        .FirstOrDefault();
                }

                // Download video
                if (selectedVideo != null)
                {
                    videoPath = Path.Combine(tempDir, $"{page.aid}.{page.cid}.P{page.index}.mp4.m4s");
                    LogMessage?.Invoke(this, $"  [Video] {selectedVideo.dfn} - {selectedVideo.codecs}");
                    await DownloadFileAsync(selectedVideo.baseUrl, videoPath, cancellationToken);
                }

                // Download audio
                if (selectedAudio != null)
                {
                    audioPath = Path.Combine(tempDir, $"{page.aid}.{page.cid}.P{page.index}.m4a.m4s");
                    LogMessage?.Invoke(this, $"  [Audio] {selectedAudio.codecs} - {selectedAudio.bandwith} kbps");
                    await DownloadFileAsync(selectedAudio.baseUrl, audioPath, cancellationToken);
                }

                // Mux video và audio nếu có cả hai
                if (!string.IsNullOrEmpty(videoPath) && !string.IsNullOrEmpty(audioPath) && !options.SkipMux)
                {
                    LogMessage?.Invoke(this, $"  [Mux] Đang ghép video và audio...");
                    await MuxVideoAudioAsync(videoPath, audioPath, outputPath, cancellationToken);
                    
                    // Cleanup temp files
                    if (File.Exists(videoPath)) File.Delete(videoPath);
                    if (File.Exists(audioPath)) File.Delete(audioPath);
                }
                else if (!string.IsNullOrEmpty(videoPath))
                {
                    // Chỉ có video
                    File.Move(videoPath, outputPath, true);
                }
                else if (!string.IsNullOrEmpty(audioPath))
                {
                    // Chỉ có audio
                    var audioOutput = Path.ChangeExtension(outputPath, ".m4a");
                    File.Move(audioPath, audioOutput, true);
                    outputPath = audioOutput;
                }


                // Cleanup temp directory
                if (Directory.Exists(tempDir) && Directory.GetFiles(tempDir).Length == 0)
                {
                    Directory.Delete(tempDir, true);
                }

                LogMessage?.Invoke(this, $"  [✓] Đã lưu: {Path.GetFileName(outputPath)}");
            }
            catch (Exception ex)
            {
                LogMessage?.Invoke(this, $"  [Lỗi] {ex.Message}");
                throw;
            }
        }

        private async Task DownloadFileAsync(string url, string filePath, CancellationToken cancellationToken)
        {
            using var client = new System.Net.Http.HttpClient();
            client.Timeout = TimeSpan.FromMinutes(30);
            client.DefaultRequestHeaders.Add("Referer", "https://www.bilibili.com");
            client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0");
            
            if (!string.IsNullOrEmpty(Config.COOKIE))
                client.DefaultRequestHeaders.Add("Cookie", Config.COOKIE);

            var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();

            long? totalBytes = response.Content.Headers.ContentLength;
            using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None);
            
            var buffer = new byte[8192];
            long totalRead = 0;
            int bytesRead;

            while ((bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length, cancellationToken)) > 0)
            {
                await fileStream.WriteAsync(buffer, 0, bytesRead, cancellationToken);
                totalRead += bytesRead;

                if (totalBytes.HasValue && totalBytes > 0)
                {
                    double progress = (double)totalRead / totalBytes.Value * 100;
                    // Report progress less frequently to avoid UI spam
                    if (totalRead % (1024 * 1024) == 0) // Every 1MB
                    {
                        LogMessage?.Invoke(this, $"    {FormatFileSize(totalRead)} / {FormatFileSize(totalBytes.Value)} ({progress:F1}%)");
                    }
                }
            }
        }

        private async Task MuxVideoAudioAsync(string videoPath, string audioPath, string outputPath, CancellationToken cancellationToken)
        {
            // Tìm ffmpeg
            string ffmpegPath = FindFFmpeg();
            if (string.IsNullOrEmpty(ffmpegPath))
            {
                LogMessage?.Invoke(this, "  [⚠️] Không tìm thấy ffmpeg, giữ file video riêng");
                File.Move(videoPath, outputPath, true);
                return;
            }

            var startInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = ffmpegPath,
                Arguments = $"-i \"{videoPath}\" -i \"{audioPath}\" -c copy -y \"{outputPath}\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using var process = System.Diagnostics.Process.Start(startInfo);
            if (process == null)
                throw new Exception("Không thể khởi động ffmpeg");

            // Đọc output để tránh bị block
            var outputTask = Task.Run(async () =>
            {
                while (!process.StandardError.EndOfStream)
                {
                    var line = await process.StandardError.ReadLineAsync();
                    if (!string.IsNullOrEmpty(line) && line.Contains("time="))
                    {
                        LogMessage?.Invoke(this, $"  [🔧] FFmpeg: {line.Trim()}");
                    }
                }
            }, cancellationToken);

            await process.WaitForExitAsync(cancellationToken);
            await outputTask;

            if (process.ExitCode != 0)
            {
                LogMessage?.Invoke(this, $"  [⚠️] FFmpeg failed with code {process.ExitCode}, giữ file video riêng");
                File.Move(videoPath, outputPath, true);
            }
        }

        private string FindFFmpeg()
        {
            string[] possiblePaths =
            {
                "ffmpeg.exe",
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ffmpeg", "ffmpeg.exe"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ffmpeg.exe"),
                @"C:\ProgramData\chocolatey\bin\ffmpeg.exe",
                @"C:\ffmpeg\bin\ffmpeg.exe",
            };

            foreach (var path in possiblePaths)
            {
                if (File.Exists(path))
                    return Path.GetFullPath(path);
            }

            // Tìm trong PATH
            try
            {
                var process = new System.Diagnostics.Process
                {
                    StartInfo = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "where",
                        Arguments = "ffmpeg",
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        CreateNoWindow = true
                    }
                };
                process.Start();
                string output = process.StandardOutput.ReadLine() ?? "";
                process.WaitForExit();
                if (File.Exists(output))
                    return output;
            }
            catch { }

            return string.Empty;
        }

        private string FormatFileSize(long fileSize)
        {
            return fileSize switch
            {
                >= 1024 * 1024 * 1024 => $"{fileSize / (1024.0 * 1024 * 1024):F2} GB",
                >= 1024 * 1024 => $"{fileSize / (1024.0 * 1024):F2} MB",
                >= 1024 => $"{fileSize / 1024.0:F2} KB",
                _ => $"{fileSize} B"
            };
        }

        private async Task DownloadSubtitlesAsync(string aid, string cid, string epId, int index, string outputDir, CancellationToken cancellationToken)
        {
            // Detect international or normal Bilibili
            bool isIntl = !string.IsNullOrEmpty(epId);
            
            var subtitles = await SubUtil.GetSubtitlesAsync(aid, cid, epId, index, isIntl);
            
            if (subtitles == null || subtitles.Count == 0)
            {
                LogMessage?.Invoke(this, "  [📝] Không có phụ đề");
                return;
            }

            LogMessage?.Invoke(this, $"  [📝] Tìm thấy {subtitles.Count} phụ đề");
            
            foreach (var subtitle in subtitles)
            {
                try
                {
                    var (code, name) = SubUtil.GetSubtitleCode(subtitle.lan);
                    string fileName = $"{aid}.{cid}.{subtitle.lan}.srt";
                    string subtitlePath = Path.Combine(outputDir, fileName);
                    
                    LogMessage?.Invoke(this, $"    [{subtitle.lan}] {name}");
                    
                    // Download subtitle JSON
                    string subtitleUrl = subtitle.url;
                    if (!subtitleUrl.StartsWith("http"))
                    {
                        subtitleUrl = "https:" + subtitleUrl;
                    }
                    
                    string json = await GetWebSourceAsync(subtitleUrl);
                    
                    // Convert JSON to SRT format
                    string srt = ConvertJsonToSrt(json);
                    
                    // Save to file
                    await File.WriteAllTextAsync(subtitlePath, srt, Encoding.UTF8, cancellationToken);
                    
                    LogMessage?.Invoke(this, $"    [✓] Đã lưu: {fileName}");
                }
                catch (Exception ex)
                {
                    LogMessage?.Invoke(this, $"    [✗] Lỗi: {subtitle.lan} - {ex.Message}");
                }
            }
        }

        private string ConvertJsonToSrt(string json)
        {
            var sb = new StringBuilder();
            int index = 1;
            
            using var doc = JsonDocument.Parse(json);
            var body = doc.RootElement.GetProperty("body");
            
            foreach (var item in body.EnumerateArray())
            {
                double from = item.GetProperty("from").GetDouble();
                double to = item.GetProperty("to").GetDouble();
                string content = item.GetProperty("content").GetString() ?? "";
                
                sb.AppendLine(index.ToString());
                sb.AppendLine($"{FormatTime(from)} --> {FormatTime(to)}");
                sb.AppendLine(content);
                sb.AppendLine();
                
                index++;
            }
            
            return sb.ToString();
        }

        private string FormatTime(double seconds)
        {
            var ts = TimeSpan.FromSeconds(seconds);
            return $"{ts.Hours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2},{ts.Milliseconds:D3}";
        }

        private string SanitizeFileName(string fileName)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var sanitized = string.Join("_", fileName.Split(invalid, StringSplitOptions.RemoveEmptyEntries));
            return sanitized.Trim().TrimEnd('.');
        }
    }
}
