namespace PopupSystem
{
    public readonly struct ShowOptions
    {
        public readonly int? PriorityOverride;
        public readonly InterruptBehavior? InterruptOverride;
        public readonly bool? RequeueOnSuspendOverride;

        public ShowOptions(int? priorityOverride = null,
                           InterruptBehavior? interruptOverride = null,
                           bool? requeueOnSuspendOverride = null)
        {
            PriorityOverride = priorityOverride;
            InterruptOverride = interruptOverride;
            RequeueOnSuspendOverride = requeueOnSuspendOverride;
        }

        public static ShowOptions WithPriority(int priority)
            => new ShowOptions(priorityOverride: priority);

        public static ShowOptions WithInterrupt(InterruptBehavior behavior)
            => new ShowOptions(interruptOverride: behavior);
    }
}