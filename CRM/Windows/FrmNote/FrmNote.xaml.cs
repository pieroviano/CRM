using Microsoft.UI.Xaml;

namespace CRM.Windows.FrmNote
{
    public sealed partial class FrmNote : Window
    {
        public FrmNote()
        {
            InitializeComponent();
            WindowHelper.Resize(this, 320, 320);
            WindowHelper.TrackActive(this);
            WindowHelper.SetIcon(this);
            view.DataContext = new FrmNoteVM(this);
        }
    }
}
