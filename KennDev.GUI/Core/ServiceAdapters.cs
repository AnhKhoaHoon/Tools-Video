using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using KennDev.VideoTools.Interfaces;
using KennDev.VideoTools.Models;
using KennDev.VideoTools.Services;

namespace KennDev.VideoTools.Core
{
    /// <summary>
    /// Service Adapters - Adapter Pattern
    /// Wrap existing services để implement interfaces mới
    /// SOLID: Open/Closed - Mở rộng functionality mà không sửa code cũ
    /// </summary>
    /// 
    #region Download Service Adapter

    public class DownloadServiceAdapter : IDownloadService
    {
        private readonly DownloadService _service;

        public event EventHandler<string>? LogMessage;
        public event EventHandler<DownloadProgressEventArgs>? ProgressChanged;
        public event EventHandler<DownloadCompletedEventArgs>? DownloadCompleted;

        public DownloadServiceAdapter(DownloadService service)
        {
            _service = service;
            _service.LogMessage += (s, e) => LogMessage?.Invoke(this, e);
            _service.ProgressChanged += (s, e) => ProgressChanged?.Invoke(this, e);
            _service.DownloadCompleted += (s, e) => DownloadCompleted?.Invoke(this, e);
        }

        public string AddToQueue(string url, DownloadOptions options)
        {
            return _service.AddToQueue(url, options);
        }

        public async Task<VideoInfo?> GetVideoInfoAsync(string url)
        {
            return await _service.GetVideoInfoAsync(url);
        }

        public Platform DetectPlatform(string url)
        {
            return _service.DetectPlatform(url);
        }
    }

    #endregion

    #region Bilibili Download Service Adapter

    public class BilibiliDownloadServiceAdapter : IBilibiliDownloadService
    {
        private readonly BilibiliDownloadService _service;

        public event EventHandler<string>? LogMessage;
        public event EventHandler<double>? ProgressChanged;

        public BilibiliDownloadServiceAdapter(BilibiliDownloadService service)
        {
            _service = service;
            _service.LogMessage += (s, e) => LogMessage?.Invoke(this, e);
            _service.ProgressChanged += (s, e) => ProgressChanged?.Invoke(this, e);
        }

        public async Task<BilibiliVideoInfo> GetVideoInfoAsync(string url)
        {
            return await _service.GetVideoInfoAsync(url);
        }

        public async Task DownloadAsync(string url, string savePath, BilibiliDownloadOptions options, CancellationToken cancellationToken = default)
        {
            await _service.DownloadAsync(url, savePath, options, cancellationToken);
        }
    }

    #endregion

    #region Content Hunter Service Adapter

    public class ContentHunterServiceAdapter : IContentHunterService
    {
        private readonly ContentHunterService _service;

        public event EventHandler<string>? LogMessage;

        public ContentHunterServiceAdapter(ContentHunterService service)
        {
            _service = service;
            _service.LogMessage += (s, e) => LogMessage?.Invoke(this, e);
        }

        public async Task<HuntResult> HuntAllPlatformsAsync(string keyword, HuntOptions options)
        {
            return await _service.HuntAllPlatformsAsync(keyword, options);
        }

        public async Task<IEnumerable<string>> GetBilibiliHotKeywordsAsync()
        {
            return await _service.GetBilibiliHotKeywordsAsync();
        }

        public async Task<string> DownloadVideoAsync(HuntedVideo video, string outputPath)
        {
            return await _service.DownloadVideoAsync(video, outputPath);
        }
    }

    #endregion

    #region Video Editor Service Adapter

    public class VideoEditorServiceAdapter : IVideoEditorService
    {
        private readonly VideoEditorService _service;

        public event EventHandler<string>? LogMessage;
        public event EventHandler<double>? ProgressChanged;

        public VideoEditorServiceAdapter(VideoEditorService service)
        {
            _service = service;
            _service.LogMessage += (s, e) => LogMessage?.Invoke(this, e);
            _service.ProgressChanged += (s, e) => ProgressChanged?.Invoke(this, e);
        }

        public async Task<string> TrimVideoAsync(string inputPath, TimeSpan start, TimeSpan end, string? outputPath = null)
        {
            return await _service.TrimVideoAsync(inputPath, start, end, outputPath);
        }

        public async Task<string> ConcatenateVideosAsync(List<string> inputPaths, string outputPath)
        {
            return await _service.ConcatenateVideosAsync(inputPaths, outputPath);
        }

        public async Task<string> ExtractAudioAsync(string videoPath, string? outputPath = null)
        {
            return await _service.ExtractAudioAsync(videoPath, outputPath);
        }

        public async Task<string> AddWatermarkAsync(string inputPath, string watermarkPath, WatermarkOptions options, string? outputPath = null)
        {
            return await _service.AddWatermarkAsync(inputPath, watermarkPath, options, outputPath);
        }
    }

    #endregion

    #region AI Service Adapter

    public class AIServiceAdapter : IAIService
    {
        private readonly AIService _service;

        public event EventHandler<string>? LogMessage;

        public AIServiceAdapter(AIService service)
        {
            _service = service;
            _service.LogMessage += (s, e) => LogMessage?.Invoke(this, e);
        }

        public async Task<string> TextToSpeechAsync(string text, string outputPath, VoiceOptions options)
        {
            return await _service.TextToSpeechAsync(text, outputPath, options);
        }

        public async Task<TranscriptionResult> SpeechToTextAsync(string audioPath, TranscriptionOptions options)
        {
            return await _service.SpeechToTextAsync(audioPath, options);
        }
    }

    #endregion

    #region Auto Review Service Adapter

    public class AutoReviewServiceAdapter : IAutoReviewService
    {
        private readonly AutoReviewService _service;

        public event EventHandler<string>? LogMessage;
        public event EventHandler<AutoReviewProgress>? ProgressChanged;

        public AutoReviewServiceAdapter(AutoReviewService service)
        {
            _service = service;
            _service.LogMessage += (s, e) => LogMessage?.Invoke(this, e);
            _service.ProgressChanged += (s, e) => ProgressChanged?.Invoke(this, e);
        }

        public async Task<AutoReviewResult> CreateAutoReviewAsync(string inputVideo, AutoReviewOptions options)
        {
            return await _service.CreateAutoReviewAsync(inputVideo, options);
        }
    }

    #endregion

    #region Translation Service Adapter

    public class TranslationServiceAdapter : ITranslationService
    {
        private readonly TranslationService _service;

        public event EventHandler<string>? LogMessage;

        public TranslationServiceAdapter(TranslationService service)
        {
            _service = service;
            _service.LogMessage += (s, e) => LogMessage?.Invoke(this, e);
        }

        public async Task<string?> TranslateAsync(string text, string targetLanguage, string? sourceLanguage = null)
        {
            return await _service.TranslateAsync(text, targetLanguage, sourceLanguage ?? "auto");
        }
    }

    #endregion
}
