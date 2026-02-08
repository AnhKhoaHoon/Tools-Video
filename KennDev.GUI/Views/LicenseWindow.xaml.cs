using System.Windows;
using KennDev.VideoTools.ViewModels;

namespace KennDev.VideoTools.Views
{
    public partial class LicenseWindow : Window
    {
        public LicenseWindow(LicenseViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            
            viewModel.RequestClose += (s, e) => 
            {
                this.DialogResult = true;
                this.Close();
            };
        }
    }
}
