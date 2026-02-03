using System;
using System.Threading.Tasks;
using System.Windows;
using KennDev.VideoTools.Core;
using KennDev.VideoTools.Core.DI;
using KennDev.VideoTools.Interfaces;
using KennDev.VideoTools.Services;

namespace KennDev.VideoTools.ViewModels
{
    /// <summary>
    /// ViewModel cho Download Tab
    /// </summary>
    public class DownloadViewModel : ViewModelBase, IDisposable
    {
        private readonly IDownloadService _service;
        private readonly AppConfiguration _config;

        private string _url = "";
        public string Url
        {
            get => _url;
            set => SetProperty(ref _url, value);
        }

        private string _statusText = "Dán link video để tải...";
        public string StatusText
        {
            get => _statusText;
            set => SetProperty(ref _statusText, value);
        }

        private double _progress;
        public double Progress
        {
            get => _progress;
            set => SetProperty(ref _progress, value);
        }

        public AsyncRelayCommand DownloadCommand { get; }
        public AsyncRelayCommand GetInfoCommand { get; }

        public DownloadViewModel()
        {
            _service = ServiceLocator.Current.Resolve<IDownloadService>();
            _config = ServiceLocator.Current.Resolve<AppConfiguration>();

            _service.LogMessage += (s, msg) => StatusText = msg;
            _service.ProgressChanged += (s, e) =>
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    Progress = e.Task.Progress;
                    StatusText = $"⬇️ {e.Task.Progress:F1}% - {e.Task.Title}";
                });
            };
            _service.DownloadCompleted += (s, e) =>
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    StatusText = e.Success ? $"✅ Hoàn thành: {e.Task.Title}" : $"❌ Lỗi: {e.ErrorMessage}";
                });
            };

            DownloadCommand = new AsyncRelayCommand(DownloadAsync, () => !string.IsNullOrWhiteSpace(Url));
            GetInfoCommand = new AsyncRelayCommand(GetInfoAsync, () => !string.IsNullOrWhiteSpace(Url));
        }

        private async Task GetInfoAsync()
        {
            try
            {
                StatusText = "🔍 Đang lấy thông tin...";
                var info = await _service.GetVideoInfoAsync(Url);
                if (info != null)
                    StatusText = $"✅ {info.Title} - {info.Duration}";
                else
                    StatusText = "❌ Không lấy được thông tin";
            }
            catch (Exception ex)
            {
                StatusText = $"❌ Lỗi: {ex.Message}";
            }
        }

        private async Task DownloadAsync()
        {
            try
            {
                StatusText = "⬇️ Đang thêm vào hàng đợi...";
                var options = new DownloadOptions
                {
                    OutputPath = _config.OutputPath,
                    Quality = VideoQuality.Best
                };
                var taskId = _service.AddToQueue(Url, options);
                StatusText = $"📥 Đã thêm: {taskId}";
            }
            catch (Exception ex)
            {
                StatusText = $"❌ Lỗi: {ex.Message}";
            }
        }

        public void Dispose() { }
    }
}
