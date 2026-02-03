using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using KennDev.VideoTools.Core;
using KennDev.VideoTools.Core.DI;
using KennDev.VideoTools.Core.Mediator;

namespace KennDev.VideoTools.ViewModels
{
    /// <summary>
    /// Main ViewModel - Quản lý toàn bộ ứng dụng
    /// Composite Pattern: Chứa các child ViewModels
    /// </summary>
    public class MainViewModel : ViewModelBase, IDisposable
    {
        private readonly IMediator _mediator;
        private readonly AppConfiguration _config;

        #region Child ViewModels

        public HunterViewModel Hunter { get; }
        public DownloadViewModel Download { get; }
        public BilibiliViewModel Bilibili { get; }
        public EditorViewModel Editor { get; }
        public ReviewViewModel Review { get; }
        public AIToolsViewModel AITools { get; }

        #endregion

        #region Properties

        private int _selectedTabIndex;
        public int SelectedTabIndex
        {
            get => _selectedTabIndex;
            set => SetProperty(ref _selectedTabIndex, value);
        }

        private string _outputPath = "";
        public string OutputPath
        {
            get => _outputPath;
            set
            {
                if (SetProperty(ref _outputPath, value))
                {
                    _config.OutputPath = value;
                    _mediator.Publish(new OutputPathChangedMessage(value));
                }
            }
        }

        private string _statusBarText = "Sẵn sàng";
        public string StatusBarText
        {
            get => _statusBarText;
            set => SetProperty(ref _statusBarText, value);
        }

        public ObservableCollection<string> ConsoleLogs { get; } = new();

        #endregion

        #region Commands

        public RelayCommand BrowseOutputCommand { get; }
        public RelayCommand OpenOutputFolderCommand { get; }
        public RelayCommand ClearConsoleCommand { get; }
        public RelayCommand<int> NavigateToTabCommand { get; }

        #endregion

        public MainViewModel()
        {
            _mediator = ServiceLocator.Current.Resolve<IMediator>();
            _config = ServiceLocator.Current.Resolve<AppConfiguration>();
            OutputPath = _config.OutputPath;

            // Initialize child ViewModels
            Hunter = ServiceLocator.Current.Resolve<HunterViewModel>();
            Download = ServiceLocator.Current.Resolve<DownloadViewModel>();
            Bilibili = ServiceLocator.Current.Resolve<BilibiliViewModel>();
            Editor = ServiceLocator.Current.Resolve<EditorViewModel>();
            Review = ServiceLocator.Current.Resolve<ReviewViewModel>();
            AITools = ServiceLocator.Current.Resolve<AIToolsViewModel>();

            // Initialize commands
            BrowseOutputCommand = new RelayCommand(_ => ExecuteBrowseOutput());
            OpenOutputFolderCommand = new RelayCommand(_ => ExecuteOpenOutputFolder());
            ClearConsoleCommand = new RelayCommand(_ => ConsoleLogs.Clear());
            NavigateToTabCommand = new RelayCommand<int>(index => SelectedTabIndex = index ?? 0);

            // Subscribe to messages
            SubscribeToMessages();
        }

        private void SubscribeToMessages()
        {
            // Log messages
            _mediator.Subscribe<LogMessage>(msg =>
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    var prefix = msg.Level switch
                    {
                        LogLevel.Error => "❌",
                        LogLevel.Warning => "⚠️",
                        LogLevel.Success => "✅",
                        LogLevel.Debug => "🔍",
                        _ => "ℹ️"
                    };
                    ConsoleLogs.Insert(0, $"[{DateTime.Now:HH:mm:ss}] {prefix} {msg.Text}");
                    while (ConsoleLogs.Count > 500) ConsoleLogs.RemoveAt(ConsoleLogs.Count - 1);
                });
            });

            // Status messages
            _mediator.Subscribe<StatusMessage>(msg =>
            {
                Application.Current.Dispatcher.Invoke(() => StatusBarText = msg.Text);
            });

            // Navigation messages
            _mediator.Subscribe<NavigateToTabMessage>(msg =>
            {
                Application.Current.Dispatcher.Invoke(() => SelectedTabIndex = msg.TabIndex);
            });

            // Open in explorer
            _mediator.Subscribe<OpenInExplorerMessage>(msg =>
            {
                try
                {
                    if (msg.SelectFile && File.Exists(msg.Path))
                    {
                        Process.Start("explorer.exe", $"/select,\"{msg.Path}\"");
                    }
                    else if (Directory.Exists(msg.Path))
                    {
                        Process.Start("explorer.exe", msg.Path);
                    }
                }
                catch { }
            });

            // Download completed
            _mediator.Subscribe<DownloadCompletedMessage>(msg =>
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    if (msg.Success)
                    {
                        StatusBarText = $"✅ Tải xong: {Path.GetFileName(msg.FilePath)}";
                        _mediator.Publish(new LogMessage($"Download completed: {msg.FilePath}", LogLevel.Success));
                    }
                    else
                    {
                        StatusBarText = $"❌ Lỗi: {msg.ErrorMessage}";
                    }
                });
            });
        }

        #region Command Implementations

        private void ExecuteBrowseOutput()
        {
            var dialog = new Ookii.Dialogs.Wpf.VistaFolderBrowserDialog
            {
                Description = "Chọn thư mục lưu video",
                UseDescriptionForTitle = true,
                SelectedPath = OutputPath
            };

            if (dialog.ShowDialog() == true)
            {
                OutputPath = dialog.SelectedPath;
                Directory.CreateDirectory(OutputPath);
            }
        }

        private void ExecuteOpenOutputFolder()
        {
            if (Directory.Exists(OutputPath))
            {
                Process.Start("explorer.exe", OutputPath);
            }
        }

        #endregion

        public void Dispose()
        {
            Hunter?.Dispose();
            Download?.Dispose();
            Bilibili?.Dispose();
            Editor?.Dispose();
            Review?.Dispose();
        }
    }
}
