using System;
using System.Windows;
using KennDev.VideoTools.Core.DI;
using KennDev.VideoTools.ViewModels;

namespace KennDev.VideoTools.Views
{
    /// <summary>
    /// MainShell - MVVM Main Window
    /// Pattern: Shell/Container pattern
    /// Chứa các UserControl Views và wire với MainViewModel
    /// </summary>
    public partial class MainShell : Window
    {
        public MainViewModel ViewModel { get; }

        public MainShell()
        {
            InitializeComponent();
            
            // Resolve MainViewModel từ ServiceLocator
            ViewModel = ServiceLocator.Current.Resolve<MainViewModel>();
            DataContext = ViewModel;
        }

        protected override void OnClosed(EventArgs e)
        {
            // Cleanup ViewModel resources
            ViewModel?.Dispose();
            base.OnClosed(e);
        }
    }
}
