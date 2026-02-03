using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using KennDev.VideoTools.Core;
using KennDev.VideoTools.Core.DI;
using KennDev.VideoTools.Interfaces;
using KennDev.VideoTools.Models;
using KennDev.VideoTools.Services;

namespace KennDev.VideoTools.ViewModels
{
    /// <summary>
    /// ViewModel cho Bilibili Download Tab
    /// </summary>
    public class BilibiliViewModel : ViewModelBase, IDisposable
    {
        private readonly IBilibiliDownloadService _service;
        private readonly AppConfiguration _config;
        private CancellationTokenSource? _cts;

        private string _url = "";
        public string Url
        {
            get => _url;
            set => SetProperty(ref _url, value);
        }

        private string _statusText = "Dán link Bilibili để tải...";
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

        private bool _isDownloading;
        public bool IsDownloading
        {
            get => _isDownloading;
            set => SetProperty(ref _isDownloading, value);
        }

        private BilibiliVideoInfo? _videoInfo;
        public BilibiliVideoInfo? VideoInfo
        {
            get => _videoInfo;
            set => SetProperty(ref _videoInfo, value);
        }

        public AsyncRelayCommand GetInfoCommand { get; }
        public AsyncRelayCommand DownloadCommand { get; }
        public RelayCommand CancelCommand { get; }

        public BilibiliViewModel()
        {
            _service = ServiceLocator.Current.Resolve<IBilibiliDownloadService>();
            _config = ServiceLocator.Current.Resolve<AppConfiguration>();

            _service.LogMessage += (s, msg) => StatusText = msg;
            _service.ProgressChanged += (s, p) =>
            {
                Application.Current.Dispatcher.Invoke(() => Progress = p);
            };

            GetInfoCommand = new AsyncRelayCommand(GetInfoAsync, () => !string.IsNullOrWhiteSpace(Url));
            DownloadCommand = new AsyncRelayCommand(DownloadAsync, () => !IsDownloading && VideoInfo != null);
            CancelCommand = new RelayCommand(() => _cts?.Cancel(), () => IsDownloading);
        }

        private async Task GetInfoAsync()
        {
            try
            {
                StatusText = "🔍 Đang lấy thông tin...";
                VideoInfo = await _service.GetVideoInfoAsync(Url);
                if (VideoInfo != null)
                {
                    StatusText = $"✅ {VideoInfo.Title}";
                    DownloadCommand.RaiseCanExecuteChanged();
                }
                else
                {
                    StatusText = "❌ Không lấy được thông tin";
                }
            }
            catch (Exception ex)
            {
                StatusText = $"❌ Lỗi: {ex.Message}";
            }
        }

        private async Task DownloadAsync()
        {
            if (string.IsNullOrWhiteSpace(Url)) return;

            IsDownloading = true;
            Progress = 0;
            _cts = new CancellationTokenSource();

            try
            {
                StatusText = "⬇️ Đang tải...";
                var options = new BilibiliDownloadOptions { Quality = 0, VideoCodec = "hevc" };
                await _service.DownloadAsync(Url, _config.OutputPath, options, _cts.Token);
                StatusText = "✅ Hoàn thành!";
            }
            catch (OperationCanceledException)
            {
                StatusText = "⚠️ Đã hủy";
            }
            catch (Exception ex)
            {
                StatusText = $"❌ Lỗi: {ex.Message}";
            }
            finally
            {
                IsDownloading = false;
                _cts?.Dispose();
                _cts = null;
            }
        }

        public void Dispose()
        {
            _cts?.Cancel();
            _cts?.Dispose();
        }
    }
}
