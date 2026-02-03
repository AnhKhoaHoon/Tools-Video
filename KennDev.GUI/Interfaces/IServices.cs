using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using KennDev.VideoTools.Models;
using KennDev.VideoTools.Services;

namespace KennDev.VideoTools.Interfaces
{
    /// <summary>
    /// Tập hợp interfaces cho các Services
    /// SOLID: Interface Segregation - Các interface tách riêng theo domain
    /// Pattern: Dependency Inversion - ViewModels phụ thuộc vào abstraction
    /// </summary>
    /// 
    #region Download Service Interfaces

    /// <summary>
    /// Interface cho dịch vụ Download chung (YouTube, TikTok, etc.)
    /// </summary>
    public interface IDownloadService
    {
        event EventHandler<string>? LogMessage;
        event EventHandler<DownloadProgressEventArgs>? ProgressChanged;
        event EventHandler<DownloadCompletedEventArgs>? DownloadCompleted;

        string AddToQueue(string url, DownloadOptions options);
        Task<VideoInfo?> GetVideoInfoAsync(string url);
        Platform DetectPlatform(string url);
    }

    /// <summary>
    /// Interface cho Bilibili Download Service
    /// </summary>
    public interface IBilibiliDownloadService
    {
        event EventHandler<string>? LogMessage;
        event EventHandler<double>? ProgressChanged;

        Task<BilibiliVideoInfo> GetVideoInfoAsync(string url);
        Task DownloadAsync(string url, string savePath, BilibiliDownloadOptions options, CancellationToken cancellationToken = default);
    }

    #endregion

    #region Content Hunter Interface

    /// <summary>
    /// Interface cho Content Hunter - Tìm video viral
    /// </summary>
    public interface IContentHunterService
    {
        event EventHandler<string>? LogMessage;

        Task<HuntResult> HuntAllPlatformsAsync(string keyword, HuntOptions options);
        Task<IEnumerable<string>> GetBilibiliHotKeywordsAsync();
        Task<string> DownloadVideoAsync(HuntedVideo video, string outputPath);
    }

    #endregion

    #region Video Editor Interface

    /// <summary>
    /// Interface cho Video Editor Service
    /// </summary>
    public interface IVideoEditorService
    {
        event EventHandler<string>? LogMessage;
        event EventHandler<double>? ProgressChanged;

        Task<string> TrimVideoAsync(string inputPath, TimeSpan start, TimeSpan end, string? outputPath = null);
        Task<string> ConcatenateVideosAsync(List<string> inputPaths, string outputPath);
        Task<string> ExtractAudioAsync(string videoPath, string? outputPath = null);
        Task<string> AddWatermarkAsync(string inputPath, string watermarkPath, WatermarkOptions options, string? outputPath = null);
    }

    #endregion

    #region AI Service Interface

    /// <summary>
    /// Interface cho AI Service
    /// </summary>
    public interface IAIService
    {
        event EventHandler<string>? LogMessage;

        Task<string> TextToSpeechAsync(string text, string outputPath, VoiceOptions options);
        Task<TranscriptionResult> SpeechToTextAsync(string audioPath, TranscriptionOptions options);
    }

    #endregion

    #region Auto Review Interface

    /// <summary>
    /// Interface cho Auto Review Service
    /// </summary>
    public interface IAutoReviewService
    {
        event EventHandler<string>? LogMessage;
        event EventHandler<AutoReviewProgress>? ProgressChanged;

        Task<AutoReviewResult> CreateAutoReviewAsync(string inputVideo, AutoReviewOptions options);
    }

    #endregion

    #region Translation Interface

    /// <summary>
    /// Interface cho Translation Service
    /// </summary>
    public interface ITranslationService
    {
        event EventHandler<string>? LogMessage;

        Task<string?> TranslateAsync(string text, string targetLanguage, string? sourceLanguage = null);
    }

    #endregion
}
