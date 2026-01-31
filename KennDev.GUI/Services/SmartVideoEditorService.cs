using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace KennDev.VideoTools.Services
{
    /// <summary>
    /// Dịch vụ chỉnh sửa video thông minh (Advanced)
    /// </summary>
    public class SmartVideoEditorService
    {
        private readonly string _ffmpegPath;
        private readonly string _ffprobePath;
        public event EventHandler<string>? LogMessage;
        public event EventHandler<double>? ProgressChanged;

        public SmartVideoEditorService(string basePath)
        {
            _ffmpegPath = Path.Combine(basePath, "ffmpeg", "ffmpeg.exe");
            _ffprobePath = Path.Combine(basePath, "ffmpeg", "ffprobe.exe");
        }

        #region Helpers
        private async Task RunFFmpegAsync(string args)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = _ffmpegPath,
                Arguments = args + " -y", // Always overwrite
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true,
                RedirectStandardOutput = true
            };

            using var process = new Process { StartInfo = startInfo };
            
            process.ErrorDataReceived += (sender, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                {
                    // Simple progress parsing can be added here
                    LogMessage?.Invoke(this, $"[FFmpeg] {e.Data}");
                }
            };

            process.Start();
            process.BeginErrorReadLine();
            await process.WaitForExitAsync();

            if (process.ExitCode != 0)
                throw new Exception($"FFmpeg exited with code {process.ExitCode}");
        }

        private string GenerateOutputPath(string inputPath, string suffix, string extension = ".mp4")
        {
            var dir = Path.GetDirectoryName(inputPath) ?? "";
            var name = Path.GetFileNameWithoutExtension(inputPath);
            return Path.Combine(dir, $"{name}{suffix}{extension}");
        }
        #endregion

        #region Auto Cut Silence (Jump Cut)

        public async Task<string> AutoCutSilenceAsync(string inputPath, double thresholdDb = -30, double minSilenceDuration = 0.5, string? outputPath = null)
        {
            outputPath ??= GenerateOutputPath(inputPath, "_jumpcut");
            LogMessage?.Invoke(this, $"[SmartCut] Đang phân tích khoảng lặng (Threshold: {thresholdDb}dB, Min: {minSilenceDuration}s)...");

            // 1. Detect silence using silencedetect filter
            var silenceInfo = await DetectSilenceAsync(inputPath, thresholdDb, minSilenceDuration);
            
            if (silenceInfo.Count == 0)
            {
                LogMessage?.Invoke(this, "[SmartCut] Không tìm thấy khoảng lặng nào.");
                return inputPath;
            }

            // 2. Build complex filter to skip silence
            // Strategy: We have silence ranges. We need to keep the "non-silence" ranges.
            var videoDuration = await GetDurationAsync(inputPath);
            var keepSegments = GetKeepSegments(silenceInfo, videoDuration);

            LogMessage?.Invoke(this, $"[SmartCut] Tìm thấy {silenceInfo.Count} khoảng lặng. Giữ lại {keepSegments.Count} đoạn hội thoại.");

            // 3. Create the filter complex
            // Use select and aselect filters for trimming to avoid re-encoding if possible? 
            // No, accurate cutting usually requires re-encoding or very precise seeking.
            // For stability, we will use trim/atrim filter complex.

            // Construct filter complex
            // [0:v]trim=start=0:end=10,setpts=PTS-STARTPTS[v0];
            // [0:a]atrim=start=0:end=10,asetpts=PTS-STARTPTS[a0]; ...
            
            // Limit number of segments to process in one go to avoid command line length limits
            // If too many, we might need a file-based concat approach. 
            // For now, let's implement the filter complex approach for up to 50 segments, 
            // or use the concat demuxer approach by extracting simple segments first (slower but safer).
            
            // Safer Approach: Streaming Copy with Concat Demuxer
            // But we need to cut accurately. '-ss' and '-to' with stream copy is frame-accurate only on keyframes.
            // For "Smart Cut" (talking head), re-encoding is preferred for smoothness.

            var filterBuilder = new StringBuilder();
            var mapBuilder = new StringBuilder();

            for (int i = 0; i < keepSegments.Count; i++)
            {
                var seg = keepSegments[i];
                // Video trim
                filterBuilder.Append($"[0:v]trim=start={seg.Start.TotalSeconds}:end={seg.End.TotalSeconds},setpts=PTS-STARTPTS[v{i}];");
                // Audio trim
                filterBuilder.Append($"[0:a]atrim=start={seg.Start.TotalSeconds}:end={seg.End.TotalSeconds},asetpts=PTS-STARTPTS[a{i}];");
                
                mapBuilder.Append($"[v{i}][a{i}]");
            }

            mapBuilder.Append($"concat=n={keepSegments.Count}:v=1:a=1[outv][outa]");

            var complexFilter = filterBuilder.ToString() + mapBuilder.ToString();
            
            // Warning: Huge command line. If segments > 50, this might fail on Windows.
            // Optimization: Write filter complex to script file? (FFmpeg -filter_complex_script)
            
            var scriptFile = Path.Combine(Path.GetTempPath(), $"filter_{Guid.NewGuid()}.txt");
            await File.WriteAllTextAsync(scriptFile, complexFilter);

            LogMessage?.Invoke(this, $"[SmartCut] Đang render video mới...");
            
            var args = $"-i \"{inputPath}\" -filter_complex_script \"{scriptFile}\" -map \"[outv]\" -map \"[outa]\" -c:v libx264 -preset veryfast -c:a aac \"{outputPath}\"";
            await RunFFmpegAsync(args);

            File.Delete(scriptFile);
            LogMessage?.Invoke(this, $"[SmartCut] ✓ Hoàn tất: {outputPath}");
            return outputPath;
        }

        private async Task<List<(TimeSpan Start, TimeSpan End)>> DetectSilenceAsync(string inputPath, double thresholdDb, double duration)
        {
            var silences = new List<(TimeSpan Start, TimeSpan End)>();
            
            var startInfo = new ProcessStartInfo
            {
                FileName = _ffmpegPath,
                Arguments = $"-i \"{inputPath}\" -af silencedetect=noise={thresholdDb}dB:d={duration} -f null -",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true
            };

            using var process = new Process { StartInfo = startInfo };
            var output = new StringBuilder();

            process.ErrorDataReceived += (s, e) => { if (e.Data != null) output.AppendLine(e.Data); };
            process.Start();
            process.BeginErrorReadLine();
            await process.WaitForExitAsync();

            var log = output.ToString();
            // Parse log: [silencedetect @ ...] silence_start: 12.34
            //            [silencedetect @ ...] silence_end: 15.67 | silence_duration: 3.33

            var matches = Regex.Matches(log, @"silence_start: (\d+(\.\d+)?)");
            var ends = Regex.Matches(log, @"silence_end: (\d+(\.\d+)?)");

            for (int i = 0; i < matches.Count; i++)
            {
                if (i < ends.Count)
                {
                    var start = double.Parse(matches[i].Groups[1].Value);
                    var end = double.Parse(ends[i].Groups[1].Value);
                    silences.Add((TimeSpan.FromSeconds(start), TimeSpan.FromSeconds(end)));
                }
            }

            return silences;
        }

        private List<(TimeSpan Start, TimeSpan End)> GetKeepSegments(List<(TimeSpan Start, TimeSpan End)> silences, TimeSpan totalDuration)
        {
            var fileEnd = totalDuration.TotalSeconds;
            var keeps = new List<(TimeSpan, TimeSpan)>();
            double currentPos = 0;

            foreach (var silence in silences)
            {
                // Keep audio before silence
                if (silence.Start.TotalSeconds > currentPos)
                {
                    keeps.Add((TimeSpan.FromSeconds(currentPos), silence.Start));
                }
                currentPos = silence.End.TotalSeconds;
            }

            // Keep remaining audio
            if (currentPos < fileEnd)
            {
                keeps.Add((TimeSpan.FromSeconds(currentPos), TimeSpan.FromSeconds(fileEnd)));
            }
            
            return keeps;
        }

        private async Task<TimeSpan> GetDurationAsync(string inputPath)
        {
            var args = $"-v quiet -print_format json -show_format \"{inputPath}\"";
            var startInfo = new ProcessStartInfo
            {
                FileName = _ffprobePath,
                Arguments = args,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true
            };

            using var process = new Process { StartInfo = startInfo };
            var output = await process.StandardOutput.ReadToEndAsync();
            await process.WaitForExitAsync();

            using var doc = System.Text.Json.JsonDocument.Parse(output);
            var duration = doc.RootElement.GetProperty("format").GetProperty("duration").GetString();
            return TimeSpan.FromSeconds(double.Parse(duration ?? "0"));
        }

        #endregion

        #region Auto Subtitles (Burn-in)

        public async Task<string> BurnSubtitlesAsync(string inputPath, string srtPath, string? outputPath = null)
        {
            outputPath ??= GenerateOutputPath(inputPath, "_subbed");
            LogMessage?.Invoke(this, $"[Subtitles] Đang render cứng phụ đề vào video...");

            // Escape path for filter
            // On Windows, paths like C:\foo need to be C\:\\foo or similar logic for filter args usually.
            // FFmpeg filter path escaping is tricky. Best use forward slashes.
            var srtEscaped = srtPath.Replace("\\", "/").Replace(":", "\\:");

            // Advanced styling: Font, Size, BackColor
            // ForceStyle='Fontname=Arial,FontSize=20,PrimaryColour=&H00FFFFFF,OutlineColour=&H00000000,BackColour=&H80000000,BorderStyle=4'
            var style = "ForceStyle='Fontname=Segoe UI,FontSize=24,PrimaryColour=&H00FFFFFF,OutlineColour=&H00000000,BackColour=&H80000000,BorderStyle=3,Outline=1,Shadow=0,MarginV=30'";

            var args = $"-i \"{inputPath}\" -vf \"subtitles='{srtEscaped}':{style}\" -c:a copy \"{outputPath}\"";
            
            await RunFFmpegAsync(args);
            LogMessage?.Invoke(this, $"[Subtitles] ✓ Hoàn tất: {outputPath}");
            return outputPath;
        }

        #endregion

        #region Effects & Music

        public async Task<string> AddBackgroundMusicAsync(string videoPath, string musicPath, double musicVolume = 0.2, string? outputPath = null)
        {
            outputPath ??= GenerateOutputPath(videoPath, "_music");
            LogMessage?.Invoke(this, $"[Music] Đang thêm nhạc nền (Volume: {musicVolume})...");

            // Mix audio: [1:a]volume=0.2[bq];[0:a][bq]amix=inputs=2:duration=first:dropout_transition=2[a]
            // duration=first: stop music when video ends
            
            var args = $"-i \"{videoPath}\" -i \"{musicPath}\" -filter_complex \"[1:a]volume={musicVolume}[bq];[0:a][bq]amix=inputs=2:duration=first:dropout_transition=2[a]\" -map 0:v -map \"[a]\" -c:v copy -c:a aac \"{outputPath}\"";

            await RunFFmpegAsync(args);
            LogMessage?.Invoke(this, $"[Music] ✓ Hoàn tất: {outputPath}");
            return outputPath;
        }

        public async Task<string> ApplyCinematicFilterAsync(string inputPath, string filterType = "cinematic", string? outputPath = null)
        {
            outputPath ??= GenerateOutputPath(inputPath, $"_{filterType}");
            LogMessage?.Invoke(this, $"[Filter] Đang áp dụng bộ lọc màu: {filterType}...");

            string filter = filterType switch
            {
                "cinematic" => "curves=preset=vintage,eq=saturation=1.2:contrast=1.1",
                "bright" => "eq=brightness=0.05:saturation=1.3",
                "noir" => "hue=s=0,eq=contrast=1.2",
                "teal_orange" => "colorbalance=rs=.3:rm=.3:rh=-.3:bs=-.3:bm=-.3:bh=.3,eq=saturation=1.2",
                _ => "eq=contrast=1.0"
            };

            var args = $"-i \"{inputPath}\" -vf \"{filter}\" -c:a copy \"{outputPath}\"";
            await RunFFmpegAsync(args);
            
            LogMessage?.Invoke(this, $"[Filter] ✓ Hoàn tất: {outputPath}");
            return outputPath;
        }

        #endregion
    }
}
