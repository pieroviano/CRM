using Xunit;
using CRM;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using System.IO;
using System.Windows;

namespace CRM.Tests
{
    public class ConfigTests
    {
        [Fact()]
        public void GetConfigTest()
        {
            Config config = Config.GetConfig();
            Assert.True(config != null);
        }
    }
}