using Xunit;
using CRM.Windows.FrmNote;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using CRMTests.TestCases;
using System.Threading;
using CRM.Model;

namespace CRM.Windows.FrmNote.Tests
{
    public class FrmNoteVMTests
    {
        [Fact()]
        public void NewSubmitCommandTest()
        {
            Model.Model m = Model.Model.GetModel();
            DefTblNotes def = new DefTblNotes();

            // set up model state
            m.ExecuteActionQuery(String.Format("DELETE FROM {0} WHERE {1} = {2};", def.TblName, def.Cid.Name, TestNote.cid));
            TestCase.PopulateTestData();
            m.Cid = TestNote.cid;
            m.LoadCustomers();
            m.LoadNotes(TestNote.cid);
            Thread.Sleep(1000);
            m.Id4Edit = null;

            // create view model
            FrmNoteVM vm = new FrmNoteVM(null);

            // check that no data has been loaded
            Assert.Equal(0, vm.Id);
            Assert.Equal(vm.Cid, TestNote.cid);
            Assert.Null(vm.CreatedBy);
            Assert.Null(vm.EntryDate);
            Assert.Null(vm.Memo);
            Assert.Null(vm.Category);
            Assert.Null(vm.Attachment);
            Assert.Null(vm.PathSrcAttachment);

            // enter data
            vm.Memo = TestNote.memo;
            vm.Category = TestNote.category;
            // attachment is not included to avoid copying which is tested separately

            vm.SubmitCommand.Execute(null);

            Thread.Sleep(1000);
            m.LoadNotes(TestNote.cid);
            Thread.Sleep(1000);

            // check new entries
            int lastEntry = m.Notes.Count - 1;
            Assert.Equal(m.Notes[lastEntry][def.Cid.Name], TestNote.cid);
            Assert.Equal(m.Notes[lastEntry][def.CreatedBy.Name], System.Environment.UserName);
            Assert.Equal(((DateTime)m.Notes[lastEntry][def.EntryDate.Name]).Date, DateTime.Now.Date);
            Assert.Equal(m.Notes[lastEntry][def.Memo.Name], TestNote.memo);
            Assert.Equal(m.Notes[lastEntry][def.Category.Name], TestNote.category);
            Assert.Equal("", m.Notes[lastEntry][def.Attachment.Name].ToString());

            // clean up
            m.ExecuteActionQuery(String.Format("DELETE FROM {0} WHERE {1} = {2};", def.TblName, def.Cid.Name, TestNote.cid));
            TestCase.CleanUp();
        }

        [Fact()]
        public void EditSubmitCommandTest()
        {
            Model.Model m = Model.Model.GetModel();
            DefTblNotes def = new DefTblNotes();

            // set up model state
            m.ExecuteActionQuery(String.Format("DELETE FROM {0} WHERE {1} = {2};", def.TblName, def.Cid.Name, TestNote.cid));
            TestCase.PopulateTestData();
            m.Cid = TestNote.cid;
            m.LoadCustomers();
            m.LoadNotes(TestNote.cid);
            Thread.Sleep(1000);
            m.Id4Edit = TestNote.cid.ToString();

            // create view model
            FrmNoteVM vm = new FrmNoteVM(null);

            // check if data has been loaded correctly
            Assert.Equal(vm.Id, TestNote.id);
            Assert.Equal(vm.Cid, TestNote.cid);
            Assert.Equal(vm.CreatedBy, TestNote.createdBy);
            Assert.Equal(vm.EntryDate, TestNote.entryDate);
            Assert.Equal(vm.Memo, TestNote.memo);
            Assert.Equal(vm.Category, TestNote.category);
            Assert.Equal(vm.Attachment, TestNote.attachment);

            // edit data
            vm.Memo = TestNote.memo + "2";
            vm.Category = TestNote.category + "2";
            // attachment is not edited to avoid copying which is tested separately

            vm.SubmitCommand.Execute(null);

            Thread.Sleep(1000);
            m.LoadNotes(TestNote.cid);
            Thread.Sleep(1000);

            // check modified entries
            Assert.Equal(m.Notes[0][def.Id.Name], TestNote.id);
            Assert.Equal(m.Notes[0][def.CreatedBy.Name], TestNote.createdBy);
            Assert.Equal(m.Notes[0][def.EntryDate.Name], TestNote.entryDate);
            Assert.Equal(m.Notes[0][def.Memo.Name], TestNote.memo + "2");
            Assert.Equal(m.Notes[0][def.Category.Name], TestNote.category + "2");
            Assert.Equal(m.Notes[0][def.Attachment.Name], TestNote.attachment);

            TestCase.CleanUp();
        }

        [Fact()]
        public async Task CopyAttachmentTest()
        {
            // set up
            String srcPath = Config.GetConfig().PathCustomerFolders + "test";
            String srcPathFile = srcPath + @"\" + TestNote.attachment;
            String dstPathFile = Config.GetConfig().PathCustomerFolders + TestNote.cid + @"\" + TestNote.attachment;
            // set up source file
            if (!Directory.Exists(srcPath))
            {
                Directory.CreateDirectory(srcPath);
            }
            if (!File.Exists(srcPathFile))
            {
                File.Create(srcPathFile).Dispose(); // release the handle so File.Copy can read it
            }

            // clean up destination folder            
            if (File.Exists(dstPathFile))
            {
                File.Delete(dstPathFile);
            }

            // set up view model and set input
            FrmNoteVM vm = new FrmNoteVM(null);
            vm.Cid = TestNote.cid;
            vm.PathSrcAttachment = srcPath + @"\";
            vm.Attachment = TestNote.attachment;

            await vm.CopyAttachment();
            Thread.Sleep(1000);

            Assert.True(File.Exists(dstPathFile));

            // clean up
            if (File.Exists(dstPathFile))
            {
                File.Delete(dstPathFile);
            }
            if (!Directory.Exists(srcPath))
            {
                Directory.Delete(srcPath);
            }
            if (!File.Exists(srcPathFile))
            {
                File.Delete(srcPathFile);
            }
        }

        [Fact()]
        public void RemoveAttachmentCommandTest()
        {
            FrmNoteVM vm = new FrmNoteVM(null);
            vm.Attachment = "file.txt";
            vm.PathSrcAttachment = "path/test";
            vm.RemoveAttachmentCommand.Execute(null);
            Assert.Null(vm.Attachment);
            Assert.Null(vm.PathSrcAttachment);
        }
    }
}