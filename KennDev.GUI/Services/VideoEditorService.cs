using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KennDev.VideoTools.Services
{
    /// <summary>
    /// Dịch vụ chỉnh sửa video - Cắt, ghép, thêm text, watermark, effects
    /// Sử dụng FFmpeg làm engine chính
    /// </summary>
    public class VideoEditorService
    {
        private readonly string _ffmpegPath;
        private readonly string _ffprobePath;

        public event EventHandler<string>? LogMessage;
        public event EventHandler<double>? ProgressChanged;

        public VideoEditorService(string basePath)
        {
            _ffmpegPath = Path.Combine(basePath, "ffmpeg", "ffmpeg.exe");
            _ffprobePath = Path.Combine(basePath, "ffmpeg", "ffprobe.exe");
        }

        #region Thông tin Video

        /// <summary>
        /// Lấy thông tin chi tiết của video
        /// </summary>
        public async Task<VideoMetadata> GetVideoInfoAsync(string videoPath)
        {
            var args = $"-v quiet -print_format json -show_format -show_streams \"{videoPath}\"";
            var json = await RunFFprobeAsync(args);

            var doc = System.Text.Json.JsonDocument.Parse(json);
            var format = doc.RootElement.GetProperty("format");
            var streams = doc.RootElement.GetProperty("streams");

            var metadata = new VideoMetadata
            {
                FilePath = videoPath,
                Duration = TimeSpan.FromSeconds(double.Parse(format.GetProperty("duration").GetString() ?? "0")),
                FileSize = long.Parse(format.GetProperty("size").GetString() ?? "0"),
                Bitrate = int.Parse(format.GetProperty("bit_rate").GetString() ?? "0")
            };

            foreach (var stream in streams.EnumerateArray())
            {
                var codecType = stream.GetProperty("codec_type").GetString();
                if (codecType == "video")
                {
                    metadata.Width = stream.GetProperty("width").GetInt32();
                    metadata.Height = stream.GetProperty("height").GetInt32();
                    metadata.VideoCodec = stream.GetProperty("codec_name").GetString() ?? "";
                    
                    if (stream.TryGetProperty("r_frame_rate", out var fps))
                    {
                        var parts = fps.GetString()?.Split('/');
                        if (parts?.Length == 2)
                        {
                            metadata.FrameRate = double.Parse(parts[0]) / double.Parse(parts[1]);
                        }
                    }
                }
                else if (codecType == "audio")
                {
                    metadata.AudioCodec = stream.GetProperty("codec_name").GetString() ?? "";
                    if (stream.TryGetProperty("sample_rate", out var sr))
                        metadata.SampleRate = int.Parse(sr.GetString() ?? "0");
                }
            }

            return metadata;
        }

        #endregion

        #region Cắt Video

        /// <summary>
        /// Cắt một đoạn video từ start đến end
        /// </summary>
        public async Task<string> TrimVideoAsync(string inputPath, TimeSpan start, TimeSpan end, string? outputPath = null)
        {
            outputPath ??= GenerateOutputPath(inputPath, "_trimmed");
            var duration = end - start;

            LogMessage?.Invoke(this, $"[Trim] Cắt video từ {start:hh\\:mm\\:ss} đến {end:hh\\:mm\\:ss}");

            var args = $"-i \"{inputPath}\" -ss {start:hh\\:mm\\:ss\\.fff} -t {duration:hh\\:mm\\:ss\\.fff} -c copy \"{outputPath}\"";
            await RunFFmpegAsync(args);

            LogMessage?.Invoke(this, $"[Trim] ✓ Đã cắt video: {outputPath}");
            return outputPath;
        }

        /// <summary>
        /// Cắt nhiều đoạn highlight và xuất riêng
        /// </summary>
        public async Task<List<string>> ExtractHighlightsAsync(string inputPath, List<HighlightInfo> highlights, string outputDir)
        {
            Directory.CreateDirectory(outputDir);
            var outputs = new List<string>();

            for (int i = 0; i < highlights.Count; i++)
            {
                var h = highlights[i];
                var outputPath = Path.Combine(outputDir, $"highlight_{i + 1:D2}.mp4");
                
                await TrimVideoAsync(inputPath, h.StartTime, h.EndTime, outputPath);
                outputs.Add(outputPath);
            }

            return outputs;
        }

        #endregion

        #region Ghép Video

        /// <summary>
        /// Ghép nhiều video thành một
        /// </summary>
        public async Task<string> ConcatenateVideosAsync(List<string> inputPaths, string outputPath)
        {
            LogMessage?.Invoke(this, $"[Concat] Ghép {inputPaths.Count} video...");

            // Tạo file danh sách
            var listFile = Path.Combine(Path.GetTempPath(), $"concat_{Guid.NewGuid():N}.txt");
            var listContent = string.Join("\n", inputPaths.Select(p => $"file '{p.Replace("\\", "/")}'"));
            await File.WriteAllTextAsync(listFile, listContent);

            try
            {
                var args = $"-f concat -safe 0 -i \"{listFile}\" -c copy \"{outputPath}\"";
                await RunFFmpegAsync(args);

                LogMessage?.Invoke(this, $"[Concat] ✓ Đã ghép video: {outputPath}");
                return outputPath;
            }
            finally
            {
                if (File.Exists(listFile))
                    File.Delete(listFile);
            }
        }

        /// <summary>
        /// Ghép video từ các highlight đã cắt
        /// </summary>
        public async Task<string> CreateHighlightReelAsync(string inputPath, List<HighlightInfo> highlights, string outputPath)
        {
            var tempDir = Path.Combine(Path.GetTempPath(), $"highlights_{Guid.NewGuid():N}");
            
            try
            {
                var clipPaths = await ExtractHighlightsAsync(inputPath, highlights, tempDir);
                return await ConcatenateVideosAsync(clipPaths, outputPath);
            }
            finally
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, true);
            }
        }

        #endregion

        #region Thêm Text/Watermark

        /// <summary>
        /// Thêm text overlay lên video
        /// </summary>
        public async Task<string> AddTextOverlayAsync(string inputPath, TextOverlayOptions options, string? outputPath = null)
        {
            outputPath ??= GenerateOutputPath(inputPath, "_text");

            LogMessage?.Invoke(this, $"[Text] Thêm text: \"{options.Text}\"");

            // Escape text cho FFmpeg
            var escapedText = options.Text.Replace("'", "'\\''").Replace(":", "\\:");
            
            var filter = new StringBuilder();
            filter.Append($"drawtext=text='{escapedText}'");
            filter.Append($":fontsize={options.FontSize}");
            filter.Append($":fontcolor={options.FontColor}");
            filter.Append($":x={GetPositionX(options.Position)}");
            filter.Append($":y={GetPositionY(options.Position)}");
            
            if (!string.IsNullOrEmpty(options.FontFile))
                filter.Append($":fontfile='{options.FontFile}'");
            
            if (options.BackgroundColor != null)
                filter.Append($":box=1:boxcolor={options.BackgroundColor}@0.5:boxborderw=5");

            // Thời gian hiển thị
            if (options.StartTime.HasValue && options.EndTime.HasValue)
            {
                filter.Append($":enable='between(t,{options.StartTime.Value.TotalSeconds},{options.EndTime.Value.TotalSeconds})'");
            }

            var args = $"-i \"{inputPath}\" -vf \"{filter}\" -codec:a copy \"{outputPath}\"";
            await RunFFmpegAsync(args);

            LogMessage?.Invoke(this, $"[Text] ✓ Đã thêm text: {outputPath}");
            return outputPath;
        }

        /// <summary>
        /// Thêm watermark (hình ảnh) lên video
        /// </summary>
        public async Task<string> AddWatermarkAsync(string inputPath, string watermarkPath, WatermarkOptions options, string? outputPath = null)
        {
            outputPath ??= GenerateOutputPath(inputPath, "_watermark");

            LogMessage?.Invoke(this, $"[Watermark] Thêm watermark...");

            var overlayPosition = GetOverlayPosition(options.Position);
            var filter = $"[1:v]scale={options.Width}:-1[wm];[0:v][wm]overlay={overlayPosition}";

            if (options.Opacity < 1.0)
            {
                filter = $"[1:v]scale={options.Width}:-1,format=rgba,colorchannelmixer=aa={options.Opacity}[wm];[0:v][wm]overlay={overlayPosition}";
            }

            var args = $"-i \"{inputPath}\" -i \"{watermarkPath}\" -filter_complex \"{filter}\" -codec:a copy \"{outputPath}\"";
            await RunFFmpegAsync(args);

            LogMessage?.Invoke(this, $"[Watermark] ✓ Đã thêm watermark: {outputPath}");
            return outputPath;
        }

        #endregion

        #region Phụ đề

        /// <summary>
        /// Thêm phụ đề vào video (burn-in)
        /// </summary>
        public async Task<string> BurnSubtitlesAsync(string inputPath, string subtitlePath, SubtitleOptions options, string? outputPath = null)
        {
            outputPath ??= GenerateOutputPath(inputPath, "_sub");

            LogMessage?.Invoke(this, $"[Subtitle] Đang burn phụ đề...");

            // Escape path cho filter subtitles
            var escapedSubPath = subtitlePath.Replace("\\", "/").Replace(":", "\\:");
            
            var filter = $"subtitles='{escapedSubPath}'";
            if (!string.IsNullOrEmpty(options.FontName))
                filter += $":force_style='FontName={options.FontName},FontSize={options.FontSize},PrimaryColour=&H{options.FontColor}'";

            var args = $"-i \"{inputPath}\" -vf \"{filter}\" -c:a copy \"{outputPath}\"";
            await RunFFmpegAsync(args);

            LogMessage?.Invoke(this, $"[Subtitle] ✓ Đã thêm phụ đề: {outputPath}");
            return outputPath;
        }

        #endregion

        #region Audio

        /// <summary>
        /// Thêm nhạc nền vào video
        /// </summary>
        public async Task<string> AddBackgroundMusicAsync(string videoPath, string audioPath, AudioMixOptions options, string? outputPath = null)
        {
            outputPath ??= GenerateOutputPath(videoPath, "_music");

            LogMessage?.Invoke(this, $"[Audio] Thêm nhạc nền...");

            // Mix audio: giảm volume nhạc nền, giữ nguyên voice
            var filter = $"[0:a]volume={options.OriginalVolume}[a0];[1:a]volume={options.BackgroundVolume}[a1];[a0][a1]amix=inputs=2:duration=first";

            var args = $"-i \"{videoPath}\" -i \"{audioPath}\" -filter_complex \"{filter}\" -c:v copy \"{outputPath}\"";
            await RunFFmpegAsync(args);

            LogMessage?.Invoke(this, $"[Audio] ✓ Đã thêm nhạc: {outputPath}");
            return outputPath;
        }

        /// <summary>
        /// Thay thế audio trong video bằng voice mới
        /// </summary>
        public async Task<string> ReplaceAudioAsync(string videoPath, string audioPath, string? outputPath = null)
        {
            outputPath ??= GenerateOutputPath(videoPath, "_newvoice");

            LogMessage?.Invoke(this, $"[Audio] Thay thế audio...");

            var args = $"-i \"{videoPath}\" -i \"{audioPath}\" -c:v copy -map 0:v:0 -map 1:a:0 -shortest \"{outputPath}\"";
            await RunFFmpegAsync(args);

            LogMessage?.Invoke(this, $"[Audio] ✓ Đã thay audio: {outputPath}");
            return outputPath;
        }

        /// <summary>
        /// Trích xuất audio từ video
        /// </summary>
        public async Task<string> ExtractAudioAsync(string videoPath, string? outputPath = null)
        {
            outputPath ??= Path.ChangeExtension(videoPath, ".mp3");

            LogMessage?.Invoke(this, $"[Audio] Trích xuất audio...");

            var args = $"-i \"{videoPath}\" -vn -acodec mp3 -ab 192k \"{outputPath}\"";
            await RunFFmpegAsync(args);

            LogMessage?.Invoke(this, $"[Audio] ✓ Đã trích xuất: {outputPath}");
            return outputPath;
        }

        #endregion

        #region Effects & Filters

        /// <summary>
        /// Áp dụng bộ lọc màu/hiệu ứng
        /// </summary>
        public async Task<string> ApplyFilterAsync(string inputPath, VideoFilter filter, string? outputPath = null)
        {
            outputPath ??= GenerateOutputPath(inputPath, $"_{filter}");

            LogMessage?.Invoke(this, $"[Filter] Áp dụng hiệu ứng: {filter}");

            var filterStr = filter switch
            {
                VideoFilter.Grayscale => "colorchannelmixer=.3:.4:.3:0:.3:.4:.3:0:.3:.4:.3",
                VideoFilter.Sepia => "colorchannelmixer=.393:.769:.189:0:.349:.686:.168:0:.272:.534:.131",
                VideoFilter.Vintage => "curves=vintage",
                VideoFilter.Dramatic => "eq=contrast=1.3:brightness=-0.05:saturation=1.2",
                VideoFilter.Warm => "colorbalance=rs=.3:gs=.1:bs=-.2:rm=.2:gm=.05:bm=-.1",
                VideoFilter.Cool => "colorbalance=rs=-.2:gs=.05:bs=.3:rm=-.1:gm=.02:bm=.2",
                VideoFilter.HighContrast => "eq=contrast=1.5:brightness=0.05",
                VideoFilter.Blur => "boxblur=5:1",
                VideoFilter.Sharpen => "unsharp=5:5:1.0:5:5:0.0",
                VideoFilter.Mirror => "hflip",
                VideoFilter.Reverse => "reverse",
                _ => ""
            };

            var args = $"-i \"{inputPath}\" -vf \"{filterStr}\" -c:a copy \"{outputPath}\"";
            await RunFFmpegAsync(args);

            LogMessage?.Invoke(this, $"[Filter] ✓ Đã áp dụng hiệu ứng: {outputPath}");
            return outputPath;
        }

        /// <summary>
        /// Thay đổi tốc độ video
        /// </summary>
        public async Task<string> ChangeSpeedAsync(string inputPath, double speedFactor, string? outputPath = null)
        {
            var suffix = speedFactor > 1 ? "_fast" : "_slow";
            outputPath ??= GenerateOutputPath(inputPath, suffix);

            LogMessage?.Invoke(this, $"[Speed] Thay đổi tốc độ x{speedFactor}...");

            // Video speed: setpts=PTS/speed, Audio speed: atempo (chỉ hỗ trợ 0.5-2.0)
            var videoPts = 1.0 / speedFactor;
            
            // Xử lý atempo cho audio (chỉ hỗ trợ 0.5-2.0, cần chain nhiều filter nếu ngoài khoảng)
            var atempoFilters = new List<string>();
            var currentSpeed = speedFactor;
            while (currentSpeed > 2.0)
            {
                atempoFilters.Add("atempo=2.0");
                currentSpeed /= 2.0;
            }
            while (currentSpeed < 0.5)
            {
                atempoFilters.Add("atempo=0.5");
                currentSpeed /= 0.5;
            }
            atempoFilters.Add($"atempo={currentSpeed:F2}");

            var audioFilter = string.Join(",", atempoFilters);
            var args = $"-i \"{inputPath}\" -filter_complex \"[0:v]setpts={videoPts:F4}*PTS[v];[0:a]{audioFilter}[a]\" -map \"[v]\" -map \"[a]\" \"{outputPath}\"";
            
            await RunFFmpegAsync(args);

            LogMessage?.Invoke(this, $"[Speed] ✓ Đã thay đổi tốc độ: {outputPath}");
            return outputPath;
        }

        /// <summary>
        /// Resize video
        /// </summary>
        public async Task<string> ResizeVideoAsync(string inputPath, int width, int height, string? outputPath = null)
        {
            outputPath ??= GenerateOutputPath(inputPath, $"_{width}x{height}");

            LogMessage?.Invoke(this, $"[Resize] Thay đổi kích thước: {width}x{height}");

            var args = $"-i \"{inputPath}\" -vf \"scale={width}:{height}:force_original_aspect_ratio=decrease,pad={width}:{height}:(ow-iw)/2:(oh-ih)/2\" -c:a copy \"{outputPath}\"";
            await RunFFmpegAsync(args);

            LogMessage?.Invoke(this, $"[Resize] ✓ Đã resize: {outputPath}");
            return outputPath;
        }

        /// <summary>
        /// Tạo thumbnail từ video
        /// </summary>
        public async Task<string> GenerateThumbnailAsync(string inputPath, TimeSpan? timestamp = null, string? outputPath = null)
        {
            outputPath ??= Path.ChangeExtension(inputPath, ".jpg");
            timestamp ??= TimeSpan.FromSeconds(5);

            var args = $"-i \"{inputPath}\" -ss {timestamp:hh\\:mm\\:ss} -vframes 1 -q:v 2 \"{outputPath}\"";
            await RunFFmpegAsync(args);

            return outputPath;
        }

        #endregion

        #region Export Presets

        /// <summary>
        /// Xuất video với preset sẵn
        /// </summary>
        public async Task<string> ExportWithPresetAsync(string inputPath, ExportPreset preset, string? outputPath = null)
        {
            var settings = GetPresetSettings(preset);
            outputPath ??= GenerateOutputPath(inputPath, $"_{preset}");

            LogMessage?.Invoke(this, $"[Export] Xuất với preset: {preset}");

            var args = $"-i \"{inputPath}\" -c:v {settings.VideoCodec} -preset {settings.Preset} -crf {settings.CRF} ";
            args += $"-vf \"scale={settings.Width}:{settings.Height}:force_original_aspect_ratio=decrease\" ";
            args += $"-c:a aac -b:a {settings.AudioBitrate} \"{outputPath}\"";

            await RunFFmpegAsync(args);

            LogMessage?.Invoke(this, $"[Export] ✓ Đã xuất: {outputPath}");
            return outputPath;
        }

        private ExportSettings GetPresetSettings(ExportPreset preset)
        {
            return preset switch
            {
                ExportPreset.YouTube4K => new ExportSettings { Width = 3840, Height = 2160, VideoCodec = "libx264", Preset = "slow", CRF = 18, AudioBitrate = "320k" },
                ExportPreset.YouTube1080 => new ExportSettings { Width = 1920, Height = 1080, VideoCodec = "libx264", Preset = "medium", CRF = 20, AudioBitrate = "256k" },
                ExportPreset.YouTube720 => new ExportSettings { Width = 1280, Height = 720, VideoCodec = "libx264", Preset = "medium", CRF = 22, AudioBitrate = "192k" },
                ExportPreset.TikTok => new ExportSettings { Width = 1080, Height = 1920, VideoCodec = "libx264", Preset = "fast", CRF = 23, AudioBitrate = "192k" },
                ExportPreset.Instagram => new ExportSettings { Width = 1080, Height = 1080, VideoCodec = "libx264", Preset = "fast", CRF = 23, AudioBitrate = "192k" },
                ExportPreset.Facebook => new ExportSettings { Width = 1280, Height = 720, VideoCodec = "libx264", Preset = "fast", CRF = 23, AudioBitrate = "192k" },
                ExportPreset.FastPreview => new ExportSettings { Width = 854, Height = 480, VideoCodec = "libx264", Preset = "ultrafast", CRF = 28, AudioBitrate = "128k" },
                _ => new ExportSettings { Width = 1920, Height = 1080, VideoCodec = "libx264", Preset = "medium", CRF = 22, AudioBitrate = "192k" }
            };
        }

        #endregion

        #region Helper Methods

        private string GenerateOutputPath(string inputPath, string suffix)
        {
            var dir = Path.GetDirectoryName(inputPath) ?? "";
            var name = Path.GetFileNameWithoutExtension(inputPath);
            var ext = Path.GetExtension(inputPath);
            return Path.Combine(dir, $"{name}{suffix}{ext}");
        }

        private string GetPositionX(TextPosition pos)
        {
            return pos switch
            {
                TextPosition.TopLeft or TextPosition.MiddleLeft or TextPosition.BottomLeft => "10",
                TextPosition.TopCenter or TextPosition.MiddleCenter or TextPosition.BottomCenter => "(w-text_w)/2",
                TextPosition.TopRight or TextPosition.MiddleRight or TextPosition.BottomRight => "w-text_w-10",
                _ => "(w-text_w)/2"
            };
        }

        private string GetPositionY(TextPosition pos)
        {
            return pos switch
            {
                TextPosition.TopLeft or TextPosition.TopCenter or TextPosition.TopRight => "10",
                TextPosition.MiddleLeft or TextPosition.MiddleCenter or TextPosition.MiddleRight => "(h-text_h)/2",
                TextPosition.BottomLeft or TextPosition.BottomCenter or TextPosition.BottomRight => "h-text_h-10",
                _ => "h-text_h-10"
            };
        }

        private string GetOverlayPosition(WatermarkPosition pos)
        {
            return pos switch
            {
                WatermarkPosition.TopLeft => "10:10",
                WatermarkPosition.TopRight => "main_w-overlay_w-10:10",
                WatermarkPosition.BottomLeft => "10:main_h-overlay_h-10",
                WatermarkPosition.BottomRight => "main_w-overlay_w-10:main_h-overlay_h-10",
                WatermarkPosition.Center => "(main_w-overlay_w)/2:(main_h-overlay_h)/2",
                _ => "main_w-overlay_w-10:main_h-overlay_h-10"
            };
        }

        private async Task RunFFmpegAsync(string args)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = _ffmpegPath,
                Arguments = $"-y {args}", // -y để overwrite
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using var process = new Process { StartInfo = startInfo };
            
            process.ErrorDataReceived += (s, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                {
                    // Parse progress từ FFmpeg output
                    if (e.Data.Contains("time="))
                    {
                        // Parse time để tính progress
                        LogMessage?.Invoke(this, e.Data);
                    }
                }
            };

            process.Start();
            process.BeginErrorReadLine();
            await process.WaitForExitAsync();

            if (process.ExitCode != 0)
            {
                throw new Exception($"FFmpeg exited with code {process.ExitCode}");
            }
        }

        private async Task<string> RunFFprobeAsync(string args)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = _ffprobePath,
                Arguments = args,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };

            using var process = new Process { StartInfo = startInfo };
            process.Start();
            var output = await process.StandardOutput.ReadToEndAsync();
            await process.WaitForExitAsync();

            return output;
        }

        #endregion
    }

    #region Models

    public class VideoMetadata
    {
        public string FilePath { get; set; } = "";
        public TimeSpan Duration { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public double FrameRate { get; set; }
        public string VideoCodec { get; set; } = "";
        public string AudioCodec { get; set; } = "";
        public int Bitrate { get; set; }
        public int SampleRate { get; set; }
        public long FileSize { get; set; }
    }

    public class TextOverlayOptions
    {
        public string Text { get; set; } = "";
        public int FontSize { get; set; } = 24;
        public string FontColor { get; set; } = "white";
        public string? BackgroundColor { get; set; }
        public string? FontFile { get; set; }
        public TextPosition Position { get; set; } = TextPosition.BottomCenter;
        public TimeSpan? StartTime { get; set; }
        public TimeSpan? EndTime { get; set; }
    }

    public enum TextPosition
    {
        TopLeft, TopCenter, TopRight,
        MiddleLeft, MiddleCenter, MiddleRight,
        BottomLeft, BottomCenter, BottomRight
    }

    public class WatermarkOptions
    {
        public WatermarkPosition Position { get; set; } = WatermarkPosition.BottomRight;
        public int Width { get; set; } = 150;
        public double Opacity { get; set; } = 0.8;
    }

    public enum WatermarkPosition
    {
        TopLeft, TopRight, BottomLeft, BottomRight, Center
    }

    public class SubtitleOptions
    {
        public string? FontName { get; set; }
        public int FontSize { get; set; } = 24;
        public string FontColor { get; set; } = "FFFFFF"; // BGR format for ASS
    }

    public class AudioMixOptions
    {
        public double OriginalVolume { get; set; } = 1.0;
        public double BackgroundVolume { get; set; } = 0.3;
    }

    public enum VideoFilter
    {
        Grayscale,
        Sepia,
        Vintage,
        Dramatic,
        Warm,
        Cool,
        HighContrast,
        Blur,
        Sharpen,
        Mirror,
        Reverse
    }

    public enum ExportPreset
    {
        YouTube4K,
        YouTube1080,
        YouTube720,
        TikTok,
        Instagram,
        Facebook,
        FastPreview
    }

    public class ExportSettings
    {
        public int Width { get; set; }
        public int Height { get; set; }
        public string VideoCodec { get; set; } = "libx264";
        public string Preset { get; set; } = "medium";
        public int CRF { get; set; } = 22;
        public string AudioBitrate { get; set; } = "192k";
    }

    #endregion
}
