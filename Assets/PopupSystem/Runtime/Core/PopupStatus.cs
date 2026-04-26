namespace PopupSystem
{
    public enum PopupStatus : byte
    {
        Pending,
        Loading,
        Initializing,
        Opening,
        Active,
        Closing,
        Suspended,
        Closed,
        Failed,
        Cancelled
    }
}
