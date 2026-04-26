using System.Collections.Generic;
using NUnit.Framework;

namespace PopupSystem.Tests.EditMode
{
    public class PopupQueueTests
    {
        private static QueueEntry Modal(int priority,
                                        InterruptBehavior interrupt = InterruptBehavior.WaitInQueue,
                                        bool requeueOnSuspend = true,
                                        string tag = null)
            => new QueueEntry(priority, interrupt, PopupLayer.Modal, requeueOnSuspend, tag);

        private static QueueEntry NonModal(int priority = 0, string tag = null)
            => new QueueEntry(priority, InterruptBehavior.WaitInQueue, PopupLayer.NonModal, false, tag);

        // ---- Submit on empty queue --------------------------------------

        [Test]
        public void Submit_WhenIdle_OpensImmediately()
        {
            var q = new PopupQueue();
            var a = Modal(0);

            var decision = q.Submit(a);

            Assert.AreEqual(DecisionKind.OpenNow, decision.Kind);
            Assert.AreSame(a, decision.NewActive);
            Assert.IsNull(decision.Displaced);
            Assert.AreSame(a, q.Active);
            Assert.AreEqual(0, q.PendingCount);
        }

        [Test]
        public void Submit_NonModal_BypassesQueue_EvenWhenModalActive()
        {
            var q = new PopupQueue();
            var modal = Modal(10);
            q.Submit(modal);

            var toast = NonModal();
            var decision = q.Submit(toast);

            Assert.AreEqual(DecisionKind.OpenParallel, decision.Kind);
            Assert.AreSame(toast, decision.NewActive);
            Assert.AreSame(modal, q.Active, "modal slot must remain unchanged by non-modal submit");
            Assert.AreEqual(0, q.PendingCount);
        }

        // ---- WaitInQueue ------------------------------------------------

        [Test]
        public void WaitInQueue_LowerPriority_BehindActive_Queues()
        {
            var q = new PopupQueue();
            var a = Modal(10);
            q.Submit(a);

            var b = Modal(5, InterruptBehavior.WaitInQueue);
            var decision = q.Submit(b);

            Assert.AreEqual(DecisionKind.Queued, decision.Kind);
            Assert.AreSame(a, q.Active);
            Assert.AreEqual(1, q.PendingCount);
            Assert.AreSame(b, q.Pending[0]);
        }

        [Test]
        public void WaitInQueue_HigherPriority_StillQueues_DoesNotInterrupt()
        {
            var q = new PopupQueue();
            q.Submit(Modal(0));

            var hi = Modal(100, InterruptBehavior.WaitInQueue);
            var decision = q.Submit(hi);

            Assert.AreEqual(DecisionKind.Queued, decision.Kind, "WaitInQueue must not preempt regardless of priority");
            Assert.AreSame(hi, q.Pending[0]);
        }

        // ---- SuspendCurrent --------------------------------------------

        [Test]
        public void SuspendCurrent_LowerPriority_Queues()
        {
            var q = new PopupQueue();
            q.Submit(Modal(50));

            var lower = Modal(10, InterruptBehavior.SuspendCurrent);
            var decision = q.Submit(lower);

            Assert.AreEqual(DecisionKind.Queued, decision.Kind);
        }

        [Test]
        public void SuspendCurrent_EqualPriority_Queues()
        {
            var q = new PopupQueue();
            q.Submit(Modal(50));

            var equal = Modal(50, InterruptBehavior.SuspendCurrent);
            var decision = q.Submit(equal);

            Assert.AreEqual(DecisionKind.Queued, decision.Kind, "must strictly outrank to suspend");
        }

        [Test]
        public void SuspendCurrent_HigherPriority_SuspendsAndOpens_RequeuesPrevious()
        {
            var q = new PopupQueue();
            var prev = Modal(10, requeueOnSuspend: true);
            q.Submit(prev);

            var hi = Modal(100, InterruptBehavior.SuspendCurrent);
            var decision = q.Submit(hi);

            Assert.AreEqual(DecisionKind.SuspendAndOpen, decision.Kind);
            Assert.AreSame(hi, decision.NewActive);
            Assert.AreSame(prev, decision.Displaced);
            Assert.AreSame(hi, q.Active);
            CollectionAssert.Contains(q.Pending, prev, "suspended entry must be requeued");
        }

        [Test]
        public void SuspendCurrent_RequeueOnSuspendFalse_DropsPrevious()
        {
            var q = new PopupQueue();
            var prev = Modal(10, requeueOnSuspend: false);
            q.Submit(prev);

            q.Submit(Modal(100, InterruptBehavior.SuspendCurrent));

            CollectionAssert.DoesNotContain(q.Pending, prev);
        }

        // ---- ReplaceCurrent --------------------------------------------

        [Test]
        public void ReplaceCurrent_HigherPriority_DisplacesAndDoesNotRequeue()
        {
            var q = new PopupQueue();
            var prev = Modal(10, requeueOnSuspend: true /* must be ignored on Replace */);
            q.Submit(prev);

            var hi = Modal(50, InterruptBehavior.ReplaceCurrent);
            var decision = q.Submit(hi);

            Assert.AreEqual(DecisionKind.ReplaceAndOpen, decision.Kind);
            Assert.AreSame(prev, decision.Displaced);
            Assert.AreSame(hi, q.Active);
            CollectionAssert.DoesNotContain(q.Pending, prev, "ReplaceCurrent never requeues");
        }

        [Test]
        public void ReplaceCurrent_LowerPriority_Queues()
        {
            var q = new PopupQueue();
            q.Submit(Modal(50));

            var decision = q.Submit(Modal(10, InterruptBehavior.ReplaceCurrent));

            Assert.AreEqual(DecisionKind.Queued, decision.Kind);
        }

        // ---- OnActiveClosed --------------------------------------------

        [Test]
        public void OnActiveClosed_NoPending_BecomesIdle()
        {
            var q = new PopupQueue();
            q.Submit(Modal(0));

            var next = q.OnActiveClosed();

            Assert.IsNull(next);
            Assert.IsTrue(q.IsIdle);
        }

        [Test]
        public void OnActiveClosed_DequeuesHighestPriorityFirst()
        {
            var q = new PopupQueue();
            q.Submit(Modal(100));               // active
            var low = Modal(1, tag: "low");
            var med = Modal(5, tag: "med");
            var hi = Modal(20, tag: "hi");
            q.Submit(low);
            q.Submit(med);
            q.Submit(hi);

            var next = q.OnActiveClosed();

            Assert.AreSame(hi, next);
            Assert.AreSame(hi, q.Active);
        }

        [Test]
        public void OnActiveClosed_FifoWithinSamePriority()
        {
            var q = new PopupQueue();
            q.Submit(Modal(100));               // active
            var first = Modal(10, tag: "1");
            var second = Modal(10, tag: "2");
            var third = Modal(10, tag: "3");
            q.Submit(first);
            q.Submit(second);
            q.Submit(third);

            var dequeued = new List<QueueEntry>();
            dequeued.Add(q.OnActiveClosed());   // returns first
            dequeued.Add(q.OnActiveClosed());   // returns second
            dequeued.Add(q.OnActiveClosed());   // returns third

            Assert.AreSame(first, dequeued[0]);
            Assert.AreSame(second, dequeued[1]);
            Assert.AreSame(third, dequeued[2]);
        }

        // ---- Suspend resume semantics -----------------------------------

        [Test]
        public void Suspended_ResumesAheadOfNewerSamePriority()
        {
            var q = new PopupQueue();
            var original = Modal(10, tag: "orig");
            q.Submit(original);

            // Higher-priority intruder suspends original.
            var intruder = Modal(100, InterruptBehavior.SuspendCurrent, tag: "intruder");
            q.Submit(intruder);

            // A newer same-priority entry queues normally.
            var newer = Modal(10, tag: "newer");
            q.Submit(newer);

            // Intruder closes → original should resume first because its sequence is older.
            var next = q.OnActiveClosed();
            Assert.AreSame(original, next, "suspended entry retains its original FIFO slot");

            // Then newer.
            var afterOriginal = q.OnActiveClosed();
            Assert.AreSame(newer, afterOriginal);
        }

        [Test]
        public void Suspended_YieldsToHigherPriorityEntryQueuedDuringIntruder()
        {
            var q = new PopupQueue();
            var original = Modal(10, tag: "orig");
            q.Submit(original);

            q.Submit(Modal(100, InterruptBehavior.SuspendCurrent, tag: "intruder"));

            // While intruder is active, a priority-50 entry queues.
            var midPriority = Modal(50, tag: "mid");
            q.Submit(midPriority);

            var next = q.OnActiveClosed();
            Assert.AreSame(midPriority, next, "higher pending priority must outrank suspended-and-requeued");

            var afterMid = q.OnActiveClosed();
            Assert.AreSame(original, afterMid);
        }

        // ---- Removal & clear --------------------------------------------

        [Test]
        public void TryRemovePending_RemovesQueuedEntry()
        {
            var q = new PopupQueue();
            q.Submit(Modal(50));
            var queued = Modal(10);
            q.Submit(queued);

            Assert.IsTrue(q.TryRemovePending(queued));
            Assert.AreEqual(0, q.PendingCount);
        }

        [Test]
        public void TryRemovePending_DoesNotRemoveActive()
        {
            var q = new PopupQueue();
            var active = Modal(50);
            q.Submit(active);

            Assert.IsFalse(q.TryRemovePending(active));
            Assert.AreSame(active, q.Active);
        }

        [Test]
        public void Clear_ResetsAllState()
        {
            var q = new PopupQueue();
            q.Submit(Modal(50));
            q.Submit(Modal(10));
            q.Submit(Modal(5));

            q.Clear();

            Assert.IsTrue(q.IsIdle);
            Assert.AreEqual(0, q.PendingCount);
        }

        // ---- Robustness -------------------------------------------------

        [Test]
        public void RapidFireSubmit_DrainPreservesPriorityAndFifo()
        {
            var q = new PopupQueue();
            q.Submit(Modal(int.MaxValue, tag: "active")); // pin the slot

            // Submit 100 entries in arbitrary order with 5 priority bands.
            var rng = new System.Random(Seed: 42);
            var byBand = new Dictionary<int, List<QueueEntry>>();
            for (int i = 0; i < 100; i++)
            {
                int band = rng.Next(0, 5);
                var e = Modal(band, tag: $"e{i}");
                q.Submit(e);
                if (!byBand.TryGetValue(band, out var list))
                    byBand[band] = list = new List<QueueEntry>();
                list.Add(e);
            }

            // Drain in priority-desc / submit-order.
            var drained = new List<QueueEntry>(100);
            for (int i = 0; i < 100; i++)
                drained.Add(q.OnActiveClosed());

            // Expected order: bands 4→0, within each band by submit order.
            var expected = new List<QueueEntry>(100);
            for (int band = 4; band >= 0; band--)
                if (byBand.TryGetValue(band, out var list))
                    expected.AddRange(list);

            CollectionAssert.AreEqual(expected, drained);
        }
    }
}
