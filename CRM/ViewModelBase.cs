using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Threading.Tasks;

namespace CRM
{
    public class ViewModelBase : INotifyPropertyChanged, IDisposable
    {
        public ViewModelBase()
        {
            Strings = Config.GetConfig().Strings;
        }
            

        public string? DisplayName { set; get; }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            this.VerifyPropertyName(propertyName);

            PropertyChangedEventHandler? handler = this.PropertyChanged;

            if (handler != null)
            {
                var e = new PropertyChangedEventArgs(propertyName);
                UiDispatcher.Post(() => handler(this, e)); // WinUI requires the UI thread
            }
        }

        [Conditional("DEBUG")]
        [DebuggerStepThrough]
        public void VerifyPropertyName(string propertyName)
        {
            // Verify that the property name matches a real,
            // public, instance property on this object.
            if (TypeDescriptor.GetProperties(this)[propertyName] == null)
            {
                string msg = "Invalid property name " + propertyName;

                if (this.ThrowOnInvalidPropertyName)
                {
                    throw new Exception(msg);
                }
                else
                {
                    Debug.Fail(msg);
                }
            }
        }

        private bool ThrowOnInvalidPropertyName { set; get; }

        public void Dispose()
        { }

        private Dictionary<string, object> strings;
        public Dictionary<string, object> Strings
        {
            get
            {
                return strings;
            }
            [MemberNotNull(nameof(strings))]
            private set
            {
                strings = value;
                OnPropertyChanged("Strings");
            }
        }
       
    }
}
