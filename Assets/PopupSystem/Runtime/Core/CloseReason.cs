namespace PopupSystem
{
    public enum CloseReason : byte
    {
        Unknown,
        UserAction,
        BackdropTap,
        BackButton,
        SuspendedForHigher,
        ReplacedByHigher,
        ApplicationQuit,
        Failed,
        Cancelled
    }
}