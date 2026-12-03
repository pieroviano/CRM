using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace CRM
{
    class RelayCommand : ICommand
    {
        readonly Action<object?> execute;
        readonly Predicate<object>? canExecute;

        public RelayCommand(Action<object?> execute, Predicate<object>? canExecute)
        {
            if (execute == null)
            {
                throw new ArgumentNullException("execute");
            }

            this.execute = execute;
            this.canExecute = canExecute;
        }

        public RelayCommand(Action<object?> execute) : this(execute, null)
        { }

        [DebuggerStepThrough]
        public bool CanExecute(object? parameter)
        {
            return parameter == null ? true : canExecute!(parameter); // null canExecute throws, as before
        }

        public event EventHandler? CanExecuteChanged
        {
            add { canExecuteChanged += value; }
            remove { canExecuteChanged -= value; }
        }

        private EventHandler? canExecuteChanged;

        public void RaiseCanExecuteChanged()
        {
            canExecuteChanged?.Invoke(this, EventArgs.Empty);
        }

        public void Execute(object? parameter)
        {
            execute(parameter);
        }
    }
}
