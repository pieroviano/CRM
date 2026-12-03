using Microsoft.UI.Dispatching;
using System;

namespace CRM
{
    /// <summary>Marshals work to the UI thread. Without a queue (tests) work runs inline.</summary>
    public static class UiDispatcher
    {
        private static DispatcherQueue? queue;

        public static void Initialize(DispatcherQueue uiQueue)
        {
            queue = uiQueue;
        }

        public static bool HasThreadAccess => queue == null || queue.HasThreadAccess;

        public static void Post(Action action)
        {
            if (queue == null || queue.HasThreadAccess)
            {
                action();
            }
            else
            {
                queue.TryEnqueue(() => action());
            }
        }
    }
}
