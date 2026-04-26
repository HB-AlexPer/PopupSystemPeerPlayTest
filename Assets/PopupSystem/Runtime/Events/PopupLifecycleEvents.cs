using System;

namespace PopupSystem
{
    public sealed class PopupLifecycleEvents : IPopupLifecycleEvents
    {
        public event Action<PopupLifecycleEvent> Any;
        public event Action<PopupLifecycleEvent> Opening;
        public event Action<PopupLifecycleEvent> Opened;
        public event Action<PopupLifecycleEvent> Closing;
        public event Action<PopupLifecycleEvent> Closed;
        public event Action<PopupLifecycleEvent, Exception> Failed;

        internal void RaiseOpening(in PopupLifecycleEvent e)
        {
            Opening?.Invoke(e);
            Any?.Invoke(e);
        }

        internal void RaiseOpened(in PopupLifecycleEvent e)
        {
            Opened?.Invoke(e);
            Any?.Invoke(e);
        }

        internal void RaiseClosing(in PopupLifecycleEvent e)
        {
            Closing?.Invoke(e);
            Any?.Invoke(e);
        }

        internal void RaiseClosed(in PopupLifecycleEvent e)
        {
            Closed?.Invoke(e);
            Any?.Invoke(e);
        }

        internal void RaiseFailed(in PopupLifecycleEvent e, Exception ex)
        {
            Failed?.Invoke(e, ex);
            Any?.Invoke(e);
        }
    }
}
