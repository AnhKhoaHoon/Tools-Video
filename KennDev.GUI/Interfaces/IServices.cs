using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using KennDev.VideoTools.Services;

namespace KennDev.VideoTools.Interfaces
{
    /// <summary>
    /// Interface cho Download Service
    /// SOLID: Interface Segregation - Chỉ chứa các method liên quan download
    /// </summary>
    public interface IDownloadService
    {
        event EventHandler<string>? LogMessage;
        event EventHandler<DownloadProgressEventArgs>? ProgressChanged;
        event EventHandler<DownloadCompletedEventArgs>? DownloadCompleted;

        Task<string?> DownloadAsync(string url, string outputPath, CancellationToken cancellationToken = default);
        Task<string?> DownloadAsync(string url, string outputPath, DownloadOptions options, CancellationToken cancellationToken = default);
        Task<VideoInfo?> GetVideoInfoAsync(string url, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Interface cho Bilibili Download Service
    /// </summary>
    public interface IBilibiliDownloadService
    {
        event EventHandler<string>? LogMessage;
        event EventHandler<double>? ProgressChanged;

        Task<BilibiliInfo?> GetVideoInfoAsync(string url, CancellationToken cancellationToken = default);
        Task<string?> DownloadAsync(Models.BilibiliDownloadOptions options, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Interface cho Content Hunter Service
    /// </summary>
    public interface IContentHunterService
    {
        event EventHandler<string>? LogMessage;

        Task<HuntResult> HuntAllPlatformsAsync(string keyword, HuntOptions options, CancellationToken cancellationToken = default);
        Task<IEnumerable<string>> GetBilibiliHotKeywordsAsync(CancellationToken cancellationToken = default);
        Task<string> DownloadVideoAsync(HuntedVideo video, string outputPath, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Interface cho Video Editor Service
    /// </summary>
    public interface IVideoEditorService
    {
        event EventHandler<string>? LogMessage;
        event EventHandler<double>? ProgressChanged;

        Task<string?> TrimVideoAsync(string inputPath, TimeSpan start, TimeSpan end, string outputPath, CancellationToken cancellationToken = default);
        Task<string?> MergeVideosAsync(string[] inputPaths, string outputPath, CancellationToken cancellationToken = default);
        Task<string?> ExtractAudioAsync(string inputPath, string outputPath, string format = "mp3", CancellationToken cancellationToken = default);
        Task<string?> CompressVideoAsync(string inputPath, string outputPath, int quality = 23, CancellationToken cancellationToken = default);
        Task<string?> AddWatermarkAsync(string inputPath, string watermarkPath, string outputPath, string position = "BottomRight", CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Interface cho AI Service
    /// </summary>
    public interface IAIService
    {
        event EventHandler<string>? LogMessage;

        Task<string?> GenerateScriptAsync(string keyword, string style = "normal", CancellationToken cancellationToken = default);
        Task<string[]> GenerateSEOTagsAsync(string title, string description, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Interface cho Auto Review Service
    /// </summary>
    public interface IAutoReviewService
    {
        event EventHandler<string>? LogMessage;
        event EventHandler<AutoReviewProgress>? ProgressChanged;

        Task StartReviewAsync(AutoReviewOptions options, CancellationToken cancellationToken = default);
        void StopReview();
        AutoReviewStats GetStatistics();
    }

    /// <summary>
    /// Interface cho Translation Service
    /// </summary>
    public interface ITranslationService
    {
        event EventHandler<string>? LogMessage;

        Task<string?> TranslateAsync(string text, string fromLanguage, string toLanguage, CancellationToken cancellationToken = default);
        Task<string?> TranslateSubtitleAsync(string inputPath, string toLanguage, string outputPath, CancellationToken cancellationToken = default);
        Task<string?> DetectLanguageAsync(string text, CancellationToken cancellationToken = default);
    }
}
