using System.Windows.Controls;
using KennDev.VideoTools.Core.DI;
using KennDev.VideoTools.ViewModels;

namespace KennDev.VideoTools.Views
{
    /// <summary>
    /// Interaction logic for BilibiliView.xaml
    /// MVVM: View chỉ chứa code tối thiểu, logic nằm trong ViewModel
    /// </summary>
    public partial class BilibiliView : UserControl
    {
        public BilibiliView()
        {
            InitializeComponent();
            DataContext = ServiceLocator.Current.Resolve<BilibiliViewModel>();
        }
    }
}
