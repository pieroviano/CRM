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

        private static ListOfCustomers.ListOfCustomers? listOfCustomers;
        public static void ListOfCustomers()
        {
            if (listOfCustomers == null)
            {
                listOfCustomers = new Pages.ListOfCustomers.ListOfCustomers();
            }
            App.MainWindow.Content = listOfCustomers;
        }

        private static Cockpit.Cockpit? cockpit;
        public static void Cockpit()
        {
            if (cockpit == null)
            {
                cockpit = new Cockpit.Cockpit();
            }
            App.MainWindow.Content = cockpit;
        }
        public static void CockpitWithCid(String? cid)
        {
            if (cid == null || cid.Equals(""))
            {
                Notifier.ShowMessage(Config.GetConfig().Strings["MsgSelectCid"].ToString()!);
            }
            else
            {
                try
                {
                    if (cockpit == null)
                    {
                        cockpit = new Cockpit.Cockpit();
                    }
                    Cockpit.CockpitVM cvm = (Cockpit.CockpitVM)cockpit.DataContext;
                    App.MainWindow.Content = cockpit;
                    cvm.CidSearchBox = int.Parse(cid);
                    cvm.UpdateCockpit();
                }
                catch (Exception e)
                {
                    Notifier.ShowMessage("Command couldn't be executed.\n" + e.Message + "\n" + e.StackTrace);
                }
            }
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
