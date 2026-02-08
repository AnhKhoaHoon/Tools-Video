using System.Threading.Tasks;
using System.Windows;
using KennDev.VideoTools.Core;
using KennDev.VideoTools.Util;
using KennDev.VideoTools.Interfaces;
using KennDev.VideoTools.Views;
using KennDev.VideoTools.Core.DI;
using KennDev.VideoTools.ViewModels;

namespace KennDev.VideoTools
{
    public partial class App : System.Windows.Application
    {
        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Khởi tạo MVVM infrastructure (DI Container, Services, ViewModels)
            Bootstrapper.Initialize();

            // License Check
            var licenseService = ServiceLocator.Current.Resolve<ILicenseService>();
            if (!await licenseService.IsLicenseSavedAndValidAsync())
            {
                var licenseVM = ServiceLocator.Current.Resolve<LicenseViewModel>();
                var licenseWindow = new LicenseWindow(licenseVM);
                
                if (licenseWindow.ShowDialog() != true)
                {
                    Shutdown();
                    return;
                }
            }

            // Auto-check và install tools khi khởi động
            await EnsureToolsInstalledAsync();

            // Start Main Window
            var mainWindow = new MainWindowPro();
            mainWindow.Show();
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
    }
}
