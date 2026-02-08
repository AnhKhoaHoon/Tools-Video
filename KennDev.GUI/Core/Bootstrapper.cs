using System;
using System.IO;
using KennDev.VideoTools.Core.DI;
using KennDev.VideoTools.Core.Mediator;
using KennDev.VideoTools.Interfaces;
using KennDev.VideoTools.Services;
using KennDev.VideoTools.ViewModels;

namespace KennDev.VideoTools.Core
{
    /// <summary>
    /// Bootstrapper - Khởi tạo và cấu hình toàn bộ ứng dụng
    /// Design Pattern: Composition Root
    /// Nơi duy nhất thực hiện DI registration
    /// </summary>
    public static class Bootstrapper
    {
        private static bool _isInitialized;
        private static readonly object _lock = new();

        public static void Initialize()
        {
            if (_isInitialized) return;

            lock (_lock)
            {
                if (_isInitialized) return;

                var container = ServiceLocator.Current;
                var basePath = AppDomain.CurrentDomain.BaseDirectory;

                // Register Core Infrastructure
                RegisterInfrastructure(container);

                // Register Services
                RegisterServices(container, basePath);

                // Register ViewModels
                RegisterViewModels(container);

                _isInitialized = true;
            }
        }

        private static void RegisterInfrastructure(ServiceLocator container)
        {
            // Event Aggregator - Singleton
            container.RegisterSingleton<IMediator>(EventAggregator.Instance);

            // Configuration
            var outputPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
                "VideoStudioPro"
            );
            Directory.CreateDirectory(outputPath);
            container.RegisterSingleton(new AppConfiguration { OutputPath = outputPath });
        }

        private static void RegisterServices(ServiceLocator container, string basePath)
        {
            // Download Services - Lazy Singleton (khởi tạo khi cần)
            container.RegisterLazySingleton<IDownloadService>(() => 
                new DownloadServiceAdapter(new DownloadService(basePath)));

            container.RegisterLazySingleton<IBilibiliDownloadService>(() => 
                new BilibiliDownloadServiceAdapter(new BilibiliDownloadService()));

            // Content Hunter
            container.RegisterLazySingleton<IContentHunterService>(() => 
                new ContentHunterServiceAdapter(new ContentHunterService(basePath)));

            // Video Editor
            container.RegisterLazySingleton<IVideoEditorService>(() => 
                new VideoEditorServiceAdapter(new VideoEditorService(basePath)));

            // AI Service
            container.RegisterLazySingleton<IAIService>(() => 
                new AIServiceAdapter(new AIService(basePath)));

            // Auto Review
            container.RegisterLazySingleton<IAutoReviewService>(() => 
                new AutoReviewServiceAdapter(new AutoReviewService(basePath)));

            // Translation
            container.RegisterLazySingleton<ITranslationService>(() => 
                new TranslationServiceAdapter(new TranslationService()));

            // License Service
            container.RegisterLazySingleton<ILicenseService>(() => new LicenseService());
        }

        private static void RegisterViewModels(ServiceLocator container)
        {
            // License ViewModel
            container.Register(() => new LicenseViewModel((ILicenseService)container.Resolve<ILicenseService>()));

            // Main ViewModel
            container.Register(() => new MainViewModel());

            // Tab ViewModels
            container.Register(() => new HunterViewModel());
            container.Register(() => new DownloadViewModel());
            container.Register(() => new BilibiliViewModel());
            container.Register(() => new EditorViewModel());
            container.Register(() => new ReviewViewModel());
            container.Register(() => new AIToolsViewModel());
        }

        /// <summary>
        /// Cleanup khi app đóng
        /// </summary>
        public static void Shutdown()
        {
            EventAggregator.Instance.Clear();
            ServiceLocator.Current.Clear();
            _isInitialized = false;
        }
    }

    /// <summary>
    /// Application Configuration
    /// </summary>
    public class AppConfiguration
    {
        public string OutputPath { get; set; } = "";
        public string BasePath => AppDomain.CurrentDomain.BaseDirectory;
    }
}
