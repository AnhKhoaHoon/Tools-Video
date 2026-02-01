using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Navigation;
using Microsoft.Win32;
using KennDev.VideoTools.Services;
using KennDev.VideoTools.Models;

namespace KennDev.VideoTools
{
    public partial class MainWindow : Window
    {
        private CancellationTokenSource? _cancellationTokenSource;
        private bool _isDownloading = false;
        private Process? _downloadProcess;
        private string _ffmpegPath = "";
        private BilibiliDownloadService _bilibiliService;

        public MainWindow()
        {
            InitializeComponent();
            _bilibiliService = new BilibiliDownloadService();
            _bilibiliService.LogMessage += (s, msg) => Dispatcher.Invoke(() => AppendLog(msg));
            _bilibiliService.ProgressChanged += (s, progress) => Dispatcher.Invoke(() => 
            {
                DownloadProgress.Value = progress;
                TxtProgressPercent.Text = $"{progress:F1}%";
            });
            InitializeApp();
        }

        private void InitializeApp()
        {

            _ffmpegPath = FindFFmpegExecutable();
            
            // Thiết lập thư mục mặc định
            string defaultPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Downloads", "Bilibili");
            TxtSavePath.Text = defaultPath;

            if (!Directory.Exists(defaultPath))
            {
                try { Directory.CreateDirectory(defaultPath); }
                catch { }
            }

            // Sử dụng BilibiliDownloadService tích hợp, không cần BBDown.exe
            AppendLog("[✓] Sử dụng Bilibili Download Service tích hợp");

            if (string.IsNullOrEmpty(_ffmpegPath))
            {
                AppendLog("[⚠️ Cảnh báo] Không tìm thấy ffmpeg.exe!");
            }
            else
            {
                AppendLog($"[✓] Đã tìm thấy FFmpeg: {_ffmpegPath}");
            }
            
            AppendLog("[BBDown GUI] Sẵn sàng! Dán URL video Bilibili và nhấn 'Phân tích' hoặc 'Tải xuống'.");
        }

        private string FindFFmpegExecutable()
        {
            string[] possiblePaths =
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ffmpeg", "ffmpeg.exe"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ffmpeg.exe"),
                @"C:\ProgramData\chocolatey\bin\ffmpeg.exe",
                @"C:\ffmpeg\bin\ffmpeg.exe",
            };

            foreach (var path in possiblePaths)
            {
                if (File.Exists(path))
                    return Path.GetFullPath(path);
            }
            
            // Tìm trong PATH
            try
            {
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "where",
                        Arguments = "ffmpeg",
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        CreateNoWindow = true
                    }
                };
                process.Start();
                string output = process.StandardOutput.ReadLine() ?? "";
                process.WaitForExit();
                if (File.Exists(output))
                    return output;
            }
            catch { }
            
            return string.Empty;
        }



        private void TxtUrl_GotFocus(object sender, RoutedEventArgs e)
        {
            if (TxtUrl.Text == "https://www.bilibili.com/video/BV...")
                TxtUrl.Text = "";
        }

        private async void BtnParse_Click(object sender, RoutedEventArgs e)
        {
            string url = TxtUrl.Text.Trim();
            if (string.IsNullOrEmpty(url) || url == "https://www.bilibili.com/video/BV...")
            {
                MessageBox.Show("Vui lòng nhập URL video Bilibili!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            BtnParse.IsEnabled = false;
            BtnParse.Content = "⏳ Đang phân tích...";
            AppendLog($"[Phân tích] URL: {url}");

            try
            {
                var videoInfo = await _bilibiliService.GetVideoInfoAsync(url);
                
                VideoInfoPanel.Visibility = Visibility.Visible;
                TxtVideoTitle.Text = videoInfo.Title;
                TxtAuthor.Text = "👤 " + videoInfo.Author;
                TxtPublishDate.Text = "📅 " + videoInfo.PublishDate.ToString("yyyy-MM-dd");
                TxtDescription.Text = $"Thời lượng: {videoInfo.Duration}\nSố phần: {videoInfo.PageCount}\n\nNhấn 'Bắt đầu tải xuống' để tải video này.";

                AppendLog("[✓] Phân tích thành công!");
            }
            catch (Exception ex)
            {
                AppendLog($"[Lỗi] {ex.Message}");
                MessageBox.Show($"Lỗi phân tích video:\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                VideoInfoPanel.Visibility = Visibility.Collapsed;
            }
            finally
            {
                BtnParse.IsEnabled = true;
                BtnParse.Content = "🔍 Phân tích";
            }
        }

        private async void BtnDownload_Click(object sender, RoutedEventArgs e)
        {
            string url = TxtUrl.Text.Trim();
            if (string.IsNullOrEmpty(url) || url == "https://www.bilibili.com/video/BV...")
            {
                MessageBox.Show("Vui lòng nhập URL video Bilibili!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (_isDownloading) return;

            _isDownloading = true;
            _cancellationTokenSource = new CancellationTokenSource();

            // Cập nhật UI
            BtnDownload.IsEnabled = false;
            BtnDownload.Content = "⬇️ ĐANG TẢI...";
            BtnCancel.Visibility = Visibility.Visible;
            ProgressPanel.Visibility = Visibility.Visible;
            TxtProgressStatus.Text = "Đang chuẩn bị...";
            DownloadProgress.Value = 0;

            AppendLog($"[Tải xuống] Bắt đầu: {url}");

            try
            {
                await StartRealDownloadAsync(url, _cancellationTokenSource.Token);
            }
            catch (OperationCanceledException)
            {
                AppendLog("[✗] Đã hủy tải xuống.");
            }
            catch (Exception ex)
            {
                AppendLog($"[Lỗi] {ex.Message}");
            }
            finally
            {
                ResetDownloadUI();
            }
        }

        private async Task StartRealDownloadAsync(string url, CancellationToken cancellationToken)
        {
            TxtProgressStatus.Text = "Đang tải xuống...";
            
            // Xác định codec
            string codec = "hevc";
            if (CmbCodec.SelectedIndex == 1)
                codec = "avc";
            else if (CmbCodec.SelectedIndex == 2)
                codec = "av1";

            // Tạo options
            var options = new BilibiliDownloadOptions
            {
                VideoCodec = codec,
                DownloadDanmaku = ChkDanmaku.IsChecked == true,
                DownloadSubtitle = ChkSubtitle.IsChecked == true,
                DownloadCover = ChkCover.IsChecked == true,
                SkipMux = ChkSkipMux.IsChecked == true,

                // Phase 1: Download Modes
                VideoOnly = RbVideoOnly.IsChecked == true,
                AudioOnly = RbAudioOnly.IsChecked == true,
                SubtitleOnly = RbSubtitleOnly.IsChecked == true,
                CoverOnly = RbCoverOnly.IsChecked == true,
                DanmakuOnly = RbDanmakuOnly.IsChecked == true,

                // Phase 1: Page Selection
                SelectPage = string.IsNullOrWhiteSpace(TxtSelectPage.Text) ? null : TxtSelectPage.Text.Trim(),

                // Phase 1: Info Mode
                OnlyShowInfo = ChkOnlyShowInfo.IsChecked == true,

                // Phase 1: Authentication
                Cookie = string.IsNullOrWhiteSpace(TxtCookie.Text) ? null : TxtCookie.Text.Trim(),
                AccessToken = string.IsNullOrWhiteSpace(TxtAccessToken.Text) ? null : TxtAccessToken.Text.Trim(),

                // Phase 1: API Mode
                UseIntlApi = ChkUseIntlApi.IsChecked == true
            };

            try
            {
                await _bilibiliService.DownloadAsync(url, TxtSavePath.Text, options, cancellationToken);
                
                TxtProgressStatus.Text = "✓ Hoàn tất!";
                TxtProgressPercent.Text = "100%";
                DownloadProgress.Value = 100;
                
                MessageBox.Show($"Tải xuống hoàn tất!\nFile được lưu tại: {TxtSavePath.Text}", 
                    "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (OperationCanceledException)
            {
                AppendLog("[✗] Đã hủy tải xuống");
            }
            catch (Exception ex)
            {
                AppendLog($"[Lỗi] {ex.Message}");
                MessageBox.Show($"Lỗi tải xuống:\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task StartRealDownloadAsync_Old(string url, CancellationToken cancellationToken)
        {
            // Backup old implementation
            _downloadProcess.ErrorDataReceived += (s, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                {
                    Dispatcher.Invoke(() => AppendLog($"[stderr] {e.Data}"));
                }
            };

            _downloadProcess.Start();
            _downloadProcess.BeginOutputReadLine();
            _downloadProcess.BeginErrorReadLine();

            // Chờ process hoàn tất
            while (!_downloadProcess.HasExited)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    _downloadProcess.Kill();
                    throw new OperationCanceledException();
                }
                await Task.Delay(100);
            }

            if (_downloadProcess.ExitCode == 0)
            {
                AppendLog("[✓] Tải xuống hoàn tất!");
                TxtProgressStatus.Text = "✓ Hoàn tất!";
                TxtProgressPercent.Text = "100%";
                DownloadProgress.Value = 100;
                
                // Mở thư mục chứa video
                MessageBox.Show($"Tải xuống hoàn tất!\nFile được lưu tại: {TxtSavePath.Text}", 
                    "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                AppendLog($"[✗] Kết thúc với mã lỗi: {_downloadProcess.ExitCode}");
            }
        }

        private void ParseProgress(string output)
        {
            // Parse tiến trình từ output của BBDown
            // Format: "Video: 50.25% Audio: 75.30%" hoặc "45.5%"
            
            var match = Regex.Match(output, @"(\d+\.?\d*)%");
            if (match.Success && double.TryParse(match.Groups[1].Value, out double percent))
            {
                DownloadProgress.Value = Math.Min(percent, 100);
                TxtProgressPercent.Text = $"{percent:F1}%";
            }

            // Parse speed
            var speedMatch = Regex.Match(output, @"(\d+\.?\d*)\s*(KB|MB|GB)/s", RegexOptions.IgnoreCase);
            if (speedMatch.Success)
            {
                TxtSpeed.Text = $"⚡ {speedMatch.Groups[1].Value} {speedMatch.Groups[2].Value}/s";
            }

            // Update status
            if (output.Contains("Downloading"))
                TxtProgressStatus.Text = "Đang tải video...";
            else if (output.Contains("Merging") || output.Contains("Muxing"))
                TxtProgressStatus.Text = "Đang ghép file...";
            else if (output.Contains("Done") || output.Contains("完成"))
                TxtProgressStatus.Text = "Hoàn tất!";
        }



        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Bạn có chắc muốn hủy tải xuống?", "Xác nhận", 
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            
            if (result == MessageBoxResult.Yes)
            {
                _cancellationTokenSource?.Cancel();
                try { _downloadProcess?.Kill(); } catch { }
                AppendLog("[✗] Đã hủy theo yêu cầu.");
            }
        }

        private void ResetDownloadUI()
        {
            _isDownloading = false;
            BtnDownload.IsEnabled = true;
            BtnDownload.Content = "⬇️ BẮT ĐẦU TẢI XUỐNG";
            BtnCancel.Visibility = Visibility.Collapsed;
            BtnPause.Visibility = Visibility.Collapsed;
        }

        private void BtnPause_Click(object sender, RoutedEventArgs e)
        {
            // BBDown không hỗ trợ pause trực tiếp
            MessageBox.Show("Tính năng tạm dừng chưa được hỗ trợ.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BtnBrowse_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFolderDialog
            {
                Title = "Chọn thư mục lưu video",
                InitialDirectory = TxtSavePath.Text
            };

            if (dialog.ShowDialog() == true)
            {
                TxtSavePath.Text = dialog.FolderName;
                AppendLog($"[Cài đặt] Thư mục lưu: {dialog.FolderName}");
            }
        }

        private async void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Tính năng đăng nhập sẽ được thêm vào sau.\nHiện tại ứng dụng hoạt động mà không cần đăng nhập.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BtnSettings_Click(object sender, RoutedEventArgs e)
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== Cài đặt Bilibili ===");
            sb.AppendLine($"Thư mục lưu: {TxtSavePath.Text}");
            sb.AppendLine($"Codec: {((System.Windows.Controls.ComboBoxItem)CmbCodec.SelectedItem)?.Content}");
            sb.AppendLine($"Chất lượng: {((System.Windows.Controls.ComboBoxItem)CmbQuality.SelectedItem)?.Content}");
            
            MessageBox.Show(sb.ToString(), "Cài đặt", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BtnClearLog_Click(object sender, RoutedEventArgs e)
        {
            TxtLog.Text = "[Log] Log đã được xóa.";
        }

        private void AppendLog(string message)
        {
            string timestamp = DateTime.Now.ToString("HH:mm:ss");
            TxtLog.Text += $"\n[{timestamp}] {message}";
            LogScrollViewer.ScrollToEnd();
        }

        private void Hyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = e.Uri.AbsoluteUri,
                UseShellExecute = true
            });
            e.Handled = true;
        }
    }
}
