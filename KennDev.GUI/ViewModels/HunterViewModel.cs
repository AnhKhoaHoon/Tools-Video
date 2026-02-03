using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using KennDev.VideoTools.Core;
using KennDev.VideoTools.Core.DI;
using KennDev.VideoTools.Core.Mediator;
using KennDev.VideoTools.Interfaces;
using KennDev.VideoTools.Services;

namespace KennDev.VideoTools.ViewModels
{
    /// <summary>
    /// ViewModel cho Hunter Tab - Tìm kiếm video viral
    /// </summary>
    public class HunterViewModel : ViewModelBase, IDisposable
    {
        private readonly IContentHunterService _service;

        private string _keyword = "";
        public string Keyword
        {
            get => _keyword;
            set => SetProperty(ref _keyword, value);
        }

        private string _statusText = "Sẵn sàng săn video viral...";
        public string StatusText
        {
            get => _statusText;
            set => SetProperty(ref _statusText, value);
        }

        private bool _isHunting;
        public bool IsHunting
        {
            get => _isHunting;
            set => SetProperty(ref _isHunting, value);
        }

        public ObservableCollection<HuntedVideo> Videos { get; } = new();

        public AsyncRelayCommand HuntCommand { get; }

        public HunterViewModel()
        {
            _service = ServiceLocator.Current.Resolve<IContentHunterService>();
            _service.LogMessage += (s, msg) => StatusText = msg;

            HuntCommand = new AsyncRelayCommand(HuntAsync, () => !IsHunting && !string.IsNullOrWhiteSpace(Keyword));
        }

        private async Task HuntAsync()
        {
            IsHunting = true;
            Videos.Clear();

            try
            {
                StatusText = $"🔍 Đang tìm '{Keyword}'...";
                var options = new HuntOptions { MaxResults = 30 };
                var result = await _service.HuntAllPlatformsAsync(Keyword, options);

                foreach (var video in result.Videos)
                    Videos.Add(video);

                StatusText = $"✅ Tìm thấy {Videos.Count} video";
            }
            catch (Exception ex)
            {
                StatusText = $"❌ Lỗi: {ex.Message}";
            }
            finally
            {
                IsHunting = false;
            }
        }

        public void Dispose() { }
    }
}
