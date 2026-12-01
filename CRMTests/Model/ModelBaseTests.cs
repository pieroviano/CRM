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
    public class ModelBaseTests
    {
        public ModelBaseTests()
        {
            mb = new ModelBase();
        }

        ModelBase mb;

        [Fact()]
        public void LoadTableTest()
        {
            DataView? dv = null;
            mb.LoadTable(out dv, "SELECT * FROM customers");
            Assert.True(dv != null);
        }

        [Fact()]
        public void ExecuteScalarTest()
        {
            object? o = mb.ExecuteScalar("SELECT Count(*) FROM customers;");
            Assert.True((long)o! >= 0);
        }

        [Fact()]
        public void ExecuteActionQueryTest()
        {
            string sqlLastId = "SELECT Max(cid) AS last_id FROM customers";

            long cid = 0;
            long.TryParse(mb.ExecuteScalar(sqlLastId)!.ToString(), out cid);
            cid++;

            mb.ExecuteActionQuery("INSERT INTO customers(cid) VALUES(" + cid.ToString("0") + ")");
            Assert.True(cid == long.Parse(mb.ExecuteScalar(sqlLastId)!.ToString()!));

            mb.ExecuteActionQuery("DELETE FROM customers WHERE cid = " + cid.ToString("0"));
            cid--;
            Assert.True(cid == long.Parse(mb.ExecuteScalar(sqlLastId)!.ToString()!));
        }
    }
}