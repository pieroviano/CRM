using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace CRM.Pages.Cockpit
{
    public sealed partial class CockpitView : UserControl
    {
        public CockpitView()
        {
            InitializeComponent();
        }

        private void Search()
        {
            if (DataContext is CockpitVM vm)
            {
                vm.SearchCommand.Execute(null);
            }
        }

        private void CidSearchBox_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == VirtualKey.Enter)
            {
                Search();
            }
        }

        private void SearchIcon_Tapped(object sender, TappedRoutedEventArgs e)
        {
            Search();
        }
    }
}
