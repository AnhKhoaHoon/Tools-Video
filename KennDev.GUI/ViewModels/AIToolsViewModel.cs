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
    /// ViewModel cho AI Tools Tab
    /// </summary>
    public class AIToolsViewModel : ViewModelBase, IDisposable
    {
        private readonly IAIService _service;
        private readonly AppConfiguration _config;

        private string _statusText = "AI Tools sẵn sàng...";
        public string StatusText
        {
            get => _statusText;
            set => SetProperty(ref _statusText, value);
        }

        private bool _isProcessing;
        public bool IsProcessing
        {
            get => _isProcessing;
            set => SetProperty(ref _isProcessing, value);
        }

        // TTS
        private string _ttsText = "";
        public string TTSText
        {
            get => _ttsText;
            set => SetProperty(ref _ttsText, value);
        }

        private string _ttsVoice = "vi-VN-HoaiMyNeural";
        public string TTSVoice
        {
            get => _ttsVoice;
            set => SetProperty(ref _ttsVoice, value);
        }

        // STT
        private string _audioPath = "";
        public string AudioPath
        {
            get => _audioPath;
            set => SetProperty(ref _audioPath, value);
        }

        private string _transcriptionResult = "";
        public string TranscriptionResult
        {
            get => _transcriptionResult;
            set => SetProperty(ref _transcriptionResult, value);
        }

        public AsyncRelayCommand TTSCommand { get; }
        public RelayCommand BrowseAudioCommand { get; }
        public AsyncRelayCommand STTCommand { get; }

        public AIToolsViewModel()
        {
            _service = ServiceLocator.Current.Resolve<IAIService>();
            _config = ServiceLocator.Current.Resolve<AppConfiguration>();

            _service.LogMessage += (s, msg) => StatusText = msg;

            TTSCommand = new AsyncRelayCommand(GenerateTTSAsync, () => !IsProcessing && !string.IsNullOrWhiteSpace(TTSText));
            BrowseAudioCommand = new RelayCommand(BrowseAudio);
            STTCommand = new AsyncRelayCommand(TranscribeAsync, () => !IsProcessing && !string.IsNullOrEmpty(AudioPath));
        }

        private async Task GenerateTTSAsync()
        {
            IsProcessing = true;
            try
            {
                StatusText = "🎤 Đang tạo voice...";
                var outputPath = System.IO.Path.Combine(_config.OutputPath, $"tts_{DateTime.Now:yyyyMMdd_HHmmss}.mp3");
                var options = new VoiceOptions
                {
                    Voice = TTSVoice,
                    Language = "vi",
                    SpeedRate = 0,
                    Pitch = 0
                };

                var result = await _service.TextToSpeechAsync(TTSText, outputPath, options);
                StatusText = $"✅ Đã tạo: {result}";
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

        private void BrowseAudio()
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Audio files|*.mp3;*.wav;*.m4a;*.aac|Video files|*.mp4;*.mkv;*.avi|All files|*.*",
                Title = "Chọn file audio/video"
            };

            if (dialog.ShowDialog() == true)
            {
                AudioPath = dialog.FileName;
                StatusText = $"Đã chọn: {System.IO.Path.GetFileName(AudioPath)}";
            }
        }

        private async Task TranscribeAsync()
        {
            IsProcessing = true;
            try
            {
                StatusText = "📝 Đang chuyển giọng nói thành văn bản...";
                var options = new TranscriptionOptions { Language = "vi", Model = "base" };
                var result = await _service.SpeechToTextAsync(AudioPath, options);
                TranscriptionResult = result.FullText;
                StatusText = $"✅ Hoàn thành - Ngôn ngữ: {result.DetectedLanguage}";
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
