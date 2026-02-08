using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using KennDev.VideoTools.Core;
using KennDev.VideoTools.Interfaces;

namespace KennDev.VideoTools.ViewModels
{
    public class LicenseViewModel : ViewModelBase
    {
        private readonly ILicenseService _licenseService;
        private string _licenseKey;
        private string _statusMessage;
        private Brush _statusColor = Brushes.White;

        public event EventHandler RequestClose;

        public LicenseViewModel(ILicenseService licenseService)
        {
            _licenseService = licenseService;
            _licenseKey = _licenseService.GetSavedLicense();
            
            ActivateCommand = new RelayCommand(async (o) => await ActivateAsync(), (o) => !string.IsNullOrWhiteSpace(LicenseKey));
            ExitCommand = new RelayCommand((o) => Application.Current.Shutdown());
        }

        public string LicenseKey
        {
            get => _licenseKey;
            set
            {
                _licenseKey = value;
                OnPropertyChanged();
            }
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set
            {
                _statusMessage = value;
                OnPropertyChanged();
            }
        }

        public Brush StatusColor
        {
            get => _statusColor;
            set
            {
                _statusColor = value;
                OnPropertyChanged();
            }
        }

        public ICommand ActivateCommand { get; }
        public ICommand ExitCommand { get; }

        private async Task ActivateAsync()
        {
            StatusMessage = "Verifying...";
            StatusColor = Brushes.Yellow;

            var result = await _licenseService.VerifyKeyAsync(LicenseKey);

            if (result.IsValid)
            {
                StatusMessage = $"Activated! Expires: {result.ExpiresAt?.ToString("yyyy-MM-dd") ?? "Never"}";
                StatusColor = Brushes.LightGreen;
                _licenseService.SaveLicense(LicenseKey);
                
                await Task.Delay(1000);
                RequestClose?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                StatusMessage = $"Activation Failed: {result.Message}";
                StatusColor = Brushes.Red;
            }
        }
    }
}
