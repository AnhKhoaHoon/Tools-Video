using System.Windows;
using System.Windows.Controls;

namespace KennDev.GUI.Views.Tabs
{
    public partial class ReviewTab : UserControl
    {
        public ReviewTab()
        {
            InitializeComponent();
        }

        // Control Properties
        public TextBox ReviewInputPathControl => ReviewInputPath;
        public ComboBox MaxHighlightsComboControl => MaxHighlightsCombo;
        public ComboBox HighlightDurationComboControl => HighlightDurationCombo;
        public CheckBox GenerateVoiceCheckControl => GenerateVoiceCheck;
        public StackPanel VoiceOptionsPanelControl => VoiceOptionsPanel;
        public ComboBox VoiceSelectComboControl => VoiceSelectCombo;
        public Slider VoiceSpeedSliderControl => VoiceSpeedSlider;
        public CheckBox AddSubtitlesCheckControl => AddSubtitlesCheck;
        public CheckBox AddWatermarkCheckControl => AddWatermarkCheck;
        public Grid WatermarkPathPanelControl => WatermarkPathPanel;
        public TextBox WatermarkPathBoxControl => WatermarkPathBox;
        public TextBlock ReviewProgressTextControl => ReviewProgressText;
        public ProgressBar ReviewProgressBarControl => ReviewProgressBar;
        public TextBlock ReviewStageTextControl => ReviewStageText;
        public TextBlock Step1Control => Step1;
        public TextBlock Step2Control => Step2;
        public TextBlock Step3Control => Step3;
        public TextBlock Step4Control => Step4;
        public TextBlock Step5Control => Step5;
        public TextBlock Step6Control => Step6;
        public ScrollViewer ReviewLogScrollerControl => ReviewLogScroller;
        public TextBlock ReviewLogTextControl => ReviewLogText;

        // Event Handlers - Delegate to MainWindowPro
        private void SelectReviewInput_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.SelectReviewInput_Click(sender, e);
        }

        private void SelectWatermark_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.SelectWatermark_Click(sender, e);
        }

        private void StartAutoReview_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.StartAutoReview_Click(sender, e);
        }
    }
}
