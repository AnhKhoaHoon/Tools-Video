using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Navigation;
using System.Windows.Threading;
using KennDev.VideoTools.Core.DI;
using KennDev.VideoTools.Models;
using KennDev.VideoTools.Services;
using KennDev.VideoTools.ViewModels;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;
using Ookii.Dialogs.Wpf;

namespace KennDev.VideoTools
{
    public partial class MainWindowPro : Window
    {
        // MVVM: MainViewModel - được bind vào DataContext
        public MainViewModel ViewModel { get; }

        private readonly string _basePath;
        private readonly DownloadService _downloadService;
        private readonly BilibiliDownloadService _bilibiliService;
        private readonly AIService _aiService;
        private readonly VideoEditorService _videoEditor;
        private readonly SmartVideoEditorService _smartEditor;
        private readonly AutoReviewService _autoReview;
        private readonly ContentHunterService _contentHunter;
        private readonly TranslationService _translator;

        private string? _currentVideoPath;
        private string? _outputPath;
        
        // Video Player
        private DispatcherTimer _videoTimer;
        private DispatcherTimer _webVideoTimer; // For WebView2 video tracking
        private bool _isDraggingSlider;
        private bool _isVideoPlaying;
        private TimeSpan _videoDuration;
        private CancellationTokenSource? _bilibiliCancellationTokenSource;
        private CancellationTokenSource? _youtubeCancellationTokenSource;
        private int _currentVideoIndex = 0;
        private int _totalVideos = 1;

        public ObservableCollection<DownloadQueueItem> DownloadQueue { get; } = new();
        public ObservableCollection<SceneResultItem> SceneResults { get; } = new();
        public ObservableCollection<HuntedVideo> HuntedVideos { get; } = new();

        // ═══ Hunter Tab Controls ═══
        private TextBox HunterKeywordBox => HunterTabControl.HunterKeywordBoxControl;
        private RadioButton HuntBilibiliCheck => HunterTabControl.HuntBilibiliCheckControl;
        private RadioButton HuntDouyinCheck => HunterTabControl.HuntDouyinCheckControl;
        private RadioButton HuntTikTokCheck => HunterTabControl.HuntTikTokCheckControl;
        private RadioButton HuntYouTubeCheck => HunterTabControl.HuntYouTubeCheckControl;
        private ComboBox MinViewsCombo => HunterTabControl.MinViewsComboControl;
        private ComboBox MaxResultsCombo => HunterTabControl.MaxResultsComboControl;
        private ItemsControl TrendingKeywordsList => HunterTabControl.TrendingKeywordsListControl;
        private TextBlock HuntResultCount => HunterTabControl.HuntResultCountControl;
        private CheckBox SelectAllHuntedCheck => HunterTabControl.SelectAllHuntedCheckControl;
        private TextBlock SelectedHuntedCount => HunterTabControl.SelectedHuntedCountControl;
        private ListBox HuntedVideosList => HunterTabControl.HuntedVideosListControl;
        private TextBlock PreviewVideoTitle => HunterTabControl.PreviewVideoTitleControl;
        private MediaElement VideoPreviewPlayer => HunterTabControl.VideoPreviewPlayerControl;
        private Microsoft.Web.WebView2.Wpf.WebView2 VideoPreviewBrowser => HunterTabControl.VideoPreviewBrowserControl;
        private Border VideoPlaceholder => HunterTabControl.VideoPlaceholderControl;
        private Border VideoLoadingIndicator => HunterTabControl.VideoLoadingIndicatorControl;
        private TextBlock VideoCurrentTime => HunterTabControl.VideoCurrentTimeControl;
        private Slider VideoProgressSlider => HunterTabControl.VideoProgressSliderControl;
        private TextBlock VideoTotalTime => HunterTabControl.VideoTotalTimeControl;
        private Button MuteButton => HunterTabControl.MuteButtonControl;
        private Slider VolumeSlider => HunterTabControl.VolumeSliderControl;
        private Button PlayPauseButton => HunterTabControl.PlayPauseButtonControl;
        private ComboBox PlaybackSpeedCombo => HunterTabControl.PlaybackSpeedComboControl;
        private TextBlock PreviewAuthor => HunterTabControl.PreviewAuthorControl;
        private TextBlock PreviewPlatform => HunterTabControl.PreviewPlatformControl;
        private TextBlock PreviewViews => HunterTabControl.PreviewViewsControl;
        private TextBlock PreviewDescription => HunterTabControl.PreviewDescriptionControl;
        private TextBlock HunterStatusText => HunterTabControl.HunterStatusTextControl;

        // Helper properties để truy cập controls từ UserControl tabs
        private TextBox BiliUrlBox => BilibiliTabControl.BiliUrlBoxControl;
        private Border BiliVideoInfoPanel => BilibiliTabControl.BiliVideoInfoPanelControl;
        private TextBlock BiliVideoTitle => BilibiliTabControl.BiliVideoTitleControl;
        private TextBlock BiliVideoAuthor => BilibiliTabControl.BiliVideoAuthorControl;
        private TextBlock BiliVideoDate => BilibiliTabControl.BiliVideoDateControl;
        private TextBlock BiliVideoDuration => BilibiliTabControl.BiliVideoDurationControl;
        private TextBlock BiliVideoPages => BilibiliTabControl.BiliVideoPagesControl;
        private TextBox BiliCustomNameBox => BilibiliTabControl.BiliCustomNameBoxControl;
        private ComboBox BiliQualityCombo => BilibiliTabControl.BiliQualityComboControl;
        private RadioButton BiliModeAll => BilibiliTabControl.BiliModeAllControl;
        private RadioButton BiliModeVideo => BilibiliTabControl.BiliModeVideoControl;
        private RadioButton BiliModeAudio => BilibiliTabControl.BiliModeAudioControl;
        private RadioButton BiliModeSub => BilibiliTabControl.BiliModeSubControl;
        private TextBox BiliSelectPageBox => BilibiliTabControl.BiliSelectPageBoxControl;
        private CheckBox BiliSkipSubCheck => BilibiliTabControl.BiliSkipSubCheckControl;
        private CheckBox BiliIntlApiCheck => BilibiliTabControl.BiliIntlApiCheckControl;
        private TextBox BiliCookieBox => BilibiliTabControl.BiliCookieBoxControl;
        private Border BiliProgressPanel => BilibiliTabControl.BiliProgressPanelControl;
        private ProgressBar BiliProgressBar => BilibiliTabControl.BiliProgressBarControl;
        private TextBlock BiliProgressText => BilibiliTabControl.BiliProgressTextControl;
        private Button BiliCancelButton => BilibiliTabControl.BiliCancelButtonControl;

        // YouTube Tab Controls
        private TextBox YouTubeUrlBox => YouTubeTabControl.YouTubeUrlBoxControl;
        private Border YouTubeVideoInfoPanel => YouTubeTabControl.YouTubeVideoInfoPanelControl;
        private TextBlock YouTubeVideoTitle => YouTubeTabControl.YouTubeVideoTitleControl;
        private TextBlock YouTubeVideoAuthor => YouTubeTabControl.YouTubeVideoAuthorControl;
        private TextBlock YouTubeVideoInfo => YouTubeTabControl.YouTubeVideoInfoControl;
        private ComboBox YouTubeQualityCombo => YouTubeTabControl.YouTubeQualityComboControl;
        private TextBox YouTubeConcurrentBox => YouTubeTabControl.YouTubeConcurrentBoxControl;
        private TextBox YouTubeLimitBox => YouTubeTabControl.YouTubeLimitBoxControl;
        private CheckBox YouTubeSubtitlesCheck => YouTubeTabControl.YouTubeSubtitlesCheckControl;
        private CheckBox YouTubeThumbnailCheck => YouTubeTabControl.YouTubeThumbnailCheckControl;
        private CheckBox YouTubeMetadataCheck => YouTubeTabControl.YouTubeMetadataCheckControl;
        private Border YouTubeProgressPanel => YouTubeTabControl.YouTubeProgressPanelControl;
        private TextBlock YouTubeProgressText => YouTubeTabControl.YouTubeProgressTextControl;
        private Button YouTubeCancelButton => YouTubeTabControl.YouTubeCancelButtonControl;
        private ProgressBar YouTubeProgressBar => YouTubeTabControl.YouTubeProgressBarControl;
        private TextBox YouTubeLogBox => YouTubeTabControl.YouTubeLogBoxControl;

        // TikTok Tab Controls
        private TextBox TikTokUrlBox => TikTokTabControl.TikTokUrlBoxControl;
        private Border TikTokVideoInfoPanel => TikTokTabControl.TikTokVideoInfoPanelControl;
        private TextBlock TikTokVideoTitle => TikTokTabControl.TikTokVideoTitleControl;
        private TextBlock TikTokVideoAuthor => TikTokTabControl.TikTokVideoAuthorControl;
        private TextBlock TikTokVideoCount => TikTokTabControl.TikTokVideoCountControl;
        private ComboBox TikTokQualityCombo => TikTokTabControl.TikTokQualityComboControl;
        private CheckBox TikTokLimitCheck => TikTokTabControl.TikTokLimitCheckControl;
        private TextBox TikTokLimitBox => TikTokTabControl.TikTokLimitBoxControl;
        private TextBox TikTokConcurrentBox => TikTokTabControl.TikTokConcurrentBoxControl;
        private Border TikTokProgressPanel => TikTokTabControl.TikTokProgressPanelControl;
        private Button TikTokCancelButton => TikTokTabControl.TikTokCancelButtonControl;
        private ProgressBar TikTokProgressBar => TikTokTabControl.TikTokProgressBarControl;
        private TextBlock TikTokProgressText => TikTokTabControl.TikTokProgressTextControl;
        private TextBox TikTokLogBox => TikTokTabControl.TikTokLogBoxControl;

        // AITools Tab Controls
        private TextBox TTSInputText => AIToolsTabControl.TTSInputTextControl;
        private ComboBox TTSVoiceCombo => AIToolsTabControl.TTSVoiceComboControl;
        private TextBox STTInputPath => AIToolsTabControl.STTInputPathControl;
        private ComboBox WhisperModelCombo => AIToolsTabControl.WhisperModelComboControl;
        private CheckBox ExportSrtCheck => AIToolsTabControl.ExportSrtCheckControl;
        private TextBox STTResultText => AIToolsTabControl.STTResultTextControl;
        private TextBox SceneInputPath => AIToolsTabControl.SceneInputPathControl;
        private ListBox SceneResultList => AIToolsTabControl.SceneResultListControl;

        // Download Tab Controls
        private TextBox UrlTextBox => DownloadTabControl.UrlTextBoxControl;
        private Border PlatformBadge => DownloadTabControl.PlatformBadgeControl;
        private TextBlock PlatformIcon => DownloadTabControl.PlatformIconControl;
        private TextBlock PlatformName => DownloadTabControl.PlatformNameControl;
        private ComboBox PlatformCombo => DownloadTabControl.PlatformComboControl;
        private ComboBox QualityCombo => DownloadTabControl.QualityComboControl;
        private TextBox ConcurrentDownloadsBox => DownloadTabControl.ConcurrentDownloadsBoxControl;
        private TextBlock QueueCountText => DownloadTabControl.QueueCountTextControl;
        private ListBox DownloadQueueList => DownloadTabControl.DownloadQueueListControl;

        // Editor Tab Controls
        private MediaElement VideoPlayer => EditorTabControl.VideoPlayerControl;
        private StackPanel EditorVideoPlaceholder => EditorTabControl.EditorVideoPlaceholderControl;
        private Border VideoInfoOverlay => EditorTabControl.VideoInfoOverlayControl;
        private TextBlock VideoInfoText => EditorTabControl.VideoInfoTextControl;
        private Button PlayPauseBtn => EditorTabControl.PlayPauseBtnControl;
        private TextBlock VideoTimeText => EditorTabControl.VideoTimeTextControl;
        private Slider VideoSlider => EditorTabControl.VideoSliderControl;
        private ComboBox ExportPresetCombo => EditorTabControl.ExportPresetComboControl;

        // Review Tab Controls
        private TextBox ReviewInputPath => ReviewTabControl.ReviewInputPathControl;
        private ComboBox MaxHighlightsCombo => ReviewTabControl.MaxHighlightsComboControl;
        private ComboBox HighlightDurationCombo => ReviewTabControl.HighlightDurationComboControl;
        private CheckBox GenerateVoiceCheck => ReviewTabControl.GenerateVoiceCheckControl;
        private StackPanel VoiceOptionsPanel => ReviewTabControl.VoiceOptionsPanelControl;
        private ComboBox VoiceSelectCombo => ReviewTabControl.VoiceSelectComboControl;
        private Slider VoiceSpeedSlider => ReviewTabControl.VoiceSpeedSliderControl;
        private CheckBox AddSubtitlesCheck => ReviewTabControl.AddSubtitlesCheckControl;
        private CheckBox AddWatermarkCheck => ReviewTabControl.AddWatermarkCheckControl;
        private Grid WatermarkPathPanel => ReviewTabControl.WatermarkPathPanelControl;
        private TextBox WatermarkPathBox => ReviewTabControl.WatermarkPathBoxControl;
        private TextBlock ReviewProgressText => ReviewTabControl.ReviewProgressTextControl;
        private ProgressBar ReviewProgressBar => ReviewTabControl.ReviewProgressBarControl;
        private TextBlock ReviewStageText => ReviewTabControl.ReviewStageTextControl;
        private TextBlock Step1 => ReviewTabControl.Step1Control;
        private TextBlock Step2 => ReviewTabControl.Step2Control;
        private TextBlock Step3 => ReviewTabControl.Step3Control;
        private TextBlock Step4 => ReviewTabControl.Step4Control;
        private TextBlock Step5 => ReviewTabControl.Step5Control;
        private TextBlock Step6 => ReviewTabControl.Step6Control;
        private ScrollViewer ReviewLogScroller => ReviewTabControl.ReviewLogScrollerControl;
        private TextBlock ReviewLogText => ReviewTabControl.ReviewLogTextControl;

        // ═══ Trend Analysis Tab Controls ═══
        private ComboBox TrendPlatformCombo => TrendAnalysisTabControl.TrendPlatformComboControl;
        private ComboBox TrendCountryCombo => TrendAnalysisTabControl.TrendCountryComboControl;
        private ListBox TrendingVideosList => TrendAnalysisTabControl.TrendingVideosListControl;
        private TextBox NicheInput => TrendAnalysisTabControl.NicheInputControl;
        private StackPanel SuggestionPanel => TrendAnalysisTabControl.SuggestionPanelControl;
        private TextBlock TrendingTopicsText => TrendAnalysisTabControl.TrendingTopicsTextControl;
        private TextBlock ContentIdeasText => TrendAnalysisTabControl.ContentIdeasTextControl;
        private TextBlock TitlePatternsText => TrendAnalysisTabControl.TitlePatternsTextControl;
        private TextBlock SeoTipsText => TrendAnalysisTabControl.SeoTipsTextControl;
        private TextBlock PlatformTipsText => TrendAnalysisTabControl.PlatformTipsTextControl;
        private TextBox ChannelUrlInput => TrendAnalysisTabControl.ChannelUrlInputControl;
        private StackPanel ChannelAnalysisPanel => TrendAnalysisTabControl.ChannelAnalysisPanelControl;
        private TextBlock AvgViewsText => TrendAnalysisTabControl.AvgViewsTextControl;
        private TextBlock MaxViewsText => TrendAnalysisTabControl.MaxViewsTextControl;
        private TextBlock OptimalLengthText => TrendAnalysisTabControl.OptimalLengthTextControl;
        private TextBlock TotalVideosText => TrendAnalysisTabControl.TotalVideosTextControl;
        private ListBox TopVideosList => TrendAnalysisTabControl.TopVideosListControl;
        private TextBlock ChannelPatternsText => TrendAnalysisTabControl.ChannelPatternsTextControl;

        public MainWindowPro()
        {
            InitializeComponent();

            // MVVM: Khởi tạo MainViewModel và set DataContext
            ViewModel = ServiceLocator.Current.Resolve<MainViewModel>();
            DataContext = ViewModel;

            // Thiết lập base path
            _basePath = AppDomain.CurrentDomain.BaseDirectory;
            
            // Sync _outputPath với ViewModel.OutputPath
            _outputPath = ViewModel.OutputPath;
            if (string.IsNullOrEmpty(_outputPath))
            {
                _outputPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "VideoStudioPro");
                ViewModel.OutputPath = _outputPath;
            }
            Directory.CreateDirectory(_outputPath);

            // Khởi tạo services
            _downloadService = new DownloadService(_basePath);
            _bilibiliService = new BilibiliDownloadService();
            _aiService = new AIService(_basePath);
            _videoEditor = new VideoEditorService(_basePath);
            _smartEditor = new SmartVideoEditorService(_basePath);
            _autoReview = new AutoReviewService(_basePath);
            _contentHunter = new ContentHunterService(_basePath);
            _translator = new TranslationService();

            // Gắn event handlers
            _downloadService.LogMessage += (s, e) => LogToConsole(e);
            _downloadService.ProgressChanged += DownloadService_ProgressChanged;
            _downloadService.DownloadCompleted += DownloadService_DownloadCompleted;

            _bilibiliService.LogMessage += (s, msg) => Dispatcher.Invoke(() => AppendBiliLog(msg));
            _bilibiliService.ProgressChanged += (s, progress) => Dispatcher.Invoke(() => 
            {
                BiliProgressBar.Value = progress;
                if (_totalVideos > 1)
                {
                    BiliProgressText.Text = $"Video {_currentVideoIndex}/{_totalVideos} - {progress:F1}%";
                }
                else
                {
                    BiliProgressText.Text = $"{progress:F1}%";
                }
            });
            _bilibiliService.EpisodeStarted += (s, episodeNum) => Dispatcher.Invoke(() =>
            {
                _currentVideoIndex++;
                BiliProgressBar.Value = 0;
                BiliProgressText.Text = $"Video {_currentVideoIndex}/{_totalVideos} - 0%";
            });

            _smartEditor.LogMessage += (s, e) => LogToConsole(e);
            _aiService.LogMessage += (s, e) => LogToConsole(e);
            _videoEditor.LogMessage += (s, e) => LogToConsole(e);
            _contentHunter.LogMessage += (s, e) => LogToConsole(e);
            _translator.LogMessage += (s, e) => LogToConsole(e);
            
            _autoReview.LogMessage += (s, e) => AddReviewLog(e);
            _autoReview.ProgressChanged += AutoReview_ProgressChanged;

            // Video Timer for playback position
            _videoTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
            _videoTimer.Tick += VideoTimer_Tick;

            // WebView2 Video Timer for tracking embedded video progress
            _webVideoTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            _webVideoTimer.Tick += WebVideoTimer_Tick;

            // Bind data
            DownloadQueueList.ItemsSource = DownloadQueue;
            SceneResultList.ItemsSource = SceneResults;
            HuntedVideosList.ItemsSource = HuntedVideos;

            // Initialize WebView2
            InitializeWebView2Async();

            // Load trending keywords on startup
            _ = LoadTrendingKeywordsAsync();
        }

        private async void InitializeWebView2Async()
        {
            try
            {
                await VideoPreviewBrowser.EnsureCoreWebView2Async();
                // Disable context menu and dev tools for cleaner experience
                VideoPreviewBrowser.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
                VideoPreviewBrowser.CoreWebView2.Settings.AreDevToolsEnabled = false;
                
                // Handle navigation completed to unmute and set volume
                VideoPreviewBrowser.CoreWebView2.NavigationCompleted += async (s, e) =>
                {
                    if (e.IsSuccess)
                    {
                        // Wait a bit for video element to be ready
                        await Task.Delay(500);
                        
                        // Unmute and set volume based on slider value
                        var volume = VolumeSlider?.Value ?? 0.7;
                        try
                        {
                            await VideoPreviewBrowser.CoreWebView2.ExecuteScriptAsync($@"
                                var video = document.querySelector('video');
                                if (video) {{
                                    video.muted = false;
                                    video.volume = {volume};
                                }}
                            ");
                            
                            // Get video duration
                            await UpdateVideoDuration();
                            
                            // Start timer to track progress
                            _webVideoTimer.Start();
                        }
                        catch { }
                    }
                };
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"WebView2 init error: {ex.Message}");
            }
        }

        private async Task UpdateVideoDuration()
        {
            try
            {
                if (VideoPreviewBrowser.CoreWebView2 == null) return;
                
                var result = await VideoPreviewBrowser.CoreWebView2.ExecuteScriptAsync(
                    "var video = document.querySelector('video'); video ? video.duration : 0;");
                
                if (double.TryParse(result, out double duration) && duration > 0)
                {
                    Dispatcher.Invoke(() =>
                    {
                        VideoProgressSlider.Maximum = duration;
                        VideoTotalTime.Text = FormatTimeSpan(TimeSpan.FromSeconds(duration));
                    });
                }
            }
            catch { }
        }

        private async void WebVideoTimer_Tick(object? sender, EventArgs e)
        {
            try
            {
                if (VideoPreviewBrowser.Visibility != Visibility.Visible || 
                    VideoPreviewBrowser.CoreWebView2 == null || 
                    _isDraggingSlider)
                    return;

                var result = await VideoPreviewBrowser.CoreWebView2.ExecuteScriptAsync(
                    @"var video = document.querySelector('video'); 
                      video ? JSON.stringify({currentTime: video.currentTime, duration: video.duration}) : null;");
                
                if (!string.IsNullOrEmpty(result) && result != "null")
                {
                    result = result.Trim('"').Replace("\\", "");
                    var data = System.Text.Json.JsonDocument.Parse(result);
                    var currentTime = data.RootElement.GetProperty("currentTime").GetDouble();
                    var duration = data.RootElement.GetProperty("duration").GetDouble();
                    
                    if (duration > 0 && VideoProgressSlider.Maximum != duration)
                    {
                        VideoProgressSlider.Maximum = duration;
                        VideoTotalTime.Text = FormatTimeSpan(TimeSpan.FromSeconds(duration));
                    }
                    
                    VideoProgressSlider.Value = currentTime;
                    VideoCurrentTime.Text = FormatTimeSpan(TimeSpan.FromSeconds(currentTime));
                }
            }
            catch { }
        }

        #region 🎯 Hunter Tab Events

        private async Task LoadTrendingKeywordsAsync()
        {
            try
            {
                var keywords = await _contentHunter.GetBilibiliHotKeywordsAsync();
                Dispatcher.Invoke(() =>
                {
                    TrendingKeywordsList.ItemsSource = keywords.Take(10);
                });
            }
            catch { }
        }

        public void QuickKeyword_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string keyword)
            {
                HunterKeywordBox.Text = keyword;
            }
        }

        public void TrendingKeyword_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string keyword)
            {
                HunterKeywordBox.Text = keyword;
            }
        }

        public async void RefreshTrending_Click(object sender, RoutedEventArgs e)
        {
            await LoadTrendingKeywordsAsync();
        }

        public async void StartHunt_Click(object sender, RoutedEventArgs e)
        {
            var keyword = HunterKeywordBox.Text?.Trim();
            if (string.IsNullOrEmpty(keyword))
            {
                MessageBox.Show("Vui lòng nhập từ khóa!", "Lỗi");
                return;
            }

            HunterStatusText.Text = $"🎯 Đang săn video: {keyword}...";
            HuntedVideos.Clear();
            
            // Reset preview
            VideoPlaceholder.Visibility = Visibility.Visible;
            VideoPreviewBrowser.Visibility = Visibility.Collapsed;
            VideoPreviewPlayer.Visibility = Visibility.Collapsed;
            PreviewVideoTitle.Text = "Chọn video để xem";

            try
            {
                // Build options
                var options = new HuntOptions
                {
                    MinViews = long.Parse((MinViewsCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "1000"),
                    MaxResults = int.Parse((MaxResultsCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "20"),
                    Platforms = new List<string>()
                };

                if (HuntBilibiliCheck.IsChecked == true) options.Platforms.Add("Bilibili");
                if (HuntDouyinCheck.IsChecked == true) options.Platforms.Add("Douyin");
                if (HuntTikTokCheck.IsChecked == true) options.Platforms.Add("TikTok");
                if (HuntYouTubeCheck.IsChecked == true) options.Platforms.Add("YouTube");

                // Hunt!
                var result = await _contentHunter.HuntAllPlatformsAsync(keyword, options);

                foreach (var video in result.Videos)
                {
                    HuntedVideos.Add(video);
                }

                HuntResultCount.Text = $" ({result.Videos.Count})";
                HunterStatusText.Text = $"✅ Tìm thấy {result.Videos.Count} video viral!";
                
                // Auto select first video for preview
                if (HuntedVideos.Count > 0)
                {
                    HuntedVideosList.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                HunterStatusText.Text = $"❌ Lỗi: {ex.Message}";
                MessageBox.Show($"Lỗi: {ex.Message}", "Lỗi");
            }
        }

        private async void DownloadHuntedVideo_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is HuntedVideo video)
            {
                try
                {
                    HunterStatusText.Text = $"📥 Đang tải: {video.Title}...";
                    var path = await _contentHunter.DownloadVideoAsync(video, _outputPath!);
                    HunterStatusText.Text = $"✓ Đã tải: {Path.GetFileName(path)}";
                    
                    System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{path}\"");
                }
                catch (Exception ex)
                {
                    HunterStatusText.Text = $"❌ Lỗi tải: {ex.Message}";
                }
            }
        }

        public void SelectAllHunted_Click(object sender, RoutedEventArgs e)
        {
            if (SelectAllHuntedCheck.IsChecked == true)
            {
                HuntedVideosList.SelectAll();
            }
            else
            {
                HuntedVideosList.UnselectAll();
            }
            UpdateSelectedCount();
        }

        private void UpdateSelectedCount()
        {
            var count = HuntedVideosList.SelectedItems.Count;
            SelectedHuntedCount.Text = $" ({count})";
        }

        // Video Preview - Selected video tracking
        private HuntedVideo? _currentPreviewVideo;
        // Note: _videoTimer and _isDraggingSlider are defined at class level

        public void HuntedVideosList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateSelectedCount();
            
            // Load preview for first selected video
            if (HuntedVideosList.SelectedItem is HuntedVideo video)
            {
                LoadVideoPreview(video);
            }
        }

        public void HuntedVideosList_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            // Double-click để xem video fullscreen trong browser
            if (HuntedVideosList.SelectedItem is HuntedVideo video)
            {
                OpenInBrowser_Click(sender, new RoutedEventArgs());
            }
        }

        private async void LoadVideoPreview(HuntedVideo video)
        {
            _currentPreviewVideo = video;
            
            // Show loading immediately
            VideoPlaceholder.Visibility = Visibility.Collapsed;
            VideoLoadingIndicator.Visibility = Visibility.Visible;
            VideoPreviewBrowser.Visibility = Visibility.Collapsed;
            VideoPreviewPlayer.Visibility = Visibility.Collapsed;
            
            // Update UI info
            PreviewVideoTitle.Text = video.Title;
            PreviewAuthor.Text = video.Author;
            PreviewPlatform.Text = video.Platform;
            PreviewViews.Text = video.ViewsDisplay + " views";
            PreviewDescription.Text = video.Description ?? "";
            HunterStatusText.Text = $"⏳ Đang tải: {video.Title}...";
            
            // Stop both players immediately to prevent dual playback
            // 1. Stop MediaElement (YouTube)
            if (VideoPreviewPlayer.Source != null)
            {
                VideoPreviewPlayer.Stop();
                VideoPreviewPlayer.Source = null;
            }
            
            // 2. Stop WebView2 (Bilibili/others) - navigate to blank to stop playback
            if (VideoPreviewBrowser.CoreWebView2 != null)
            {
                try
                {
                    // Navigate to blank page immediately to stop any playing video
                    VideoPreviewBrowser.NavigateToString(@"
                        <!DOCTYPE html>
                        <html><head><meta charset='utf-8'></head>
                        <body style='background:#000;'></body></html>");
                }
                catch { }
            }
            
            try
            {
                // Try to get direct video URL for YouTube using yt-dlp
                if (video.Platform.ToLower() == "youtube" && !string.IsNullOrEmpty(video.VideoUrl))
                {
                    var directUrl = await GetYouTubeDirectUrlAsync(video.VideoUrl);
                    if (!string.IsNullOrEmpty(directUrl))
                    {
                        // Play directly in MediaElement
                        VideoPreviewBrowser.Visibility = Visibility.Collapsed;
                        VideoPreviewPlayer.Visibility = Visibility.Visible;
                        VideoPreviewPlayer.Source = new Uri(directUrl);
                        VideoPreviewPlayer.Play();
                        
                        VideoLoadingIndicator.Visibility = Visibility.Collapsed;
                        HunterStatusText.Text = $"▶ Đang phát: {video.Title}";
                        return;
                    }
                }
                
                // Fallback to WebView2 embed for other platforms
                if (VideoPreviewBrowser.CoreWebView2 == null)
                {
                    await VideoPreviewBrowser.EnsureCoreWebView2Async();
                }
                
                string embedHtml = GenerateEmbedHtml(video);
                
                VideoPreviewPlayer.Visibility = Visibility.Collapsed;
                VideoPreviewBrowser.Visibility = Visibility.Visible;
                
                VideoPreviewBrowser.NavigateToString(embedHtml);
                
                VideoLoadingIndicator.Visibility = Visibility.Collapsed;
                HunterStatusText.Text = $"▶ Đang xem: {video.Title}";
            }
            catch (Exception ex)
            {
                VideoLoadingIndicator.Visibility = Visibility.Collapsed;
                VideoPlaceholder.Visibility = Visibility.Visible;
                HunterStatusText.Text = $"❌ Không thể tải preview: {ex.Message}";
            }
        }

        private async Task<string> GetYouTubeDirectUrlAsync(string videoUrl)
        {
            try
            {
                // Find yt-dlp
                var ytDlpPath = Path.Combine(_basePath, "tools", "yt-dlp.exe");
                if (!File.Exists(ytDlpPath))
                {
                    // Try system PATH
                    ytDlpPath = "yt-dlp";
                }
                
                var startInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = ytDlpPath,
                    Arguments = $"-f \"best[height<=720]\" --get-url \"{videoUrl}\"",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                
                using var process = System.Diagnostics.Process.Start(startInfo);
                if (process == null) return "";
                
                var output = await process.StandardOutput.ReadToEndAsync();
                await process.WaitForExitAsync();
                
                if (process.ExitCode == 0 && !string.IsNullOrWhiteSpace(output))
                {
                    var url = output.Trim().Split('\n')[0].Trim();
                    if (url.StartsWith("http"))
                    {
                        return url;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"yt-dlp error: {ex.Message}");
            }
            
            return "";
        }

        private string GenerateEmbedHtml(HuntedVideo video)
        {
            string embedUrl = "";
            bool canEmbed = false;
            
            switch (video.Platform.ToLower())
            {
                case "youtube":
                    // YouTube will be handled by yt-dlp, show fallback if reaching here
                    return GenerateFallbackHtml(video);
                    
                case "bilibili":
                    var bvMatch = System.Text.RegularExpressions.Regex.Match(video.VideoUrl ?? video.VideoId ?? "", @"(BV\w+)");
                    if (bvMatch.Success)
                    {
                        // Create wrapper HTML with player control API
                        return $@"
                            <!DOCTYPE html>
                            <html>
                            <head>
                                <meta charset='utf-8'>
                                <meta name='viewport' content='width=device-width, initial-scale=1'>
                                <style>
                                    * {{ margin: 0; padding: 0; box-sizing: border-box; }}
                                    html, body {{ 
                                        width: 100%; 
                                        height: 100%; 
                                        background: #000; 
                                        overflow: hidden; 
                                    }}
                                    iframe {{ 
                                        width: 100%; 
                                        height: 100%; 
                                        border: none; 
                                        display: block;
                                    }}
                                </style>
                                <script>
                                    let player;
                                    let isPlaying = true;
                                    
                                    window.addEventListener('load', function() {{
                                        player = document.querySelector('iframe');
                                        
                                        // Create global control functions
                                        window.togglePlayPause = function() {{
                                            if (!player) return;
                                            try {{
                                                // Send postMessage to Bilibili player
                                                if (isPlaying) {{
                                                    player.contentWindow.postMessage({{event: 'command', func: 'pauseVideo'}}, '*');
                                                }} else {{
                                                    player.contentWindow.postMessage({{event: 'command', func: 'playVideo'}}, '*');
                                                }}
                                                isPlaying = !isPlaying;
                                            }} catch(e) {{
                                                console.error('Toggle play/pause failed:', e);
                                            }}
                                        }};
                                        
                                        window.seekTo = function(seconds) {{
                                            if (!player) return;
                                            try {{
                                                player.contentWindow.postMessage({{event: 'command', func: 'seekTo', args: [seconds]}}, '*');
                                            }} catch(e) {{
                                                console.error('Seek failed:', e);
                                            }}
                                        }};
                                        
                                        window.setVolume = function(volume) {{
                                            if (!player) return;
                                            try {{
                                                player.contentWindow.postMessage({{event: 'command', func: 'setVolume', args: [volume * 100]}}, '*');
                                            }} catch(e) {{
                                                console.error('Set volume failed:', e);
                                            }}
                                        }};
                                        
                                        window.setPlaybackRate = function(rate) {{
                                            if (!player) return;
                                            try {{
                                                player.contentWindow.postMessage({{event: 'command', func: 'setPlaybackRate', args: [rate]}}, '*');
                                            }} catch(e) {{
                                                console.error('Set playback rate failed:', e);
                                            }}
                                        }};
                                    }});
                                </script>
                            </head>
                            <body>
                                <iframe src='https://player.bilibili.com/player.html?bvid={bvMatch.Groups[1].Value}&autoplay=1&high_quality=1' 
                                        allowfullscreen 
                                        allow='accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture'
                                        referrerpolicy='strict-origin-when-cross-origin'></iframe>
                            </body>
                            </html>";
                    }
                    break;
            }

            if (canEmbed && !string.IsNullOrEmpty(embedUrl))
            {
                return $@"
                    <!DOCTYPE html>
                    <html>
                    <head>
                        <meta charset='utf-8'>
                        <meta name='viewport' content='width=device-width, initial-scale=1'>
                        <style>
                            * {{ margin: 0; padding: 0; box-sizing: border-box; }}
                            html, body {{ 
                                width: 100%; 
                                height: 100%; 
                                background: #000; 
                                overflow: hidden; 
                            }}
                            iframe {{ 
                                width: 100%; 
                                height: 100%; 
                                border: none; 
                                display: block;
                            }}
                        </style>
                    </head>
                    <body>
                        <iframe src='{embedUrl}' 
                                allowfullscreen 
                                allow='accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture'
                                referrerpolicy='strict-origin-when-cross-origin'></iframe>
                    </body>
                    </html>";
            }
            
            // Fallback for unsupported platforms
            return GenerateFallbackHtml(video);
        }

        private string GenerateFallbackHtml(HuntedVideo video)
        {
            return $@"
                <!DOCTYPE html>
                <html>
                <head>
                    <meta charset='utf-8'>
                    <style>
                        body {{ 
                            background: #12121A; 
                            color: white; 
                            font-family: 'Segoe UI', Arial, sans-serif; 
                            display: flex; 
                            flex-direction: column; 
                            align-items: center; 
                            justify-content: center; 
                            height: 100vh; 
                            margin: 0; 
                        }}
                        .icon {{ font-size: 64px; opacity: 0.5; margin-bottom: 20px; }}
                        .message {{ color: #888; font-size: 14px; margin-bottom: 20px; }}
                        a {{ 
                            color: #FB7299; 
                            text-decoration: none; 
                            padding: 12px 28px; 
                            border: 2px solid #FB7299; 
                            border-radius: 8px; 
                            font-size: 14px;
                            transition: all 0.3s;
                        }}
                        a:hover {{ 
                            background: #FB7299; 
                            color: white; 
                        }}
                    </style>
                </head>
                <body>
                    <div class='icon'>🎬</div>
                    <p class='message'>{video.Platform} không hỗ trợ embed trực tiếp</p>
                    <a href='{video.VideoUrl}' target='_blank'>🔗 Mở trong trình duyệt</a>
                </body>
                </html>";
        }

        public void VideoPreviewPlayer_MediaOpened(object sender, RoutedEventArgs e)
        {
            if (VideoPreviewPlayer.NaturalDuration.HasTimeSpan)
            {
                VideoProgressSlider.Maximum = VideoPreviewPlayer.NaturalDuration.TimeSpan.TotalSeconds;
                VideoTotalTime.Text = FormatTimeSpan(VideoPreviewPlayer.NaturalDuration.TimeSpan);
            }
            VideoLoadingIndicator.Visibility = Visibility.Collapsed;
            
            // Start timer for progress update - reuse existing timer
            _videoTimer.Start();
        }

        public void VideoPreviewPlayer_MediaEnded(object sender, RoutedEventArgs e)
        {
            PlayPauseButton.Content = "▶";
            _videoTimer?.Stop();
            VideoPreviewPlayer.Position = TimeSpan.Zero;
        }

        private async Task StopCurrentVideoAsync()
        {
            // Stop MediaElement player
            if (VideoPreviewPlayer.Source != null)
            {
                VideoPreviewPlayer.Stop();
                VideoPreviewPlayer.Source = null;
            }
            
            // Stop WebView2 video - MUST clear completely to stop background playback
            if (VideoPreviewBrowser.CoreWebView2 != null)
            {
                try
                {
                    // First try to pause via JavaScript
                    var platform = _currentPreviewVideo?.Platform?.ToLower() ?? "";
                    if (platform == "bilibili")
                    {
                        // For Bilibili, try to pause video in iframe first
                        try
                        {
                            await VideoPreviewBrowser.CoreWebView2.ExecuteScriptAsync(@"
                                try {
                                    var iframe = document.querySelector('iframe');
                                    if (iframe && iframe.contentWindow) {
                                        var video = iframe.contentWindow.document.querySelector('video');
                                        if (video) {
                                            video.pause();
                                            video.src = '';
                                        }
                                    }
                                } catch(e) {}");
                        }
                        catch { }
                    }
                    
                    // Then navigate to blank page to fully stop any background media
                    VideoPreviewBrowser.NavigateToString(@"
                        <!DOCTYPE html>
                        <html>
                        <head><meta charset='utf-8'></head>
                        <body style='background:#000;'></body>
                        </html>");
                    
                    // Wait a bit for navigation to complete
                    await Task.Delay(100);
                }
                catch { }
            }
            
            // Stop timer
            _videoTimer?.Stop();
            PlayPauseButton.Content = "▶";
        }

        // Note: VideoTimer_Tick is defined elsewhere and shared

        public async void PlayPauseButton_Click(object sender, RoutedEventArgs e)
        {
            if (VideoPreviewBrowser.Visibility == Visibility.Visible && VideoPreviewBrowser.CoreWebView2 != null)
            {
                // Control video trong WebView2 qua JavaScript
                try
                {
                    var platform = _currentPreviewVideo?.Platform?.ToLower() ?? "";
                    string script = platform switch
                    {
                        "youtube" => @"
                            var video = document.querySelector('video');
                            if (video) { 
                                if (video.paused) video.play(); 
                                else video.pause(); 
                            }",
                        "bilibili" => @"
                            if (typeof togglePlayPause === 'function') {
                                togglePlayPause();
                            }",
                        _ => ""
                    };
                    
                    if (!string.IsNullOrEmpty(script))
                    {
                        await VideoPreviewBrowser.CoreWebView2.ExecuteScriptAsync(script);
                        PlayPauseButton.Content = PlayPauseButton.Content.ToString() == "▶" ? "⏸" : "▶";
                    }
                }
                catch { }
                return;
            }

            if (VideoPreviewPlayer.Source == null) return;

            if (PlayPauseButton.Content.ToString() == "▶")
            {
                VideoPreviewPlayer.Play();
                PlayPauseButton.Content = "⏸";
            }
            else
            {
                VideoPreviewPlayer.Pause();
                PlayPauseButton.Content = "▶";
            }
        }

        public async void VideoRewind_Click(object sender, RoutedEventArgs e)
        {
            if (VideoPreviewBrowser.Visibility == Visibility.Visible && VideoPreviewBrowser.CoreWebView2 != null)
            {
                try
                {
                    var platform = _currentPreviewVideo?.Platform?.ToLower() ?? "";
                    string script = platform == "bilibili"
                        ? @"
                            // Bilibili doesn't support relative seek easily, skip for now
                            "
                        : "var video = document.querySelector('video'); if (video) video.currentTime -= 10;";
                    
                    await VideoPreviewBrowser.CoreWebView2.ExecuteScriptAsync(script);
                }
                catch { }
                return;
            }
            
            if (VideoPreviewPlayer.Source != null)
            {
                var newPos = VideoPreviewPlayer.Position - TimeSpan.FromSeconds(10);
                VideoPreviewPlayer.Position = newPos < TimeSpan.Zero ? TimeSpan.Zero : newPos;
            }
        }

        public async void VideoForward_Click(object sender, RoutedEventArgs e)
        {
            if (VideoPreviewBrowser.Visibility == Visibility.Visible && VideoPreviewBrowser.CoreWebView2 != null)
            {
                try
                {
                    var platform = _currentPreviewVideo?.Platform?.ToLower() ?? "";
                    string script = platform == "bilibili"
                        ? @"
                            // Bilibili doesn't support relative seek easily, skip for now
                            "
                        : "var video = document.querySelector('video'); if (video) video.currentTime += 10;";
                    
                    await VideoPreviewBrowser.CoreWebView2.ExecuteScriptAsync(script);
                }
                catch { }
                return;
            }
            
            if (VideoPreviewPlayer.Source != null && VideoPreviewPlayer.NaturalDuration.HasTimeSpan)
            {
                var newPos = VideoPreviewPlayer.Position + TimeSpan.FromSeconds(10);
                var maxPos = VideoPreviewPlayer.NaturalDuration.TimeSpan;
                VideoPreviewPlayer.Position = newPos > maxPos ? maxPos : newPos;
            }
        }

        public void VideoProgressSlider_PreviewMouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            _isDraggingSlider = true;
        }

        public async void VideoProgressSlider_PreviewMouseUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            _isDraggingSlider = false;
            
            // Seek in WebView2 video
            if (VideoPreviewBrowser.Visibility == Visibility.Visible && VideoPreviewBrowser.CoreWebView2 != null)
            {
                try
                {
                    var platform = _currentPreviewVideo?.Platform?.ToLower() ?? "";
                    var seekTime = VideoProgressSlider.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    string script = platform == "bilibili"
                        ? $@"
                            if (typeof seekTo === 'function') {{
                                seekTo({seekTime});
                            }}"
                        : $"var video = document.querySelector('video'); if (video) video.currentTime = {seekTime};";
                    
                    await VideoPreviewBrowser.CoreWebView2.ExecuteScriptAsync(script);
                }
                catch { }
            }
            
            if (VideoPreviewPlayer.Source != null)
            {
                VideoPreviewPlayer.Position = TimeSpan.FromSeconds(VideoProgressSlider.Value);
            }
        }

        public async void VolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (VideoPreviewPlayer != null)
            {
                VideoPreviewPlayer.Volume = VolumeSlider.Value;
                MuteButton.Content = VolumeSlider.Value == 0 ? "🔇" : "🔊";
            }
            
            // Also control WebView2 video volume
            if (VideoPreviewBrowser.Visibility == Visibility.Visible && VideoPreviewBrowser.CoreWebView2 != null)
            {
                try
                {
                    var platform = _currentPreviewVideo?.Platform?.ToLower() ?? "";
                    var volumeValue = VolumeSlider.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    string script = platform == "bilibili" 
                        ? $@"
                            if (typeof setVolume === 'function') {{
                                setVolume({volumeValue});
                            }}"
                        : $"var video = document.querySelector('video'); if (video) video.volume = {volumeValue};";
                    
                    await VideoPreviewBrowser.CoreWebView2.ExecuteScriptAsync(script);
                }
                catch { }
            }
        }

        public async void MuteButton_Click(object sender, RoutedEventArgs e)
        {
            if (VolumeSlider.Value > 0)
            {
                VolumeSlider.Tag = VolumeSlider.Value; // Store previous value
                VolumeSlider.Value = 0;
            }
            else
            {
                VolumeSlider.Value = VolumeSlider.Tag is double prev ? prev : 0.7;
            }
            
            // Also mute/unmute WebView2 video
            if (VideoPreviewBrowser.Visibility == Visibility.Visible && VideoPreviewBrowser.CoreWebView2 != null)
            {
                try
                {
                    var platform = _currentPreviewVideo?.Platform?.ToLower() ?? "";
                    var volumeValue = VolumeSlider.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    string script = platform == "bilibili"
                        ? $@"
                            if (typeof setVolume === 'function') {{
                                setVolume({volumeValue});
                            }}"
                        : $"var video = document.querySelector('video'); if (video) video.muted = {(VolumeSlider.Value == 0 ? "true" : "false")};";
                    
                    await VideoPreviewBrowser.CoreWebView2.ExecuteScriptAsync(script);
                }
                catch { }
            }
        }

        public async void PlaybackSpeedCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (VideoPreviewPlayer != null && PlaybackSpeedCombo.SelectedItem is ComboBoxItem item)
            {
                if (double.TryParse(item.Tag?.ToString(), out double speed))
                {
                    VideoPreviewPlayer.SpeedRatio = speed;
                    
                    // Also control WebView2 video speed
                    if (VideoPreviewBrowser.Visibility == Visibility.Visible && VideoPreviewBrowser.CoreWebView2 != null)
                    {
                        try
                        {
                            var platform = _currentPreviewVideo?.Platform?.ToLower() ?? "";
                            var speedValue = speed.ToString(System.Globalization.CultureInfo.InvariantCulture);
                            string script = platform == "bilibili"
                                ? $@"
                                    if (typeof setPlaybackRate === 'function') {{
                                        setPlaybackRate({speedValue});
                                    }}"
                                : $"var video = document.querySelector('video'); if (video) video.playbackRate = {speedValue};";
                            
                            await VideoPreviewBrowser.CoreWebView2.ExecuteScriptAsync(script);
                        }
                        catch { }
                    }
                }
            }
        }

        public void OpenInBrowser_Click(object sender, RoutedEventArgs e)
        {
            if (_currentPreviewVideo != null && !string.IsNullOrEmpty(_currentPreviewVideo.VideoUrl))
            {
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = _currentPreviewVideo.VideoUrl,
                        UseShellExecute = true
                    });
                }
                catch (Exception ex)
                {
                    HunterStatusText.Text = $"Không thể mở: {ex.Message}";
                }
            }
        }

        public async void DownloadPreviewVideo_Click(object sender, RoutedEventArgs e)
        {
            if (_currentPreviewVideo == null)
            {
                MessageBox.Show("Vui lòng chọn video để tải!", "Lỗi");
                return;
            }

            try
            {
                HunterStatusText.Text = $"📥 Đang tải: {_currentPreviewVideo.Title}...";
                var path = await _contentHunter.DownloadVideoAsync(_currentPreviewVideo, _outputPath!);
                HunterStatusText.Text = $"✓ Đã tải: {Path.GetFileName(path)}";
                
                System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{path}\"");
            }
            catch (Exception ex)
            {
                HunterStatusText.Text = $"❌ Lỗi tải: {ex.Message}";
            }
        }

        private async void DownloadAndProcessPreview_Click(object sender, RoutedEventArgs e)
        {
            if (_currentPreviewVideo == null)
            {
                MessageBox.Show("Vui lòng chọn video để xử lý!", "Lỗi");
                return;
            }

            var video = _currentPreviewVideo;
            try
            {
                // 1. Download
                HunterStatusText.Text = $"📥 [1/4] Tải: {video.Title}...";
                var videoPath = await _contentHunter.DownloadVideoAsync(video, _outputPath!);

                // 2. Transcribe (STT)
                HunterStatusText.Text = $"🎤 [2/4] Nhận dạng giọng nói...";
                var transcript = await _aiService.SpeechToTextAsync(videoPath, new TranscriptionOptions { Model = "base" });

                // 3. Translate to Vietnamese
                HunterStatusText.Text = $"🌐 [3/4] Dịch sang tiếng Việt...";
                var translatedText = await _translator.TranslateAsync(transcript.FullText, "vi");

                // 4. Generate Vietnamese voice
                HunterStatusText.Text = $"🎙️ [4/4] Tạo voice tiếng Việt...";
                var voicePath = Path.ChangeExtension(videoPath, "_vi_voice.mp3");
                await _aiService.TextToSpeechAsync(translatedText, voicePath, new VoiceOptions { Voice = "vi-VN-HoaiMyNeural" });

                // 5. Replace audio in video
                var outputPath = Path.ChangeExtension(videoPath, "_vi.mp4");
                await _videoEditor.ReplaceAudioAsync(videoPath, voicePath, outputPath);

                HunterStatusText.Text = $"✓ Đã xử lý xong: {video.Title}";
                System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{outputPath}\"");
            }
            catch (Exception ex)
            {
                HunterStatusText.Text = $"❌ Lỗi xử lý: {ex.Message}";
            }
        }

        private string FormatTimeSpan(TimeSpan ts)
        {
            return ts.Hours > 0 
                ? ts.ToString(@"h\:mm\:ss") 
                : ts.ToString(@"m\:ss");
        }

        public async void DownloadSelectedHunted_Click(object sender, RoutedEventArgs e)
        {
            var selected = HuntedVideosList.SelectedItems.Cast<HuntedVideo>().ToList();
            if (selected.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn video để tải!", "Lỗi");
                return;
            }

            HunterStatusText.Text = $"📥 Đang tải {selected.Count} video...";

            try
            {
                var paths = await _contentHunter.DownloadBatchAsync(selected, _outputPath!);
                HunterStatusText.Text = $"✓ Đã tải {paths.Count}/{selected.Count} video!";
                
                if (paths.Count > 0)
                    System.Diagnostics.Process.Start("explorer.exe", Path.GetDirectoryName(paths[0]) ?? _outputPath!);
            }
            catch (Exception ex)
            {
                HunterStatusText.Text = $"❌ Lỗi: {ex.Message}";
            }
        }

        private async void AutoProcessHunted_Click(object sender, RoutedEventArgs e)
        {
            var selected = HuntedVideosList.SelectedItems.Cast<HuntedVideo>().ToList();
            if (selected.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn video để xử lý!", "Lỗi");
                return;
            }

            HunterStatusText.Text = $"🚀 Đang xử lý tự động {selected.Count} video...";

            foreach (var video in selected)
            {
                try
                {
                    // 1. Download
                    HunterStatusText.Text = $"📥 [1/4] Tải: {video.Title}...";
                    var videoPath = await _contentHunter.DownloadVideoAsync(video, _outputPath!);

                    // 2. Transcribe (STT)
                    HunterStatusText.Text = $"🎤 [2/4] Nhận dạng giọng nói...";
                    var transcript = await _aiService.SpeechToTextAsync(videoPath, new TranscriptionOptions { Model = "base" });

                    // 3. Translate to Vietnamese
                    HunterStatusText.Text = $"🌐 [3/4] Dịch sang tiếng Việt...";
                    var translatedText = await _translator.TranslateAsync(transcript.FullText, "vi");

                    // 4. Generate Vietnamese voice
                    HunterStatusText.Text = $"🎙️ [4/4] Tạo voice tiếng Việt...";
                    var voicePath = Path.ChangeExtension(videoPath, "_vi_voice.mp3");
                    await _aiService.TextToSpeechAsync(translatedText, voicePath, new VoiceOptions { Voice = "vi-VN-HoaiMyNeural" });

                    // 5. Replace audio in video
                    var outputPath = Path.ChangeExtension(videoPath, "_vi.mp4");
                    await _videoEditor.ReplaceAudioAsync(videoPath, voicePath, outputPath);

                    HunterStatusText.Text = $"✓ Đã xử lý xong: {video.Title}";
                }
                catch (Exception ex)
                {
                    LogToConsole($"❌ Lỗi xử lý {video.Title}: {ex.Message}");
                }
            }

            HunterStatusText.Text = $"✓ Đã xử lý xong {selected.Count} video!";
            System.Diagnostics.Process.Start("explorer.exe", _outputPath!);
        }

        #endregion

        #region Download Tab Events

        public void PasteUrl_Click(object sender, RoutedEventArgs e)
        {
            if (Clipboard.ContainsText())
            {
                UrlTextBox.Text = Clipboard.GetText();
                DetectPlatform(UrlTextBox.Text);
            }
        }

        public void PlatformCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Cập nhật UI khi người dùng chọn platform
            if (PlatformCombo.SelectedIndex > 0)
            {
                var platformNames = new[] { "", "YouTube", "TikTok", "Bilibili", "Facebook", "Instagram", "Twitter/X" };
                var platformIcons = new[] { "", "▶️", "♪", "📺", "📘", "📷", "🐦" };
                
                PlatformBadge.Visibility = Visibility.Visible;
                PlatformIcon.Text = platformIcons[PlatformCombo.SelectedIndex];
                PlatformName.Text = platformNames[PlatformCombo.SelectedIndex];
            }
            else if (!string.IsNullOrEmpty(UrlTextBox?.Text))
            {
                DetectPlatform(UrlTextBox.Text);
            }
            else
            {
                PlatformBadge.Visibility = Visibility.Collapsed;
            }
        }

        private void DetectPlatform(string url)
        {
            var platform = _downloadService.DetectPlatform(url);
            if (platform != Platform.Unknown)
            {
                PlatformBadge.Visibility = Visibility.Visible;
                (PlatformIcon.Text, PlatformName.Text) = platform switch
                {
                    Platform.YouTube => ("▶️", "YouTube"),
                    Platform.TikTok => ("♪", "TikTok"),
                    Platform.Bilibili => ("📺", "Bilibili"),
                    Platform.Facebook => ("📘", "Facebook"),
                    Platform.Instagram => ("📷", "Instagram"),
                    Platform.Twitter => ("🐦", "Twitter/X"),
                    _ => ("🎬", platform.ToString())
                };
                
                // Tự động chọn platform trong combo
                PlatformCombo.SelectedIndex = platform switch
                {
                    Platform.YouTube => 1,
                    Platform.TikTok => 2,
                    Platform.Bilibili => 3,
                    Platform.Facebook => 4,
                    Platform.Instagram => 5,
                    Platform.Twitter => 6,
                    _ => 0
                };
            }
            else
            {
                PlatformBadge.Visibility = Visibility.Collapsed;
            }
        }

        public async void Download_Click(object sender, RoutedEventArgs e)
        {
            var input = UrlTextBox.Text.Trim();
            if (string.IsNullOrEmpty(input))
            {
                MessageBox.Show("Vui lòng nhập URL!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Parse multiple URLs (mỗi link một dòng)
            var urls = input.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(u => u.Trim())
                .Where(u => !string.IsNullOrEmpty(u) && (u.StartsWith("http://") || u.StartsWith("https://")))
                .ToList();

            if (urls.Count == 0)
            {
                MessageBox.Show("Không tìm thấy URL hợp lệ!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Check for Bilibili URLs and redirect to Bilibili tab
            var bilibiliUrls = urls.Where(u => u.Contains("bilibili.com") || u.Contains("b23.tv")).ToList();
            if (bilibiliUrls.Any())
            {
                var result = MessageBox.Show(
                    $"Phát hiện {bilibiliUrls.Count} link Bilibili!\n\nVui lòng sử dụng tab 📺 Bilibili để tải video Bilibili.\n\nBạn có muốn chuyển sang tab Bilibili ngay không?",
                    "Chuyển sang tab Bilibili",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Information);
                
                if (result == MessageBoxResult.Yes)
                {
                    // Find the TabControl by name and switch to Bilibili tab
                    var tabControl = this.FindName("MainTabControl") as TabControl;
                    if (tabControl != null)
                    {
                        tabControl.SelectedIndex = 0; // Switch to Bilibili tab (first tab)
                    }
                }
                return;
            }

            // Show confirmation for multiple URLs
            if (urls.Count > 1)
            {
                var result = MessageBox.Show($"Sẽ tải {urls.Count} video song song.\nBạn có muốn tiếp tục?", 
                    "Xác nhận", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result != MessageBoxResult.Yes)
                    return;
            }

            StatusText.Text = urls.Count > 1 ? $"⏳ Đang tải {urls.Count} video..." : "⏳ Đang tải...";
            CurrentTaskText.Text = urls.Count > 1 ? $"{urls.Count} videos" : urls[0];

            var quality = QualityCombo.SelectedIndex switch
            {
                0 => VideoQuality.Best,
                1 => VideoQuality.HD1080,
                2 => VideoQuality.HD720,
                3 => VideoQuality.SD480,
                4 => VideoQuality.AudioOnly,
                _ => VideoQuality.Best
            };

            // Apply concurrent downloads setting
            if (int.TryParse(ConcurrentDownloadsBox.Text, out int maxConcurrent))
            {
                _downloadService.SetMaxConcurrentDownloads(Math.Clamp(maxConcurrent, 1, 10));
            }

            // Download all URLs in parallel
            var downloadTasks = urls.Select(url => Task.Run(async () =>
            {
                var taskId = _downloadService.AddToQueue(url, new DownloadOptions
                {
                    OutputPath = _outputPath ?? "",
                    Quality = quality,
                    DownloadSubtitles = true,
                    DownloadThumbnail = true
                });

                // Add to visual queue
                await Dispatcher.InvokeAsync(() =>
                {
                    DownloadQueue.Add(new DownloadQueueItem
                    {
                        Id = taskId,
                        Title = url.Length > 50 ? url[..50] + "..." : url,
                        Platform = _downloadService.DetectPlatform(url).ToString(),
                        Status = "Đang tải",
                        Progress = 0
                    });
                    UpdateQueueCount();
                });

                return taskId;
            })).ToList();

            // Wait for all downloads to start
            await Task.WhenAll(downloadTasks);

            if (urls.Count > 1)
            {
                StatusText.Text = $"✓ Đã bắt đầu tải {urls.Count} video!";
            }
        }

        public void AddToQueue_Click(object sender, RoutedEventArgs e)
        {
            var input = UrlTextBox.Text.Trim();
            if (string.IsNullOrEmpty(input))
            {
                MessageBox.Show("Vui lòng nhập URL!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Parse multiple URLs
            var urls = input.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(u => u.Trim())
                .Where(u => !string.IsNullOrEmpty(u) && (u.StartsWith("http://") || u.StartsWith("https://")))
                .ToList();

            foreach (var url in urls)
            {
                var taskId = _downloadService.AddToQueue(url, new DownloadOptions
                {
                    OutputPath = _outputPath ?? ""
                });

                DownloadQueue.Add(new DownloadQueueItem
                {
                    Id = taskId,
                    Title = url.Length > 50 ? url[..50] + "..." : url,
                    Platform = _downloadService.DetectPlatform(url).ToString(),
                    Status = "Đang chờ",
                    Progress = 0
                });
            }
            UpdateQueueCount();
        }

        public void StartAllQueue_Click(object sender, RoutedEventArgs e)
        {
            // Queue tự động xử lý
            StatusText.Text = "▶ Đang xử lý hàng đợi...";
        }

        public void PauseQueue_Click(object sender, RoutedEventArgs e)
        {
            StatusText.Text = "⏸ Đã tạm dừng";
        }

        public void ClearQueue_Click(object sender, RoutedEventArgs e)
        {
            DownloadQueue.Clear();
            UpdateQueueCount();
        }

        private void DownloadService_ProgressChanged(object? sender, DownloadProgressEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                foreach (var item in DownloadQueue)
                {
                    if (item.Id == e.Task.Id)
                    {
                        item.Progress = (int)(e.Task.Progress * 100);
                        item.Status = $"Đang tải {item.Progress}%";
                        break;
                    }
                }
            });
        }

        private void DownloadService_DownloadCompleted(object? sender, DownloadCompletedEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                foreach (var item in DownloadQueue)
                {
                    if (item.Id == e.Task.Id)
                    {
                        item.Status = e.Success ? "✓ Hoàn thành" : "✗ Lỗi";
                        item.Progress = e.Success ? 100 : 0;
                        break;
                    }
                }

                if (e.Success)
                {
                    StatusText.Text = "✓ Tải xong!";
                }
                else
                {
                    StatusText.Text = $"✗ Lỗi: {e.ErrorMessage}";
                }
            });
        }

        private void UpdateQueueCount()
        {
            QueueCountText.Text = DownloadQueue.Count.ToString();
        }

        #endregion

        #region Video Editor Tab Events

        public void OpenVideoEditor_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Video files|*.mp4;*.mkv;*.avi;*.mov;*.webm|All files|*.*"
            };
            if (dialog.ShowDialog() == true)
            {
                LoadVideoToPlayer(dialog.FileName);
            }
        }

        private void LoadVideoToPlayer(string path)
        {
            try
            {
                _currentVideoPath = path;
                VideoPlayer.Source = new Uri(path);
                VideoPlayer.Play();
                _isVideoPlaying = true;
                _videoTimer.Start();
                
                // Hide placeholder, show video
                EditorVideoPlaceholder.Visibility = Visibility.Collapsed;
                VideoInfoOverlay.Visibility = Visibility.Visible;
                VideoInfoText.Text = $"📁 {Path.GetFileName(path)}";
                
                PlayPauseBtn.Content = "⏸";
                StatusText.Text = $"Đã mở: {Path.GetFileName(path)}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không thể mở video: {ex.Message}", "Lỗi");
            }
        }

        public void VideoPlayer_MediaOpened(object sender, RoutedEventArgs e)
        {
            if (VideoPlayer.NaturalDuration.HasTimeSpan)
            {
                _videoDuration = VideoPlayer.NaturalDuration.TimeSpan;
                VideoSlider.Maximum = _videoDuration.TotalSeconds;
                UpdateVideoTime();
            }
        }

        public void VideoPlayer_MediaEnded(object sender, RoutedEventArgs e)
        {
            VideoPlayer.Stop();
            _isVideoPlaying = false;
            PlayPauseBtn.Content = "▶";
            VideoSlider.Value = 0;
        }

        private void VideoTimer_Tick(object? sender, EventArgs e)
        {
            if (!_isDraggingSlider && VideoPlayer.NaturalDuration.HasTimeSpan)
            {
                VideoSlider.Value = VideoPlayer.Position.TotalSeconds;
                UpdateVideoTime();
            }
        }

        private void UpdateVideoTime()
        {
            var current = VideoPlayer.Position;
            VideoTimeText.Text = $"{current:hh\\:mm\\:ss} / {_videoDuration:hh\\:mm\\:ss}";
        }

        public void VideoPlayPause_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_currentVideoPath)) return;

            if (_isVideoPlaying)
            {
                VideoPlayer.Pause();
                _isVideoPlaying = false;
                PlayPauseBtn.Content = "▶";
            }
            else
            {
                VideoPlayer.Play();
                _isVideoPlaying = true;
                PlayPauseBtn.Content = "⏸";
            }
        }

        public void VideoSeekStart_Click(object sender, RoutedEventArgs e)
        {
            VideoPlayer.Position = TimeSpan.Zero;
        }

        public void VideoSeekEnd_Click(object sender, RoutedEventArgs e)
        {
            if (_videoDuration.TotalSeconds > 5)
            {
                VideoPlayer.Position = _videoDuration - TimeSpan.FromSeconds(5);
            }
        }

        public void VideoMute_Click(object sender, RoutedEventArgs e)
        {
            VideoPlayer.IsMuted = !VideoPlayer.IsMuted;
        }

        public void VideoSlider_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            _isDraggingSlider = true;
        }

        public void VideoSlider_PreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            _isDraggingSlider = false;
            VideoPlayer.Position = TimeSpan.FromSeconds(VideoSlider.Value);
        }

        public void VideoSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isDraggingSlider)
            {
                VideoPlayer.Position = TimeSpan.FromSeconds(e.NewValue);
                UpdateVideoTime();
            }
        }

        public async void TrimVideo_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_currentVideoPath))
            {
                MessageBox.Show("Vui lòng mở video trước!", "Lỗi");
                return;
            }

            // TODO: Hiển thị dialog chọn thời gian start/end
            var start = TimeSpan.FromSeconds(10);
            var end = TimeSpan.FromSeconds(30);

            StatusText.Text = "⏳ Đang cắt video...";
            var output = await _videoEditor.TrimVideoAsync(_currentVideoPath, start, end);
            StatusText.Text = $"✓ Đã cắt: {Path.GetFileName(output)}";
        }

        public void MergeVideos_Click(object sender, RoutedEventArgs e)
        {
            // TODO: Implement merge dialog
            MessageBox.Show("Tính năng ghép video sẽ được cập nhật!", "Thông báo");
        }

        public async void ChangeSpeed_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_currentVideoPath)) return;

            StatusText.Text = "⏳ Đang thay đổi tốc độ...";
            var output = await _videoEditor.ChangeSpeedAsync(_currentVideoPath, 1.5); // x1.5
            StatusText.Text = $"✓ Đã hoàn thành: {Path.GetFileName(output)}";
        }

        public void ResizeVideo_Click(object sender, RoutedEventArgs e)
        {
            // TODO: Implement resize dialog
            MessageBox.Show("Tính năng resize sẽ được cập nhật!", "Thông báo");
        }

        public void AddText_Click(object sender, RoutedEventArgs e)
        {
            // TODO: Implement text overlay dialog
            MessageBox.Show("Tính năng thêm text sẽ được cập nhật!", "Thông báo");
        }

        public void AddWatermark_Click(object sender, RoutedEventArgs e)
        {
            // TODO: Implement watermark dialog
            MessageBox.Show("Tính năng thêm watermark sẽ được cập nhật!", "Thông báo");
        }

        public void BurnSubtitles_Click(object sender, RoutedEventArgs e)
        {
            // TODO: Implement subtitle dialog
            MessageBox.Show("Tính năng burn phụ đề sẽ được cập nhật!", "Thông báo");
        }

        public void AddMusic_Click(object sender, RoutedEventArgs e)
        {
            // TODO: Implement music dialog
            MessageBox.Show("Tính năng thêm nhạc sẽ được cập nhật!", "Thông báo");
        }

        public async void ExtractAudio_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_currentVideoPath)) return;

            StatusText.Text = "⏳ Đang trích xuất audio...";
            var output = await _videoEditor.ExtractAudioAsync(_currentVideoPath);
            StatusText.Text = $"✓ Đã trích xuất: {Path.GetFileName(output)}";
        }

        public void ReplaceVoice_Click(object sender, RoutedEventArgs e)
        {
            // TODO: Implement voice replacement
            MessageBox.Show("Tính năng thay voice sẽ được cập nhật!", "Thông báo");
        }

        public async void ApplyFilter_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_currentVideoPath)) return;

            var button = sender as Button;
            var filterName = button?.Tag?.ToString();

            if (Enum.TryParse<VideoFilter>(filterName, out var filter))
            {
                StatusText.Text = $"⏳ Đang áp dụng hiệu ứng {filterName}...";
                var output = await _videoEditor.ApplyFilterAsync(_currentVideoPath, filter);
                StatusText.Text = $"✓ Đã áp dụng: {Path.GetFileName(output)}";
            }
        }

        public async void AutoCutSilence_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_currentVideoPath))
            {
                MessageBox.Show("Vui lòng mở video trước!", "Lỗi");
                return;
            }

            try
            {
                StatusText.Text = "⏳ Đang phân tích và cắt khoảng lặng...";
                var output = await _smartEditor.AutoCutSilenceAsync(_currentVideoPath);
                StatusText.Text = $"✓ Đã cắt: {Path.GetFileName(output)}";
                
                // Mở file sau khi xong
                System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{output}\"");
            }
            catch (Exception ex)
            {
                StatusText.Text = $"❌ Lỗi: {ex.Message}";
                MessageBox.Show($"Lỗi: {ex.Message}", "Lỗi");
            }
        }

        public async void AutoCaptions_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_currentVideoPath))
            {
                MessageBox.Show("Vui lòng mở video trước!", "Lỗi");
                return;
            }

            try
            {
                StatusText.Text = "⏳ Đang nhận dạng giọng nói (Whisper AI)...";
                
                // 1. Extract audio & Transcribe
                var transcript = await _aiService.SpeechToTextAsync(_currentVideoPath, new TranscriptionOptions { Model = "base" });
                
                // 2. Save SRT
                var srtPath = Path.ChangeExtension(_currentVideoPath, ".srt");
                await _aiService.ExportSrtAsync(transcript, srtPath);
                
                StatusText.Text = "⏳ Đang burn phụ đề vào video...";
                
                // 3. Burn-in subtitles
                var output = await _smartEditor.BurnSubtitlesAsync(_currentVideoPath, srtPath);
                
                StatusText.Text = $"✓ Đã thêm sub: {Path.GetFileName(output)}";
                System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{output}\"");
            }
            catch (Exception ex)
            {
                StatusText.Text = $"❌ Lỗi: {ex.Message}";
                MessageBox.Show($"Lỗi: {ex.Message}\n\nĐảm bảo đã cài đặt: pip install openai-whisper", "Lỗi");
            }
        }

        public void AutoBGM_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Vui lòng chọn file nhạc nền!", "Thông báo");
            var openFileDialog = new OpenFileDialog { Filter = "Audio Files|*.mp3;*.wav;*.m4a" };
            if (openFileDialog.ShowDialog() == true)
            {
                // TODO: Implement Auto Ducking logic in SmartEditor
                // await _smartEditor.AddBackgroundMusicAsync(_currentVideoPath, openFileDialog.FileName);
            }
        }

        public async void ExportVideo_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_currentVideoPath)) return;

            var preset = ExportPresetCombo.SelectedIndex switch
            {
                0 => ExportPreset.YouTube1080,
                1 => ExportPreset.YouTube4K,
                2 => ExportPreset.TikTok,
                3 => ExportPreset.Instagram,
                4 => ExportPreset.Facebook,
                5 => ExportPreset.FastPreview,
                _ => ExportPreset.YouTube1080
            };

            StatusText.Text = "⏳ Đang xuất video...";
            var output = await _videoEditor.ExportWithPresetAsync(_currentVideoPath, preset);
            StatusText.Text = $"✓ Đã xuất: {Path.GetFileName(output)}";
        }

        #endregion

        #region Auto Review Tab Events

        public void SelectReviewInput_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Video files|*.mp4;*.mkv;*.avi;*.mov|All files|*.*"
            };
            if (dialog.ShowDialog() == true)
            {
                ReviewInputPath.Text = dialog.FileName;
            }
        }

        public void SelectWatermark_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Image files|*.png;*.jpg;*.jpeg|All files|*.*"
            };
            if (dialog.ShowDialog() == true)
            {
                WatermarkPathBox.Text = dialog.FileName;
            }
        }

        public async void StartAutoReview_Click(object sender, RoutedEventArgs e)
        {
            var inputPath = ReviewInputPath.Text;
            if (string.IsNullOrEmpty(inputPath) || !File.Exists(inputPath))
            {
                MessageBox.Show("Vui lòng chọn video nguồn!", "Lỗi");
                return;
            }

            // Reset UI
            ReviewProgressBar.Value = 0;
            ReviewProgressText.Text = "Đang bắt đầu...";
            ReviewLogText.Text = "";
            ResetSteps();

            var options = new AutoReviewOptions
            {
                GenerateNewVoice = GenerateVoiceCheck.IsChecked == true,
                AddSubtitles = AddSubtitlesCheck.IsChecked == true,
                WatermarkPath = AddWatermarkCheck.IsChecked == true ? WatermarkPathBox.Text : null,
                VoiceSpeed = (int)VoiceSpeedSlider.Value
            };

            // Parse highlight options
            var maxHighlights = MaxHighlightsCombo.SelectedIndex switch
            {
                0 => 5, 1 => 10, 2 => 15, 3 => 20, _ => 10
            };
            options.HighlightOptions.MaxHighlights = maxHighlights;

            try
            {
                var result = await _autoReview.CreateAutoReviewAsync(inputPath, options);
                
                if (result.Success)
                {
                    MessageBox.Show($"✓ Đã tạo video review thành công!\n\nFile: {result.OutputVideo}", 
                        "Hoàn thành", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AutoReview_ProgressChanged(object? sender, AutoReviewProgress e)
        {
            Dispatcher.Invoke(() =>
            {
                ReviewProgressBar.Value = e.Percent;
                ReviewProgressText.Text = e.Message;
                ReviewStageText.Text = $"Bước: {e.Stage}";

                // Update steps
                UpdateStepStatus(e.Stage);
            });
        }

        private void UpdateStepStatus(string stage)
        {
            switch (stage)
            {
                case "analyzing": Step1.Text = "🔄 1. Phân tích video"; break;
                case "cutting": Step1.Text = "✅ 1. Phân tích video"; Step2.Text = "🔄 2. Cắt ghép highlight"; break;
                case "transcribing": Step2.Text = "✅ 2. Cắt ghép highlight"; Step3.Text = "🔄 3. Nhận dạng giọng nói"; break;
                case "voicing": Step3.Text = "✅ 3. Nhận dạng giọng nói"; Step4.Text = "🔄 4. Tạo voice review"; break;
                case "subtitling": Step4.Text = "✅ 4. Tạo voice review"; Step5.Text = "🔄 5. Thêm phụ đề"; break;
                case "exporting": Step5.Text = "✅ 5. Thêm phụ đề"; Step6.Text = "🔄 6. Xuất video final"; break;
                case "completed": Step6.Text = "✅ 6. Xuất video final"; break;
            }
        }

        private void ResetSteps()
        {
            Step1.Text = "⬜ 1. Phân tích video";
            Step2.Text = "⬜ 2. Cắt ghép highlight";
            Step3.Text = "⬜ 3. Nhận dạng giọng nói";
            Step4.Text = "⬜ 4. Tạo voice review";
            Step5.Text = "⬜ 5. Thêm phụ đề";
            Step6.Text = "⬜ 6. Xuất video final";
        }

        private void AddReviewLog(string message)
        {
            Dispatcher.Invoke(() =>
            {
                ReviewLogText.Text += $"\n{DateTime.Now:HH:mm:ss} {message}";
                ReviewLogScroller.ScrollToEnd();
            });
        }

        #endregion

        #region AI Tools Tab Events

        public async void GenerateTTS_Click(object sender, RoutedEventArgs e)
        {
            var text = TTSInputText.Text;
            if (string.IsNullOrEmpty(text))
            {
                MessageBox.Show("Vui lòng nhập văn bản!", "Lỗi");
                return;
            }

            var voiceName = TTSVoiceCombo.SelectedIndex switch
            {
                0 => "vi-VN-HoaiMyNeural",
                1 => "vi-VN-NamMinhNeural",
                2 => "en-US-JennyNeural",
                3 => "ja-JP-NanamiNeural",
                _ => "vi-VN-HoaiMyNeural"
            };

            var dialog = new SaveFileDialog
            {
                Filter = "MP3 files|*.mp3",
                FileName = "voice_output.mp3"
            };

            if (dialog.ShowDialog() == true)
            {
                StatusText.Text = "⏳ Đang tạo voice...";
                try
                {
                    await _aiService.TextToSpeechAsync(text, dialog.FileName, new VoiceOptions
                    {
                        Voice = voiceName
                    });
                    StatusText.Text = "✓ Đã tạo voice!";
                    MessageBox.Show($"Đã lưu: {dialog.FileName}", "Hoàn thành");
                }
                catch (Exception ex)
                {
                    StatusText.Text = "✗ Lỗi tạo voice";
                    MessageBox.Show($"Lỗi: {ex.Message}\n\nHãy đảm bảo đã cài đặt: pip install edge-tts", "Lỗi");
                }
            }
        }

        public void SelectSTTInput_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Audio/Video|*.mp3;*.wav;*.mp4;*.mkv|All files|*.*"
            };
            if (dialog.ShowDialog() == true)
            {
                STTInputPath.Text = dialog.FileName;
            }
        }

        public async void TranscribeAudio_Click(object sender, RoutedEventArgs e)
        {
            var inputPath = STTInputPath.Text;
            if (string.IsNullOrEmpty(inputPath) || !File.Exists(inputPath))
            {
                MessageBox.Show("Vui lòng chọn file audio/video!", "Lỗi");
                return;
            }

            var model = WhisperModelCombo.SelectedIndex switch
            {
                0 => "tiny",
                1 => "base",
                2 => "small",
                3 => "medium",
                4 => "large",
                _ => "base"
            };

            StatusText.Text = "⏳ Đang nhận dạng...";
            STTResultText.Text = "Đang xử lý...";

            try
            {
                var result = await _aiService.SpeechToTextAsync(inputPath, new TranscriptionOptions
                {
                    Model = model
                });

                STTResultText.Text = result.FullText;
                StatusText.Text = $"✓ Nhận dạng xong! Ngôn ngữ: {result.DetectedLanguage}";

                if (ExportSrtCheck.IsChecked == true)
                {
                    var srtPath = Path.ChangeExtension(inputPath, ".srt");
                    await _aiService.ExportSrtAsync(result, srtPath);
                    MessageBox.Show($"Đã lưu phụ đề: {srtPath}", "Hoàn thành");
                }
            }
            catch (Exception ex)
            {
                StatusText.Text = "✗ Lỗi nhận dạng";
                MessageBox.Show($"Lỗi: {ex.Message}\n\nHãy đảm bảo đã cài đặt: pip install openai-whisper", "Lỗi");
            }
        }

        public void SelectSceneInput_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Video files|*.mp4;*.mkv;*.avi;*.mov|All files|*.*"
            };
            if (dialog.ShowDialog() == true)
            {
                SceneInputPath.Text = dialog.FileName;
            }
        }

        public async void DetectScenes_Click(object sender, RoutedEventArgs e)
        {
            var inputPath = SceneInputPath.Text;
            if (string.IsNullOrEmpty(inputPath) || !File.Exists(inputPath))
            {
                MessageBox.Show("Vui lòng chọn video!", "Lỗi");
                return;
            }

            StatusText.Text = "⏳ Đang phát hiện cảnh...";
            SceneResults.Clear();

            try
            {
                var scenes = await _aiService.DetectScenesAsync(inputPath);

                foreach (var scene in scenes)
                {
                    SceneResults.Add(new SceneResultItem
                    {
                        Index = scene.Index,
                        TimeRange = $"{scene.StartTime:mm\\:ss} - {scene.EndTime:mm\\:ss}",
                        Duration = $"({scene.Duration:ss\\.f}s)"
                    });
                }

                StatusText.Text = $"✓ Phát hiện {scenes.Count} cảnh";
            }
            catch (Exception ex)
            {
                StatusText.Text = "✗ Lỗi phát hiện cảnh";
                MessageBox.Show($"Lỗi: {ex.Message}\n\nHãy đảm bảo đã cài đặt: pip install scenedetect[opencv]", "Lỗi");
            }
        }

        public async void FindHighlights_Click(object sender, RoutedEventArgs e)
        {
            var inputPath = SceneInputPath.Text;
            if (string.IsNullOrEmpty(inputPath) || !File.Exists(inputPath))
            {
                MessageBox.Show("Vui lòng chọn video!", "Lỗi");
                return;
            }

            StatusText.Text = "⏳ Đang tìm highlight...";
            SceneResults.Clear();

            try
            {
                var highlights = await _aiService.FindHighlightsAsync(inputPath);

                int idx = 1;
                foreach (var h in highlights)
                {
                    SceneResults.Add(new SceneResultItem
                    {
                        Index = idx++,
                        TimeRange = $"{h.StartTime:mm\\:ss} - {h.EndTime:mm\\:ss}",
                        Duration = $"⭐ {h.Score:F1}"
                    });
                }

                StatusText.Text = $"✓ Tìm thấy {highlights.Count} highlight";
            }
            catch (Exception ex)
            {
                StatusText.Text = "✗ Lỗi tìm highlight";
                MessageBox.Show($"Lỗi: {ex.Message}\n\nHãy đảm bảo đã cài đặt: pip install opencv-python numpy", "Lỗi");
            }
        }

        public void ExtractAllHighlights_Click(object sender, RoutedEventArgs e)
        {
            // TODO: Implement extract all highlights
            MessageBox.Show("Tính năng đang được phát triển!", "Thông báo");
        }

        #endregion

        #region Trend Analysis Events

        private readonly TrendAnalysisService _trendService = new();
        private List<TrendingVideo> _currentTrendingVideos = new();
        private ChannelAnalysis? _currentChannelAnalysis;

        public void TrendPlatformCombo_Changed(object sender, SelectionChangedEventArgs e)
        {
            // Kiểm tra null khi khởi tạo
            if (TrendingVideosList == null) return;
            
            // Reset trending list when platform changes
            _currentTrendingVideos.Clear();
            TrendingVideosList.ItemsSource = null;
        }

        public async void GetTrending_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var platform = (TrendPlatformCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "YouTube";
                var countryItem = TrendCountryCombo.SelectedItem as ComboBoxItem;
                var countryCode = countryItem?.Tag?.ToString() ?? "US";
                
                StatusText.Text = $"🔍 Đang lấy trending {platform}...";

                // Đảm bảo chỉ gắn event handler 1 lần
                _trendService.LogMessage -= TrendService_LogMessage;
                _trendService.LogMessage += TrendService_LogMessage;

                List<TrendingVideo> videos;
                if (platform == "YouTube")
                {
                    videos = await _trendService.GetYouTubeTrendingAsync(countryCode, "0", 30);
                }
                else
                {
                    videos = await _trendService.GetTikTokTrendingAsync(countryCode, 30);
                }

                _currentTrendingVideos = videos;

                // Hiển thị kết quả với rank
                var displayItems = _currentTrendingVideos.Select((v, i) => new TrendingVideoDisplay
                {
                    Rank = $"#{i + 1}",
                    Title = v.Title,
                    Channel = v.Channel,
                    ViewCountFormatted = v.ViewCountFormatted,
                    Url = v.Url
                }).ToList();

                TrendingVideosList.ItemsSource = displayItems;

                // Cập nhật trending topics
                if (_currentTrendingVideos.Count > 0)
                {
                    var topWords = _currentTrendingVideos
                        .SelectMany(v => v.Title.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                        .Where(w => w.Length > 3)
                        .GroupBy(w => w.ToLower())
                        .OrderByDescending(g => g.Count())
                        .Take(15)
                        .Select(g => g.Key);
                    
                    TrendingTopicsText.Text = string.Join(", ", topWords);
                }

                StatusText.Text = $"✅ Đã lấy {_currentTrendingVideos.Count} video trending từ {platform}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Exception: {ex.Message}\n\n{ex.StackTrace}", "Error");
                StatusText.Text = $"❌ Lỗi: {ex.Message}";
            }
        }

        private void TrendService_LogMessage(object? sender, string msg)
        {
            Dispatcher.Invoke(() => StatusText.Text = msg);
        }

        public void TrendingVideosList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (TrendingVideosList.SelectedItem is TrendingVideoDisplay video)
            {
                // Copy URL vào clipboard hoặc mở trong browser
                Clipboard.SetText(video.Url);
                StatusText.Text = $"📋 Đã copy URL: {video.Title}";
            }
        }

        public async void AnalyzeTrends_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_currentTrendingVideos.Count == 0)
                {
                    MessageBox.Show("Hãy lấy trending trước!", "Thông báo");
                    return;
                }

                StatusText.Text = "🤖 Đang phân tích xu hướng...";
                
                var niche = NicheInput.Text;
                var suggestion = await _trendService.GenerateContentSuggestionsAsync(_currentTrendingVideos, null, niche);

                // Cập nhật UI
                if (suggestion.ContentIdeas.Count > 0)
                {
                    ContentIdeasText.Text = string.Join("\n", suggestion.ContentIdeas.Take(10).Select(i => $"• {i}"));
                }

                if (suggestion.TitlePatterns.Count > 0)
                {
                    TitlePatternsText.Text = string.Join("\n", suggestion.TitlePatterns.Select(p => $"• {p}"));
                }

                if (suggestion.SeoTips.Count > 0)
                {
                    SeoTipsText.Text = string.Join("\n", suggestion.SeoTips.Select(t => $"• {t}"));
                }

                // Platform tips
                var platform = (TrendPlatformCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "YouTube";
                if (suggestion.PlatformTips.TryGetValue(platform, out var tips))
                {
                    PlatformTipsText.Text = $"{platform}:\n" + string.Join("\n", tips.Select(t => $"  {t}"));
                }

                StatusText.Text = $"✅ Đã phân tích xong! Optimal length: {suggestion.OptimalLength}";
            }
            catch (Exception ex)
            {
                StatusText.Text = "❌ Lỗi phân tích";
                MessageBox.Show($"Lỗi: {ex.Message}", "Lỗi");
            }
        }

        public async void AnalyzeChannel_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var channelUrl = ChannelUrlInput.Text.Trim();
                if (string.IsNullOrEmpty(channelUrl))
                {
                    MessageBox.Show("Hãy nhập URL kênh!", "Thông báo");
                    return;
                }

                StatusText.Text = "📊 Đang phân tích kênh...";

                _trendService.LogMessage += (s, msg) => Dispatcher.Invoke(() => StatusText.Text = msg);

                _currentChannelAnalysis = await _trendService.AnalyzeYouTubeChannelAsync(channelUrl);

                // Cập nhật UI
                AvgViewsText.Text = FormatNumber(_currentChannelAnalysis.AverageViews);
                MaxViewsText.Text = FormatNumber(_currentChannelAnalysis.MaxViews);
                OptimalLengthText.Text = _currentChannelAnalysis.OptimalDurationRange;
                TotalVideosText.Text = _currentChannelAnalysis.TotalVideos.ToString();

                // Top videos
                TopVideosList.ItemsSource = _currentChannelAnalysis.TopPerformingVideos.Select(v => new TrendingVideoDisplay
                {
                    Title = v.Title,
                    ViewCountFormatted = v.ViewCountFormatted
                }).ToList();

                // Patterns
                if (_currentChannelAnalysis.CommonTitlePatterns.Count > 0)
                {
                    ChannelPatternsText.Text = string.Join("\n", _currentChannelAnalysis.CommonTitlePatterns.Take(10).Select(p => $"• {p}"));
                }

                StatusText.Text = $"✅ Đã phân tích xong kênh - {_currentChannelAnalysis.TotalVideos} video";
            }
            catch (Exception ex)
            {
                StatusText.Text = "❌ Lỗi phân tích kênh";
                MessageBox.Show($"Lỗi: {ex.Message}\n\nHãy đảm bảo URL kênh đúng định dạng và đã cài đặt yt-dlp", "Lỗi");
            }
        }

        private string FormatNumber(long num)
        {
            if (num >= 1_000_000_000) return $"{num / 1_000_000_000.0:F1}B";
            if (num >= 1_000_000) return $"{num / 1_000_000.0:F1}M";
            if (num >= 1_000) return $"{num / 1_000.0:F1}K";
            return num.ToString();
        }

        #endregion

        #region Common Events

        private void OpenSettings_Click(object sender, RoutedEventArgs e)
        {
            // Tạo Settings Window
            var settingsWindow = new Window
            {
                Title = "⚙️ Cài đặt",
                Width = 600,
                Height = 400,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(13, 13, 21)),
                ResizeMode = ResizeMode.NoResize
            };

            var mainGrid = new Grid { Margin = new Thickness(20) };
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Header
            var headerText = new TextBlock
            {
                Text = "⚙️ Cài đặt ứng dụng",
                FontSize = 20,
                FontWeight = FontWeights.Bold,
                Foreground = System.Windows.Media.Brushes.White,
                Margin = new Thickness(0, 0, 0, 20)
            };
            Grid.SetRow(headerText, 0);
            mainGrid.Children.Add(headerText);

            // Content
            var contentStack = new StackPanel { Margin = new Thickness(0) };
            Grid.SetRow(contentStack, 1);

            // Output Path Setting
            var outputPathLabel = new TextBlock
            {
                Text = "📁 Thư mục lưu file (mặc định)",
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = System.Windows.Media.Brushes.White,
                Margin = new Thickness(0, 0, 0, 8)
            };
            contentStack.Children.Add(outputPathLabel);

            var outputPathDesc = new TextBlock
            {
                Text = "Tất cả video tải xuống sẽ được lưu vào thư mục này (theo từng nền tảng: Bilibili/, YouTube/, TikTok/)",
                FontSize = 11,
                Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(139, 139, 167)),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 8)
            };
            contentStack.Children.Add(outputPathDesc);

            var pathGrid = new Grid();
            pathGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            pathGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var outputPathBox = new TextBox
            {
                Text = ViewModel.OutputPath,
                IsReadOnly = true,
                Padding = new Thickness(12, 10, 12, 10),
                FontSize = 13,
                Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(18, 18, 26)),
                Foreground = System.Windows.Media.Brushes.White,
                BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(45, 45, 68)),
                BorderThickness = new Thickness(1)
            };
            Grid.SetColumn(outputPathBox, 0);
            pathGrid.Children.Add(outputPathBox);

            var browseButton = new Button
            {
                Content = "📁 Chọn thư mục",
                Padding = new Thickness(16, 10, 16, 10),
                Margin = new Thickness(10, 0, 0, 0),
                Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(251, 114, 153)),
                Foreground = System.Windows.Media.Brushes.White,
                BorderThickness = new Thickness(0),
                FontWeight = FontWeights.SemiBold,
                Cursor = Cursors.Hand
            };
            Grid.SetColumn(browseButton, 1);
            pathGrid.Children.Add(browseButton);

            browseButton.Click += (s, args) =>
            {
                var dialog = new VistaFolderBrowserDialog
                {
                    Description = "Chọn thư mục lưu video",
                    UseDescriptionForTitle = true,
                    SelectedPath = ViewModel.OutputPath
                };

                if (dialog.ShowDialog() == true)
                {
                    outputPathBox.Text = dialog.SelectedPath;
                }
            };

            contentStack.Children.Add(pathGrid);

            // Open folder button
            var openFolderButton = new Button
            {
                Content = "📂 Mở thư mục lưu",
                Padding = new Thickness(12, 8, 12, 8),
                Margin = new Thickness(0, 10, 0, 0),
                Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0, 212, 170)),
                Foreground = System.Windows.Media.Brushes.White,
                BorderThickness = new Thickness(0),
                FontWeight = FontWeights.SemiBold,
                Cursor = Cursors.Hand,
                HorizontalAlignment = HorizontalAlignment.Left
            };
            openFolderButton.Click += (s, args) =>
            {
                try
                {
                    if (Directory.Exists(ViewModel.OutputPath))
                    {
                        System.Diagnostics.Process.Start("explorer.exe", ViewModel.OutputPath);
                    }
                    else
                    {
                        MessageBox.Show("Thư mục không tồn tại!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Không thể mở thư mục: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            };
            contentStack.Children.Add(openFolderButton);

            // Info about current path
            var currentPathInfo = new TextBlock
            {
                Text = $"📊 Thư mục hiện tại: {ViewModel.OutputPath}",
                FontSize = 11,
                Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(139, 139, 167)),
                Margin = new Thickness(0, 10, 0, 0)
            };
            contentStack.Children.Add(currentPathInfo);

            mainGrid.Children.Add(contentStack);

            // Buttons
            var buttonStack = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 20, 0, 0)
            };
            Grid.SetRow(buttonStack, 2);

            var cancelButton = new Button
            {
                Content = "Hủy",
                Padding = new Thickness(20, 10, 20, 10),
                Background = System.Windows.Media.Brushes.Transparent,
                Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(251, 114, 153)),
                BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(251, 114, 153)),
                BorderThickness = new Thickness(1),
                FontWeight = FontWeights.SemiBold,
                Cursor = Cursors.Hand
            };
            cancelButton.Click += (s, args) => settingsWindow.Close();
            buttonStack.Children.Add(cancelButton);

            var saveButton = new Button
            {
                Content = "💾 Lưu",
                Padding = new Thickness(20, 10, 20, 10),
                Margin = new Thickness(10, 0, 0, 0),
                Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(251, 114, 153)),
                Foreground = System.Windows.Media.Brushes.White,
                BorderThickness = new Thickness(0),
                FontWeight = FontWeights.SemiBold,
                Cursor = Cursors.Hand
            };
            saveButton.Click += (s, args) =>
            {
                var newPath = outputPathBox.Text;
                if (!string.IsNullOrEmpty(newPath) && Directory.Exists(newPath))
                {
                    ViewModel.OutputPath = newPath;
                    _outputPath = newPath;
                    Directory.CreateDirectory(newPath);
                    
                    MessageBox.Show("Đã lưu cài đặt thành công!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                    settingsWindow.Close();
                }
                else
                {
                    MessageBox.Show("Thư mục không tồn tại! Vui lòng chọn thư mục hợp lệ.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            };
            buttonStack.Children.Add(saveButton);

            mainGrid.Children.Add(buttonStack);
            settingsWindow.Content = mainGrid;
            settingsWindow.ShowDialog();
        }

        private void LogToConsole(string message)
        {
            Dispatcher.Invoke(() =>
            {
                CurrentTaskText.Text = message.Length > 80 ? message[..80] + "..." : message;
            });
        }

        #endregion

        #region 📺 Bilibili Tab Events

        public void BiliUrl_GotFocus(object sender, RoutedEventArgs e)
        {
            if (BiliUrlBox.Text == "https://www.bilibili.com/video/BV...")
                BiliUrlBox.Text = "";
        }

        public async void BiliParse_Click(object sender, RoutedEventArgs e)
        {
            string input = BiliUrlBox.Text.Trim();
            if (string.IsNullOrEmpty(input) || input == "https://www.bilibili.com/video/BV...")
            {
                MessageBox.Show("Vui lòng nhập URL video Bilibili!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Parse multiple URLs
            var urls = input.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(u => u.Trim())
                .Where(u => !string.IsNullOrEmpty(u) && u.StartsWith("http"))
                .ToList();

            if (urls.Count == 0)
            {
                MessageBox.Show("Không tìm thấy URL hợp lệ!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var btn = sender as System.Windows.Controls.Button;
            if (btn != null)
            {
                btn.IsEnabled = false;
                btn.Content = "⏳ Đang phân tích...";
            }

            try
            {
                if (urls.Count == 1)
                {
                    // Single URL - show detailed info
                    var videoInfo = await _bilibiliService.GetVideoInfoAsync(urls[0]);
                    
                    BiliVideoInfoPanel.Visibility = Visibility.Visible;
                    BiliVideoTitle.Text = videoInfo.Title;
                    BiliVideoAuthor.Text = $"👤 {videoInfo.Author}";
                    BiliVideoDate.Text = $"📅 {videoInfo.PublishDate:yyyy-MM-dd}";
                    BiliVideoDuration.Text = $"⏱️ {videoInfo.Duration}";
                    BiliVideoPages.Text = $"📑 {videoInfo.PageCount} phần";
                }
                else
                {
                    // Multiple URLs - show summary
                    int successCount = 0;
                    int totalPages = 0;
                    var failedUrls = new List<string>();

                    for (int i = 0; i < urls.Count; i++)
                    {
                        try
                        {
                            var videoInfo = await _bilibiliService.GetVideoInfoAsync(urls[i]);
                            successCount++;
                            totalPages += videoInfo.PageCount;
                        }
                        catch
                        {
                            failedUrls.Add($"URL {i + 1}");
                        }
                    }

                    BiliVideoInfoPanel.Visibility = Visibility.Visible;
                    BiliVideoTitle.Text = $"📋 Phân tích nhiều video ({successCount}/{urls.Count} thành công)";
                    BiliVideoAuthor.Text = $"👤 Nhiều tác giả";
                    BiliVideoDate.Text = $"📅 {DateTime.Now:yyyy-MM-dd}";
                    BiliVideoDuration.Text = $"⏱️ Nhiều video";
                    BiliVideoPages.Text = $"📑 Tổng: {totalPages} phần";

                    if (failedUrls.Count > 0)
                    {
                        MessageBox.Show($"Không thể phân tích: {string.Join(", ", failedUrls)}", 
                            "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi phân tích video:\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                BiliVideoInfoPanel.Visibility = Visibility.Collapsed;
            }
            finally
            {
                if (btn != null)
                {
                    btn.IsEnabled = true;
                    btn.Content = "🔍 Phân tích";
                }
            }
        }

        public async void BiliDownload_Click(object sender, RoutedEventArgs e)
        {
            string input = BiliUrlBox.Text.Trim();
            if (string.IsNullOrEmpty(input) || input == "https://www.bilibili.com/video/BV...")
            {
                MessageBox.Show("Vui lòng nhập URL video Bilibili!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Parse multiple URLs (mỗi link một dòng)
            var urls = input.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(u => u.Trim())
                .Where(u => !string.IsNullOrEmpty(u) && u.StartsWith("http"))
                .ToList();

            if (urls.Count == 0)
            {
                MessageBox.Show("Không tìm thấy URL hợp lệ!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Show info về số lượng URLs sẽ tải
            if (urls.Count > 1)
            {
                var result = MessageBox.Show($"Sẽ tải {urls.Count} video.\nBạn có muốn tiếp tục?", 
                    "Xác nhận", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result != MessageBoxResult.Yes)
                    return;
            }

            var btn = sender as System.Windows.Controls.Button;
            if (btn != null)
            {
                btn.IsEnabled = false;
                btn.Content = "⬇️ ĐANG TẢI...";
            }

            // Tạo CancellationTokenSource mới
            _bilibiliCancellationTokenSource = new CancellationTokenSource();

            BiliProgressPanel.Visibility = Visibility.Visible;
            BiliProgressBar.Value = 0;
            BiliProgressText.Text = "0%";
            BiliCancelButton.IsEnabled = true;

            try
            {
                // Default to HEVC (H.265), with auto-fallback to AVC/AV1 if not available
                string codec = "hevc";

                // Lấy quality từ ComboBox
                int qualityId = 0; // 0 = tốt nhất
                if (BiliQualityCombo.SelectedItem is ComboBoxItem selectedQuality && selectedQuality.Tag != null)
                {
                    qualityId = int.Parse(selectedQuality.Tag.ToString() ?? "0");
                }

                // Tạo options
                var options = new BilibiliDownloadOptions
                {
                    VideoCodec = codec,
                    DownloadDanmaku = false,
                    DownloadCover = false,
                    SkipMux = false,
                    SkipSubtitle = BiliSkipSubCheck.IsChecked == true,

                    // Quality
                    Quality = qualityId,

                    // Custom filename
                    CustomFileName = string.IsNullOrWhiteSpace(BiliCustomNameBox.Text) ? null : BiliCustomNameBox.Text.Trim(),

                    // Download Modes
                    VideoOnly = BiliModeVideo.IsChecked == true,
                    AudioOnly = BiliModeAudio.IsChecked == true,
                    SubtitleOnly = BiliModeSub.IsChecked == true,

                    // Page Selection
                    SelectPage = string.IsNullOrWhiteSpace(BiliSelectPageBox.Text) ? null : BiliSelectPageBox.Text.Trim(),

                    // Authentication
                    Cookie = string.IsNullOrWhiteSpace(BiliCookieBox.Text) ? null : BiliCookieBox.Text.Trim(),

                    // API Mode
                    UseIntlApi = BiliIntlApiCheck.IsChecked == true
                };

                // Sử dụng output path từ settings
                string savePath = Path.Combine(ViewModel.OutputPath, "Bilibili");
                Directory.CreateDirectory(savePath);

                // Download multiple URLs
                int successCount = 0;
                int failCount = 0;
                
                // Phase 1: Đếm tổng số tập thực tế từ tất cả URL
                AppendBiliLog($"[Phân tích] Đang kiểm tra số lượng tập từ {urls.Count} URL...");
                var urlPageCounts = new List<int>();
                int totalEpisodes = 0;
                
                for (int i = 0; i < urls.Count; i++)
                {
                    try
                    {
                        int pageCount = await _bilibiliService.GetPageCountAsync(urls[i]);
                        urlPageCounts.Add(pageCount);
                        totalEpisodes += pageCount;
                        AppendBiliLog($"[URL {i + 1}] {urls[i]} - {pageCount} tập");
                    }
                    catch (Exception ex)
                    {
                        AppendBiliLog($"[URL {i + 1}] Lỗi khi kiểm tra: {ex.Message} - Giả định 1 tập");
                        urlPageCounts.Add(1);
                        totalEpisodes += 1;
                    }
                }
                
                // Set tracking variables với tổng số tập thực tế
                _totalVideos = totalEpisodes;
                _currentVideoIndex = 0;
                
                AppendBiliLog($"[Tổng kết] Tổng cộng {totalEpisodes} tập từ {urls.Count} URL");
                
                // Phase 2: Download từng URL
                for (int i = 0; i < urls.Count; i++)
                {
                    try
                    {
                        // Update options with video index for custom filename
                        options.VideoIndex = i + 1;
                        options.TotalVideos = urls.Count;
                        
                        int episodesInThisUrl = urlPageCounts[i];
                        AppendBiliLog($"[{i + 1}/{urls.Count}] Bắt đầu tải: {urls[i]} ({episodesInThisUrl} tập)");
                        
                        await _bilibiliService.DownloadAsync(urls[i], savePath, options, _bilibiliCancellationTokenSource.Token);
                        
                        // Cập nhật video index sau khi tải xong URL này
                        _currentVideoIndex += episodesInThisUrl;
                        
                        successCount++;
                        AppendBiliLog($"[{i + 1}/{urls.Count}] ✓ Hoàn tất");
                    }
                    catch (OperationCanceledException)
                    {
                        throw; // Re-throw để xử lý ở ngoài
                    }
                    catch (Exception ex)
                    {
                        failCount++;
                        AppendBiliLog($"[{i + 1}/{urls.Count}] ✗ Lỗi: {ex.Message}");
                        MessageBox.Show($"Lỗi tải URL {i + 1}:\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                
                // Kiểm tra xem có bị hủy không
                if (!_bilibiliCancellationTokenSource.Token.IsCancellationRequested)
                {
                    BiliProgressBar.Value = 100;
                    BiliProgressText.Text = "100% - Hoàn tất!";
                    
                    string message = urls.Count == 1 
                        ? $"Tải xuống hoàn tất!\nFile được lưu tại: {savePath}"
                        : $"Tải xuống hoàn tất!\nThành công: {successCount}/{urls.Count}\nThất bại: {failCount}\nThư mục: {savePath}";
                    
                    MessageBox.Show(message, "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (OperationCanceledException)
            {
                // Đã xử lý trong BiliCancel_Click, không cần làm gì thêm
            }
            catch (Exception ex)
            {
                BiliProgressPanel.Visibility = Visibility.Collapsed;
                MessageBox.Show($"Lỗi tải xuống:\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                BiliCancelButton.IsEnabled = false;
                _bilibiliCancellationTokenSource?.Dispose();
                _bilibiliCancellationTokenSource = null;
                
                if (btn != null)
                {
                    btn.IsEnabled = true;
                    btn.Content = "⬇️ Bắt đầu tải xuống";
                }
            }
        }

        public void BiliCancel_Click(object sender, RoutedEventArgs e)
        {
            if (_bilibiliCancellationTokenSource != null && !_bilibiliCancellationTokenSource.IsCancellationRequested)
            {
                _bilibiliCancellationTokenSource.Cancel();
                
                // Ẩn progress panel ngay lập tức
                BiliProgressPanel.Visibility = Visibility.Collapsed;
                
                // Hiện thông báo đã hủy
                MessageBox.Show("Đã hủy tải xuống!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void AppendBiliLog(string message)
        {
            // No-op: log removed from UI
        }

        #endregion

        #region ♪ TikTok Tab Events

        private CancellationTokenSource? _tiktokCancellationTokenSource;

        public void TikTokUrl_GotFocus(object sender, RoutedEventArgs e)
        {
            if (TikTokUrlBox.Text == "https://www.tiktok.com/@username")
                TikTokUrlBox.Text = "";
        }

        public async void TikTokParse_Click(object sender, RoutedEventArgs e)
        {
            string input = TikTokUrlBox.Text.Trim();
            if (string.IsNullOrEmpty(input) || input == "https://www.tiktok.com/@username")
            {
                MessageBox.Show("Vui lòng nhập URL TikTok!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var btn = sender as System.Windows.Controls.Button;
            if (btn != null)
            {
                btn.IsEnabled = false;
                btn.Content = "⏳ Đang phân tích...";
            }

            try
            {
                AppendTikTokLog($"[Phân tích] {input}");
                
                // Detect URL type
                if (input.Contains("/@"))
                {
                    // Profile URL - get profile info using yt-dlp
                    var username = input.Split("/@").Last().Split('?').First().Split('/').First();
                    AppendTikTokLog($"[Đang lấy] Thông tin profile @{username}...");
                    
                    try
                    {
                        var ytDlpPath = Path.Combine(_basePath, "tools", "yt-dlp.exe");
                        if (!File.Exists(ytDlpPath))
                        {
                            AppendTikTokLog("[Tải] Đang tải yt-dlp...");
                            await EnsureYtDlpExists(ytDlpPath);
                        }

                        // Use yt-dlp to get profile info in JSON format
                        var startInfo = new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = ytDlpPath,
                            Arguments = $"-J --flat-playlist \"{input}\"",
                            UseShellExecute = false,
                            RedirectStandardOutput = true,
                            RedirectStandardError = true,
                            CreateNoWindow = true
                        };

                        using var process = System.Diagnostics.Process.Start(startInfo);
                        if (process != null)
                        {
                            var output = await process.StandardOutput.ReadToEndAsync();
                            await process.WaitForExitAsync();

                            try
                            {
                                // Parse JSON response
                                var json = System.Text.Json.JsonDocument.Parse(output);
                                var root = json.RootElement;

                                var videoCount = root.TryGetProperty("playlist_count", out var countProp) ? countProp.GetInt32() : 0;
                                var uploaderName = root.TryGetProperty("title", out var titleProp) ? titleProp.GetString() : $"@{username}";

                                TikTokVideoInfoPanel.Visibility = Visibility.Visible;
                                TikTokVideoTitle.Text = uploaderName ?? $"@{username}";
                                TikTokVideoAuthor.Text = $"👤 @{username}";
                                TikTokVideoCount.Text = $"📊 {videoCount} video";
                                
                                AppendTikTokLog($"[✓] Profile: {uploaderName ?? username}");
                                AppendTikTokLog($"[✓] Videos: {videoCount}");
                            }
                            catch (System.Text.Json.JsonException)
                            {
                                // Fallback to simple count
                                if (int.TryParse(output.Trim(), out int videoCount))
                                {
                                    TikTokVideoInfoPanel.Visibility = Visibility.Visible;
                                    TikTokVideoTitle.Text = $"Profile: @{username}";
                                    TikTokVideoAuthor.Text = $"👤 @{username}";
                                    TikTokVideoCount.Text = $"📊 {videoCount} video";
                                    
                                    AppendTikTokLog($"[✓] Tìm thấy {videoCount} video trong profile");
                                }
                            }
                        }
                    }
                    catch (Exception exProfile)
                    {
                        // Fallback if yt-dlp fails
                        TikTokVideoInfoPanel.Visibility = Visibility.Visible;
                        TikTokVideoTitle.Text = $"Profile: @{username}";
                        TikTokVideoAuthor.Text = $"👤 @{username}";
                        TikTokVideoCount.Text = "📊 Sẽ tải tất cả video công khai";
                        
                        AppendTikTokLog($"[Cảnh báo] Không thể lấy thông tin: {exProfile.Message}");
                    }
                }
                else
                {
                    // Single video - get video info including tags
                    AppendTikTokLog($"[Đang lấy] Thông tin video...");
                    
                    try
                    {
                        var ytDlpPath = Path.Combine(_basePath, "tools", "yt-dlp.exe");
                        if (!File.Exists(ytDlpPath))
                        {
                            AppendTikTokLog("[Tải] Đang tải yt-dlp...");
                            await EnsureYtDlpExists(ytDlpPath);
                        }

                        // Use yt-dlp to get video info in JSON format
                        var startInfo = new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = ytDlpPath,
                            Arguments = $"-J \"{input}\"",
                            UseShellExecute = false,
                            RedirectStandardOutput = true,
                            RedirectStandardError = true,
                            CreateNoWindow = true
                        };

                        using var process = System.Diagnostics.Process.Start(startInfo);
                        if (process != null)
                        {
                            var output = await process.StandardOutput.ReadToEndAsync();
                            await process.WaitForExitAsync();

                            // Parse JSON response
                            var json = System.Text.Json.JsonDocument.Parse(output);
                            var root = json.RootElement;

                            var title = root.TryGetProperty("title", out var titleProp) ? titleProp.GetString() : "Video TikTok";
                            var uploader = root.TryGetProperty("uploader", out var uploaderProp) ? uploaderProp.GetString() : "Unknown";
                            
                            // Extract tags
                            var tags = new List<string>();
                            if (root.TryGetProperty("tags", out var tagsProp) && tagsProp.ValueKind == System.Text.Json.JsonValueKind.Array)
                            {
                                foreach (var tag in tagsProp.EnumerateArray())
                                {
                                    var tagValue = tag.GetString();
                                    if (!string.IsNullOrEmpty(tagValue))
                                    {
                                        tags.Add(tagValue);
                                    }
                                }
                            }

                            TikTokVideoInfoPanel.Visibility = Visibility.Visible;
                            TikTokVideoTitle.Text = title ?? "Video TikTok";
                            TikTokVideoAuthor.Text = $"👤 {uploader}";
                            TikTokVideoCount.Text = "";
                            
                            AppendTikTokLog($"[✓] Tiêu đề: {title}");
                            AppendTikTokLog($"[✓] Tác giả: {uploader}");
                            
                            if (tags.Count > 0)
                            {
                                var tagsText = string.Join(", ", tags.Select(t => $"#{t}"));
                                AppendTikTokLog($"[✓] Tags: {tagsText}");
                            }
                            else
                            {
                                AppendTikTokLog("[!] Không tìm thấy tags");
                            }
                        }
                    }
                    catch (Exception exVideo)
                    {
                        // Fallback if yt-dlp fails
                        TikTokVideoInfoPanel.Visibility = Visibility.Visible;
                        TikTokVideoTitle.Text = "Video TikTok";
                        TikTokVideoAuthor.Text = "📹 Video đơn";
                        TikTokVideoCount.Text = "";
                        
                        AppendTikTokLog($"[Cảnh báo] Không thể lấy thông tin: {exVideo.Message}");
                        AppendTikTokLog("[OK] Phát hiện video đơn");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi phân tích:\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                AppendTikTokLog($"[Lỗi] {ex.Message}");
            }
            finally
            {
                if (btn != null)
                {
                    btn.IsEnabled = true;
                    btn.Content = "🔍 Phân tích";
                }
            }
        }

        public async void TikTokDownload_Click(object sender, RoutedEventArgs e)
        {
            string input = TikTokUrlBox.Text.Trim();
            if (string.IsNullOrEmpty(input) || input == "https://www.tiktok.com/@username")
            {
                MessageBox.Show("Vui lòng nhập URL TikTok!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var btn = sender as System.Windows.Controls.Button;
            if (btn != null)
            {
                btn.IsEnabled = false;
                btn.Content = "⬇️ ĐANG TẢI...";
            }

            _tiktokCancellationTokenSource = new CancellationTokenSource();
            TikTokProgressPanel.Visibility = Visibility.Visible;
            TikTokProgressBar.Value = 0;
            TikTokProgressText.Text = "0%";
            TikTokCancelButton.IsEnabled = true;

            try
            {
                var quality = TikTokQualityCombo.SelectedIndex switch
                {
                    0 => VideoQuality.Best,
                    1 => VideoQuality.HD1080,
                    2 => VideoQuality.HD720,
                    3 => VideoQuality.SD480,
                    4 => VideoQuality.AudioOnly,
                    _ => VideoQuality.Best
                };

                var options = new DownloadOptions
                {
                    OutputPath = Path.Combine(ViewModel.OutputPath, "TikTok"),
                    Quality = quality,
                    DownloadSubtitles = true,
                    DownloadThumbnail = true
                };

                Directory.CreateDirectory(options.OutputPath);

                // Get concurrent downloads setting
                int maxConcurrent = 3;
                if (int.TryParse(TikTokConcurrentBox.Text, out int concurrent))
                {
                    maxConcurrent = Math.Clamp(concurrent, 1, 10);
                }

                AppendTikTokLog($"[Bắt đầu] Đang tải từ: {input}");
                AppendTikTokLog($"[Cài đặt] Chất lượng: {quality}, Song song: {maxConcurrent}, Thư mục: {options.OutputPath}");

                // Parse URLs (support multiple lines)
                var urls = input.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(u => u.Trim())
                    .Where(u => !string.IsNullOrEmpty(u) && u.StartsWith("http"))
                    .ToList();

                // Separate profile/playlist URLs from single video URLs
                var profileUrls = urls.Where(u => u.Contains("/@") && !u.Contains("/video/")).ToList();
                var singleVideoUrls = urls.Except(profileUrls).ToList();

                int totalCount = singleVideoUrls.Count;
                int completedCount = 0;
                var lockObj = new object();

                // Handle profile/playlist URLs separately (they download multiple videos)
                if (profileUrls.Any())
                {
                    foreach (var profileUrl in profileUrls)
                    {
                        await Task.Run(async () =>
                        {
                            await Dispatcher.InvokeAsync(() => AppendTikTokLog($"[Profile] Đang phân tích: {profileUrl}"));
                            
                            var ytDlpPath = Path.Combine(_basePath, "tools", "yt-dlp.exe");
                            if (!File.Exists(ytDlpPath))
                            {
                                await Dispatcher.InvokeAsync(() => AppendTikTokLog("[Tải] Đang tải yt-dlp..."));
                                await EnsureYtDlpExists(ytDlpPath);
                            }

                            // First, get total count from profile
                            int totalProfileVideos = 0;
                            int actualTotal = 0;
                            
                            // Get actual count from profile
                            var countInfo = new System.Diagnostics.ProcessStartInfo
                            {
                                FileName = ytDlpPath,
                                Arguments = $"-J --flat-playlist \"{profileUrl}\"",
                                UseShellExecute = false,
                                RedirectStandardOutput = true,
                                CreateNoWindow = true
                            };

                            using var countProcess = System.Diagnostics.Process.Start(countInfo);
                            if (countProcess != null)
                            {
                                var output = await countProcess.StandardOutput.ReadToEndAsync();
                                await countProcess.WaitForExitAsync();

                                try
                                {
                                    var json = System.Text.Json.JsonDocument.Parse(output);
                                    var root = json.RootElement;
                                    
                                    if (root.TryGetProperty("playlist_count", out var countProp))
                                    {
                                        actualTotal = countProp.GetInt32();
                                    }
                                    else if (root.TryGetProperty("entries", out var entriesProp))
                                    {
                                        actualTotal = entriesProp.GetArrayLength();
                                    }
                                }
                                catch { }
                            }

                            // Apply limit if specified
                            var limitText = await Dispatcher.InvokeAsync(() => TikTokLimitBox.Text);
                            var limitArg = "";
                            
                            if (int.TryParse(limitText, out int limit) && limit > 0)
                            {
                                limitArg = $"--max-downloads {limit}";
                                totalProfileVideos = Math.Min(limit, actualTotal); // Use the smaller number
                                await Dispatcher.InvokeAsync(() => AppendTikTokLog($"[Tổng số] {actualTotal} video, giới hạn tải {limit} video"));
                            }
                            else
                            {
                                totalProfileVideos = actualTotal;
                            }

                            if (totalProfileVideos > 0)
                            {
                                await Dispatcher.InvokeAsync(() => 
                                {
                                    AppendTikTokLog($"[Profile] Tổng số: {totalProfileVideos} video");
                                    TikTokProgressText.Text = $"Profile: 0/{totalProfileVideos} video";
                                });
                            }

                            // Get list of video URLs from profile for parallel download
                            var getUrlsInfo = new System.Diagnostics.ProcessStartInfo
                            {
                                FileName = ytDlpPath,
                                Arguments = $"--flat-playlist --print url {limitArg} \"{profileUrl}\"",
                                UseShellExecute = false,
                                RedirectStandardOutput = true,
                                CreateNoWindow = true
                            };

                            var videoUrls = new List<string>();
                            using (var urlProcess = System.Diagnostics.Process.Start(getUrlsInfo))
                            {
                                if (urlProcess != null)
                                {
                                    while (!urlProcess.StandardOutput.EndOfStream)
                                    {
                                        var url = await urlProcess.StandardOutput.ReadLineAsync();
                                        if (!string.IsNullOrWhiteSpace(url))
                                        {
                                            videoUrls.Add(url.Trim());
                                        }
                                    }
                                    await urlProcess.WaitForExitAsync();
                                }
                            }

                            await Dispatcher.InvokeAsync(() => AppendTikTokLog($"[Profile] Bắt đầu tải {videoUrls.Count} video song song (max {maxConcurrent})..."));

                            // Download videos in parallel
                            var qualityArg = quality switch
                            {
                                VideoQuality.HD1080 => "-f \"bestvideo[height<=1080]+bestaudio/best[height<=1080]\"",
                                VideoQuality.HD720 => "-f \"bestvideo[height<=720]+bestaudio/best[height<=720]\"",
                                VideoQuality.SD480 => "-f \"bestvideo[height<=480]+bestaudio/best[height<=480]\"",
                                VideoQuality.AudioOnly => "-f bestaudio",
                                _ => "-f best"
                            };

                            int profileCompletedCount = 0;
                            var profileLock = new object();
                            var profileSemaphore = new System.Threading.SemaphoreSlim(maxConcurrent);

                            var profileDownloadTasks = videoUrls.Select(async (videoUrl, index) =>
                            {
                                await profileSemaphore.WaitAsync(_tiktokCancellationTokenSource.Token);
                                try
                                {
                                    var arguments = $"{qualityArg} -o \"{options.OutputPath}\\%(title)s.%(ext)s\" \"{videoUrl}\"";
                                    
                                    var startInfo = new System.Diagnostics.ProcessStartInfo
                                    {
                                        FileName = ytDlpPath,
                                        Arguments = arguments,
                                        UseShellExecute = false,
                                        RedirectStandardOutput = true,
                                        RedirectStandardError = true,
                                        CreateNoWindow = true
                                    };

                                    using var process = System.Diagnostics.Process.Start(startInfo);
                                    if (process != null)
                                    {
                                        await process.WaitForExitAsync(_tiktokCancellationTokenSource.Token);
                                        
                                        if (process.ExitCode == 0)
                                        {
                                            lock (profileLock)
                                            {
                                                profileCompletedCount++;
                                                var progress = (double)profileCompletedCount / totalProfileVideos * 100;
                                                Dispatcher.Invoke(() =>
                                                {
                                                    TikTokProgressBar.Value = progress;
                                                    TikTokProgressText.Text = $"Profile: {profileCompletedCount}/{totalProfileVideos} video";
                                                    AppendTikTokLog($"[✓] Video {profileCompletedCount}/{totalProfileVideos}");
                                                });
                                            }
                                        }
                                    }
                                }
                                catch (Exception ex)
                                {
                                    await Dispatcher.InvokeAsync(() => AppendTikTokLog($"[✗] Lỗi video {index + 1}: {ex.Message}"));
                                }
                                finally
                                {
                                    profileSemaphore.Release();
                                }
                            }).ToList();

                            await Task.WhenAll(profileDownloadTasks);
                            
                            await Dispatcher.InvokeAsync(() => AppendTikTokLog($"[✓] Profile hoàn tất: {profileCompletedCount}/{totalProfileVideos} video"));
                        });
                    }
                    
                    if (!singleVideoUrls.Any())
                    {
                        TikTokProgressBar.Value = 100;
                        TikTokProgressText.Text = "Hoàn tất profile downloads!";
                        AppendTikTokLog($"[✓] HOÀN TẤT tải profile!");
                        MessageBox.Show($"Đã tải xong profile(s)!\nLưu tại: {options.OutputPath}", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }
                }

                // Download single videos with parallel limit
                if (singleVideoUrls.Any())
                {
                    AppendTikTokLog($"[Video] Đang tải {totalCount} video đơn...");
                    TikTokProgressBar.Value = 0;
                    TikTokProgressText.Text = $"0/{totalCount} video";
                    
                    var semaphore = new System.Threading.SemaphoreSlim(maxConcurrent);
                    var downloadTasks = singleVideoUrls.Select(async url =>
                {
                    await semaphore.WaitAsync(_tiktokCancellationTokenSource.Token);
                    try
                    {
                        await Dispatcher.InvokeAsync(() => AppendTikTokLog($"[↓] Đang tải: {url}"));
                        
                        // Use yt-dlp directly for better control
                        var ytDlpPath = Path.Combine(_basePath, "tools", "yt-dlp.exe");
                        if (!File.Exists(ytDlpPath))
                        {
                            await Dispatcher.InvokeAsync(() => AppendTikTokLog("[Tải] Đang tải yt-dlp..."));
                            await EnsureYtDlpExists(ytDlpPath);
                        }

                        var qualityArg = quality switch
                        {
                            VideoQuality.HD1080 => "-f \"bestvideo[height<=1080]+bestaudio/best[height<=1080]\"",
                            VideoQuality.HD720 => "-f \"bestvideo[height<=720]+bestaudio/best[height<=720]\"",
                            VideoQuality.SD480 => "-f \"bestvideo[height<=480]+bestaudio/best[height<=480]\"",
                            VideoQuality.AudioOnly => "-f bestaudio",
                            _ => "-f best"
                        };

                        // Add limit argument for profile URLs
                        var limitArg = "";
                        if (url.Contains("/@") && !url.Contains("/video/"))
                        {
                            if (int.TryParse(TikTokLimitBox.Text, out int limit) && limit > 0)
                            {
                                limitArg = $"--max-downloads {limit}";
                            }
                        }

                        var arguments = $"{qualityArg} {limitArg} -o \"{options.OutputPath}\\%(title)s.%(ext)s\" \"{url}\"";
                        
                        var startInfo = new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = ytDlpPath,
                            Arguments = arguments,
                            UseShellExecute = false,
                            RedirectStandardOutput = true,
                            RedirectStandardError = true,
                            CreateNoWindow = true
                        };

                        using var process = System.Diagnostics.Process.Start(startInfo);
                        if (process != null)
                        {
                            await process.WaitForExitAsync(_tiktokCancellationTokenSource.Token);
                            
                            if (process.ExitCode == 0)
                            {
                                lock (lockObj)
                                {
                                    completedCount++;
                                    var progress = (double)completedCount / totalCount * 100;
                                    Dispatcher.Invoke(() =>
                                    {
                                        TikTokProgressBar.Value = progress;
                                        TikTokProgressText.Text = $"{completedCount}/{totalCount} video";
                                        AppendTikTokLog($"[✓] Hoàn tất: {url} ({completedCount}/{totalCount})");
                                    });
                                }
                            }
                            else
                            {
                                var error = await process.StandardError.ReadToEndAsync();
                                await Dispatcher.InvokeAsync(() => AppendTikTokLog($"[✗] Lỗi: {error}"));
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        await Dispatcher.InvokeAsync(() => AppendTikTokLog($"[✗] Lỗi tải {url}: {ex.Message}"));
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                }).ToList();

                await Task.WhenAll(downloadTasks);

                TikTokProgressBar.Value = 100;
                TikTokProgressText.Text = $"{completedCount}/{totalCount} video - Hoàn tất!";
                AppendTikTokLog($"[✓] HOÀN TẤT! Đã tải {completedCount}/{totalCount} video");
                
                MessageBox.Show($"Đã tải xong {completedCount}/{totalCount} video!\nLưu tại: {options.OutputPath}", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (OperationCanceledException)
            {
                TikTokProgressPanel.Visibility = Visibility.Collapsed;
                AppendTikTokLog("[✖] Đã hủy bởi người dùng");
            }
            catch (Exception ex)
            {
                TikTokProgressPanel.Visibility = Visibility.Collapsed;
                MessageBox.Show($"Lỗi tải xuống:\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                AppendTikTokLog($"[✗] Lỗi: {ex.Message}");
            }
            finally
            {
                TikTokCancelButton.IsEnabled = false;
                _tiktokCancellationTokenSource?.Dispose();
                _tiktokCancellationTokenSource = null;
                
                if (btn != null)
                {
                    btn.IsEnabled = true;
                    btn.Content = "⬇️ TẢI NGAY";
                }
            }
        }

        public void TikTokCancel_Click(object sender, RoutedEventArgs e)
        {
            if (_tiktokCancellationTokenSource != null && !_tiktokCancellationTokenSource.IsCancellationRequested)
            {
                _tiktokCancellationTokenSource.Cancel();
                TikTokProgressPanel.Visibility = Visibility.Collapsed;
                MessageBox.Show("Đã hủy tải xuống!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                AppendTikTokLog("[✖] Đã hủy bởi người dùng");
            }
        }

        private void AppendTikTokLog(string message)
        {
            TikTokLogBox.AppendText($"{DateTime.Now:HH:mm:ss} {message}\n");
            TikTokLogBox.ScrollToEnd();
        }

        #endregion

        #region === YOUTUBE TAB ===

        public async void YouTubeParse_Click(object sender, RoutedEventArgs e)
        {
            string input = YouTubeUrlBox.Text.Trim();
            if (string.IsNullOrEmpty(input))
            {
                MessageBox.Show("Vui lòng nhập URL YouTube!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var btn = sender as System.Windows.Controls.Button;
            if (btn != null)
            {
                btn.IsEnabled = false;
                btn.Content = "⏳ Đang phân tích...";
            }

            try
            {
                AppendYouTubeLog($"[Phân tích] {input}");
                
                // Detect URL type
                var isPlaylist = input.Contains("playlist?list=") || input.Contains("&list=");
                var isChannel = input.Contains("/@") || input.Contains("/channel/") || input.Contains("/c/") || input.Contains("/user/");
                
                var ytDlpPath = Path.Combine(_basePath, "tools", "yt-dlp.exe");
                if (!File.Exists(ytDlpPath))
                {
                    AppendYouTubeLog("[Tải] Đang tải yt-dlp...");
                    await EnsureYtDlpExists(ytDlpPath);
                }

                // Use yt-dlp to get info in JSON format
                var args = isPlaylist || isChannel ? "-J --flat-playlist" : "-J";
                var startInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = ytDlpPath,
                    Arguments = $"{args} \"{input}\"",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using var process = System.Diagnostics.Process.Start(startInfo);
                if (process != null)
                {
                    var output = await process.StandardOutput.ReadToEndAsync();
                    await process.WaitForExitAsync();

                    try
                    {
                        // Parse JSON response
                        var json = System.Text.Json.JsonDocument.Parse(output);
                        var root = json.RootElement;

                        if (isPlaylist || isChannel)
                        {
                            // Playlist or Channel
                            var title = root.TryGetProperty("title", out var titleProp) ? titleProp.GetString() : "Playlist";
                            var videoCount = 0;
                            
                            if (root.TryGetProperty("playlist_count", out var countProp))
                            {
                                videoCount = countProp.GetInt32();
                            }
                            else if (root.TryGetProperty("entries", out var entriesProp))
                            {
                                videoCount = entriesProp.GetArrayLength();
                            }

                            var uploader = root.TryGetProperty("uploader", out var uploaderProp) ? uploaderProp.GetString() : "";

                            YouTubeVideoInfoPanel.Visibility = Visibility.Visible;
                            YouTubeVideoTitle.Text = title ?? "Playlist/Channel";
                            YouTubeVideoAuthor.Text = !string.IsNullOrEmpty(uploader) ? $"👤 {uploader}" : "👤 Unknown";
                            YouTubeVideoInfo.Text = $"📊 {videoCount} video";
                            
                            AppendYouTubeLog($"[✓] Tên: {title}");
                            AppendYouTubeLog($"[✓] Kênh: {uploader}");
                            AppendYouTubeLog($"[✓] Tổng số: {videoCount} video");
                        }
                        else
                        {
                            // Single video
                            var title = root.TryGetProperty("title", out var titleProp) ? titleProp.GetString() : "Video";
                            var uploader = root.TryGetProperty("uploader", out var uploaderProp) ? uploaderProp.GetString() : "Unknown";
                            var duration = root.TryGetProperty("duration", out var durationProp) ? durationProp.GetInt32() : 0;
                            var viewCount = root.TryGetProperty("view_count", out var viewProp) ? viewProp.GetInt64() : 0;

                            YouTubeVideoInfoPanel.Visibility = Visibility.Visible;
                            YouTubeVideoTitle.Text = title ?? "Video";
                            YouTubeVideoAuthor.Text = $"👤 {uploader}";
                            YouTubeVideoInfo.Text = $"⏱️ {TimeSpan.FromSeconds(duration):mm\\:ss} | 👁️ {FormatNumber(viewCount)} views";
                            
                            AppendYouTubeLog($"[✓] Tiêu đề: {title}");
                            AppendYouTubeLog($"[✓] Kênh: {uploader}");
                            AppendYouTubeLog($"[✓] Thời lượng: {TimeSpan.FromSeconds(duration):mm\\:ss}");
                            AppendYouTubeLog($"[✓] Lượt xem: {FormatNumber(viewCount)}");
                        }
                    }
                    catch (System.Text.Json.JsonException ex)
                    {
                        YouTubeVideoInfoPanel.Visibility = Visibility.Visible;
                        YouTubeVideoTitle.Text = "Video YouTube";
                        YouTubeVideoAuthor.Text = "📹 Phát hiện video";
                        YouTubeVideoInfo.Text = "";
                        
                        AppendYouTubeLog($"[Cảnh báo] Không parse được JSON: {ex.Message}");
                        AppendYouTubeLog("[OK] Có thể tải xuống");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi phân tích:\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                AppendYouTubeLog($"[Lỗi] {ex.Message}");
            }
            finally
            {
                if (btn != null)
                {
                    btn.IsEnabled = true;
                    btn.Content = "🔍 Phân tích";
                }
            }
        }

        public async void YouTubeDownload_Click(object sender, RoutedEventArgs e)
        {
            string input = YouTubeUrlBox.Text.Trim();
            if (string.IsNullOrEmpty(input))
            {
                MessageBox.Show("Vui lòng nhập URL YouTube!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var btn = sender as System.Windows.Controls.Button;
            if (btn != null)
            {
                btn.IsEnabled = false;
                btn.Content = "⬇️ ĐANG TẢI...";
            }

            _youtubeCancellationTokenSource = new CancellationTokenSource();
            YouTubeProgressPanel.Visibility = Visibility.Visible;
            YouTubeProgressBar.Value = 0;
            YouTubeProgressText.Text = "0%";
            YouTubeCancelButton.IsEnabled = true;

            try
            {
                var quality = YouTubeQualityCombo.SelectedIndex switch
                {
                    0 => VideoQuality.Best,
                    1 => VideoQuality.Best,      // 4K -> Best
                    2 => VideoQuality.Best,      // 2K -> Best
                    3 => VideoQuality.HD1080,
                    4 => VideoQuality.HD720,
                    5 => VideoQuality.SD480,
                    6 => VideoQuality.SD480,     // 360p -> 480p
                    7 => VideoQuality.AudioOnly,
                    _ => VideoQuality.Best
                };

                var options = new DownloadOptions
                {
                    OutputPath = Path.Combine(ViewModel.OutputPath, "YouTube"),
                    Quality = quality,
                    DownloadSubtitles = YouTubeSubtitlesCheck.IsChecked == true,
                    DownloadThumbnail = YouTubeThumbnailCheck.IsChecked == true
                };

                Directory.CreateDirectory(options.OutputPath);

                int maxConcurrent = 3;
                if (int.TryParse(YouTubeConcurrentBox.Text, out int concurrent))
                {
                    maxConcurrent = Math.Clamp(concurrent, 1, 10);
                }

                AppendYouTubeLog($"[Bắt đầu] {input}");
                AppendYouTubeLog($"[Cài đặt] Chất lượng: {quality}, Song song: {maxConcurrent}");

                var urls = input.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(u => u.Trim())
                    .Where(u => !string.IsNullOrEmpty(u) && u.StartsWith("http"))
                    .ToList();

                var playlistUrls = urls.Where(u => u.Contains("playlist?list=") || u.Contains("/@") || u.Contains("/channel/")).ToList();
                var singleVideoUrls = urls.Except(playlistUrls).ToList();

                int completedCount = 0;

                // Handle playlists (simplified version - uses yt-dlp built-in parallel)
                if (playlistUrls.Any())
                {
                    foreach (var url in playlistUrls)
                    {
                        AppendYouTubeLog($"[Playlist] {url}");
                        YouTubeProgressText.Text = "Đang phân tích playlist...";
                        
                        var ytDlpPath = Path.Combine(_basePath, "tools", "yt-dlp.exe");
                        
                        if (!File.Exists(ytDlpPath))
                        {
                            AppendYouTubeLog("[Tải] Đang tải yt-dlp...");
                            await EnsureYtDlpExists(ytDlpPath);
                        }
                        
                        var qualityArg = quality switch
                        {
                            VideoQuality.Best => "",  // No format selection = best available with auto merge
                            VideoQuality.HD1080 => "-f \"bestvideo[height<=1080]+bestaudio/best[height<=1080]\"",
                            VideoQuality.HD720 => "-f \"bestvideo[height<=720]+bestaudio/best[height<=720]\"",
                            VideoQuality.SD480 => "-f \"bestvideo[height<=480]+bestaudio/best[height<=480]\"",
                            VideoQuality.AudioOnly => "-f bestaudio",
                            _ => ""  // Default to best
                        };

                        var subsArg = YouTubeSubtitlesCheck.IsChecked == true ? "--write-auto-subs --sub-langs \"vi,en\" --ignore-errors" : "";
                        var limitArg = !string.IsNullOrEmpty(YouTubeLimitBox.Text) ? $"--max-downloads {YouTubeLimitBox.Text}" : "";
                        
                        var args = $"{qualityArg} {subsArg} {limitArg} --no-warnings -o \"{options.OutputPath}\\%(title)s.%(ext)s\" \"{url}\"";
                        
                        AppendYouTubeLog($"[Command] yt-dlp {args}");
                        
                        var psi = new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = ytDlpPath,
                            Arguments = args,
                            UseShellExecute = false,
                            RedirectStandardOutput = true,
                            RedirectStandardError = true,
                            CreateNoWindow = true
                        };

                        using var proc = System.Diagnostics.Process.Start(psi);
                        if (proc != null)
                        {
                            int playlistCompleted = 0;
                            int playlistTotal = 0;
                            
                            // Read output asynchronously
                            var outputTask = Task.Run(async () =>
                            {
                                while (!proc.StandardOutput.EndOfStream)
                                {
                                    var line = await proc.StandardOutput.ReadLineAsync();
                                    if (!string.IsNullOrEmpty(line))
                                    {
                                        Dispatcher.Invoke(() => AppendYouTubeLog(line));
                                        
                                        // Parse progress from yt-dlp output: "[download] Downloading item 1 of 50"
                                        if (line.Contains("[download] Downloading item"))
                                        {
                                            var match = System.Text.RegularExpressions.Regex.Match(line, @"item (\d+) of (\d+)");
                                            if (match.Success)
                                            {
                                                playlistCompleted = int.Parse(match.Groups[1].Value);
                                                playlistTotal = int.Parse(match.Groups[2].Value);
                                                Dispatcher.Invoke(() => 
                                                {
                                                    var progressText = singleVideoUrls.Any() 
                                                        ? $"Playlist: {playlistCompleted}/{playlistTotal} | Còn {singleVideoUrls.Count} video đơn"
                                                        : $"{playlistCompleted}/{playlistTotal} video";
                                                    YouTubeProgressText.Text = progressText;
                                                    YouTubeProgressBar.Value = (double)playlistCompleted / playlistTotal * 100;
                                                });
                                            }
                                        }
                                        // Also check for "Downloading video X of Y"
                                        else if (line.Contains("Downloading video"))
                                        {
                                            var match = System.Text.RegularExpressions.Regex.Match(line, @"video (\d+) of (\d+)");
                                            if (match.Success)
                                            {
                                                playlistCompleted = int.Parse(match.Groups[1].Value);
                                                playlistTotal = int.Parse(match.Groups[2].Value);
                                                Dispatcher.Invoke(() => 
                                                {
                                                    var progressText = singleVideoUrls.Any() 
                                                        ? $"Playlist: {playlistCompleted}/{playlistTotal} | Còn {singleVideoUrls.Count} video đơn"
                                                        : $"{playlistCompleted}/{playlistTotal} video";
                                                    YouTubeProgressText.Text = progressText;
                                                    YouTubeProgressBar.Value = (double)playlistCompleted / playlistTotal * 100;
                                                });
                                            }
                                        }
                                    }
                                }
                            });

                            await proc.WaitForExitAsync(_youtubeCancellationTokenSource.Token);
                            await outputTask;
                            
                            if (proc.ExitCode == 0)
                            {
                                AppendYouTubeLog($"[✓] Playlist hoàn tất");
                            }
                            else
                            {
                                var error = await proc.StandardError.ReadToEndAsync();
                                AppendYouTubeLog($"[✗] Lỗi: {error}");
                            }
                        }
                    }
                }

                // Handle single videos
                if (singleVideoUrls.Any())
                {
                    AppendYouTubeLog($"[Video] Tải {singleVideoUrls.Count} video đơn...");
                    YouTubeProgressText.Text = $"0/{singleVideoUrls.Count} video đơn";
                    YouTubeProgressBar.Value = 0;
                    
                    var ytDlpPath = Path.Combine(_basePath, "tools", "yt-dlp.exe");
                    if (!File.Exists(ytDlpPath))
                    {
                        AppendYouTubeLog("[Tải] Đang tải yt-dlp...");
                        await EnsureYtDlpExists(ytDlpPath);
                    }
                    
                    var semaphore = new System.Threading.SemaphoreSlim(maxConcurrent);
                    var lockObj = new object();
                    
                    var tasks = singleVideoUrls.Select(async url =>
                    {
                        await semaphore.WaitAsync(_youtubeCancellationTokenSource.Token);
                        try
                        {
                            var qualityArg = quality switch
                            {
                                VideoQuality.Best => "",  // No format selection = best available with auto merge
                                VideoQuality.HD1080 => "-f \"bestvideo[height<=1080]+bestaudio/best[height<=1080]\"",
                                VideoQuality.HD720 => "-f \"bestvideo[height<=720]+bestaudio/best[height<=720]\"",
                                VideoQuality.SD480 => "-f \"bestvideo[height<=480]+bestaudio/best[height<=480]\"",
                                VideoQuality.AudioOnly => "-f bestaudio",
                                _ => ""  // Default to best
                            };

                            var subsArg = YouTubeSubtitlesCheck.IsChecked == true ? "--write-auto-subs --sub-langs \"vi,en\" --ignore-errors" : "";
                            var args = $"{qualityArg} {subsArg} --no-warnings -o \"{options.OutputPath}\\%(title)s.%(ext)s\" \"{url}\"";
                            
                            Dispatcher.Invoke(() => AppendYouTubeLog($"[Tải] {url}"));
                            
                            var psi = new System.Diagnostics.ProcessStartInfo
                            {
                                FileName = ytDlpPath,
                                Arguments = args,
                                UseShellExecute = false,
                                RedirectStandardOutput = true,
                                RedirectStandardError = true,
                                CreateNoWindow = true
                            };

                            using var proc = System.Diagnostics.Process.Start(psi);
                            if (proc != null)
                            {
                                // Read output asynchronously
                                var outputTask = Task.Run(async () =>
                                {
                                    while (!proc.StandardOutput.EndOfStream)
                                    {
                                        var line = await proc.StandardOutput.ReadLineAsync();
                                        if (!string.IsNullOrEmpty(line) && (line.Contains("Downloading") || line.Contains("100%") || line.Contains("error")))
                                        {
                                            Dispatcher.Invoke(() => AppendYouTubeLog(line));
                                        }
                                    }
                                });

                                await proc.WaitForExitAsync(_youtubeCancellationTokenSource.Token);
                                await outputTask;
                                
                                if (proc.ExitCode == 0)
                                {
                                    lock (lockObj)
                                    {
                                        completedCount++;
                                        var progress = (double)completedCount / singleVideoUrls.Count * 100;
                                        Dispatcher.Invoke(() =>
                                        {
                                            YouTubeProgressBar.Value = progress;
                                            YouTubeProgressText.Text = $"{completedCount}/{singleVideoUrls.Count} video";
                                            AppendYouTubeLog($"[✓] {completedCount}/{singleVideoUrls.Count}");
                                        });
                                    }
                                }
                                else
                                {
                                    var error = await proc.StandardError.ReadToEndAsync();
                                    Dispatcher.Invoke(() => AppendYouTubeLog($"[✗] Lỗi: {error}"));
                                }
                            }
                        }
                        finally
                        {
                            semaphore.Release();
                        }
                    }).ToList();

                    await Task.WhenAll(tasks);
                }

                YouTubeProgressBar.Value = 100;
                YouTubeProgressText.Text = "Hoàn tất!";
                AppendYouTubeLog($"[✓] HOÀN TẤT!");
                MessageBox.Show($"Đã tải xong!\nLưu tại: {options.OutputPath}", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (OperationCanceledException)
            {
                YouTubeProgressPanel.Visibility = Visibility.Collapsed;
                AppendYouTubeLog("[✖] Đã hủy");
            }
            catch (Exception ex)
            {
                YouTubeProgressPanel.Visibility = Visibility.Collapsed;
                MessageBox.Show($"Lỗi: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                AppendYouTubeLog($"[✗] {ex.Message}");
            }
            finally
            {
                YouTubeCancelButton.IsEnabled = false;
                _youtubeCancellationTokenSource?.Dispose();
                _youtubeCancellationTokenSource = null;
                
                if (btn != null)
                {
                    btn.IsEnabled = true;
                    btn.Content = "⬇️ TẢI NGAY";
                }
            }
        }

        public void YouTubeCancel_Click(object sender, RoutedEventArgs e)
        {
            _youtubeCancellationTokenSource?.Cancel();
            YouTubeProgressPanel.Visibility = Visibility.Collapsed;
            AppendYouTubeLog("[✖] Đã hủy");
        }

        private void AppendYouTubeLog(string message)
        {
            YouTubeLogBox.AppendText($"{DateTime.Now:HH:mm:ss} {message}\n");
            YouTubeLogBox.ScrollToEnd();
        }

        #endregion

        private async Task EnsureYtDlpExists(string ytDlpPath)
        {
            var toolsDir = Path.GetDirectoryName(ytDlpPath);
            if (!string.IsNullOrEmpty(toolsDir))
                Directory.CreateDirectory(toolsDir);

            using var client = new System.Net.Http.HttpClient();
            var downloadUrl = "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe";
            
            var bytes = await client.GetByteArrayAsync(downloadUrl);
            await File.WriteAllBytesAsync(ytDlpPath, bytes);
        }

        private string FormatNumber(int number)
        {
            if (number >= 1000000)
                return $"{number / 1000000.0:F1}M";
            if (number >= 1000)
                return $"{number / 1000.0:F1}K";
            return number.ToString();
        }

        private void Hyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
                e.Handled = true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Không thể mở link: {ex.Message}");
            }
        }
    }

    #region View Models

    public class DownloadQueueItem : System.ComponentModel.INotifyPropertyChanged
    {
        public string Id { get; set; } = "";
        
        private string _title = "";
        public string Title { get => _title; set { _title = value; OnPropertyChanged(nameof(Title)); } }
        
        private string _platform = "";
        public string Platform { get => _platform; set { _platform = value; OnPropertyChanged(nameof(Platform)); } }
        
        private string _status = "";
        public string Status { get => _status; set { _status = value; OnPropertyChanged(nameof(Status)); } }
        
        private int _progress;
        public int Progress { get => _progress; set { _progress = value; OnPropertyChanged(nameof(Progress)); } }

        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(name));
    }

    public class SceneResultItem
    {
        public int Index { get; set; }
        public string TimeRange { get; set; } = "";
        public string Duration { get; set; } = "";
    }

    public class TrendingVideoDisplay
    {
        public string Rank { get; set; } = "";
        public string Title { get; set; } = "";
        public string Channel { get; set; } = "";
        public string ViewCountFormatted { get; set; } = "";
        public string Url { get; set; } = "";
    }

    #endregion
}
