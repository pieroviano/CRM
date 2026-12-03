using Microsoft.UI.Xaml;

namespace CRM.Windows.FrmCustomer
{
    public sealed partial class FrmCustomer : Window
    {
        public FrmCustomer()
        {
            InitializeComponent();
            WindowHelper.Resize(this, 320, 320);
            WindowHelper.TrackActive(this);
            WindowHelper.SetIcon(this);
            view.DataContext = new FrmCustomerVM(this);
        }
    }
}
