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
    /// ViewModel cho Hunter Tab - Tìm kiếm video viral
    /// SOLID: Single Responsibility - Chỉ xử lý logic của Hunter feature
    /// </summary>
    public class HunterViewModel : ViewModelBase, IDisposable
    {
        private readonly IContentHunterService _contentHunter;
        private readonly IMediator _mediator;
        private readonly AppConfiguration _config;
        private CancellationTokenSource? _cancellationTokenSource;

        #region Properties

        private string _keyword = "";
        public string Keyword
        {
            get => _keyword;
            set => SetProperty(ref _keyword, value);
        }

        private string _statusText = "Sẵn sàng săn video viral...";
        public string StatusText
        {
            get => _statusText;
            set => SetProperty(ref _statusText, value);
        }

        private bool _isHunting;
        public bool IsHunting
        {
            get => _isHunting;
            set
            {
                if (SetProperty(ref _isHunting, value))
                {
                    StartHuntCommand.RaiseCanExecuteChanged();
                    StopHuntCommand.RaiseCanExecuteChanged();
                }
            }
        }

        private HuntedVideo? _selectedVideo;
        public HuntedVideo? SelectedVideo
        {
            get => _selectedVideo;
            set
            {
                if (SetProperty(ref _selectedVideo, value) && value != null)
                {
                    _mediator.Publish(new VideoPreviewRequestMessage(value));
                }
            }
        }

        private int _resultCount;
        public int ResultCount
        {
            get => _resultCount;
            set => SetProperty(ref _resultCount, value);
        }

        // Hunt Options
        private long _minViews = 1000;
        public long MinViews
        {
            get => _minViews;
            set => SetProperty(ref _minViews, value);
        }

        private int _maxResults = 20;
        public int MaxResults
        {
            get => _maxResults;
            set => SetProperty(ref _maxResults, value);
        }

        private bool _huntBilibili = true;
        public bool HuntBilibili
        {
            get => _huntBilibili;
            set => SetProperty(ref _huntBilibili, value);
        }

        private bool _huntDouyin = true;
        public bool HuntDouyin
        {
            get => _huntDouyin;
            set => SetProperty(ref _huntDouyin, value);
        }

        private bool _huntTikTok = true;
        public bool HuntTikTok
        {
            get => _huntTikTok;
            set => SetProperty(ref _huntTikTok, value);
        }

        private bool _huntYouTube;
        public bool HuntYouTube
        {
            get => _huntYouTube;
            set => SetProperty(ref _huntYouTube, value);
        }

        public ObservableCollection<HuntedVideo> HuntedVideos { get; } = new();
        public ObservableCollection<string> TrendingKeywords { get; } = new();

        #endregion

        #region Commands

        public AsyncRelayCommand StartHuntCommand { get; }
        public RelayCommand StopHuntCommand { get; }
        public AsyncRelayCommand RefreshTrendingCommand { get; }
        public AsyncRelayCommand<HuntedVideo> DownloadVideoCommand { get; }
        public RelayCommand<string> SetKeywordCommand { get; }

        #endregion

        public HunterViewModel()
        {
            _contentHunter = ServiceLocator.Current.Resolve<IContentHunterService>();
            _mediator = ServiceLocator.Current.Resolve<IMediator>();
            _config = ServiceLocator.Current.Resolve<AppConfiguration>();

            // Wire up service events
            _contentHunter.LogMessage += (s, msg) => 
                Application.Current.Dispatcher.Invoke(() => StatusText = msg);

            // Initialize commands
            StartHuntCommand = new AsyncRelayCommand(ExecuteStartHuntAsync, () => !IsHunting && !string.IsNullOrWhiteSpace(Keyword));
            StopHuntCommand = new RelayCommand(_ => ExecuteStopHunt(), _ => IsHunting);
            RefreshTrendingCommand = new AsyncRelayCommand(ExecuteRefreshTrendingAsync);
            DownloadVideoCommand = new AsyncRelayCommand<HuntedVideo>(ExecuteDownloadVideoAsync);
            SetKeywordCommand = new RelayCommand<string>(keyword => Keyword = keyword ?? "");

            // Load initial data
            _ = ExecuteRefreshTrendingAsync();
        }

        #region Command Implementations

        private async Task ExecuteStartHuntAsync()
        {
            if (string.IsNullOrWhiteSpace(Keyword)) return;

            try
            {
                IsHunting = true;
                _cancellationTokenSource = new CancellationTokenSource();
                
                StatusText = $"🎯 Đang săn video: {Keyword}...";
                HuntedVideos.Clear();

                var options = new HuntOptions
                {
                    MinViews = MinViews,
                    MaxResults = MaxResults,
                    Platforms = BuildPlatformsList()
                };

                var result = await _contentHunter.HuntAllPlatformsAsync(
                    Keyword, options, _cancellationTokenSource.Token);

                foreach (var video in result.Videos)
                {
                    HuntedVideos.Add(video);
                }

                ResultCount = result.Videos.Count;
                StatusText = $"✅ Tìm thấy {ResultCount} video viral!";

                // Auto select first
                if (HuntedVideos.Count > 0)
                {
                    SelectedVideo = HuntedVideos[0];
                }
            }
            catch (OperationCanceledException)
            {
                StatusText = "⏹ Đã dừng tìm kiếm";
            }
            catch (Exception ex)
            {
                StatusText = $"❌ Lỗi: {ex.Message}";
                _mediator.Publish(new LogMessage($"Hunt error: {ex.Message}", LogLevel.Error));
            }
            finally
            {
                IsHunting = false;
                _cancellationTokenSource?.Dispose();
                _cancellationTokenSource = null;
            }
        }

        private void ExecuteStopHunt()
        {
            _cancellationTokenSource?.Cancel();
        }

        private async Task ExecuteRefreshTrendingAsync()
        {
            try
            {
                var keywords = await _contentHunter.GetBilibiliHotKeywordsAsync();
                
                Application.Current.Dispatcher.Invoke(() =>
                {
                    TrendingKeywords.Clear();
                    foreach (var kw in keywords)
                    {
                        TrendingKeywords.Add(kw);
                        if (TrendingKeywords.Count >= 10) break;
                    }
                });
            }
            catch (Exception ex)
            {
                _mediator.Publish(new LogMessage($"Load trending error: {ex.Message}", LogLevel.Warning));
            }
        }

        private async Task ExecuteDownloadVideoAsync(HuntedVideo? video)
        {
            if (video == null) return;

            try
            {
                StatusText = $"📥 Đang tải: {video.Title}...";
                var path = await _contentHunter.DownloadVideoAsync(video, _config.OutputPath);
                
                StatusText = $"✅ Đã tải: {System.IO.Path.GetFileName(path)}";
                _mediator.Publish(new OpenInExplorerMessage(path, SelectFile: true));
            }
            catch (Exception ex)
            {
                StatusText = $"❌ Lỗi tải: {ex.Message}";
            }
        }

        private System.Collections.Generic.List<string> BuildPlatformsList()
        {
            var platforms = new System.Collections.Generic.List<string>();
            if (HuntBilibili) platforms.Add("Bilibili");
            if (HuntDouyin) platforms.Add("Douyin");
            if (HuntTikTok) platforms.Add("TikTok");
            if (HuntYouTube) platforms.Add("YouTube");
            return platforms;
        }

        #endregion

        public void Dispose()
        {
            _cancellationTokenSource?.Cancel();
            _cancellationTokenSource?.Dispose();
        }
    }

    /// <summary>
    /// Generic version of AsyncRelayCommand
    /// </summary>
    public class AsyncRelayCommand<T> : System.Windows.Input.ICommand
    {
        private readonly Func<T?, Task> _execute;
        private readonly Predicate<T?>? _canExecute;
        private bool _isExecuting;

        public AsyncRelayCommand(Func<T?, Task> execute, Predicate<T?>? canExecute = null)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        public event EventHandler? CanExecuteChanged
        {
            add => System.Windows.Input.CommandManager.RequerySuggested += value;
            remove => System.Windows.Input.CommandManager.RequerySuggested -= value;
        }

        public bool CanExecute(object? parameter) => !_isExecuting && (_canExecute?.Invoke((T?)parameter) ?? true);

        public async void Execute(object? parameter)
        {
            if (_isExecuting) return;
            _isExecuting = true;
            try { await _execute((T?)parameter); }
            finally { _isExecuting = false; }
        }
    }

    public class RelayCommand<T> : System.Windows.Input.ICommand
    {
        private readonly Action<T?> _execute;
        private readonly Predicate<T?>? _canExecute;

        public RelayCommand(Action<T?> execute, Predicate<T?>? canExecute = null)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        public event EventHandler? CanExecuteChanged
        {
            add => System.Windows.Input.CommandManager.RequerySuggested += value;
            remove => System.Windows.Input.CommandManager.RequerySuggested -= value;
        }

        public bool CanExecute(object? parameter) => _canExecute?.Invoke((T?)parameter) ?? true;
        public void Execute(object? parameter) => _execute((T?)parameter);
    }
}
