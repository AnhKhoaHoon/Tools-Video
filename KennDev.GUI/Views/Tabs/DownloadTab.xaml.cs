using System.Windows;
using System.Windows.Controls;

namespace KennDev.GUI.Views.Tabs
{
    public partial class DownloadTab : UserControl
    {
        public DownloadTab()
        {
            InitializeComponent();
        }

        // Control Properties
        public TextBox UrlTextBoxControl => UrlTextBox;
        public Border PlatformBadgeControl => PlatformBadge;
        public TextBlock PlatformIconControl => PlatformIcon;
        public TextBlock PlatformNameControl => PlatformName;
        public ComboBox PlatformComboControl => PlatformCombo;
        public ComboBox QualityComboControl => QualityCombo;
        public TextBox OutputPathTextBoxControl => OutputPathTextBox;
        public TextBox ConcurrentDownloadsBoxControl => ConcurrentDownloadsBox;
        public TextBlock QueueCountTextControl => QueueCountText;
        public ListBox DownloadQueueListControl => DownloadQueueList;

        // Event Handlers - Delegate to MainWindowPro
        private void PasteUrl_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.PasteUrl_Click(sender, e);
        }

        private void PlatformCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.PlatformCombo_SelectionChanged(sender, e);
        }

        private void BrowseOutput_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.BrowseOutput_Click(sender, e);
        }

        private void Download_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.Download_Click(sender, e);
        }

        private void AddToQueue_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.AddToQueue_Click(sender, e);
        }

        private void StartAllQueue_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.StartAllQueue_Click(sender, e);
        }

        private void PauseQueue_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.PauseQueue_Click(sender, e);
        }

        private void ClearQueue_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.ClearQueue_Click(sender, e);
        }
    }
}
