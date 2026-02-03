using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;
using KennDev.VideoTools.Core;
using KennDev.VideoTools.Core.DI;
using KennDev.VideoTools.Interfaces;

namespace KennDev.VideoTools.ViewModels
{
    /// <summary>
    /// ViewModel cho Video Editor Tab
    /// </summary>
    public class EditorViewModel : ViewModelBase, IDisposable
    {
        private readonly IVideoEditorService _service;
        private readonly AppConfiguration _config;

        private string _inputPath = "";
        public string InputPath
        {
            get => _inputPath;
            set => SetProperty(ref _inputPath, value);
        }

        private string _statusText = "Chọn video để chỉnh sửa...";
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

        private bool _isProcessing;
        public bool IsProcessing
        {
            get => _isProcessing;
            set => SetProperty(ref _isProcessing, value);
        }

        private TimeSpan _trimStart = TimeSpan.Zero;
        public TimeSpan TrimStart
        {
            get => _trimStart;
            set => SetProperty(ref _trimStart, value);
        }

        private TimeSpan _trimEnd = TimeSpan.FromMinutes(1);
        public TimeSpan TrimEnd
        {
            get => _trimEnd;
            set => SetProperty(ref _trimEnd, value);
        }

        public RelayCommand BrowseCommand { get; }
        public AsyncRelayCommand TrimCommand { get; }
        public AsyncRelayCommand ExtractAudioCommand { get; }

        public EditorViewModel()
        {
            _service = ServiceLocator.Current.Resolve<IVideoEditorService>();
            _config = ServiceLocator.Current.Resolve<AppConfiguration>();

            _service.LogMessage += (s, msg) => StatusText = msg;
            _service.ProgressChanged += (s, p) =>
            {
                Application.Current.Dispatcher.Invoke(() => Progress = p);
            };

            BrowseCommand = new RelayCommand(Browse);
            TrimCommand = new AsyncRelayCommand(TrimAsync, () => !IsProcessing && !string.IsNullOrEmpty(InputPath));
            ExtractAudioCommand = new AsyncRelayCommand(ExtractAudioAsync, () => !IsProcessing && !string.IsNullOrEmpty(InputPath));
        }

        private void Browse()
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Video files|*.mp4;*.mkv;*.avi;*.mov|All files|*.*",
                Title = "Chọn video"
            };

            if (dialog.ShowDialog() == true)
            {
                InputPath = dialog.FileName;
                StatusText = $"Đã chọn: {System.IO.Path.GetFileName(InputPath)}";
            }
        }

        private async Task TrimAsync()
        {
            IsProcessing = true;
            try
            {
                StatusText = "✂️ Đang cắt video...";
                var output = await _service.TrimVideoAsync(InputPath, TrimStart, TrimEnd);
                StatusText = $"✅ Đã cắt: {output}";
            }
            catch (Exception ex)
            {
                StatusText = $"❌ Lỗi: {ex.Message}";
            }
            finally
            {
                IsProcessing = false;
            }
        }

        private async Task ExtractAudioAsync()
        {
            IsProcessing = true;
            try
            {
                StatusText = "🎵 Đang trích xuất audio...";
                var output = await _service.ExtractAudioAsync(InputPath);
                StatusText = $"✅ Đã xuất: {output}";
            }
            catch (Exception ex)
            {
                StatusText = $"❌ Lỗi: {ex.Message}";
            }
            finally
            {
                IsProcessing = false;
            }
        }

        public void Dispose() { }
    }
}
