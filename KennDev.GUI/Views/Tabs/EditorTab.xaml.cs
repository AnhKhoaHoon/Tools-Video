using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace KennDev.GUI.Views.Tabs
{
    public partial class EditorTab : UserControl
    {
        public EditorTab()
        {
            InitializeComponent();
        }

        // Control Properties
        public MediaElement VideoPlayerControl => VideoPlayer;
        public StackPanel EditorVideoPlaceholderControl => EditorVideoPlaceholder;
        public Border VideoInfoOverlayControl => VideoInfoOverlay;
        public TextBlock VideoInfoTextControl => VideoInfoText;
        public Button PlayPauseBtnControl => PlayPauseBtn;
        public TextBlock VideoTimeTextControl => VideoTimeText;
        public Slider VideoSliderControl => VideoSlider;
        public ComboBox ExportPresetComboControl => ExportPresetCombo;

        // Event Handlers - Delegate to MainWindowPro
        private void OpenVideoEditor_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.OpenVideoEditor_Click(sender, e);
        }

        private void TrimVideo_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.TrimVideo_Click(sender, e);
        }

        private void MergeVideos_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.MergeVideos_Click(sender, e);
        }

        private void ChangeSpeed_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.ChangeSpeed_Click(sender, e);
        }

        private void ResizeVideo_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.ResizeVideo_Click(sender, e);
        }

        private void AddText_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.AddText_Click(sender, e);
        }

        private void AddWatermark_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.AddWatermark_Click(sender, e);
        }

        private void BurnSubtitles_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.BurnSubtitles_Click(sender, e);
        }

        private void AddMusic_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.AddMusic_Click(sender, e);
        }

        private void ExtractAudio_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.ExtractAudio_Click(sender, e);
        }

        private void ReplaceVoice_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.ReplaceVoice_Click(sender, e);
        }

        private void VideoPlayer_MediaOpened(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.VideoPlayer_MediaOpened(sender, e);
        }

        private void VideoPlayer_MediaEnded(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.VideoPlayer_MediaEnded(sender, e);
        }

        private void VideoSeekStart_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.VideoSeekStart_Click(sender, e);
        }

        private void VideoPlayPause_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.VideoPlayPause_Click(sender, e);
        }

        private void VideoSeekEnd_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.VideoSeekEnd_Click(sender, e);
        }

        private void VideoMute_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.VideoMute_Click(sender, e);
        }

        private void VideoSlider_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.VideoSlider_PreviewMouseDown(sender, e);
        }

        private void VideoSlider_PreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.VideoSlider_PreviewMouseUp(sender, e);
        }

        private void VideoSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.VideoSlider_ValueChanged(sender, e);
        }

        private void AutoCutSilence_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.AutoCutSilence_Click(sender, e);
        }

        private void AutoCaptions_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.AutoCaptions_Click(sender, e);
        }

        private void AutoBGM_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.AutoBGM_Click(sender, e);
        }

        private void ApplyFilter_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.ApplyFilter_Click(sender, e);
        }

        private void ExportVideo_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.ExportVideo_Click(sender, e);
        }
    }
}
