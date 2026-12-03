using System;
using System.Threading.Tasks;

namespace CRM
{
    /// <summary>Shows messages to the user. The app sets a UI implementation at startup.</summary>
    public interface INotifier
    {
        /// <summary>Non-blocking message; may be called from any thread.</summary>
        void ShowMessage(string text, string? caption = null);

        /// <summary>Message that is shown before the call returns, usable before any window exists.</summary>
        void ShowMessageBlocking(string text, string? caption = null);

        Task<bool> ConfirmAsync(string text, string caption);
    }

    public static class Notifier
    {
        public static INotifier Current { get; set; } = new NullNotifier();

        public static void ShowMessage(string text, string? caption = null) => Current.ShowMessage(text, caption);

        public static void ShowMessageBlocking(string text, string? caption = null) => Current.ShowMessageBlocking(text, caption);

        public static Task<bool> ConfirmAsync(string text, string caption) => Current.ConfirmAsync(text, caption);
    }

    /// <summary>Default without UI (tests): writes to stderr, confirmations return <see cref="ConfirmResult"/>.</summary>
    public class NullNotifier : INotifier
    {
        public bool ConfirmResult { get; set; }

        public void ShowMessage(string text, string? caption = null)
        {
            Console.Error.WriteLine(caption == null ? text : caption + ": " + text);
        }

        public void ShowMessageBlocking(string text, string? caption = null) => ShowMessage(text, caption);

        public Task<bool> ConfirmAsync(string text, string caption)
        {
            ShowMessage(text, caption);
            return Task.FromResult(ConfirmResult);
        }
    }
}
