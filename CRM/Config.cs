using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using System.IO;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Xml.Linq;

namespace CRM
{
    public class Config
    {
        public Config()
        {
            LoadConfig();
            config = this;
        }

        private static Config? config;
        public static Config GetConfig()
        {
            if (config == null)
            {
                new Config();
            }
            return config!; // set by the constructor
        }

        [MemberNotNull(nameof(Language), nameof(Strings), nameof(ConnectionString), nameof(PathCustomerFolders))]
        private void LoadConfig()
        {            
            XmlDocument xdoc = new XmlDocument();
            xdoc.Load("Config.xml");

            Language = xdoc.SelectSingleNode("//language")!.InnerText;
            SetStringsDictionary();

            ConnectionString = "Server=" + xdoc.SelectSingleNode("//connectionString/server")!.InnerText + ";"
                + "User Id=" + xdoc.SelectSingleNode("//connectionString/user")!.InnerText + ";"
                + "Password=" + xdoc.SelectSingleNode("//connectionString/password")!.InnerText + ";"
                + "Database=" + xdoc.SelectSingleNode("//connectionString/databaseName")!.InnerText + ";";

            // get path for file folders of customers and close application if path does not exist.
            PathCustomerFolders = xdoc.SelectSingleNode("//pathCustomerFolders")!.InnerText;
            if ( !(PathCustomerFolders.EndsWith(@"\") || PathCustomerFolders.EndsWith(@"/")) )
            {
                PathCustomerFolders += @"\";
            }
            if(!Directory.Exists(PathCustomerFolders))
            {
                Notifier.ShowMessageBlocking(String.Format(@Strings["MsgConfigPathDoesNotExist"].ToString()!, PathCustomerFolders));
                Environment.Exit(0);            
            }                        
        }

        public String ConnectionString { get; private set; }

        public String PathCustomerFolders { get; private set; }

        public String Language { get; private set; }

        public Dictionary<string, object> Strings { get; private set; }
        /// <summary>
        /// Load the string table for the configured language from the embedded StringsXxx.xaml data files.
        /// </summary>        
        [MemberNotNull(nameof(Strings))]
        private void SetStringsDictionary()
        {
            String dic = "";            
            switch (Language)
            {
                case "es":
                    dic = "StringsSpanish.xaml";                    
                    break;
                case "de":
                    dic = "StringsGerman.xaml";
                    break;
                default:
                    dic = "StringsDefault.xaml";
                    break;
            }
            using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("CRM.Resources." + dic)!;
            XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
            Strings = new Dictionary<string, object>();
            foreach (XElement e in XDocument.Load(stream).Root!.Elements())
            {
                string? key = (string?)e.Attribute(x + "Key");
                if (key != null)
                {
                    Strings[key] = e.Value;
                }
            }
        }

    }

   
    




}
