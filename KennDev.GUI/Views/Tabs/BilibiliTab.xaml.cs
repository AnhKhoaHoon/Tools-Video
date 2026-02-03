using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace KennDev.GUI.Views.Tabs
{
    public partial class BilibiliTab : UserControl
    {
        // Public properties để MainWindowPro có thể truy cập controls
        public TextBox BiliUrlBoxControl => BiliUrlBox;
        public Border BiliVideoInfoPanelControl => BiliVideoInfoPanel;
        public TextBlock BiliVideoTitleControl => BiliVideoTitle;
        public TextBlock BiliVideoAuthorControl => BiliVideoAuthor;
        public TextBlock BiliVideoDateControl => BiliVideoDate;
        public TextBlock BiliVideoDurationControl => BiliVideoDuration;
        public TextBlock BiliVideoPagesControl => BiliVideoPages;
        public TextBox BiliSavePathBoxControl => BiliSavePathBox;
        public TextBox BiliCustomNameBoxControl => BiliCustomNameBox;
        public ComboBox BiliQualityComboControl => BiliQualityCombo;
        public RadioButton BiliModeAllControl => BiliModeAll;
        public RadioButton BiliModeVideoControl => BiliModeVideo;
        public RadioButton BiliModeAudioControl => BiliModeAudio;
        public RadioButton BiliModeSubControl => BiliModeSub;
        public TextBox BiliSelectPageBoxControl => BiliSelectPageBox;
        public CheckBox BiliSkipSubCheckControl => BiliSkipSubCheck;
        public CheckBox BiliIntlApiCheckControl => BiliIntlApiCheck;
        public TextBox BiliCookieBoxControl => BiliCookieBox;
        public Border BiliProgressPanelControl => BiliProgressPanel;
        public ProgressBar BiliProgressBarControl => BiliProgressBar;
        public TextBlock BiliProgressTextControl => BiliProgressText;
        public Button BiliCancelButtonControl => BiliCancelButton;

        public BilibiliTab()
        {
            InitializeComponent();
        }

        // Event handlers - delegate to parent MainWindowPro
        private void BiliUrl_GotFocus(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.BiliUrl_GotFocus(sender, e);
        }

        private void BiliParse_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.BiliParse_Click(sender, e);
        }

        private void BiliBrowse_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.BiliBrowse_Click(sender, e);
        }

        private void BiliDownload_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.BiliDownload_Click(sender, e);
        }

        private void BiliCancel_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.BiliCancel_Click(sender, e);
        }
    }
}
