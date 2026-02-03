using System.Windows.Controls;
using KennDev.VideoTools.Core.DI;
using KennDev.VideoTools.ViewModels;

namespace KennDev.VideoTools.Views
{
    /// <summary>
    /// Interaction logic for HunterView.xaml
    /// </summary>
    public partial class HunterView : UserControl
    {
        public HunterView()
        {
            InitializeComponent();
            DataContext = ServiceLocator.Current.Resolve<HunterViewModel>();
        }
    }
}
