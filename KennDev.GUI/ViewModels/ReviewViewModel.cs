using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using KennDev.VideoTools.Core;
using KennDev.VideoTools.Core.DI;
using KennDev.VideoTools.Core.Mediator;
using KennDev.VideoTools.Interfaces;

namespace KennDev.VideoTools.ViewModels
{
    /// <summary>
    /// ViewModel cho Auto Review Tab
    /// </summary>
    public class ReviewViewModel : ViewModelBase, IDisposable
    {
        private readonly IAutoReviewService _autoReview;
        private readonly IMediator _mediator;
        private readonly AppConfiguration _config;
        private CancellationTokenSource? _cancellationTokenSource;

        #region Properties

        private string _statusText = "Sẵn sàng review tự động...";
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

        private bool _isReviewing;
        public bool IsReviewing
        {
            get => _isReviewing;
            set
            {
                if (SetProperty(ref _isReviewing, value))
                {
                    StartCommand?.RaiseCanExecuteChanged();
                    StopCommand?.RaiseCanExecuteChanged();
                }
            }
        }

        // Review Options
        private string _videoFolder = "";
        public string VideoFolder
        {
            get => _videoFolder;
            set => SetProperty(ref _videoFolder, value);
        }

        private int _intervalSeconds = 30;
        public int IntervalSeconds
        {
            get => _intervalSeconds;
            set => SetProperty(ref _intervalSeconds, value);
        }

        private bool _autoLike = true;
        public bool AutoLike
        {
            get => _autoLike;
            set => SetProperty(ref _autoLike, value);
        }

        private bool _autoFollow;
        public bool AutoFollow
        {
            get => _autoFollow;
            set => SetProperty(ref _autoFollow, value);
        }

        private bool _autoComment;
        public bool AutoComment
        {
            get => _autoComment;
            set => SetProperty(ref _autoComment, value);
        }

        // Statistics
        private int _totalViewed;
        public int TotalViewed
        {
            get => _totalViewed;
            set => SetProperty(ref _totalViewed, value);
        }

        private int _totalLiked;
        public int TotalLiked
        {
            get => _totalLiked;
            set => SetProperty(ref _totalLiked, value);
        }

        private string _totalTime = "00:00:00";
        public string TotalTime
        {
            get => _totalTime;
            set => SetProperty(ref _totalTime, value);
        }

        public ObservableCollection<string> ReviewLogs { get; } = new();
        public ObservableCollection<string> CommentTemplates { get; } = new()
        {
            "Great video! 👍",
            "Thanks for sharing!",
            "Very helpful content",
            "Amazing work! 🎉"
        };

        #endregion

        #region Commands

        public RelayCommand BrowseFolderCommand { get; }
        public AsyncRelayCommand StartCommand { get; }
        public RelayCommand StopCommand { get; }
        public RelayCommand ClearLogsCommand { get; }
        public RelayCommand AddTemplateCommand { get; }

        #endregion

        public ReviewViewModel()
        {
            _autoReview = ServiceLocator.Current.Resolve<IAutoReviewService>();
            _mediator = ServiceLocator.Current.Resolve<IMediator>();
            _config = ServiceLocator.Current.Resolve<AppConfiguration>();

            // Set default folder
            VideoFolder = _config.OutputPath;

            // Wire up service events
            _autoReview.LogMessage += (s, msg) =>
                Application.Current.Dispatcher.Invoke(() =>
                {
                    ReviewLogs.Insert(0, $"[{DateTime.Now:HH:mm:ss}] {msg}");
                    StatusText = msg;
                    while (ReviewLogs.Count > 200) ReviewLogs.RemoveAt(ReviewLogs.Count - 1);
                });

            _autoReview.ProgressChanged += (s, p) =>
                Application.Current.Dispatcher.Invoke(() =>
                {
                    Progress = p;
                    UpdateStatistics();
                });

            // Initialize commands
            BrowseFolderCommand = new RelayCommand(_ => ExecuteBrowseFolder());
            StartCommand = new AsyncRelayCommand(ExecuteStartAsync, () => !IsReviewing);
            StopCommand = new RelayCommand(_ => ExecuteStop(), _ => IsReviewing);
            ClearLogsCommand = new RelayCommand(_ => ReviewLogs.Clear());
            AddTemplateCommand = new RelayCommand(_ => CommentTemplates.Add("New template..."));
        }

        #region Command Implementations

        private void ExecuteBrowseFolder()
        {
            var dialog = new Ookii.Dialogs.Wpf.VistaFolderBrowserDialog
            {
                Description = "Chọn thư mục chứa video",
                UseDescriptionForTitle = true
            };

            if (dialog.ShowDialog() == true)
            {
                VideoFolder = dialog.SelectedPath;
            }
        }

        private async Task ExecuteStartAsync()
        {
            try
            {
                IsReviewing = true;
                _cancellationTokenSource = new CancellationTokenSource();

                StatusText = "🚀 Bắt đầu auto review...";

                var options = new AutoReviewOptions
                {
                    VideoFolder = VideoFolder,
                    IntervalSeconds = IntervalSeconds,
                    AutoLike = AutoLike,
                    AutoFollow = AutoFollow,
                    AutoComment = AutoComment,
                    CommentTemplates = new string[CommentTemplates.Count]
                };
                CommentTemplates.CopyTo(options.CommentTemplates, 0);

                await _autoReview.StartReviewAsync(options, _cancellationTokenSource.Token);
            }
            catch (OperationCanceledException)
            {
                StatusText = "⏹ Đã dừng review";
            }
            catch (Exception ex)
            {
                StatusText = $"❌ Lỗi: {ex.Message}";
            }
            finally
            {
                IsReviewing = false;
            }
        }

        private void ExecuteStop()
        {
            _autoReview.StopReview();
            _cancellationTokenSource?.Cancel();
        }

        private void UpdateStatistics()
        {
            var stats = _autoReview.GetStatistics();
            TotalViewed = stats.TotalViewed;
            TotalLiked = stats.TotalLiked;
            TotalTime = stats.TotalTime.ToString(@"hh\:mm\:ss");
        }

        #endregion

        public void Dispose()
        {
            _cancellationTokenSource?.Cancel();
            _cancellationTokenSource?.Dispose();
        }
    }
}
