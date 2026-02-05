using System;
using System.Threading.Tasks;
using System.Windows;
using KennDev.VideoTools.Services;

namespace KennDev.VideoTools.Views
{
    public partial class UpdateWindow : Window
    {
        private readonly UpdateService _updateService;
        private readonly UpdateInfo _updateInfo;
        
        public UpdateWindow(UpdateService updateService, UpdateInfo updateInfo)
        {
            InitializeComponent();
            
            _updateService = updateService;
            _updateInfo = updateInfo;
            
            LoadUpdateInfo();
        }
        
        private void LoadUpdateInfo()
        {
            CurrentVersionText.Text = _updateInfo.CurrentVersion;
            LatestVersionText.Text = _updateInfo.LatestVersion;
            ReleaseNotesText.Text = _updateInfo.ReleaseNotes;
        }
        
        private async void UpdateButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Disable buttons
                UpdateButton.IsEnabled = false;
                SkipButton.IsEnabled = false;
                
                // Show progress
                ProgressPanel.Visibility = Visibility.Visible;
                ProgressText.Text = "Đang tải xuống...";
                
                var progress = new Progress<double>(percentage =>
                {
                    DownloadProgress.Value = percentage;
                    ProgressPercentText.Text = $"{percentage:F1}%";
                });
                
                // Download update
                var downloadedFile = await _updateService.DownloadUpdateAsync(
                    _updateInfo.DownloadUrl, 
                    _updateInfo.FileName, 
                    progress);
                
                if (downloadedFile != null)
                {
                    ProgressText.Text = "Tải xuống hoàn tất! Đang cài đặt...";
                    await Task.Delay(500); // Small delay for UI update
                    
                    // Install update (this will close the app)
                    _updateService.InstallUpdate(downloadedFile);
                }
                else
                {
                    MessageBox.Show("Không thể tải xuống bản cập nhật. Vui lòng thử lại sau.", 
                        "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    
                    UpdateButton.IsEnabled = true;
                    SkipButton.IsEnabled = true;
                    ProgressPanel.Visibility = Visibility.Collapsed;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi cập nhật: {ex.Message}", 
                    "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                
                UpdateButton.IsEnabled = true;
                SkipButton.IsEnabled = true;
                ProgressPanel.Visibility = Visibility.Collapsed;
            }
        }
        
        private void SkipButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
