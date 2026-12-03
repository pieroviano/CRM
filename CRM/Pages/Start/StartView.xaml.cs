using Microsoft.UI.Xaml.Controls;

namespace CRM.Pages.Start
{
    public sealed partial class StartView : UserControl
    {
        private bool animated;

        public StartView()
        {
            InitializeComponent();
            Loaded += (s, e) =>
            {
                if (!animated)
                {
                    animated = true;
                    aniStart.Begin();
                }
            };
        }
    }
}
