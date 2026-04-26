using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PopupSystem
{
    public sealed class PopupManager : IPopupService, IDisposable
    {
        private const float BackdropFadeDuration = 0.18f;

        private readonly IPopupAssetProvider _assetProvider;
        private readonly PopupCanvasRoot _canvasRoot;
        private readonly PopupQueue _queue = new PopupQueue();
        private readonly PopupInstancePool _pool;
        private readonly PopupLifecycleEvents _events = new PopupLifecycleEvents();
        private readonly Dictionary<QueueEntry, PopupRecord> _byEntry = new Dictionary<QueueEntry, PopupRecord>();
        private readonly List<PopupRecord> _activeNonModal = new List<PopupRecord>();
        private readonly Transform _hiddenRoot;
        private bool _disposed;

        public IPopupLifecycleEvents Events => _events;

        public PopupManager(IPopupAssetProvider assetProvider, PopupCanvasRoot canvasRoot)
        {
            _assetProvider = assetProvider ?? throw new ArgumentNullException(nameof(assetProvider));
            _canvasRoot = canvasRoot != null ? canvasRoot : throw new ArgumentNullException(nameof(canvasRoot));

            var hidden = new GameObject("PopupPool");
            hidden.transform.SetParent(canvasRoot.transform, false);
            hidden.SetActive(false);
            _hiddenRoot = hidden.transform;
            _pool = new PopupInstancePool(_hiddenRoot);

            var backdrop = _canvasRoot.ModalBackdrop;
            if (backdrop != null) backdrop.Tapped += OnBackdropTapped;
        }

        public async UniTask<IPopupHandle<TPayload>> ShowAsync<TPayload>(
            PopupConfig config,
            TPayload payload,
            ShowOptions options = default,
            CancellationToken ct = default)
            where TPayload : IPopupPayload
        {
            ThrowIfDisposed();
            if (config == null) throw new ArgumentNullException(nameof(config));

            var record = new PopupRecord(this, config, payload, options);
            var handle = new PopupHandle<TPayload>(record);
            EnqueueRecord(record);

            try
            {
                await ProcessDecisionAsync(record, ct);
            }
            catch (Exception)
            {
                throw;
            }
            return handle;
        }

        public async UniTask<IPopupHandle> ShowAsync(IPopupRequest request, CancellationToken ct = default)
        {
            ThrowIfDisposed();
            if (request == null) throw new ArgumentNullException(nameof(request));

            var record = new PopupRecord(this, request.Config, request.Payload, request.Options);
            var handle = new PopupHandle(record);
            EnqueueRecord(record);

            await ProcessDecisionAsync(record, ct);
            return handle;
        }

        public async UniTask CloseAllAsync(CancellationToken ct = default)
        {
            var snapshot = new List<PopupRecord>(_byEntry.Values);
            for (int i = 0; i < snapshot.Count; i++)
            {
                var r = snapshot[i];
                if (IsTerminal(r.Status)) continue;
                await CloseAsync(r, CloseReason.UserAction, ct);
            }
        }

        public bool TryRequestBack()
        {
            var entry = _queue.Active;
            if (entry == null) return false;
            if (!_byEntry.TryGetValue(entry, out var record)) return false;
            if (record.Status != PopupStatus.Active) return false;
            if (!record.Config.Cancellable) return false;
            CloseAsync(record, CloseReason.BackButton, CancellationToken.None).Forget();
            return true;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _queue.Clear();
            _byEntry.Clear();
            _activeNonModal.Clear();
            _pool.Dispose();
            if (_canvasRoot != null && _canvasRoot.ModalBackdrop != null)
                _canvasRoot.ModalBackdrop.Tapped -= OnBackdropTapped;
        }

        // ---- Internal: open / close orchestration ------------------------

        internal async UniTask CloseAsync(PopupRecord record, CloseReason reason, CancellationToken ct)
        {
            if (record == null) return;
            if (IsTerminal(record.Status)) return;

            // Pending in the queue (never opened) — drop without UI work.
            if (record.Status == PopupStatus.Pending && record.ActiveView == null)
            {
                _queue.TryRemovePending(record.Entry);
                record.Status = PopupStatus.Cancelled;
                record.CloseReason = reason;
                _byEntry.Remove(record.Entry);
                record.CompleteCancelled();
                return;
            }

            // Cancel any in-flight load/open work.
            CancelOperation(record);

            await CloseViewAsync(record, reason, ct);

            if (record.Config.Layer == PopupLayer.NonModal)
            {
                _activeNonModal.Remove(record);
                _byEntry.Remove(record.Entry);
                return;
            }

            _byEntry.Remove(record.Entry);
            AdvanceQueue();
        }

        private void EnqueueRecord(PopupRecord record)
        {
            var config = record.Config;
            var options = record.Options;
            var entry = new QueueEntry(
                priority: options.PriorityOverride ?? config.Priority,
                interrupt: options.InterruptOverride ?? config.Interrupt,
                layer: config.Layer,
                requeueOnSuspend: options.RequeueOnSuspendOverride ?? true,
                tag: record);
            record.Entry = entry;
            _byEntry[entry] = record;
        }

        private async UniTask ProcessDecisionAsync(PopupRecord record, CancellationToken ct)
        {
            var decision = _queue.Submit(record.Entry);

            switch (decision.Kind)
            {
                case DecisionKind.OpenNow:
                    await OpenRecordAsync(record, ct);
                    break;

                case DecisionKind.OpenParallel:
                    _activeNonModal.Add(record);
                    await OpenRecordAsync(record, ct);
                    break;

                case DecisionKind.Queued:
                    // Wait until the queue dequeues this record and AdvanceQueue triggers its open.
                    await record.FirstActiveTask.AttachExternalCancellation(ct);
                    break;

                case DecisionKind.SuspendAndOpen:
                {
                    var suspended = (PopupRecord)decision.Displaced.Tag;
                    await SuspendViewAsync(suspended);
                    await OpenRecordAsync(record, ct);
                    break;
                }

                case DecisionKind.ReplaceAndOpen:
                {
                    var replaced = (PopupRecord)decision.Displaced.Tag;
                    await CloseViewAsync(replaced, CloseReason.ReplacedByHigher, CancellationToken.None);
                    _byEntry.Remove(replaced.Entry);
                    await OpenRecordAsync(record, ct);
                    break;
                }
            }
        }

        private async UniTask OpenRecordAsync(PopupRecord record, CancellationToken externalCt)
        {
            var cts = CancellationTokenSource.CreateLinkedTokenSource(externalCt);
            record.OperationCts = cts;
            var token = cts.Token;
            var config = record.Config;

            try
            {
                // 1. Load asset.
                record.Status = PopupStatus.Loading;
                record.AssetProvider = _assetProvider;
                record.LoadedAsset = await _assetProvider.LoadAsync(config.Source, token);

                // 2. Acquire view (pool or fresh).
                record.Status = PopupStatus.Initializing;
                var parent = _canvasRoot.GetParentFor(config.Layer);
                if (!_pool.TryRent(config, out var view))
                    view = _pool.Instantiate(config, record.LoadedAsset.Prefab, parent);
                else
                    view.transform.SetParent(parent, false);

                view.gameObject.SetActive(true);
                view.transform.SetAsLastSibling();
                view.Handle = new PopupHandle(record);
                record.ActiveView = view;

                // 3. Bind config + payload (typed view casts internally).
                await view.BindAsync(config, record.Payload, token);

                // 4. Backdrop for modal layers.
                BackdropView backdrop = null;
                if (config.Layer != PopupLayer.NonModal)
                {
                    backdrop = _canvasRoot.ModalBackdrop;
                    if (backdrop != null) backdrop.TapToCloseEnabled = config.TapOutsideToClose;
                }

                // 5. Opening transition.
                record.Status = PopupStatus.Opening;
                _events.RaiseOpening(new PopupLifecycleEvent(config.Id, config.Layer, PopupStatus.Opening));

                var openTransition = config.OpenTransition != null ? config.OpenTransition.CreateTransition() : null;
                var tasks = ListPool<UniTask>.Rent();
                try
                {
                    if (backdrop != null && !backdrop.gameObject.activeSelf)
                        tasks.Add(backdrop.FadeInAsync(BackdropFadeDuration, token));
                    if (openTransition != null)
                        tasks.Add(openTransition.PlayAsync(view.Root, view.CanvasGroup, TransitionDirection.In, token));
                    else
                        view.CanvasGroup.alpha = 1f;

                    if (tasks.Count > 0) await UniTask.WhenAll(tasks);
                }
                finally { ListPool<UniTask>.Return(tasks); }

                // 6. Active.
                record.Status = PopupStatus.Active;
                await view.InvokeOpenedAsync();
                _events.RaiseOpened(new PopupLifecycleEvent(config.Id, config.Layer, PopupStatus.Active));
                record.MarkFirstActive();
            }
            catch (OperationCanceledException)
            {
                await TeardownAfterFailureAsync(record, CloseReason.Cancelled);
                record.CompleteCancelled();
                if (config.Layer != PopupLayer.NonModal) AdvanceQueue();
                throw;
            }
            catch (Exception ex)
            {
                await TeardownAfterFailureAsync(record, CloseReason.Failed);
                _events.RaiseFailed(new PopupLifecycleEvent(config.Id, config.Layer, PopupStatus.Failed, CloseReason.Failed), ex);
                record.CompleteFailed(ex);
                if (config.Layer != PopupLayer.NonModal) AdvanceQueue();
                throw;
            }
            finally
            {
                if (record.OperationCts == cts)
                {
                    cts.Dispose();
                    record.OperationCts = null;
                }
            }
        }

        private async UniTask TeardownAfterFailureAsync(PopupRecord record, CloseReason reason)
        {
            record.CloseReason = reason;
            record.Status = reason == CloseReason.Cancelled ? PopupStatus.Cancelled : PopupStatus.Failed;

            var view = record.ActiveView;
            if (view != null)
            {
                view.InvokeDisposed();
                _pool.TryReturn(record.Config, view);
                record.ActiveView = null;
            }
            ReleaseAsset(record);
            _byEntry.Remove(record.Entry);
            await UniTask.CompletedTask;
        }

        private async UniTask SuspendViewAsync(PopupRecord record)
        {
            await CloseViewAsync(record, CloseReason.SuspendedForHigher, CancellationToken.None);
            // Record stays in _byEntry; queue already requeued its entry.
            record.Status = PopupStatus.Suspended;
        }

        private async UniTask CloseViewAsync(PopupRecord record, CloseReason reason, CancellationToken ct)
        {
            CancelOperation(record);

            var view = record.ActiveView;
            if (view == null)
            {
                record.Status = reason == CloseReason.SuspendedForHigher ? PopupStatus.Suspended : PopupStatus.Closed;
                record.CloseReason = reason;
                ReleaseAsset(record);
                if (reason != CloseReason.SuspendedForHigher) record.Complete();
                return;
            }

            record.Status = PopupStatus.Closing;
            record.CloseReason = reason;
            _events.RaiseClosing(new PopupLifecycleEvent(record.Config.Id, record.Config.Layer, PopupStatus.Closing, reason));

            try { await view.InvokeClosingAsync(); } catch { /* best-effort */ }

            var closeTransition = record.Config.CloseTransition != null ? record.Config.CloseTransition.CreateTransition() : null;

            BackdropView backdrop = null;
            bool fadeBackdrop = false;
            if (record.Config.Layer != PopupLayer.NonModal)
            {
                backdrop = _canvasRoot.ModalBackdrop;
                fadeBackdrop = backdrop != null && !HasAnotherModalNeedingBackdrop(record);
            }

            var tasks = ListPool<UniTask>.Rent();
            try
            {
                if (closeTransition != null)
                    tasks.Add(SafePlayAsync(closeTransition, view, TransitionDirection.Out, ct));
                else
                    view.CanvasGroup.alpha = 0f;
                if (fadeBackdrop) tasks.Add(SafeFadeOutAsync(backdrop, ct));

                if (tasks.Count > 0) await UniTask.WhenAll(tasks);
            }
            finally { ListPool<UniTask>.Return(tasks); }

            view.InvokeDisposed();
            _pool.TryReturn(record.Config, view);
            record.ActiveView = null;
            ReleaseAsset(record);

            record.Status = reason == CloseReason.SuspendedForHigher ? PopupStatus.Suspended : PopupStatus.Closed;
            _events.RaiseClosed(new PopupLifecycleEvent(record.Config.Id, record.Config.Layer, record.Status, reason));

            if (reason != CloseReason.SuspendedForHigher)
                record.Complete();
        }

        private static async UniTask SafePlayAsync(ITransition t, PopupView view, TransitionDirection dir, CancellationToken ct)
        {
            try { await t.PlayAsync(view.Root, view.CanvasGroup, dir, ct); }
            catch (OperationCanceledException) { /* swallow on close */ }
        }

        private static async UniTask SafeFadeOutAsync(BackdropView backdrop, CancellationToken ct)
        {
            try { await backdrop.FadeOutAsync(BackdropFadeDuration, ct); }
            catch (OperationCanceledException) { /* swallow on close */ }
        }

        private bool HasAnotherModalNeedingBackdrop(PopupRecord exclude)
        {
            // Another modal is "needed" if queue still has it active or pending in modal/system layers.
            var active = _queue.Active;
            if (active != null && _byEntry.TryGetValue(active, out var activeRecord) && activeRecord != exclude && activeRecord.Config.Layer != PopupLayer.NonModal)
                return true;

            for (int i = 0; i < _queue.Pending.Count; i++)
            {
                var p = _queue.Pending[i];
                if (p.Layer != PopupLayer.NonModal) return true;
            }
            return false;
        }

        private void AdvanceQueue()
        {
            var next = _queue.OnActiveClosed();
            if (next == null) return;
            if (!_byEntry.TryGetValue(next, out var record)) return;
            // Open the dequeued record. If it was Suspended, OpenRecordAsync resets status.
            OpenRecordAsync(record, CancellationToken.None).Forget();
        }

        private void OnBackdropTapped()
        {
            var entry = _queue.Active;
            if (entry == null) return;
            if (!_byEntry.TryGetValue(entry, out var record)) return;
            if (record.Status != PopupStatus.Active) return;
            if (!record.Config.TapOutsideToClose) return;
            CloseAsync(record, CloseReason.BackdropTap, CancellationToken.None).Forget();
        }

        private void ReleaseAsset(PopupRecord record)
        {
            if (record.LoadedAsset != null && record.AssetProvider != null)
            {
                record.AssetProvider.Release(record.LoadedAsset);
                record.LoadedAsset = null;
            }
        }

        private static void CancelOperation(PopupRecord record)
        {
            if (record.OperationCts != null)
            {
                try { record.OperationCts.Cancel(); } catch { }
                record.OperationCts.Dispose();
                record.OperationCts = null;
            }
        }

        private static bool IsTerminal(PopupStatus s) =>
            s == PopupStatus.Closed || s == PopupStatus.Failed || s == PopupStatus.Cancelled;

        private void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(PopupManager));
        }

        // Tiny private list pool (avoids per-show allocation when batching open/close subtasks).
        private static class ListPool<T>
        {
            private static readonly Stack<List<T>> _stack = new Stack<List<T>>();

            public static List<T> Rent()
            {
                lock (_stack)
                {
                    if (_stack.Count > 0) return _stack.Pop();
                }
                return new List<T>(capacity: 4);
            }

            public static void Return(List<T> list)
            {
                if (list == null) return;
                list.Clear();
                lock (_stack)
                {
                    if (_stack.Count < 16) _stack.Push(list);
                }
            }
        }
    }
}
