using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Data;

namespace CRM.Pages.Cockpit
{
    public class AttachmentTemplateSelector : DataTemplateSelector
    {
        public DataTemplate? DefaultTemplate { get; set; }
        public DataTemplate? AttachmentTemplate { get; set; }

        protected override DataTemplate SelectTemplateCore(object item)
        {
            if (item is DataRowView dr && !dr[Model.Model.GetModel().TblNotes.Attachment.Name].ToString()!.Equals(""))
            {
                return AttachmentTemplate!;
            }
            return DefaultTemplate!;
        }

        protected override DataTemplate SelectTemplateCore(object item, DependencyObject container)
        {
            return SelectTemplateCore(item);
        }
    }
}
