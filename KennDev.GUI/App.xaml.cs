using System.Threading.Tasks;
using System.Windows;
using KennDev.VideoTools.Core;
using KennDev.VideoTools.Services;
using KennDev.VideoTools.Util;
using KennDev.VideoTools.Views;

namespace KennDev.VideoTools
{
    public partial class App : System.Windows.Application
    {
        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Khởi tạo MVVM infrastructure (DI Container, Services, ViewModels)
            Bootstrapper.Initialize();

            // Check for updates (non-blocking)
            _ = CheckForUpdatesAsync();

            // Auto-check và install tools khi khởi động
            await EnsureToolsInstalledAsync();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            // Cleanup resources
            Bootstrapper.Shutdown();
            base.OnExit(e);
        }

        private async Task EnsureToolsInstalledAsync()
        {
            try
            {
                // Hiển thị splash screen hoặc loading indicator nếu cần
                // Trong trường hợp này, install sẽ chạy im lặng
                await ToolsManager.EnsureAllToolsAsync();
            }
            catch
            {
                // Ignore errors - app vẫn có thể chạy được một phần
            }
        }

        private async Task CheckForUpdatesAsync()
        {
            try
            {
                // Đợi một chút để app khởi động hoàn toàn
                await Task.Delay(3000);

                var updateService = new UpdateService();
                var updateInfo = await updateService.CheckForUpdatesAsync();

                if (updateInfo != null)
                {
                    // Có update mới, hiển thị dialog
                    await Dispatcher.InvokeAsync(() =>
                    {
                        var updateWindow = new UpdateWindow(updateService, updateInfo);
                        updateWindow.ShowDialog();
                    });
                }
            }
            catch
            {
                // Ignore errors - update check không nên làm crash app
            }
        }
    }
}
