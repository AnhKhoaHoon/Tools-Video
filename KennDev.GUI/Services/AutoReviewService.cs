using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace KennDev.VideoTools.Services
{
    /// <summary>
    /// Dịch vụ tự động tạo video review phim
    /// Tích hợp: Tìm highlight → Edit → Voice → Sub → Xuất
    /// </summary>
    public class AutoReviewService
    {
        private readonly AIService _aiService;
        private readonly VideoEditorService _videoEditor;
        private readonly string _basePath;

        public event EventHandler<string>? LogMessage;
        public event EventHandler<AutoReviewProgress>? ProgressChanged;

        public AutoReviewService(string basePath)
        {
            _basePath = basePath;
            _aiService = new AIService(basePath);
            _videoEditor = new VideoEditorService(basePath);

            // Forward log messages
            _aiService.LogMessage += (s, e) => LogMessage?.Invoke(this, e);
            _videoEditor.LogMessage += (s, e) => LogMessage?.Invoke(this, e);
        }

        /// <summary>
        /// Tự động tạo video review từ source video
        /// </summary>
        public async Task<AutoReviewResult> CreateAutoReviewAsync(string inputVideo, AutoReviewOptions options)
        {
            var result = new AutoReviewResult
            {
                SourceVideo = inputVideo,
                StartTime = DateTime.Now
            };

            var tempDir = Path.Combine(_basePath, "temp", $"review_{DateTime.Now:yyyyMMdd_HHmmss}");
            Directory.CreateDirectory(tempDir);

            try
            {
                // ═══════════════════════════════════════════════════════════════
                // BƯỚC 1: PHÂN TÍCH VIDEO - Tìm các cảnh hay/kịch tính
                // ═══════════════════════════════════════════════════════════════
                ReportProgress("Phân tích video...", 0, "analyzing");
                LogMessage?.Invoke(this, "═══ BƯỚC 1: Phân tích video ═══");

                var highlights = await _aiService.FindHighlightsAsync(inputVideo, options.HighlightOptions);
                result.Highlights = highlights;

                LogMessage?.Invoke(this, $"✓ Tìm thấy {highlights.Count} điểm hay trong video");

                // ═══════════════════════════════════════════════════════════════
                // BƯỚC 2: CẮT VÀ GHÉP CÁC HIGHLIGHT
                // ═══════════════════════════════════════════════════════════════
                ReportProgress("Cắt ghép highlight...", 20, "cutting");
                LogMessage?.Invoke(this, "═══ BƯỚC 2: Cắt ghép highlight ═══");

                var highlightReel = Path.Combine(tempDir, "highlight_reel.mp4");
                await _videoEditor.CreateHighlightReelAsync(inputVideo, highlights, highlightReel);
                
                result.IntermediateFiles.Add(highlightReel);
                var currentVideo = highlightReel;

                // ═══════════════════════════════════════════════════════════════
                // BƯỚC 3: NHẬN DẠNG GIỌNG NÓI (Speech-to-Text)
                // ═══════════════════════════════════════════════════════════════
                ReportProgress("Nhận dạng giọng nói...", 35, "transcribing");
                LogMessage?.Invoke(this, "═══ BƯỚC 3: Nhận dạng giọng nói ═══");

                // Trích xuất audio
                var audioFile = Path.Combine(tempDir, "audio.mp3");
                await _videoEditor.ExtractAudioAsync(currentVideo, audioFile);

                // Speech-to-text
                var transcription = await _aiService.SpeechToTextAsync(audioFile, new TranscriptionOptions
                {
                    Language = options.SourceLanguage,
                    Model = options.WhisperModel
                });
                
                result.OriginalTranscription = transcription;
                LogMessage?.Invoke(this, $"✓ Nhận dạng xong - Ngôn ngữ: {transcription.DetectedLanguage}");

                // ═══════════════════════════════════════════════════════════════
                // BƯỚC 4: TẠO SCRIPT REVIEW (Tùy chọn: Dùng AI viết lời bình)
                // ═══════════════════════════════════════════════════════════════
                string reviewScript = transcription.FullText; // Default: dùng transcript gốc

                if (options.GenerateReviewScript)
                {
                    ReportProgress("Tạo script review...", 45, "scripting");
                    LogMessage?.Invoke(this, "═══ BƯỚC 4: Tạo script review ═══");

                    // TODO: Gọi AI (GPT/Claude/Ollama) để viết script review
                    // Hiện tại dùng transcript gốc
                    reviewScript = await GenerateReviewScriptAsync(transcription.FullText, options);
                    result.ReviewScript = reviewScript;
                }

                // ═══════════════════════════════════════════════════════════════
                // BƯỚC 5: TẠO VOICE MỚI (Text-to-Speech)
                // ═══════════════════════════════════════════════════════════════
                string voiceFile = audioFile; // Default: giữ audio gốc

                if (options.GenerateNewVoice)
                {
                    ReportProgress("Tạo voice review...", 55, "voicing");
                    LogMessage?.Invoke(this, "═══ BƯỚC 5: Tạo voice review ═══");

                    voiceFile = Path.Combine(tempDir, "review_voice.mp3");
                    await _aiService.TextToSpeechAsync(reviewScript, voiceFile, new VoiceOptions
                    {
                        Voice = options.VoiceName,
                        Language = options.OutputLanguage,
                        SpeedRate = options.VoiceSpeed
                    });
                    
                    result.VoiceFile = voiceFile;
                    LogMessage?.Invoke(this, $"✓ Đã tạo voice: {voiceFile}");
                }

                // ═══════════════════════════════════════════════════════════════
                // BƯỚC 6: THAY THẾ AUDIO (Voice mới)
                // ═══════════════════════════════════════════════════════════════
                if (options.GenerateNewVoice)
                {
                    ReportProgress("Thay audio...", 65, "replacing_audio");
                    LogMessage?.Invoke(this, "═══ BƯỚC 6: Thay audio ═══");

                    var videoWithNewVoice = Path.Combine(tempDir, "video_new_voice.mp4");
                    await _videoEditor.ReplaceAudioAsync(currentVideo, voiceFile, videoWithNewVoice);
                    currentVideo = videoWithNewVoice;
                    result.IntermediateFiles.Add(currentVideo);
                }

                // ═══════════════════════════════════════════════════════════════
                // BƯỚC 7: TẠO PHỤ ĐỀ
                // ═══════════════════════════════════════════════════════════════
                if (options.AddSubtitles)
                {
                    ReportProgress("Tạo phụ đề...", 75, "subtitling");
                    LogMessage?.Invoke(this, "═══ BƯỚC 7: Tạo phụ đề ═══");

                    // Tạo phụ đề từ transcript hoặc script mới
                    var subtitleSource = options.GenerateNewVoice 
                        ? await _aiService.SpeechToTextAsync(voiceFile, new TranscriptionOptions { Model = "base" })
                        : transcription;

                    var srtFile = Path.Combine(tempDir, "subtitles.srt");
                    await _aiService.ExportSrtAsync(subtitleSource, srtFile);
                    result.SubtitleFile = srtFile;

                    // Burn subtitles vào video
                    var videoWithSub = Path.Combine(tempDir, "video_with_sub.mp4");
                    await _videoEditor.BurnSubtitlesAsync(currentVideo, srtFile, new SubtitleOptions
                    {
                        FontSize = options.SubtitleFontSize,
                        FontColor = options.SubtitleColor
                    }, videoWithSub);
                    currentVideo = videoWithSub;
                    result.IntermediateFiles.Add(currentVideo);
                }

                // ═══════════════════════════════════════════════════════════════
                // BƯỚC 8: THÊM WATERMARK/LOGO (Tùy chọn)
                // ═══════════════════════════════════════════════════════════════
                if (!string.IsNullOrEmpty(options.WatermarkPath) && File.Exists(options.WatermarkPath))
                {
                    ReportProgress("Thêm watermark...", 85, "watermarking");
                    LogMessage?.Invoke(this, "═══ BƯỚC 8: Thêm watermark ═══");

                    var videoWithWatermark = Path.Combine(tempDir, "video_watermark.mp4");
                    await _videoEditor.AddWatermarkAsync(currentVideo, options.WatermarkPath, new WatermarkOptions
                    {
                        Position = WatermarkPosition.BottomRight,
                        Width = 120,
                        Opacity = 0.7
                    }, videoWithWatermark);
                    currentVideo = videoWithWatermark;
                }

                // ═══════════════════════════════════════════════════════════════
                // BƯỚC 9: XUẤT VIDEO FINAL
                // ═══════════════════════════════════════════════════════════════
                ReportProgress("Xuất video final...", 90, "exporting");
                LogMessage?.Invoke(this, "═══ BƯỚC 9: Xuất video final ═══");

                var outputPath = options.OutputPath ?? Path.Combine(
                    Path.GetDirectoryName(inputVideo) ?? _basePath,
                    $"{Path.GetFileNameWithoutExtension(inputVideo)}_review.mp4"
                );

                await _videoEditor.ExportWithPresetAsync(currentVideo, options.ExportPreset, outputPath);

                result.OutputVideo = outputPath;
                result.Success = true;
                result.EndTime = DateTime.Now;

                // ═══════════════════════════════════════════════════════════════
                // HOÀN THÀNH
                // ═══════════════════════════════════════════════════════════════
                ReportProgress("Hoàn thành!", 100, "completed");
                LogMessage?.Invoke(this, $"═══ HOÀN THÀNH ═══");
                LogMessage?.Invoke(this, $"✓ Video review: {result.OutputVideo}");
                LogMessage?.Invoke(this, $"✓ Thời gian: {(result.EndTime - result.StartTime):mm\\:ss}");

                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
                LogMessage?.Invoke(this, $"✗ Lỗi: {ex.Message}");
                throw;
            }
            finally
            {
                // Dọn dẹp temp files nếu cần
                if (options.CleanupTempFiles && Directory.Exists(tempDir))
                {
                    try { Directory.Delete(tempDir, true); } catch { }
                }
            }
        }

        /// <summary>
        /// Tạo script review từ transcript (có thể tích hợp AI)
        /// </summary>
        private async Task<string> GenerateReviewScriptAsync(string originalTranscript, AutoReviewOptions options)
        {
            // TODO: Tích hợp với AI API (GPT-4, Claude, Ollama, etc.)
            // Prompt: "Viết lời bình review phim từ nội dung sau: {originalTranscript}"
            
            // Hiện tại trả về transcript gốc, có thể mở rộng sau
            LogMessage?.Invoke(this, "[Script] Đang sử dụng transcript gốc (tích hợp AI trong phiên bản sau)");
            
            await Task.Delay(100); // Placeholder
            return originalTranscript;
        }

        private void ReportProgress(string message, int percent, string stage)
        {
            ProgressChanged?.Invoke(this, new AutoReviewProgress
            {
                Message = message,
                Percent = percent,
                Stage = stage
            });
        }

        #region Quick Actions

        /// <summary>
        /// Tạo nhanh video highlight (chỉ cắt ghép, không voice/sub)
        /// </summary>
        public async Task<string> QuickHighlightAsync(string inputVideo, string outputPath)
        {
            var highlights = await _aiService.FindHighlightsAsync(inputVideo, new HighlightOptions
            {
                MaxHighlights = 5,
                MinDuration = 5,
                MaxDuration = 30
            });

            return await _videoEditor.CreateHighlightReelAsync(inputVideo, highlights, outputPath);
        }

        /// <summary>
        /// Tạo nhanh phụ đề cho video
        /// </summary>
        public async Task<string> QuickSubtitleAsync(string inputVideo, string? language = null)
        {
            var audioPath = await _videoEditor.ExtractAudioAsync(inputVideo);
            var transcription = await _aiService.SpeechToTextAsync(audioPath, new TranscriptionOptions
            {
                Language = language
            });

            var srtPath = Path.ChangeExtension(inputVideo, ".srt");
            await _aiService.ExportSrtAsync(transcription, srtPath);

            // Cleanup audio temp
            if (File.Exists(audioPath)) File.Delete(audioPath);

            return srtPath;
        }

        /// <summary>
        /// Đọc text thành voice và lưu file
        /// </summary>
        public async Task<string> QuickVoiceAsync(string text, string outputPath, string language = "vi")
        {
            return await _aiService.TextToSpeechAsync(text, outputPath, new VoiceOptions
            {
                Language = language
            });
        }

        #endregion
    }

    #region Models

    public class AutoReviewOptions
    {
        // Input/Output
        public string? OutputPath { get; set; }
        public string SourceLanguage { get; set; } = ""; // Auto detect
        public string OutputLanguage { get; set; } = "vi";

        // Highlight detection
        public HighlightOptions HighlightOptions { get; set; } = new HighlightOptions
        {
            MaxHighlights = 10,
            MinDuration = 5,
            MaxDuration = 45
        };

        // Speech/Voice
        public string WhisperModel { get; set; } = "base"; // tiny, base, small, medium, large
        public bool GenerateReviewScript { get; set; } = false; // Dùng AI viết script
        public bool GenerateNewVoice { get; set; } = false; // Tạo voice mới
        public string? VoiceName { get; set; } // e.g., "vi-VN-HoaiMyNeural"
        public int VoiceSpeed { get; set; } = 0; // -50 to +100

        // Subtitles
        public bool AddSubtitles { get; set; } = true;
        public int SubtitleFontSize { get; set; } = 22;
        public string SubtitleColor { get; set; } = "FFFFFF";

        // Watermark
        public string? WatermarkPath { get; set; }

        // Export
        public ExportPreset ExportPreset { get; set; } = ExportPreset.YouTube1080;

        // Cleanup
        public bool CleanupTempFiles { get; set; } = true;
    }

    public class AutoReviewResult
    {
        public string SourceVideo { get; set; } = "";
        public string OutputVideo { get; set; } = "";
        public List<HighlightInfo> Highlights { get; set; } = new();
        public TranscriptionResult? OriginalTranscription { get; set; }
        public string? ReviewScript { get; set; }
        public string? VoiceFile { get; set; }
        public string? SubtitleFile { get; set; }
        public List<string> IntermediateFiles { get; set; } = new();
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
    }

    public class AutoReviewProgress
    {
        public string Message { get; set; } = "";
        public int Percent { get; set; }
        public string Stage { get; set; } = "";
    }

    #endregion
}
