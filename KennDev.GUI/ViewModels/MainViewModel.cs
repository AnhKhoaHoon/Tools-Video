using System;
using KennDev.VideoTools.Core;
using KennDev.VideoTools.Core.DI;
using KennDev.VideoTools.Core.Mediator;

namespace KennDev.VideoTools.ViewModels
{
    /// <summary>
    /// Main ViewModel - Điều phối tất cả các TabViewModels
    /// Pattern: Facade - Cung cấp interface đơn giản cho View
    /// </summary>
    public class MainViewModel : ViewModelBase, IDisposable
    {
        private readonly IMediator _mediator;

        public HunterViewModel HunterVM { get; }
        public DownloadViewModel DownloadVM { get; }
        public BilibiliViewModel BilibiliVM { get; }
        public EditorViewModel EditorVM { get; }
        public ReviewViewModel ReviewVM { get; }
        public AIToolsViewModel AIToolsVM { get; }

        private int _selectedTabIndex;
        public int SelectedTabIndex
        {
            get => _selectedTabIndex;
            set => SetProperty(ref _selectedTabIndex, value);
        }

        private string _statusText = "Sẵn sàng";
        public string StatusText
        {
            get => _statusText;
            set => SetProperty(ref _statusText, value);
        }

        private string _outputPath = "";
        public string OutputPath
        {
            get => _outputPath;
            set
            {
                if (SetProperty(ref _outputPath, value))
                {
                    _mediator.Publish(new OutputPathChangedMessage(value));
                }
            }
        }

        public MainViewModel()
        {
            _mediator = ServiceLocator.Current.Resolve<IMediator>();

            var config = ServiceLocator.Current.Resolve<AppConfiguration>();
            _outputPath = config.OutputPath;

            HunterVM = ServiceLocator.Current.Resolve<HunterViewModel>();
            DownloadVM = ServiceLocator.Current.Resolve<DownloadViewModel>();
            BilibiliVM = ServiceLocator.Current.Resolve<BilibiliViewModel>();
            EditorVM = ServiceLocator.Current.Resolve<EditorViewModel>();
            ReviewVM = ServiceLocator.Current.Resolve<ReviewViewModel>();
            AIToolsVM = ServiceLocator.Current.Resolve<AIToolsViewModel>();

            _mediator.Subscribe<LogMessage>(msg => StatusText = msg.Text);
            _mediator.Subscribe<StatusMessage>(msg => StatusText = msg.Text);
            _mediator.Subscribe<NavigateToTabMessage>(msg => SelectedTabIndex = msg.TabIndex);
        }

        public void Dispose()
        {
            HunterVM?.Dispose();
            DownloadVM?.Dispose();
            BilibiliVM?.Dispose();
            EditorVM?.Dispose();
            ReviewVM?.Dispose();
            AIToolsVM?.Dispose();
        }
    }
}
