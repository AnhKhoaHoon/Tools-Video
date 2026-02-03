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
    /// ViewModel cho Download Tab (YouTube, Facebook, TikTok, etc.)
    /// </summary>
    public class DownloadViewModel : ViewModelBase, IDisposable
    {
        private readonly IDownloadService _downloadService;
        private readonly IMediator _mediator;
        private readonly AppConfiguration _config;
        private CancellationTokenSource? _cancellationTokenSource;

        #region Properties

        private string _url = "";
        public string Url
        {
            get => _url;
            set => SetProperty(ref _url, value, () => GetInfoCommand?.RaiseCanExecuteChanged());
        }

        private string _statusText = "Dán link video để tải...";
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

        private VideoInfo? _currentVideoInfo;
        public VideoInfo? CurrentVideoInfo
        {
            get => _currentVideoInfo;
            set => SetProperty(ref _currentVideoInfo, value);
        }

        // Download Options
        private string _selectedQuality = "best";
        public string SelectedQuality
        {
            get => _selectedQuality;
            set => SetProperty(ref _selectedQuality, value);
        }

        private bool _audioOnly;
        public bool AudioOnly
        {
            get => _audioOnly;
            set => SetProperty(ref _audioOnly, value);
        }

        private bool _downloadSubtitles;
        public bool DownloadSubtitles
        {
            get => _downloadSubtitles;
            set => SetProperty(ref _downloadSubtitles, value);
        }

        public ObservableCollection<DownloadQueueItem> DownloadQueue { get; } = new();
        public ObservableCollection<string> QualityOptions { get; } = new()
        {
            "best", "1080p", "720p", "480p", "360p", "audio"
        };

        #endregion

        #region Commands

        public AsyncRelayCommand GetInfoCommand { get; }
        public AsyncRelayCommand DownloadCommand { get; }
        public RelayCommand CancelCommand { get; }
        public RelayCommand ClearQueueCommand { get; }
        public RelayCommand<DownloadQueueItem> RemoveFromQueueCommand { get; }

        #endregion

        public DownloadViewModel()
        {
            _downloadService = ServiceLocator.Current.Resolve<IDownloadService>();
            _mediator = ServiceLocator.Current.Resolve<IMediator>();
            _config = ServiceLocator.Current.Resolve<AppConfiguration>();

            // Wire up service events
            _downloadService.LogMessage += (s, msg) =>
                Application.Current.Dispatcher.Invoke(() => StatusText = msg);
            
            _downloadService.ProgressChanged += (s, p) =>
                Application.Current.Dispatcher.Invoke(() => Progress = p);

            _downloadService.DownloadCompleted += (s, e) =>
                Application.Current.Dispatcher.Invoke(() =>
                {
                    IsDownloading = false;
                    if (e.Success)
                    {
                        StatusText = $"✅ Tải xong: {System.IO.Path.GetFileName(e.FilePath)}";
                        _mediator.Publish(new DownloadCompletedMessage(e.FilePath, true));
                    }
                    else
                    {
                        StatusText = $"❌ Lỗi: {e.ErrorMessage}";
                    }
                });

            // Initialize commands
            GetInfoCommand = new AsyncRelayCommand(ExecuteGetInfoAsync, () => !string.IsNullOrWhiteSpace(Url) && !IsDownloading);
            DownloadCommand = new AsyncRelayCommand(ExecuteDownloadAsync, () => !string.IsNullOrWhiteSpace(Url) && !IsDownloading);
            CancelCommand = new RelayCommand(_ => ExecuteCancel(), _ => IsDownloading);
            ClearQueueCommand = new RelayCommand(_ => DownloadQueue.Clear());
            RemoveFromQueueCommand = new RelayCommand<DownloadQueueItem>(item =>
            {
                if (item != null) DownloadQueue.Remove(item);
            });

            // Subscribe to messages
            _mediator.Subscribe<DownloadRequestMessage>(OnDownloadRequested);
        }

        #region Command Implementations

        private async Task ExecuteGetInfoAsync()
        {
            try
            {
                StatusText = "🔍 Đang lấy thông tin video...";
                var info = await _downloadService.GetVideoInfoAsync(Url);
                
                if (info != null)
                {
                    CurrentVideoInfo = info;
                    StatusText = $"📹 {info.Title} - {info.Author}";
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
                _cancellationTokenSource = new CancellationTokenSource();

                StatusText = "📥 Đang tải video...";

                var options = new DownloadServiceOptions
                {
                    Quality = SelectedQuality,
                    AudioOnly = AudioOnly,
                    DownloadSubtitles = DownloadSubtitles
                };

                var result = await _downloadService.DownloadAsync(
                    Url, _config.OutputPath, options, _cancellationTokenSource.Token);

                if (!string.IsNullOrEmpty(result))
                {
                    // Add to queue history
                    DownloadQueue.Insert(0, new DownloadQueueItem
                    {
                        Title = CurrentVideoInfo?.Title ?? System.IO.Path.GetFileName(result),
                        Url = Url,
                        Status = "✅ Hoàn thành",
                        FilePath = result
                    });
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

        private void OnDownloadRequested(DownloadRequestMessage message)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                Url = message.Url;
                _ = ExecuteDownloadAsync();
            });
        }

        #endregion

        public void Dispose()
        {
            _mediator.Unsubscribe<DownloadRequestMessage>(OnDownloadRequested);
            _cancellationTokenSource?.Cancel();
            _cancellationTokenSource?.Dispose();
        }
    }
}
