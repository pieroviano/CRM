using Xunit;
using CRM.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Data;

namespace CRM.Model.Tests
{
    public class ModelTests
    {
        [Fact()]
        public void LoadCustomersTest()
        {
            Model m = Model.GetModel();
            DataView? dv = null;
            dv = m.Customers;
            Assert.True(dv != null);
        }

        [Fact()]
        public void LoadContactPersonsTest()
        {
            Model m = Model.GetModel();
            DataView? dv = null;
            dv = m.ContactPersons;
            Assert.True(dv != null);
        }

        [Fact()]
        public void LoadNotesTest()
        {
            Model m = Model.GetModel();
            DataView? dv = null;
            dv = m.Notes;
            Assert.True(dv != null);
        }
    }
}