using System;
using System.Collections.Generic;

namespace PopupSystem
{
    public sealed class PopupQueue
    {
        private readonly List<QueueEntry> _pending = new List<QueueEntry>(capacity: 16);
        private QueueEntry _active;
        private long _sequence;

        public QueueEntry Active => _active;
        public IReadOnlyList<QueueEntry> Pending => _pending;
        public int PendingCount => _pending.Count;
        public bool IsIdle => _active == null && _pending.Count == 0;

        public QueueDecision Submit(QueueEntry entry)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            entry.Sequence = ++_sequence;

            // Non-modal popups never block and are never blocked.
            if (entry.Layer == PopupLayer.NonModal)
                return new QueueDecision(DecisionKind.OpenParallel, entry, displaced: null);

            // Slot is free → open immediately.
            if (_active == null)
            {
                _active = entry;
                return new QueueDecision(DecisionKind.OpenNow, entry, displaced: null);
            }

            // Slot is busy. Resolve by interrupt behavior.
            switch (entry.Interrupt)
            {
                case InterruptBehavior.WaitInQueue:
                    InsertSorted(entry);
                    return new QueueDecision(DecisionKind.Queued, entry, displaced: null);

                case InterruptBehavior.SuspendCurrent:
                    if (entry.Priority <= _active.Priority)
                    {
                        InsertSorted(entry);
                        return new QueueDecision(DecisionKind.Queued, entry, displaced: null);
                    }
                    var suspended = _active;
                    _active = entry;
                    if (suspended.RequeueOnSuspend)
                        InsertSorted(suspended);
                    return new QueueDecision(DecisionKind.SuspendAndOpen, entry, suspended);

                case InterruptBehavior.ReplaceCurrent:
                    if (entry.Priority <= _active.Priority)
                    {
                        InsertSorted(entry);
                        return new QueueDecision(DecisionKind.Queued, entry, displaced: null);
                    }
                    var replaced = _active;
                    _active = entry;
                    return new QueueDecision(DecisionKind.ReplaceAndOpen, entry, replaced);

                default:
                    throw new ArgumentOutOfRangeException(nameof(entry), entry.Interrupt, null);
            }
        }

        public QueueEntry OnActiveClosed()
        {
            _active = null;
            if (_pending.Count == 0)
                return null;

            var next = _pending[0];
            _pending.RemoveAt(0);
            _active = next;
            return next;
        }

        public bool TryRemovePending(QueueEntry entry)
        {
            return _pending.Remove(entry);
        }

        public void Clear()
        {
            _pending.Clear();
            _active = null;
        }

        // Pending list is kept ordered by (Priority desc, Sequence asc).
        // Smallest Sequence at a given priority wins (FIFO + suspended entries keep their original slot).
        private void InsertSorted(QueueEntry entry)
        {
            int i = 0;
            while (i < _pending.Count)
            {
                var e = _pending[i];
                if (entry.Priority > e.Priority) break;
                if (entry.Priority == e.Priority && entry.Sequence < e.Sequence) break;
                i++;
            }
            _pending.Insert(i, entry);
        }
    }
}
