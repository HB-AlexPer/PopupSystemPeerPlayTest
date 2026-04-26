using System;

namespace PopupSystem
{
    public interface IPopupLifecycleEvents
    {
        event Action<PopupLifecycleEvent> Any;
        event Action<PopupLifecycleEvent> Opening;
        event Action<PopupLifecycleEvent> Opened;
        event Action<PopupLifecycleEvent> Closing;
        event Action<PopupLifecycleEvent> Closed;
        event Action<PopupLifecycleEvent, Exception> Failed;
    }
}