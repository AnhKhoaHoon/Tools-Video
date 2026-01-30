using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace KennDev.VideoTools.Services
{
    /// <summary>
    /// Dịch vụ AI tích hợp - Text-to-Speech, Speech-to-Text, Scene Detection
    /// </summary>
    public class AIService
    {
        private readonly string _basePath;
        private readonly string _whisperPath;
        private readonly string _pythonPath;

        public event EventHandler<string>? LogMessage;

        public AIService(string basePath)
        {
            _basePath = basePath;
            _whisperPath = Path.Combine(basePath, "tools", "whisper");
            _pythonPath = "python"; // Sử dụng Python từ PATH
        }

        #region Text-to-Speech (Edge TTS - Miễn phí)

        /// <summary>
        /// Tạo voice từ text sử dụng Edge TTS (Miễn phí, chất lượng cao)
        /// Hỗ trợ tiếng Việt tốt!
        /// </summary>
        public async Task<string> TextToSpeechAsync(string text, string outputPath, VoiceOptions options)
        {
            LogMessage?.Invoke(this, $"[TTS] Đang tạo voice: {text.Substring(0, Math.Min(50, text.Length))}...");

            // Sử dụng edge-tts (cần cài đặt: pip install edge-tts)
            var voice = options.Voice ?? GetDefaultVoice(options.Language);
            var rate = options.SpeedRate > 0 ? $"+{options.SpeedRate}%" : $"{options.SpeedRate}%";
            var pitch = options.Pitch > 0 ? $"+{options.Pitch}Hz" : $"{options.Pitch}Hz";

            var pythonCode = $@"
import edge_tts
import asyncio

async def main():
    communicate = edge_tts.Communicate(
        text='''{text.Replace("'", "\\'")}''',
        voice='{voice}',
        rate='{rate}',
        pitch='{pitch}'
    )
    await communicate.save(r'{outputPath}')
    
asyncio.run(main())
";

            var tempScript = Path.Combine(Path.GetTempPath(), $"tts_{Guid.NewGuid():N}.py");
            await File.WriteAllTextAsync(tempScript, pythonCode);

            try
            {
                var result = await RunPythonAsync(tempScript);
                if (File.Exists(outputPath))
                {
                    LogMessage?.Invoke(this, $"[TTS] ✓ Đã tạo voice: {outputPath}");
                    return outputPath;
                }
                throw new Exception($"Không tạo được file audio: {result}");
            }
            finally
            {
                if (File.Exists(tempScript))
                    File.Delete(tempScript);
            }
        }

        /// <summary>
        /// Lấy danh sách voices hỗ trợ
        /// </summary>
        public async Task<List<VoiceInfo>> GetAvailableVoicesAsync(string? language = null)
        {
            var voices = new List<VoiceInfo>();

            // Vietnamese voices
            voices.AddRange(new[]
            {
                new VoiceInfo { Name = "vi-VN-HoaiMyNeural", Language = "vi-VN", Gender = "Female", Description = "Tiếng Việt - Hoài My (Nữ)" },
                new VoiceInfo { Name = "vi-VN-NamMinhNeural", Language = "vi-VN", Gender = "Male", Description = "Tiếng Việt - Nam Minh (Nam)" },
            });

            // English voices
            voices.AddRange(new[]
            {
                new VoiceInfo { Name = "en-US-JennyNeural", Language = "en-US", Gender = "Female", Description = "English US - Jenny (Female)" },
                new VoiceInfo { Name = "en-US-GuyNeural", Language = "en-US", Gender = "Male", Description = "English US - Guy (Male)" },
                new VoiceInfo { Name = "en-GB-SoniaNeural", Language = "en-GB", Gender = "Female", Description = "English UK - Sonia (Female)" },
            });

            // Chinese voices
            voices.AddRange(new[]
            {
                new VoiceInfo { Name = "zh-CN-XiaoxiaoNeural", Language = "zh-CN", Gender = "Female", Description = "中文 - 晓晓 (女)" },
                new VoiceInfo { Name = "zh-CN-YunxiNeural", Language = "zh-CN", Gender = "Male", Description = "中文 - 云希 (男)" },
            });

            // Japanese voices
            voices.AddRange(new[]
            {
                new VoiceInfo { Name = "ja-JP-NanamiNeural", Language = "ja-JP", Gender = "Female", Description = "日本語 - 七海 (女)" },
                new VoiceInfo { Name = "ja-JP-KeitaNeural", Language = "ja-JP", Gender = "Male", Description = "日本語 - 圭太 (男)" },
            });

            // Korean voices
            voices.AddRange(new[]
            {
                new VoiceInfo { Name = "ko-KR-SunHiNeural", Language = "ko-KR", Gender = "Female", Description = "한국어 - 선히 (여)" },
                new VoiceInfo { Name = "ko-KR-InJoonNeural", Language = "ko-KR", Gender = "Male", Description = "한국어 - 인준 (남)" },
            });

            if (language != null)
            {
                voices = voices.FindAll(v => v.Language.StartsWith(language, StringComparison.OrdinalIgnoreCase));
            }

            return voices;
        }

        private string GetDefaultVoice(string? language)
        {
            return language?.ToLower() switch
            {
                "vi" or "vi-vn" => "vi-VN-HoaiMyNeural",
                "en" or "en-us" => "en-US-JennyNeural",
                "zh" or "zh-cn" => "zh-CN-XiaoxiaoNeural",
                "ja" or "ja-jp" => "ja-JP-NanamiNeural",
                "ko" or "ko-kr" => "ko-KR-SunHiNeural",
                _ => "vi-VN-HoaiMyNeural"
            };
        }

        #endregion

        #region Speech-to-Text (Whisper - Miễn phí)

        /// <summary>
        /// Chuyển audio/video thành text sử dụng Whisper
        /// </summary>
        public async Task<TranscriptionResult> SpeechToTextAsync(string audioPath, TranscriptionOptions options)
        {
            LogMessage?.Invoke(this, $"[STT] Đang nhận dạng giọng nói: {Path.GetFileName(audioPath)}");

            var outputDir = Path.GetDirectoryName(audioPath) ?? Path.GetTempPath();
            var model = options.Model ?? "base"; // tiny, base, small, medium, large

            var pythonCode = $@"
import whisper
import json

model = whisper.load_model('{model}')
result = model.transcribe(r'{audioPath}', language='{options.Language ?? ""}' or None)

# Output JSON
output = {{
    'text': result['text'],
    'segments': [{{
        'start': seg['start'],
        'end': seg['end'],
        'text': seg['text']
    }} for seg in result['segments']],
    'language': result.get('language', 'unknown')
}}
print(json.dumps(output, ensure_ascii=False))
";

            var tempScript = Path.Combine(Path.GetTempPath(), $"stt_{Guid.NewGuid():N}.py");
            await File.WriteAllTextAsync(tempScript, pythonCode);

            try
            {
                var result = await RunPythonAsync(tempScript);
                var json = JsonDocument.Parse(result);
                var root = json.RootElement;

                var transcription = new TranscriptionResult
                {
                    FullText = root.GetProperty("text").GetString() ?? "",
                    DetectedLanguage = root.GetProperty("language").GetString() ?? "unknown"
                };

                foreach (var seg in root.GetProperty("segments").EnumerateArray())
                {
                    transcription.Segments.Add(new TranscriptionSegment
                    {
                        Start = TimeSpan.FromSeconds(seg.GetProperty("start").GetDouble()),
                        End = TimeSpan.FromSeconds(seg.GetProperty("end").GetDouble()),
                        Text = seg.GetProperty("text").GetString() ?? ""
                    });
                }

                LogMessage?.Invoke(this, $"[STT] ✓ Đã nhận dạng xong, ngôn ngữ: {transcription.DetectedLanguage}");
                return transcription;
            }
            finally
            {
                if (File.Exists(tempScript))
                    File.Delete(tempScript);
            }
        }

        /// <summary>
        /// Xuất phụ đề SRT từ kết quả nhận dạng
        /// </summary>
        public async Task<string> ExportSrtAsync(TranscriptionResult transcription, string outputPath)
        {
            var srt = new System.Text.StringBuilder();
            int index = 1;

            foreach (var segment in transcription.Segments)
            {
                srt.AppendLine(index.ToString());
                srt.AppendLine($"{FormatSrtTime(segment.Start)} --> {FormatSrtTime(segment.End)}");
                srt.AppendLine(segment.Text.Trim());
                srt.AppendLine();
                index++;
            }

            await File.WriteAllTextAsync(outputPath, srt.ToString());
            return outputPath;
        }

        private string FormatSrtTime(TimeSpan time)
        {
            return $"{time.Hours:D2}:{time.Minutes:D2}:{time.Seconds:D2},{time.Milliseconds:D3}";
        }

        #endregion

        #region Scene Detection (PySceneDetect)

        /// <summary>
        /// Phát hiện các cảnh trong video
        /// </summary>
        public async Task<List<SceneInfo>> DetectScenesAsync(string videoPath, SceneDetectionOptions? options = null)
        {
            LogMessage?.Invoke(this, $"[Scene] Đang phân tích video: {Path.GetFileName(videoPath)}");

            options ??= new SceneDetectionOptions();

            var pythonCode = $@"
from scenedetect import detect, ContentDetector, AdaptiveDetector
import json

# Sử dụng ContentDetector để phát hiện thay đổi nội dung
scene_list = detect(r'{videoPath}', ContentDetector(threshold={options.Threshold}))

scenes = []
for i, scene in enumerate(scene_list):
    start, end = scene
    scenes.append({{
        'index': i + 1,
        'start_time': start.get_seconds(),
        'end_time': end.get_seconds(),
        'start_frame': start.get_frames(),
        'end_frame': end.get_frames(),
        'duration': (end - start).get_seconds()
    }})

print(json.dumps(scenes))
";

            var tempScript = Path.Combine(Path.GetTempPath(), $"scene_{Guid.NewGuid():N}.py");
            await File.WriteAllTextAsync(tempScript, pythonCode);

            try
            {
                var result = await RunPythonAsync(tempScript);
                var json = JsonDocument.Parse(result);
                var scenes = new List<SceneInfo>();

                foreach (var scene in json.RootElement.EnumerateArray())
                {
                    scenes.Add(new SceneInfo
                    {
                        Index = scene.GetProperty("index").GetInt32(),
                        StartTime = TimeSpan.FromSeconds(scene.GetProperty("start_time").GetDouble()),
                        EndTime = TimeSpan.FromSeconds(scene.GetProperty("end_time").GetDouble()),
                        StartFrame = scene.GetProperty("start_frame").GetInt32(),
                        EndFrame = scene.GetProperty("end_frame").GetInt32(),
                        Duration = TimeSpan.FromSeconds(scene.GetProperty("duration").GetDouble())
                    });
                }

                LogMessage?.Invoke(this, $"[Scene] ✓ Phát hiện {scenes.Count} cảnh");
                return scenes;
            }
            finally
            {
                if (File.Exists(tempScript))
                    File.Delete(tempScript);
            }
        }

        #endregion

        #region Highlight Detection (Tìm cảnh hay/kịch tính)

        /// <summary>
        /// Tìm các đoạn highlight trong video (cảnh kịch tính, thay đổi nhiều)
        /// </summary>
        public async Task<List<HighlightInfo>> FindHighlightsAsync(string videoPath, HighlightOptions? options = null)
        {
            LogMessage?.Invoke(this, $"[Highlight] Đang tìm điểm hay trong video...");

            options ??= new HighlightOptions();

            var pythonCode = $@"
import cv2
import numpy as np
import json
from collections import deque

cap = cv2.VideoCapture(r'{videoPath}')
fps = cap.get(cv2.CAP_PROP_FPS)
total_frames = int(cap.get(cv2.CAP_PROP_FRAME_COUNT))

# Phân tích mức độ thay đổi giữa các frame
frame_diffs = []
prev_frame = None
frame_idx = 0

while True:
    ret, frame = cap.read()
    if not ret:
        break
    
    # Resize để tăng tốc
    frame = cv2.resize(frame, (320, 180))
    gray = cv2.cvtColor(frame, cv2.COLOR_BGR2GRAY)
    
    if prev_frame is not None:
        diff = cv2.absdiff(prev_frame, gray)
        diff_score = np.mean(diff)
        frame_diffs.append((frame_idx, diff_score))
    
    prev_frame = gray
    frame_idx += 1

cap.release()

# Tìm các đoạn có nhiều thay đổi (action scenes)
highlights = []
window_size = int(fps * {options.WindowSeconds})  # Cửa sổ phân tích
threshold = np.percentile([d[1] for d in frame_diffs], {options.PercentileThreshold})

i = 0
while i < len(frame_diffs):
    if frame_diffs[i][1] > threshold:
        # Tìm điểm bắt đầu và kết thúc của highlight
        start_idx = max(0, i - int(fps * 2))  # 2 giây trước
        end_idx = i
        
        # Mở rộng highlight nếu vẫn còn action
        while end_idx < len(frame_diffs) and frame_diffs[end_idx][1] > threshold * 0.7:
            end_idx += 1
        
        end_idx = min(end_idx + int(fps * 2), len(frame_diffs) - 1)  # 2 giây sau
        
        # Tính score trung bình
        avg_score = np.mean([frame_diffs[j][1] for j in range(start_idx, end_idx)])
        
        start_time = frame_diffs[start_idx][0] / fps
        end_time = frame_diffs[end_idx][0] / fps
        duration = end_time - start_time
        
        if duration >= {options.MinDuration} and duration <= {options.MaxDuration}:
            highlights.append({{
                'start_time': start_time,
                'end_time': end_time,
                'duration': duration,
                'score': float(avg_score),
                'type': 'action'
            }})
        
        i = end_idx + 1
    else:
        i += 1

# Sắp xếp theo score giảm dần và lấy top highlights
highlights = sorted(highlights, key=lambda x: x['score'], reverse=True)[:{options.MaxHighlights}]
highlights = sorted(highlights, key=lambda x: x['start_time'])

print(json.dumps(highlights))
";

            var tempScript = Path.Combine(Path.GetTempPath(), $"highlight_{Guid.NewGuid():N}.py");
            await File.WriteAllTextAsync(tempScript, pythonCode);

            try
            {
                var result = await RunPythonAsync(tempScript);
                var json = JsonDocument.Parse(result);
                var highlights = new List<HighlightInfo>();

                foreach (var h in json.RootElement.EnumerateArray())
                {
                    highlights.Add(new HighlightInfo
                    {
                        StartTime = TimeSpan.FromSeconds(h.GetProperty("start_time").GetDouble()),
                        EndTime = TimeSpan.FromSeconds(h.GetProperty("end_time").GetDouble()),
                        Duration = TimeSpan.FromSeconds(h.GetProperty("duration").GetDouble()),
                        Score = h.GetProperty("score").GetDouble(),
                        Type = h.GetProperty("type").GetString() ?? "unknown"
                    });
                }

                LogMessage?.Invoke(this, $"[Highlight] ✓ Tìm thấy {highlights.Count} điểm hay");
                return highlights;
            }
            finally
            {
                if (File.Exists(tempScript))
                    File.Delete(tempScript);
            }
        }

        #endregion

        #region Helper Methods

        private async Task<string> RunPythonAsync(string scriptPath, int timeoutSeconds = 300)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = _pythonPath,
                Arguments = $"\"{scriptPath}\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using var process = new Process { StartInfo = startInfo };
            process.Start();

            var outputTask = process.StandardOutput.ReadToEndAsync();
            var errorTask = process.StandardError.ReadToEndAsync();

            var completed = process.WaitForExit(timeoutSeconds * 1000);
            if (!completed)
            {
                process.Kill();
                throw new TimeoutException($"Python script timed out after {timeoutSeconds} seconds");
            }

            var error = await errorTask;
            if (process.ExitCode != 0 && !string.IsNullOrEmpty(error))
            {
                throw new Exception($"Python error: {error}");
            }

            return await outputTask;
        }

        /// <summary>
        /// Kiểm tra và cài đặt các thư viện Python cần thiết
        /// </summary>
        public async Task<bool> CheckAndInstallDependenciesAsync()
        {
            LogMessage?.Invoke(this, "[Setup] Đang kiểm tra thư viện Python...");

            var packages = new[]
            {
                "edge-tts",          // Text-to-Speech
                "openai-whisper",    // Speech-to-Text
                "scenedetect[opencv]", // Scene Detection
                "opencv-python",     // Video processing
                "numpy"              // Math operations
            };

            foreach (var package in packages)
            {
                LogMessage?.Invoke(this, $"[Setup] Cài đặt {package}...");
                
                var startInfo = new ProcessStartInfo
                {
                    FileName = "pip",
                    Arguments = $"install {package}",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using var process = new Process { StartInfo = startInfo };
                process.Start();
                await process.WaitForExitAsync();
            }

            LogMessage?.Invoke(this, "[Setup] ✓ Đã cài đặt xong các thư viện AI");
            return true;
        }

        #endregion
    }

    #region Models

    public class VoiceOptions
    {
        public string? Voice { get; set; }
        public string Language { get; set; } = "vi";
        public int SpeedRate { get; set; } = 0; // -50 to +100
        public int Pitch { get; set; } = 0; // -50 to +50 Hz
    }

    public class VoiceInfo
    {
        public string Name { get; set; } = "";
        public string Language { get; set; } = "";
        public string Gender { get; set; } = "";
        public string Description { get; set; } = "";
    }

    public class TranscriptionOptions
    {
        public string? Language { get; set; } // null = auto detect
        public string Model { get; set; } = "base"; // tiny, base, small, medium, large
        public bool Translate { get; set; } // Dịch sang tiếng Anh
    }

    public class TranscriptionResult
    {
        public string FullText { get; set; } = "";
        public string DetectedLanguage { get; set; } = "";
        public List<TranscriptionSegment> Segments { get; set; } = new();
    }

    public class TranscriptionSegment
    {
        public TimeSpan Start { get; set; }
        public TimeSpan End { get; set; }
        public string Text { get; set; } = "";
    }

    public class SceneDetectionOptions
    {
        public double Threshold { get; set; } = 27.0; // Ngưỡng phát hiện thay đổi
    }

    public class SceneInfo
    {
        public int Index { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public int StartFrame { get; set; }
        public int EndFrame { get; set; }
        public TimeSpan Duration { get; set; }
    }

    public class HighlightOptions
    {
        public double WindowSeconds { get; set; } = 3.0;
        public double PercentileThreshold { get; set; } = 85; // Top 15% thay đổi
        public double MinDuration { get; set; } = 3.0; // Tối thiểu 3 giây
        public double MaxDuration { get; set; } = 60.0; // Tối đa 60 giây
        public int MaxHighlights { get; set; } = 10;
    }

    public class HighlightInfo
    {
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public TimeSpan Duration { get; set; }
        public double Score { get; set; }
        public string Type { get; set; } = ""; // action, emotion, speech
    }

    #endregion
}
