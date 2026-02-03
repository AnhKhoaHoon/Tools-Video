using System;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;
using KennDev.VideoTools.Core;
using KennDev.VideoTools.Core.DI;
using KennDev.VideoTools.Interfaces;
using KennDev.VideoTools.Services;

namespace KennDev.VideoTools.ViewModels
{
    /// <summary>
    /// ViewModel cho Auto Review Tab
    /// </summary>
    public class ReviewViewModel : ViewModelBase, IDisposable
    {
        private readonly IAutoReviewService _service;
        private readonly AppConfiguration _config;

        private string _inputVideo = "";
        public string InputVideo
        {
            get => _inputVideo;
            set => SetProperty(ref _inputVideo, value);
        }

        private string _statusText = "Chọn video để review tự động...";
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

        private bool _isReviewing;
        public bool IsReviewing
        {
            get => _isReviewing;
            set => SetProperty(ref _isReviewing, value);
        }

        public RelayCommand BrowseCommand { get; }
        public AsyncRelayCommand ReviewCommand { get; }

        public ReviewViewModel()
        {
            _service = ServiceLocator.Current.Resolve<IAutoReviewService>();
            _config = ServiceLocator.Current.Resolve<AppConfiguration>();

            _service.LogMessage += (s, msg) => StatusText = msg;
            _service.ProgressChanged += (s, e) =>
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    Progress = e.Percent;
                    StatusText = $"🔄 {e.Stage}: {e.Percent}% - {e.Message}";
                });
            };

            BrowseCommand = new RelayCommand(Browse);
            ReviewCommand = new AsyncRelayCommand(ReviewAsync, () => !IsReviewing && !string.IsNullOrEmpty(InputVideo));
        }

        private void Browse()
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Video files|*.mp4;*.mkv;*.avi;*.mov|All files|*.*",
                Title = "Chọn video để review"
            };

            if (dialog.ShowDialog() == true)
            {
                InputVideo = dialog.FileName;
                StatusText = $"Đã chọn: {System.IO.Path.GetFileName(InputVideo)}";
            }
        }

        private async Task ReviewAsync()
        {
            IsReviewing = true;
            Progress = 0;

            try
            {
                StatusText = "🔄 Đang review video...";
                var options = new AutoReviewOptions
                {
                    OutputPath = _config.OutputPath,
                    AddSubtitles = true,
                    OutputLanguage = "vi"
                };

                var result = await _service.CreateAutoReviewAsync(InputVideo, options);

                if (result.Success)
                    StatusText = $"✅ Hoàn thành: {result.OutputVideo}";
                else
                    StatusText = $"❌ Lỗi: {result.ErrorMessage}";
            }
            catch (Exception ex)
            {
                StatusText = $"❌ Lỗi: {ex.Message}";
            }
            finally
            {
                IsReviewing = false;
            }
        }

        public void Dispose() { }
    }
}
