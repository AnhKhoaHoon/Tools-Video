using System.Windows;
using System.Windows.Controls;

namespace KennDev.GUI.Views.Tabs
{
    public partial class TrendAnalysisTab : UserControl
    {
        public TrendAnalysisTab()
        {
            InitializeComponent();
        }

        // Control Properties
        public ComboBox TrendPlatformComboControl => TrendPlatformCombo;
        public ComboBox TrendCountryComboControl => TrendCountryCombo;
        public ListBox TrendingVideosListControl => TrendingVideosList;
        public TextBox NicheInputControl => NicheInput;
        public StackPanel SuggestionPanelControl => SuggestionPanel;
        public TextBlock TrendingTopicsTextControl => TrendingTopicsText;
        public TextBlock ContentIdeasTextControl => ContentIdeasText;
        public TextBlock TitlePatternsTextControl => TitlePatternsText;
        public TextBlock SeoTipsTextControl => SeoTipsText;
        public TextBlock PlatformTipsTextControl => PlatformTipsText;
        public TextBox ChannelUrlInputControl => ChannelUrlInput;
        public StackPanel ChannelAnalysisPanelControl => ChannelAnalysisPanel;
        public TextBlock AvgViewsTextControl => AvgViewsText;
        public TextBlock MaxViewsTextControl => MaxViewsText;
        public TextBlock OptimalLengthTextControl => OptimalLengthText;
        public TextBlock TotalVideosTextControl => TotalVideosText;
        public ListBox TopVideosListControl => TopVideosList;
        public TextBlock ChannelPatternsTextControl => ChannelPatternsText;

        // Event Handlers - Delegate to MainWindowPro
        private void TrendPlatformCombo_Changed(object sender, SelectionChangedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.TrendPlatformCombo_Changed(sender, e);
        }

        private void GetTrending_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.GetTrending_Click(sender, e);
        }

        private void TrendingVideosList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.TrendingVideosList_SelectionChanged(sender, e);
        }

        private void AnalyzeTrends_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.AnalyzeTrends_Click(sender, e);
        }

        private void AnalyzeChannel_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as KennDev.VideoTools.MainWindowPro;
            mainWindow?.AnalyzeChannel_Click(sender, e);
        }
    }
}
