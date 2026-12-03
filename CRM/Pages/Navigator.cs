using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CRM.Pages
{
    class Navigator
    {
        private static Start.Start? start;
        public static Start.Start? StartPage
        {
            get
            {
                return start;
            }
            set
            {
                start = value;
            }
        }
        public static void Start()
        {
            if (start == null)
            {
                start = new Start.Start();
            }
            App.MainWindow.Content = start;
        }

        public static void ListOfCustomers()
        {
            Notifier.ShowMessage("Not converted yet");
        }

        public static void Cockpit()
        {
            Notifier.ShowMessage("Not converted yet");
        }

        private static List<Action> AsyncUpdateCalls = new List<Action>();
        /// <summary>
        /// Registers a method that should be called to asynchronously update a table of a viewmodel.
        /// </summary>
        /// <param name="method">The method which updates the property of the viewmodel.</param>
        public static void RegisterUpdateMethod(Action method)
        {
            AsyncUpdateCalls.Add(method);
        }
        public static void UpdateTablesAsync()
        {
            foreach(Action a in AsyncUpdateCalls)
            {
                Task.Run(a);
            }
        }

    }
}
