using Xunit;
using CRM.Pages.Cockpit;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CRMTests.TestCases;

namespace CRM.Pages.Cockpit.Tests
{
    public class CockpitVMTests
    {
        public CockpitVMTests()
        {
            vm = new CockpitVM();
        }

        CockpitVM vm;

        [Fact()]
        public void UpdateCockpitTest()
        {
            TestCase.PopulateTestData();

            // simulate user input
            vm.CidSearchBox = TestCustomer.cid;
            vm.UpdateCockpit();

            System.Threading.Thread.Sleep(1000); // wait for async operations

            Assert.Equal(vm.CidSearchBox, TestCustomer.cid);
            Assert.Equal(vm.Cid, TestCustomer.cid);
            Assert.Equal(vm.Company, TestCustomer.company);
            Assert.Equal(vm.Address, TestCustomer.address);
            Assert.Equal(vm.Zip, TestCustomer.zip);
            Assert.Equal(vm.City, TestCustomer.city);
            Assert.Equal(vm.Country, TestCustomer.country);
            Assert.Equal(vm.ContractId, TestCustomer.contractId);
            Assert.Equal(vm.ContractDate, TestCustomer.contractDate);

            Assert.True(vm.Notes.Count == 1);
            Assert.True(vm.ContactPersons.Count == 1);

            TestCase.CleanUp();
        }

        [Fact()]
        public void SearchCommandTest()
        {
            TestCase.PopulateTestData();

            vm.Cid = TestCustomer.cid;
            vm.SearchCommand.Execute(null);
            System.Threading.Thread.Sleep(1000);

            Assert.True(vm.Notes.Count == 1);
            Assert.True(vm.ContactPersons.Count == 1);

            TestCase.CleanUp();
        }
    }
}