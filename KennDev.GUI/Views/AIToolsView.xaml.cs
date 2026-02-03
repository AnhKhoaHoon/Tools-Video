using System.Windows.Controls;
using KennDev.VideoTools.Core.DI;
using KennDev.VideoTools.ViewModels;

namespace KennDev.VideoTools.Views
{
    /// <summary>
    /// Interaction logic for AIToolsView.xaml
    /// </summary>
    public partial class AIToolsView : UserControl
    {
        public AIToolsView()
        {
            InitializeComponent();
            DataContext = ServiceLocator.Current.Resolve<AIToolsViewModel>();
        }
    }
}
