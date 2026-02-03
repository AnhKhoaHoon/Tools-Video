using System.Windows;
using System.Windows.Controls;

namespace KennDev.GUI.Views.Tabs
{
    public partial class TikTokTab : UserControl
    {
        // Public properties
        public TextBox TikTokUrlBoxControl => TikTokUrlBox;
        public Border TikTokVideoInfoPanelControl => TikTokVideoInfoPanel;
        public TextBlock TikTokVideoTitleControl => TikTokVideoTitle;
        public TextBlock TikTokVideoAuthorControl => TikTokVideoAuthor;
        public TextBlock TikTokVideoCountControl => TikTokVideoCount;
        public TextBox TikTokSavePathBoxControl => TikTokSavePathBox;
        public ComboBox TikTokQualityComboControl => TikTokQualityCombo;
        public CheckBox TikTokLimitCheckControl => TikTokLimitCheck;
        public TextBox TikTokLimitBoxControl => TikTokLimitBox;
        public TextBox TikTokConcurrentBoxControl => TikTokConcurrentBox;
        public Border TikTokProgressPanelControl => TikTokProgressPanel;
        public Button TikTokCancelButtonControl => TikTokCancelButton;
        public ProgressBar TikTokProgressBarControl => TikTokProgressBar;
        public TextBlock TikTokProgressTextControl => TikTokProgressText;
        public TextBox TikTokLogBoxControl => TikTokLogBox;

        public TikTokTab()
        {
            InitializeComponent();
        }

        private void TikTokUrl_GotFocus(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.TikTokUrl_GotFocus(sender, e);
        }

        private void TikTokParse_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.TikTokParse_Click(sender, e);
        }

        private void TikTokBrowse_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.TikTokBrowse_Click(sender, e);
        }

        private void TikTokDownload_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.TikTokDownload_Click(sender, e);
        }

        private void TikTokCancel_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.TikTokCancel_Click(sender, e);
        }
    }
}
