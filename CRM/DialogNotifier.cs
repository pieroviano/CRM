using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace CRM
{
    /// <summary>INotifier backed by ContentDialog on the active window. Dialogs are queued, since only one can be open.</summary>
    public class DialogNotifier : INotifier
    {
        private readonly SemaphoreSlim gate = new SemaphoreSlim(1, 1);

        public void ShowMessage(string text, string? caption = null)
        {
            _ = ShowAsync(text, caption ?? "", null);
        }

        public void ShowMessageBlocking(string text, string? caption = null)
        {
            MessageBoxW(IntPtr.Zero, text, caption ?? "CRM", 0);
        }

        public Task<bool> ConfirmAsync(string text, string caption)
        {
            return ShowAsync(text, caption, "No");
        }

        private async Task<bool> ShowAsync(string text, string caption, string? closeText)
        {
            var tcs = new TaskCompletionSource<bool>();
            UiDispatcher.Post(async () =>
            {
                try
                {
                    await gate.WaitAsync();
                    try
                    {
                        tcs.SetResult(await ShowOnUiThreadAsync(text, caption, closeText));
                    }
                    finally
                    {
                        gate.Release();
                    }
                }
                catch (Exception e)
                {
                    System.Diagnostics.Debug.WriteLine(e);
                    tcs.TrySetResult(false);
                }
            });
            return await tcs.Task;
        }

        private static async Task<bool> ShowOnUiThreadAsync(string text, string caption, string? closeText)
        {
            XamlRoot? root = App.ActiveWindow?.Content?.XamlRoot;
            if (root == null)
            {
                System.Diagnostics.Debug.WriteLine(caption + ": " + text);
                return false;
            }
            var dialog = new ContentDialog
            {
                XamlRoot = root,
                Title = caption,
                Content = new ScrollViewer { Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true }, MaxHeight = 400 },
                DefaultButton = ContentDialogButton.Primary
            };
            if (closeText == null)
            {
                dialog.CloseButtonText = "OK";
                await dialog.ShowAsync();
                return true;
            }
            dialog.PrimaryButtonText = "Yes";
            dialog.CloseButtonText = closeText;
            return await dialog.ShowAsync() == ContentDialogResult.Primary;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);
    }
}
