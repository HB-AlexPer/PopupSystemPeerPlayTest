namespace PopupSystem
{
    public sealed class QueueEntry
    {
        public int Priority { get; }
        public InterruptBehavior Interrupt { get; }
        public PopupLayer Layer { get; }
        public bool RequeueOnSuspend { get; }
        public object Tag { get; }

        internal long Sequence { get; set; }

        public QueueEntry(
            int priority,
            InterruptBehavior interrupt,
            PopupLayer layer,
            bool requeueOnSuspend,
            object tag = null)
        {
            Priority = priority;
            Interrupt = interrupt;
            Layer = layer;
            RequeueOnSuspend = requeueOnSuspend;
            Tag = tag;
        }
    }
}
