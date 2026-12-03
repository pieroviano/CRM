using Microsoft.UI.Xaml.Controls;

namespace CRM.Pages.Start
{
    public sealed partial class Start : Page
    {
        public Start()
        {
            InitializeComponent();
            Navigator.StartPage = this; // avoid initializing Start twice in order to show animation only ones
        }
    }
}
