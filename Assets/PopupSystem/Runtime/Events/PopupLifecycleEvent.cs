namespace PopupSystem
{
    public readonly struct PopupLifecycleEvent
    {
        public readonly string Id;
        public readonly PopupLayer Layer;
        public readonly PopupStatus Status;
        public readonly CloseReason Reason;

        public PopupLifecycleEvent(string id, PopupLayer layer, PopupStatus status, CloseReason reason = CloseReason.Unknown)
        {
            Id = id;
            Layer = layer;
            Status = status;
            Reason = reason;
        }
    }
}