using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using KennDev.VideoTools.Core;
using KennDev.VideoTools.Core.DI;
using KennDev.VideoTools.Core.Mediator;
using KennDev.VideoTools.Interfaces;

namespace KennDev.VideoTools.ViewModels
{
    /// <summary>
    /// ViewModel cho Video Editor Tab
    /// </summary>
    public class EditorViewModel : ViewModelBase, IDisposable
    {
        private readonly IVideoEditorService _videoEditor;
        private readonly IMediator _mediator;
        private readonly AppConfiguration _config;
        private CancellationTokenSource? _cancellationTokenSource;

        #region Properties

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
            set
            {
                if (SetProperty(ref _isProcessing, value))
                {
                    TrimCommand?.RaiseCanExecuteChanged();
                    ExtractAudioCommand?.RaiseCanExecuteChanged();
                    CompressCommand?.RaiseCanExecuteChanged();
                }
            }
        }

        // Trim options
        private TimeSpan _trimStart;
        public TimeSpan TrimStart
        {
            get => _trimStart;
            set => SetProperty(ref _trimStart, value);
        }

        private TimeSpan _trimEnd;
        public TimeSpan TrimEnd
        {
            get => _trimEnd;
            set => SetProperty(ref _trimEnd, value);
        }

        // Compress options
        private int _compressQuality = 23;
        public int CompressQuality
        {
            get => _compressQuality;
            set => SetProperty(ref _compressQuality, value);
        }

        // Extract audio options
        private string _audioFormat = "mp3";
        public string AudioFormat
        {
            get => _audioFormat;
            set => SetProperty(ref _audioFormat, value);
        }

        public ObservableCollection<string> EditorLogs { get; } = new();
        public ObservableCollection<string> AudioFormatOptions { get; } = new() { "mp3", "aac", "wav", "flac" };

        #endregion

        #region Commands

        public RelayCommand BrowseInputCommand { get; }
        public AsyncRelayCommand TrimCommand { get; }
        public AsyncRelayCommand ExtractAudioCommand { get; }
        public AsyncRelayCommand CompressCommand { get; }
        public RelayCommand CancelCommand { get; }

        #endregion

        public EditorViewModel()
        {
            _videoEditor = ServiceLocator.Current.Resolve<IVideoEditorService>();
            _mediator = ServiceLocator.Current.Resolve<IMediator>();
            _config = ServiceLocator.Current.Resolve<AppConfiguration>();

            // Wire up service events
            _videoEditor.LogMessage += (s, msg) =>
                Application.Current.Dispatcher.Invoke(() =>
                {
                    EditorLogs.Insert(0, $"[{DateTime.Now:HH:mm:ss}] {msg}");
                    StatusText = msg;
                });

            _videoEditor.ProgressChanged += (s, p) =>
                Application.Current.Dispatcher.Invoke(() => Progress = p);

            // Initialize commands
            BrowseInputCommand = new RelayCommand(_ => ExecuteBrowseInput());
            TrimCommand = new AsyncRelayCommand(ExecuteTrimAsync, () => !string.IsNullOrEmpty(InputPath) && !IsProcessing);
            ExtractAudioCommand = new AsyncRelayCommand(ExecuteExtractAudioAsync, () => !string.IsNullOrEmpty(InputPath) && !IsProcessing);
            CompressCommand = new AsyncRelayCommand(ExecuteCompressAsync, () => !string.IsNullOrEmpty(InputPath) && !IsProcessing);
            CancelCommand = new RelayCommand(_ => _cancellationTokenSource?.Cancel(), _ => IsProcessing);
        }

        #region Command Implementations

        private void ExecuteBrowseInput()
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Video files|*.mp4;*.mkv;*.avi;*.mov;*.webm|All files|*.*",
                Title = "Chọn video"
            };

            if (dialog.ShowDialog() == true)
            {
                InputPath = dialog.FileName;
                StatusText = $"📹 Đã chọn: {System.IO.Path.GetFileName(InputPath)}";
            }
        }

        private async Task ExecuteTrimAsync()
        {
            try
            {
                IsProcessing = true;
                _cancellationTokenSource = new CancellationTokenSource();

                var outputPath = GetOutputPath("_trimmed");
                StatusText = "✂️ Đang cắt video...";

                var result = await _videoEditor.TrimVideoAsync(
                    InputPath, TrimStart, TrimEnd, outputPath, _cancellationTokenSource.Token);

                if (!string.IsNullOrEmpty(result))
                {
                    StatusText = $"✅ Đã cắt: {System.IO.Path.GetFileName(result)}";
                    _mediator.Publish(new OpenInExplorerMessage(result, SelectFile: true));
                }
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

        private async Task ExecuteExtractAudioAsync()
        {
            try
            {
                IsProcessing = true;
                _cancellationTokenSource = new CancellationTokenSource();

                var outputPath = GetOutputPath($".{AudioFormat}", changeExtension: true);
                StatusText = "🎵 Đang tách audio...";

                var result = await _videoEditor.ExtractAudioAsync(
                    InputPath, outputPath, AudioFormat, _cancellationTokenSource.Token);

                if (!string.IsNullOrEmpty(result))
                {
                    StatusText = $"✅ Đã tách: {System.IO.Path.GetFileName(result)}";
                    _mediator.Publish(new OpenInExplorerMessage(result, SelectFile: true));
                }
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

        private async Task ExecuteCompressAsync()
        {
            try
            {
                IsProcessing = true;
                _cancellationTokenSource = new CancellationTokenSource();

                var outputPath = GetOutputPath("_compressed");
                StatusText = "📦 Đang nén video...";

                var result = await _videoEditor.CompressVideoAsync(
                    InputPath, outputPath, CompressQuality, _cancellationTokenSource.Token);

                if (!string.IsNullOrEmpty(result))
                {
                    StatusText = $"✅ Đã nén: {System.IO.Path.GetFileName(result)}";
                    _mediator.Publish(new OpenInExplorerMessage(result, SelectFile: true));
                }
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

        private string GetOutputPath(string suffix, bool changeExtension = false)
        {
            var fileName = System.IO.Path.GetFileNameWithoutExtension(InputPath);
            var ext = changeExtension ? suffix : System.IO.Path.GetExtension(InputPath);
            var newName = changeExtension ? $"{fileName}{ext}" : $"{fileName}{suffix}{ext}";
            return System.IO.Path.Combine(_config.OutputPath, newName);
        }

        #endregion

        public void Dispose()
        {
            _cancellationTokenSource?.Cancel();
            _cancellationTokenSource?.Dispose();
        }
    }
}
