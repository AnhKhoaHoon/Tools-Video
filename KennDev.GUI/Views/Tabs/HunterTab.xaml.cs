using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Web.WebView2.Wpf;

namespace KennDev.GUI.Views.Tabs
{
    public partial class HunterTab : UserControl
    {
        public HunterTab()
        {
            InitializeComponent();
        }

        // ═══ Control Properties ═══
        public TextBox HunterKeywordBoxControl => HunterKeywordBox;
        public RadioButton HuntBilibiliCheckControl => HuntBilibiliCheck;
        public RadioButton HuntDouyinCheckControl => HuntDouyinCheck;
        public RadioButton HuntTikTokCheckControl => HuntTikTokCheck;
        public RadioButton HuntYouTubeCheckControl => HuntYouTubeCheck;
        public ComboBox MinViewsComboControl => MinViewsCombo;
        public ComboBox MaxResultsComboControl => MaxResultsCombo;
        public ItemsControl TrendingKeywordsListControl => TrendingKeywordsList;
        public TextBlock HuntResultCountControl => HuntResultCount;
        public CheckBox SelectAllHuntedCheckControl => SelectAllHuntedCheck;
        public TextBlock SelectedHuntedCountControl => SelectedHuntedCount;
        public ListBox HuntedVideosListControl => HuntedVideosList;
        public TextBlock PreviewVideoTitleControl => PreviewVideoTitle;
        public MediaElement VideoPreviewPlayerControl => VideoPreviewPlayer;
        public WebView2 VideoPreviewBrowserControl => VideoPreviewBrowser;
        public Border VideoPlaceholderControl => VideoPlaceholder;
        public Border VideoLoadingIndicatorControl => VideoLoadingIndicator;
        public TextBlock VideoCurrentTimeControl => VideoCurrentTime;
        public Slider VideoProgressSliderControl => VideoProgressSlider;
        public TextBlock VideoTotalTimeControl => VideoTotalTime;
        public Button MuteButtonControl => MuteButton;
        public Slider VolumeSliderControl => VolumeSlider;
        public Button PlayPauseButtonControl => PlayPauseButton;
        public ComboBox PlaybackSpeedComboControl => PlaybackSpeedCombo;
        public TextBlock PreviewAuthorControl => PreviewAuthor;
        public TextBlock PreviewPlatformControl => PreviewPlatform;
        public TextBlock PreviewViewsControl => PreviewViews;
        public TextBlock PreviewDescriptionControl => PreviewDescription;
        public TextBlock HunterStatusTextControl => HunterStatusText;

        // ═══ Event Handler Delegates ═══
        private void StartHunt_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.StartHunt_Click(sender, e);
        }

        private void QuickKeyword_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.QuickKeyword_Click(sender, e);
        }

        private void RefreshTrending_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.RefreshTrending_Click(sender, e);
        }

        private void TrendingKeyword_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.TrendingKeyword_Click(sender, e);
        }

        private void SelectAllHunted_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.SelectAllHunted_Click(sender, e);
        }

        private void HuntedVideosList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.HuntedVideosList_SelectionChanged(sender, e);
        }

        private void HuntedVideosList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.HuntedVideosList_MouseDoubleClick(sender, e);
        }

        private void VideoPreviewPlayer_MediaEnded(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.VideoPreviewPlayer_MediaEnded(sender, e);
        }

        private void VideoPreviewPlayer_MediaOpened(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.VideoPreviewPlayer_MediaOpened(sender, e);
        }

        private void VideoProgressSlider_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.VideoProgressSlider_PreviewMouseDown(sender, e);
        }

        private void VideoProgressSlider_PreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.VideoProgressSlider_PreviewMouseUp(sender, e);
        }

        private void MuteButton_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.MuteButton_Click(sender, e);
        }

        private void VolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.VolumeSlider_ValueChanged(sender, e);
        }

        private void VideoRewind_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.VideoRewind_Click(sender, e);
        }

        private void PlayPauseButton_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.PlayPauseButton_Click(sender, e);
        }

        private void VideoForward_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.VideoForward_Click(sender, e);
        }

        private void PlaybackSpeedCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.PlaybackSpeedCombo_SelectionChanged(sender, e);
        }

        private void OpenInBrowser_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.OpenInBrowser_Click(sender, e);
        }

        private void DownloadPreviewVideo_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.DownloadPreviewVideo_Click(sender, e);
        }

        private void DownloadSelectedHunted_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.DownloadSelectedHunted_Click(sender, e);
        }
    }
}
