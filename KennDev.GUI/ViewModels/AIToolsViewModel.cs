using System;
using System.Threading.Tasks;
using System.Windows;
using KennDev.VideoTools.Core;
using KennDev.VideoTools.Core.DI;
using KennDev.VideoTools.Core.Mediator;
using KennDev.VideoTools.Interfaces;

namespace KennDev.VideoTools.ViewModels
{
    /// <summary>
    /// ViewModel cho AI Tools Tab
    /// </summary>
    public class AIToolsViewModel : ViewModelBase
    {
        private readonly IAIService _aiService;
        private readonly ITranslationService _translator;
        private readonly IMediator _mediator;

        #region Properties

        private string _statusText = "Sẵn sàng sử dụng AI...";
        public string StatusText
        {
            get => _statusText;
            set => SetProperty(ref _statusText, value);
        }

        private bool _isProcessing;
        public bool IsProcessing
        {
            get => _isProcessing;
            set
            {
                if (SetProperty(ref _isProcessing, value))
                {
                    GenerateScriptCommand?.RaiseCanExecuteChanged();
                    TranslateCommand?.RaiseCanExecuteChanged();
                    GenerateTagsCommand?.RaiseCanExecuteChanged();
                }
            }
        }

        // Script Generator
        private string _scriptKeyword = "";
        public string ScriptKeyword
        {
            get => _scriptKeyword;
            set => SetProperty(ref _scriptKeyword, value);
        }

        private string _scriptStyle = "normal";
        public string ScriptStyle
        {
            get => _scriptStyle;
            set => SetProperty(ref _scriptStyle, value);
        }

        private string _generatedScript = "";
        public string GeneratedScript
        {
            get => _generatedScript;
            set => SetProperty(ref _generatedScript, value);
        }

        // Translation
        private string _sourceText = "";
        public string SourceText
        {
            get => _sourceText;
            set => SetProperty(ref _sourceText, value);
        }

        private string _translatedText = "";
        public string TranslatedText
        {
            get => _translatedText;
            set => SetProperty(ref _translatedText, value);
        }

        private string _sourceLanguage = "auto";
        public string SourceLanguage
        {
            get => _sourceLanguage;
            set => SetProperty(ref _sourceLanguage, value);
        }

        private string _targetLanguage = "vi";
        public string TargetLanguage
        {
            get => _targetLanguage;
            set => SetProperty(ref _targetLanguage, value);
        }

        // SEO Tags
        private string _seoTitle = "";
        public string SeoTitle
        {
            get => _seoTitle;
            set => SetProperty(ref _seoTitle, value);
        }

        private string _seoDescription = "";
        public string SeoDescription
        {
            get => _seoDescription;
            set => SetProperty(ref _seoDescription, value);
        }

        private string _generatedTags = "";
        public string GeneratedTags
        {
            get => _generatedTags;
            set => SetProperty(ref _generatedTags, value);
        }

        public System.Collections.ObjectModel.ObservableCollection<string> StyleOptions { get; } = new()
        {
            "normal", "funny", "educational", "dramatic", "casual"
        };

        public System.Collections.ObjectModel.ObservableCollection<string> LanguageOptions { get; } = new()
        {
            "auto", "vi", "en", "zh", "ja", "ko", "th"
        };

        #endregion

        #region Commands

        public AsyncRelayCommand GenerateScriptCommand { get; }
        public AsyncRelayCommand TranslateCommand { get; }
        public AsyncRelayCommand GenerateTagsCommand { get; }
        public RelayCommand CopyScriptCommand { get; }
        public RelayCommand CopyTranslationCommand { get; }
        public RelayCommand CopyTagsCommand { get; }

        #endregion

        public AIToolsViewModel()
        {
            _aiService = ServiceLocator.Current.Resolve<IAIService>();
            _translator = ServiceLocator.Current.Resolve<ITranslationService>();
            _mediator = ServiceLocator.Current.Resolve<IMediator>();

            // Wire up service events
            _aiService.LogMessage += (s, msg) =>
                Application.Current.Dispatcher.Invoke(() => StatusText = msg);

            _translator.LogMessage += (s, msg) =>
                Application.Current.Dispatcher.Invoke(() => StatusText = msg);

            // Initialize commands
            GenerateScriptCommand = new AsyncRelayCommand(ExecuteGenerateScriptAsync, () => !IsProcessing && !string.IsNullOrWhiteSpace(ScriptKeyword));
            TranslateCommand = new AsyncRelayCommand(ExecuteTranslateAsync, () => !IsProcessing && !string.IsNullOrWhiteSpace(SourceText));
            GenerateTagsCommand = new AsyncRelayCommand(ExecuteGenerateTagsAsync, () => !IsProcessing && !string.IsNullOrWhiteSpace(SeoTitle));
            
            CopyScriptCommand = new RelayCommand(_ => CopyToClipboard(GeneratedScript));
            CopyTranslationCommand = new RelayCommand(_ => CopyToClipboard(TranslatedText));
            CopyTagsCommand = new RelayCommand(_ => CopyToClipboard(GeneratedTags));
        }

        #region Command Implementations

        private async Task ExecuteGenerateScriptAsync()
        {
            try
            {
                IsProcessing = true;
                StatusText = "🤖 Đang tạo script...";

                var result = await _aiService.GenerateScriptAsync(ScriptKeyword, ScriptStyle);
                
                if (!string.IsNullOrEmpty(result))
                {
                    GeneratedScript = result;
                    StatusText = "✅ Đã tạo script thành công!";
                }
                else
                {
                    StatusText = "❌ Không thể tạo script";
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

        private async Task ExecuteTranslateAsync()
        {
            try
            {
                IsProcessing = true;
                StatusText = "🌐 Đang dịch...";

                var result = await _translator.TranslateAsync(SourceText, SourceLanguage, TargetLanguage);
                
                if (!string.IsNullOrEmpty(result))
                {
                    TranslatedText = result;
                    StatusText = "✅ Đã dịch thành công!";
                }
                else
                {
                    StatusText = "❌ Không thể dịch";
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

        private async Task ExecuteGenerateTagsAsync()
        {
            try
            {
                IsProcessing = true;
                StatusText = "🏷️ Đang tạo tags SEO...";

                var tags = await _aiService.GenerateSEOTagsAsync(SeoTitle, SeoDescription);
                
                if (tags != null && tags.Length > 0)
                {
                    GeneratedTags = string.Join(", ", tags);
                    StatusText = $"✅ Đã tạo {tags.Length} tags!";
                }
                else
                {
                    StatusText = "❌ Không thể tạo tags";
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

        private void CopyToClipboard(string text)
        {
            if (!string.IsNullOrEmpty(text))
            {
                Clipboard.SetText(text);
                StatusText = "📋 Đã copy vào clipboard!";
            }
        }

        #endregion
    }
}
