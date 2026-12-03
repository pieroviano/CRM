using Microsoft.UI.Xaml;

namespace CRM.Windows.FrmContactPerson
{
    public sealed partial class FrmContactPerson : Window
    {
        public FrmContactPerson()
        {
            InitializeComponent();
            WindowHelper.Resize(this, 320, 320);
            WindowHelper.TrackActive(this);
            WindowHelper.SetIcon(this);
            view.DataContext = new FrmContactPersonVM(this);
        }
    }
}
