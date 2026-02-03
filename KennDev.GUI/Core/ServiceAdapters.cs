using System;
using System.Threading;
using System.Threading.Tasks;
using KennDev.VideoTools.Interfaces;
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
        public event EventHandler<double>? ProgressChanged;
        public event EventHandler<DownloadCompletedEventArgs>? DownloadCompleted;

        public DownloadServiceAdapter(DownloadService service)
        {
            _service = service;
            
            // Forward events
            _service.LogMessage += (s, e) => LogMessage?.Invoke(this, e);
            _service.ProgressChanged += (s, e) => ProgressChanged?.Invoke(this, e);
            _service.DownloadCompleted += (s, e) => DownloadCompleted?.Invoke(this, 
                new DownloadCompletedEventArgs { FilePath = e ?? "", Success = !string.IsNullOrEmpty(e) });
        }

        public async Task<string?> DownloadAsync(string url, string outputPath, CancellationToken cancellationToken = default)
        {
            return await _service.DownloadVideoAsync(url, outputPath);
        }

        public async Task<string?> DownloadAsync(string url, string outputPath, DownloadServiceOptions options, CancellationToken cancellationToken = default)
        {
            // TODO: Apply options
            return await _service.DownloadVideoAsync(url, outputPath);
        }

        public async Task<VideoInfo?> GetVideoInfoAsync(string url, CancellationToken cancellationToken = default)
        {
            var info = await _service.GetVideoInfoAsync(url);
            if (info == null) return null;

            return new VideoInfo
            {
                Title = info.Title,
                Author = info.Author,
                Duration = TimeSpan.FromSeconds(info.Duration),
                Thumbnail = info.Thumbnail
            };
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

        public async Task<BilibiliVideoInfo?> GetVideoInfoAsync(string url, CancellationToken cancellationToken = default)
        {
            var info = await _service.GetVideoInfoAsync(url);
            if (info == null) return null;

            return new BilibiliVideoInfo
            {
                Bvid = info.Bvid,
                Title = info.Title,
                Author = info.Author,
                Cover = info.Cover,
                Duration = (int)info.Duration,
                Views = info.Views,
                Pages = info.Pages.ConvertAll(p => new BilibiliPageInfo
                {
                    Index = p.Index,
                    Title = p.Title,
                    Duration = (int)p.Duration
                })
            };
        }

        public async Task<string?> DownloadAsync(Models.BilibiliDownloadOptions options, CancellationToken cancellationToken = default)
        {
            return await _service.DownloadAsync(options, cancellationToken);
        }

        public async Task<System.Collections.Generic.IEnumerable<BilibiliVideoInfo>> GetPlaylistAsync(string url, CancellationToken cancellationToken = default)
        {
            var info = await GetVideoInfoAsync(url, cancellationToken);
            return info != null ? new[] { info } : Array.Empty<BilibiliVideoInfo>();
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

        public async Task<Models.HuntResult> HuntAllPlatformsAsync(string keyword, Models.HuntOptions options, CancellationToken cancellationToken = default)
        {
            return await _service.HuntAllPlatformsAsync(keyword, options);
        }

        public async Task<System.Collections.Generic.IEnumerable<string>> GetBilibiliHotKeywordsAsync(CancellationToken cancellationToken = default)
        {
            return await _service.GetBilibiliHotKeywordsAsync();
        }

        public async Task<string> DownloadVideoAsync(Models.HuntedVideo video, string outputPath, CancellationToken cancellationToken = default)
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

        public async Task<string?> TrimVideoAsync(string inputPath, TimeSpan start, TimeSpan end, string outputPath, CancellationToken cancellationToken = default)
        {
            return await _service.TrimVideoAsync(inputPath, start, end, outputPath);
        }

        public async Task<string?> MergeVideosAsync(string[] inputPaths, string outputPath, CancellationToken cancellationToken = default)
        {
            return await _service.MergeVideosAsync(inputPaths, outputPath);
        }

        public async Task<string?> ExtractAudioAsync(string inputPath, string outputPath, string format = "mp3", CancellationToken cancellationToken = default)
        {
            return await _service.ExtractAudioAsync(inputPath, outputPath, format);
        }

        public async Task<string?> CompressVideoAsync(string inputPath, string outputPath, int quality = 23, CancellationToken cancellationToken = default)
        {
            return await _service.CompressVideoAsync(inputPath, outputPath, quality);
        }

        public async Task<string?> AddWatermarkAsync(string inputPath, string watermarkPath, string outputPath, WatermarkPosition position = WatermarkPosition.BottomRight, CancellationToken cancellationToken = default)
        {
            return await _service.AddWatermarkAsync(inputPath, watermarkPath, outputPath, position.ToString());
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

        public async Task<string?> GenerateScriptAsync(string keyword, string style = "normal", CancellationToken cancellationToken = default)
        {
            return await _service.GenerateScriptAsync(keyword, style);
        }

        public async Task<VideoAnalysisResult?> AnalyzeVideoAsync(string videoPath, CancellationToken cancellationToken = default)
        {
            var result = await _service.AnalyzeVideoAsync(videoPath);
            if (result == null) return null;

            return new VideoAnalysisResult
            {
                Summary = result.Summary,
                Tags = result.Tags,
                KeyMoments = result.KeyMoments,
                EngagementScore = result.EngagementScore
            };
        }

        public async Task<string[]> SuggestThumbnailsAsync(string videoPath, CancellationToken cancellationToken = default)
        {
            return await _service.SuggestThumbnailsAsync(videoPath);
        }

        public async Task<string[]> GenerateSEOTagsAsync(string title, string description, CancellationToken cancellationToken = default)
        {
            return await _service.GenerateSEOTagsAsync(title, description);
        }
    }

    #endregion

    #region Auto Review Service Adapter

    public class AutoReviewServiceAdapter : IAutoReviewService
    {
        private readonly AutoReviewService _service;

        public event EventHandler<string>? LogMessage;
        public event EventHandler<double>? ProgressChanged;

        public AutoReviewServiceAdapter(AutoReviewService service)
        {
            _service = service;
            _service.LogMessage += (s, e) => LogMessage?.Invoke(this, e);
            _service.ProgressChanged += (s, e) => ProgressChanged?.Invoke(this, e);
        }

        public async Task StartReviewAsync(AutoReviewOptions options, CancellationToken cancellationToken = default)
        {
            await _service.StartReviewAsync(new Services.AutoReviewOptions
            {
                VideoFolder = options.VideoFolder,
                IntervalSeconds = options.IntervalSeconds,
                AutoLike = options.AutoLike,
                AutoFollow = options.AutoFollow,
                AutoComment = options.AutoComment,
                CommentTemplates = options.CommentTemplates
            }, cancellationToken);
        }

        public void StopReview()
        {
            _service.StopReview();
        }

        public ReviewStatistics GetStatistics()
        {
            var stats = _service.GetStatistics();
            return new ReviewStatistics
            {
                TotalViewed = stats.TotalViewed,
                TotalLiked = stats.TotalLiked,
                TotalFollowed = stats.TotalFollowed,
                TotalCommented = stats.TotalCommented,
                TotalTime = stats.TotalTime
            };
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

        public async Task<string?> TranslateAsync(string text, string fromLanguage, string toLanguage, CancellationToken cancellationToken = default)
        {
            return await _service.TranslateAsync(text, fromLanguage, toLanguage);
        }

        public async Task<string?> TranslateSubtitleAsync(string inputPath, string toLanguage, string outputPath, CancellationToken cancellationToken = default)
        {
            return await _service.TranslateSubtitleAsync(inputPath, toLanguage, outputPath);
        }

        public async Task<string?> DetectLanguageAsync(string text, CancellationToken cancellationToken = default)
        {
            return await _service.DetectLanguageAsync(text);
        }
    }

    #endregion
}
