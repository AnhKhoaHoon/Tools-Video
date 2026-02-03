using System.Windows;
using System.Windows.Controls;

namespace KennDev.GUI.Views.Tabs
{
    public partial class AIToolsTab : UserControl
    {
        // Public properties
        public TextBox TTSInputTextControl => TTSInputText;
        public ComboBox TTSVoiceComboControl => TTSVoiceCombo;
        public TextBox STTInputPathControl => STTInputPath;
        public ComboBox WhisperModelComboControl => WhisperModelCombo;
        public CheckBox ExportSrtCheckControl => ExportSrtCheck;
        public TextBox STTResultTextControl => STTResultText;
        public TextBox SceneInputPathControl => SceneInputPath;
        public ListBox SceneResultListControl => SceneResultList;

        public AIToolsTab()
        {
            InitializeComponent();
        }

        private void GenerateTTS_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.GenerateTTS_Click(sender, e);
        }

        private void SelectSTTInput_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.SelectSTTInput_Click(sender, e);
        }

        private void TranscribeAudio_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.TranscribeAudio_Click(sender, e);
        }

        private void SelectSceneInput_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.SelectSceneInput_Click(sender, e);
        }

        private void DetectScenes_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.DetectScenes_Click(sender, e);
        }

        private void FindHighlights_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.FindHighlights_Click(sender, e);
        }

        private void ExtractAllHighlights_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.ExtractAllHighlights_Click(sender, e);
        }
    }
}
