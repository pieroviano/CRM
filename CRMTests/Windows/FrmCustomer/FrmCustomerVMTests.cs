using Xunit;
using CRM.Windows.FrmCustomer;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CRMTests.TestCases;
using CRM.Model;
using System.Threading;
using System.Data;

namespace CRM.Windows.FrmCustomer.Tests
{
    public class FrmCustomerVMTests
    {
        [Fact()]
        public void NewSubmitCommandTest()
        {
            Model.Model m = Model.Model.GetModel();
            DefTblCustomers def = new DefTblCustomers();

            // set up model state
            TestCase.PopulateTestData();
            m.LoadCustomers();
            Thread.Sleep(1000);
            m.Id4Edit = null;

            // create view model
            FrmCustomerVM vm = new FrmCustomerVM(null);

            // check that no data has been loaded
            Assert.Equal(vm.Cid, 0);
            Assert.Equal(vm.Company, null);
            Assert.Equal(vm.Address, null);
            Assert.Equal(vm.Zip, null);
            Assert.Equal(vm.City, null);
            Assert.Equal(vm.Country, null);
            Assert.Equal(vm.ContractId, null);
            Assert.Equal(vm.ContractDate, null);

            // enter data
            vm.Company = TestCustomer.company;
            vm.Address = TestCustomer.address;
            vm.Zip = TestCustomer.zip;
            vm.City = TestCustomer.city;
            vm.Country = TestCustomer.country;
            vm.ContractId = TestCustomer.contractId;
            vm.ContractDate = TestCustomer.contractDate;

            vm.SubmitCommand.Execute(null);

            Thread.Sleep(1000);
            m.LoadCustomers();
            Thread.Sleep(1000);

            int cid = int.Parse(m.ExecuteScalar(String.Format("SELECT Max({0}) FROM {1};", def.Cid.Name, def.TblName)).ToString());

            DataRow dr = (from d in m.Customers.Table.AsEnumerable()
                          where d[def.Cid.Name].Equals(cid)
                          select d).First();

            // check new entries
            Assert.Equal(dr[def.Cid.Name], cid);
            Assert.Equal(dr[def.Company.Name], TestCustomer.company);
            Assert.Equal(dr[def.Address.Name], TestCustomer.address);
            Assert.Equal(dr[def.Zip.Name], TestCustomer.zip);
            Assert.Equal(dr[def.City.Name], TestCustomer.city);
            Assert.Equal(dr[def.Country.Name], TestCustomer.country);
            Assert.Equal(dr[def.ContractId.Name], TestCustomer.contractId);
            Assert.Equal(dr[def.ContractDate.Name], TestCustomer.contractDate);

            // clean up
            m.ExecuteActionQuery(String.Format("DELETE FROM {0} WHERE {1} = {2};", def.TblName, def.Cid.Name, cid));
            TestCase.CleanUp();
        }

        [Fact()]
        public void EditSubmitCommandTest()
        {
            Model.Model m = Model.Model.GetModel();
            DefTblCustomers def = new DefTblCustomers();

            // set up model state
            TestCase.PopulateTestData();
            m.LoadCustomers();
            Thread.Sleep(1000);
            m.Id4Edit = TestCustomer.cid.ToString();

            // create view model
            FrmCustomerVM vm = new FrmCustomerVM(null);

            // check if data has been loaded correctly
            Assert.Equal(vm.Cid, TestCustomer.cid);
            Assert.Equal(vm.Company, TestCustomer.company);
            Assert.Equal(vm.Address, TestCustomer.address);
            Assert.Equal(vm.Zip, TestCustomer.zip);
            Assert.Equal(vm.City, TestCustomer.city);
            Assert.Equal(vm.Country, TestCustomer.country);
            Assert.Equal(vm.ContractId, TestCustomer.contractId);
            Assert.Equal(vm.ContractDate, TestCustomer.contractDate);

            // edit data
            vm.Company = TestCustomer.company + "2";
            vm.Address = TestCustomer.address + "2";
            vm.Zip = TestCustomer.zip + "2";
            vm.City = TestCustomer.city + "2";
            vm.Country = TestCustomer.country + "2";
            vm.ContractId = TestCustomer.contractId + "2";
            vm.ContractDate = TestCustomer.contractDate.Value.AddDays(2);

            vm.SubmitCommand.Execute(null);

            Thread.Sleep(1000);
            m.LoadCustomers();
            Thread.Sleep(1000);

            DataRow dr = (from d in m.Customers.Table.AsEnumerable()
                          where d[def.Cid.Name].Equals(TestCustomer.cid)
                          select d).First();

            // check modified entries
            Assert.Equal(dr[def.Cid.Name], TestCustomer.cid);
            Assert.Equal(dr[def.Company.Name], TestCustomer.company + "2");
            Assert.Equal(dr[def.Address.Name], TestCustomer.address + "2");
            Assert.Equal(dr[def.Zip.Name], TestCustomer.zip + "2");
            Assert.Equal(dr[def.City.Name], TestCustomer.city + "2");
            Assert.Equal(dr[def.Country.Name], TestCustomer.country + "2");
            Assert.Equal(dr[def.ContractId.Name], TestCustomer.contractId + "2");
            Assert.Equal(dr[def.ContractDate.Name], TestCustomer.contractDate.Value.AddDays(2));

            TestCase.CleanUp();
        }
    }
}