using System.Windows.Controls;
using KennDev.VideoTools.Core.DI;
using KennDev.VideoTools.ViewModels;

namespace KennDev.VideoTools.Views
{
    /// <summary>
    /// Interaction logic for ReviewView.xaml
    /// </summary>
    public partial class ReviewView : UserControl
    {
        public ReviewView()
        {
            InitializeComponent();
            DataContext = ServiceLocator.Current.Resolve<ReviewViewModel>();
        }
    }
}
