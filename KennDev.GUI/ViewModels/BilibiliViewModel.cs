using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using KennDev.VideoTools.Core;
using KennDev.VideoTools.Core.DI;
using KennDev.VideoTools.Core.Mediator;
using KennDev.VideoTools.Interfaces;
using KennDev.VideoTools.Models;

namespace KennDev.VideoTools.ViewModels
{
    /// <summary>
    /// ViewModel cho Bilibili Download Tab
    /// </summary>
    public class BilibiliViewModel : ViewModelBase, IDisposable
    {
        private readonly IBilibiliDownloadService _bilibiliService;
        private readonly IMediator _mediator;
        private readonly AppConfiguration _config;
        private CancellationTokenSource? _cancellationTokenSource;

        #region Properties

        private string _url = "";
        public string Url
        {
            get => _url;
            set => SetProperty(ref _url, value);
        }

        private string _statusText = "Dán link Bilibili để tải...";
        public string StatusText
        {
            get => _statusText;
            set => SetProperty(ref _statusText, value);
        }

        private double _progress;
        public double Progress
        {
            get => _progress;
            set => SetProperty(ref _progress, value);
        }

        private string _progressText = "0%";
        public string ProgressText
        {
            get => _progressText;
            set => SetProperty(ref _progressText, value);
        }

        private bool _isDownloading;
        public bool IsDownloading
        {
            get => _isDownloading;
            set
            {
                if (SetProperty(ref _isDownloading, value))
                {
                    DownloadCommand?.RaiseCanExecuteChanged();
                    CancelCommand?.RaiseCanExecuteChanged();
                }
            }
        }

        private BilibiliVideoInfo? _currentVideoInfo;
        public BilibiliVideoInfo? CurrentVideoInfo
        {
            get => _currentVideoInfo;
            set => SetProperty(ref _currentVideoInfo, value);
        }

        // Download Options
        private string _selectedQuality = "Auto";
        public string SelectedQuality
        {
            get => _selectedQuality;
            set => SetProperty(ref _selectedQuality, value);
        }

        private string _selectedCodec = "AVC";
        public string SelectedCodec
        {
            get => _selectedCodec;
            set => SetProperty(ref _selectedCodec, value);
        }

        private bool _downloadDanmaku = true;
        public bool DownloadDanmaku
        {
            get => _downloadDanmaku;
            set => SetProperty(ref _downloadDanmaku, value);
        }

        private bool _downloadSubtitle = true;
        public bool DownloadSubtitle
        {
            get => _downloadSubtitle;
            set => SetProperty(ref _downloadSubtitle, value);
        }

        private bool _downloadCover = true;
        public bool DownloadCover
        {
            get => _downloadCover;
            set => SetProperty(ref _downloadCover, value);
        }

        private bool _downloadAll;
        public bool DownloadAll
        {
            get => _downloadAll;
            set => SetProperty(ref _downloadAll, value);
        }

        public ObservableCollection<BilibiliPageInfo> VideoPages { get; } = new();
        public ObservableCollection<string> DownloadLogs { get; } = new();

        public ObservableCollection<string> QualityOptions { get; } = new()
        {
            "Auto", "4K", "1080P 60fps", "1080P", "720P", "480P", "360P"
        };

        public ObservableCollection<string> CodecOptions { get; } = new()
        {
            "AVC", "HEVC", "AV1"
        };

        #endregion

        #region Commands

        public AsyncRelayCommand GetInfoCommand { get; }
        public AsyncRelayCommand DownloadCommand { get; }
        public RelayCommand CancelCommand { get; }
        public RelayCommand ClearLogsCommand { get; }

        #endregion

        public BilibiliViewModel()
        {
            _bilibiliService = ServiceLocator.Current.Resolve<IBilibiliDownloadService>();
            _mediator = ServiceLocator.Current.Resolve<IMediator>();
            _config = ServiceLocator.Current.Resolve<AppConfiguration>();

            // Wire up service events
            _bilibiliService.LogMessage += (s, msg) =>
                Application.Current.Dispatcher.Invoke(() =>
                {
                    DownloadLogs.Insert(0, $"[{DateTime.Now:HH:mm:ss}] {msg}");
                    StatusText = msg;
                    // Keep only last 100 logs
                    while (DownloadLogs.Count > 100) DownloadLogs.RemoveAt(DownloadLogs.Count - 1);
                });

            _bilibiliService.ProgressChanged += (s, p) =>
                Application.Current.Dispatcher.Invoke(() =>
                {
                    Progress = p;
                    ProgressText = $"{p:F1}%";
                });

            // Initialize commands
            GetInfoCommand = new AsyncRelayCommand(ExecuteGetInfoAsync, () => !string.IsNullOrWhiteSpace(Url));
            DownloadCommand = new AsyncRelayCommand(ExecuteDownloadAsync, () => !string.IsNullOrWhiteSpace(Url) && !IsDownloading);
            CancelCommand = new RelayCommand(_ => ExecuteCancel(), _ => IsDownloading);
            ClearLogsCommand = new RelayCommand(_ => DownloadLogs.Clear());
        }

        #region Command Implementations

        private async Task ExecuteGetInfoAsync()
        {
            try
            {
                StatusText = "🔍 Đang lấy thông tin video Bilibili...";
                var info = await _bilibiliService.GetVideoInfoAsync(Url);

                if (info != null)
                {
                    CurrentVideoInfo = info;
                    VideoPages.Clear();
                    foreach (var page in info.Pages)
                    {
                        VideoPages.Add(page);
                    }
                    StatusText = $"📹 {info.Title} - {info.Author} ({info.Pages.Count} phần)";
                }
                else
                {
                    StatusText = "❌ Không thể lấy thông tin video";
                }
            }
            catch (Exception ex)
            {
                StatusText = $"❌ Lỗi: {ex.Message}";
            }
        }

        private async Task ExecuteDownloadAsync()
        {
            if (string.IsNullOrWhiteSpace(Url)) return;

            try
            {
                IsDownloading = true;
                Progress = 0;
                ProgressText = "0%";
                _cancellationTokenSource = new CancellationTokenSource();

                StatusText = "📥 Đang tải video Bilibili...";

                var options = new BilibiliDownloadOptions
                {
                    Url = Url,
                    OutputPath = _config.OutputPath,
                    Quality = SelectedQuality,
                    Codec = SelectedCodec,
                    DownloadDanmaku = DownloadDanmaku,
                    DownloadSubtitle = DownloadSubtitle,
                    DownloadCover = DownloadCover,
                    DownloadAll = DownloadAll
                };

                var result = await _bilibiliService.DownloadAsync(options, _cancellationTokenSource.Token);

                if (!string.IsNullOrEmpty(result))
                {
                    StatusText = $"✅ Tải xong: {System.IO.Path.GetFileName(result)}";
                    _mediator.Publish(new DownloadCompletedMessage(result, true));
                }
            }
            catch (OperationCanceledException)
            {
                StatusText = "⏹ Đã hủy tải";
            }
            catch (Exception ex)
            {
                StatusText = $"❌ Lỗi: {ex.Message}";
            }
            finally
            {
                IsDownloading = false;
                _cancellationTokenSource?.Dispose();
                _cancellationTokenSource = null;
            }
        }

        private void ExecuteCancel()
        {
            _cancellationTokenSource?.Cancel();
        }

        #endregion

        public void Dispose()
        {
            _cancellationTokenSource?.Cancel();
            _cancellationTokenSource?.Dispose();
        }
    }
}
