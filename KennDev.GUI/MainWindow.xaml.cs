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

namespace KennDev.VideoTools
{
    public partial class MainWindow : Window
    {
        private CancellationTokenSource? _cancellationTokenSource;
        private bool _isDownloading = false;
        private Process? _downloadProcess;
        private string _bbdownPath = "";
        private string _ffmpegPath = "";

        public MainWindow()
        {
            InitializeComponent();
            InitializeApp();
        }

        private void InitializeApp()
        {
            // Tìm BBDown.exe
            _bbdownPath = FindBBDownExecutable();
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

            if (string.IsNullOrEmpty(_bbdownPath))
            {
                AppendLog("[⚠️ Cảnh báo] Không tìm thấy BBDown.exe!");
                AppendLog("[💡 Gợi ý] Hãy build BBDown CLI trước hoặc copy BBDown.exe vào thư mục này.");
            }
            else
            {
                AppendLog($"[✓] Đã tìm thấy BBDown: {_bbdownPath}");
            }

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

        private string FindBBDownExecutable()
        {
            string[] possiblePaths =
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "BBDown.exe"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "bbdown-cli", "BBDown.exe"),
                @"C:\Users\HNC\Desktop\Tools tải bilibili\BBDown\BBDown\bin\Release\net9.0\BBDown.exe",
                @"C:\Users\HNC\Desktop\Tools tải bilibili\BBDown\BBDown\bin\Debug\net9.0\BBDown.exe",
            };

            foreach (var path in possiblePaths)
            {
                if (File.Exists(path))
                    return Path.GetFullPath(path);
            }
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

            if (string.IsNullOrEmpty(_bbdownPath))
            {
                MessageBox.Show("Không tìm thấy BBDown.exe!\nVui lòng build BBDown CLI trước.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            BtnParse.IsEnabled = false;
            BtnParse.Content = "⏳ Đang phân tích...";
            AppendLog($"[Phân tích] URL: {url}");

            try
            {
                var result = await RunBBDownAsync($"\"{url}\" -info", CancellationToken.None);
                
                VideoInfoPanel.Visibility = Visibility.Visible;
                
                // Parse title từ output
                var titleMatch = Regex.Match(result, @"Title:\s*(.+?)(?:\r?\n|$)");
                if (titleMatch.Success)
                    TxtVideoTitle.Text = titleMatch.Groups[1].Value.Trim();
                else
                    TxtVideoTitle.Text = "Video Bilibili";

                // Parse author
                var authorMatch = Regex.Match(result, @"Owner:\s*(.+?)(?:\r?\n|$)");
                if (authorMatch.Success)
                    TxtAuthor.Text = "👤 " + authorMatch.Groups[1].Value.Trim();

                TxtPublishDate.Text = "📅 " + DateTime.Now.ToString("yyyy-MM-dd");
                TxtDescription.Text = "Nhấn 'Bắt đầu tải xuống' để tải video này.";

                AppendLog("[✓] Phân tích thành công!");
            }
            catch (Exception ex)
            {
                AppendLog($"[Lỗi] {ex.Message}");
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

            if (string.IsNullOrEmpty(_bbdownPath))
            {
                MessageBox.Show("Không tìm thấy BBDown.exe!\nVui lòng build BBDown CLI trước.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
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
            // Xây dựng arguments
            StringBuilder args = new StringBuilder();
            args.Append($"\"{url}\"");
            args.Append($" --work-dir \"{TxtSavePath.Text}\"");
            
            // Thêm đường dẫn ffmpeg
            if (!string.IsNullOrEmpty(_ffmpegPath))
            {
                args.Append($" --ffmpeg-path \"{_ffmpegPath}\"");
            }

            // Encoding priority
            if (CmbCodec.SelectedIndex == 0)
                args.Append(" -e \"hevc\"");
            else if (CmbCodec.SelectedIndex == 1)
                args.Append(" -e \"avc\"");
            else if (CmbCodec.SelectedIndex == 2)
                args.Append(" -e \"av1\"");

            // Các tùy chọn
            if (ChkDanmaku.IsChecked == true)
                args.Append(" -dd");
            if (ChkSubtitle.IsChecked == true)
                args.Append(" --skip-subtitle false");
            if (ChkCover.IsChecked == true)
                args.Append(" --skip-cover false");
            if (ChkSkipMux.IsChecked == true)
                args.Append(" --skip-mux");
            if (ChkInteractive.IsChecked == true)
                args.Append(" -ia");

            string arguments = args.ToString();
            AppendLog($"[Lệnh] BBDown {arguments}");

            var startInfo = new ProcessStartInfo
            {
                FileName = _bbdownPath,
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
                WorkingDirectory = TxtSavePath.Text
            };

            _downloadProcess = new Process { StartInfo = startInfo };
            
            _downloadProcess.OutputDataReceived += (s, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                {
                    Dispatcher.Invoke(() =>
                    {
                        AppendLog(e.Data);
                        ParseProgress(e.Data);
                    });
                }
            };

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

        private async Task<string> RunBBDownAsync(string arguments, CancellationToken cancellationToken)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = _bbdownPath,
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            using var process = new Process { StartInfo = startInfo };
            var output = new StringBuilder();
            var error = new StringBuilder();

            process.OutputDataReceived += (s, e) => { if (e.Data != null) output.AppendLine(e.Data); };
            process.ErrorDataReceived += (s, e) => { if (e.Data != null) error.AppendLine(e.Data); };

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            await process.WaitForExitAsync(cancellationToken);

            string result = output.ToString();
            AppendLog(result);

            if (process.ExitCode != 0 && error.Length > 0)
            {
                AppendLog($"[stderr] {error}");
            }

            return result;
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
            if (string.IsNullOrEmpty(_bbdownPath))
            {
                MessageBox.Show("Không tìm thấy BBDown.exe!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            AppendLog("[Đăng nhập] Đang mở cửa sổ đăng nhập...");
            
            // Chạy BBDown login trong terminal mới để người dùng có thể quét QR
            var startInfo = new ProcessStartInfo
            {
                FileName = _bbdownPath,
                Arguments = "login",
                UseShellExecute = true,
                CreateNoWindow = false
            };
            
            Process.Start(startInfo);
            AppendLog("[Đăng nhập] Vui lòng quét mã QR trong cửa sổ terminal để đăng nhập.");
        }

        private void BtnSettings_Click(object sender, RoutedEventArgs e)
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== Thông tin BBDown ===");
            sb.AppendLine($"BBDown Path: {_bbdownPath}");
            sb.AppendLine($"Thư mục lưu: {TxtSavePath.Text}");
            sb.AppendLine($"Codec: {((System.Windows.Controls.ComboBoxItem)CmbCodec.SelectedItem)?.Content}");
            sb.AppendLine($"Chất lượng: {((System.Windows.Controls.ComboBoxItem)CmbQuality.SelectedItem)?.Content}");
            
            MessageBox.Show(sb.ToString(), "Cài đặt", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BtnClearLog_Click(object sender, RoutedEventArgs e)
        {
            TxtLog.Text = "[BBDown] Log đã được xóa.";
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
