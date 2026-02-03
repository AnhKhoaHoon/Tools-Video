using System.Windows;
using System.Windows.Controls;

namespace KennDev.GUI.Views.Tabs
{
    public partial class YouTubeTab : UserControl
    {
        // Public properties để MainWindowPro truy cập
        public TextBox YouTubeUrlBoxControl => YouTubeUrlBox;
        public Border YouTubeVideoInfoPanelControl => YouTubeVideoInfoPanel;
        public TextBlock YouTubeVideoTitleControl => YouTubeVideoTitle;
        public TextBlock YouTubeVideoAuthorControl => YouTubeVideoAuthor;
        public TextBlock YouTubeVideoInfoControl => YouTubeVideoInfo;
        public ComboBox YouTubeQualityComboControl => YouTubeQualityCombo;
        public TextBox YouTubeConcurrentBoxControl => YouTubeConcurrentBox;
        public TextBox YouTubeLimitBoxControl => YouTubeLimitBox;
        public CheckBox YouTubeSubtitlesCheckControl => YouTubeSubtitlesCheck;
        public CheckBox YouTubeThumbnailCheckControl => YouTubeThumbnailCheck;
        public CheckBox YouTubeMetadataCheckControl => YouTubeMetadataCheck;
        public TextBox YouTubeSavePathBoxControl => YouTubeSavePathBox;
        public Border YouTubeProgressPanelControl => YouTubeProgressPanel;
        public TextBlock YouTubeProgressTextControl => YouTubeProgressText;
        public Button YouTubeCancelButtonControl => YouTubeCancelButton;
        public ProgressBar YouTubeProgressBarControl => YouTubeProgressBar;
        public TextBox YouTubeLogBoxControl => YouTubeLogBox;

        public YouTubeTab()
        {
            InitializeComponent();
        }

        private void YouTubeParse_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.YouTubeParse_Click(sender, e);
        }

        private void YouTubeBrowse_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.YouTubeBrowse_Click(sender, e);
        }

        private void YouTubeDownload_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.YouTubeDownload_Click(sender, e);
        }

        private void YouTubeCancel_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.YouTubeCancel_Click(sender, e);
        }
    }
}
