using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using System;

namespace CRM
{
    public sealed partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            WindowHelper.Resize(this, 1225, 650);
            WindowHelper.TrackActive(this);
            WindowHelper.SetIcon(this);
            AppWindow.Closing += AppWindow_Closing;
            Model.Model.GetModel().LoadAllTablesAsync();
        }

        private void AppWindow_Closing(AppWindow sender, AppWindowClosingEventArgs e)
        {
            foreach (IAsyncResult ar in Model.Model.GetModel().Tasks)
            {
                if (ar.IsCompleted == false)
                {
                    e.Cancel = true;
                }
            }
        }
    }
}
