using System.Threading.Tasks;
using System.Windows;
using KennDev.VideoTools.Util;

namespace KennDev.VideoTools
{
    public partial class App : System.Windows.Application
    {
        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Auto-check và install tools khi khởi động
            await EnsureToolsInstalledAsync();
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
