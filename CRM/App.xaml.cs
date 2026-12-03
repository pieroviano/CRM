using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using System;

namespace CRM
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
        }

        /// <summary>The main window; <see cref="Pages.Navigator"/> swaps its content.</summary>
        public static Window MainWindow { get; private set; } = null!; // set in OnLaunched

        /// <summary>The most recently activated window; dialogs are shown on it.</summary>
        public static Window? ActiveWindow { get; set; }

        protected override void OnLaunched(LaunchActivatedEventArgs args)
        {
            UiDispatcher.Initialize(DispatcherQueue.GetForCurrentThread());
            Notifier.Current = new DialogNotifier();
            MainWindow = new MainWindow();
            ActiveWindow = MainWindow;
            MainWindow.Activate();
        }
    }
}
