namespace PopupSystem
{
    public enum DecisionKind : byte
    {
        OpenNow,         // active slot was free; entry is now active
        OpenParallel,    // non-modal; bypassed queue
        Queued,          // active was busy; entry inserted into pending
        SuspendAndOpen,  // entry preempted active; previous active suspended (and possibly requeued)
        ReplaceAndOpen   // entry preempted active; previous active replaced (not requeued)
    }

    public readonly struct QueueDecision
    {
        public readonly DecisionKind Kind;
        public readonly QueueEntry NewActive;
        public readonly QueueEntry Displaced;

        public QueueDecision(DecisionKind kind, QueueEntry newActive, QueueEntry displaced)
        {
            Kind = kind;
            NewActive = newActive;
            Displaced = displaced;
        }
    }
}
