using System.Threading;
using Cysharp.Threading.Tasks;

namespace PopupSystem
{
    internal sealed class PopupHandle<TPayload> : IPopupHandle<TPayload> where TPayload : IPopupPayload
    {
        private readonly PopupRecord _record;

        public PopupHandle(PopupRecord record) => _record = record;

        public string Id => _record.Config.Id;
        public PopupStatus Status => _record.Status;
        public CloseReason CloseReason => _record.CloseReason;
        public UniTask Completion => _record.CompletionTask;
        public TPayload Payload => (TPayload)_record.Payload;

        public UniTask CloseAsync(CancellationToken ct = default) => _record.Manager.CloseAsync(_record, CloseReason.UserAction, ct);
        public void Close() => _record.Manager.CloseAsync(_record, CloseReason.UserAction, CancellationToken.None).Forget();
    }

    internal sealed class PopupHandle : IPopupHandle
    {
        private readonly PopupRecord _record;

        public PopupHandle(PopupRecord record) => _record = record;

        public string Id => _record.Config.Id;
        public PopupStatus Status => _record.Status;
        public CloseReason CloseReason => _record.CloseReason;
        public UniTask Completion => _record.CompletionTask;

        public UniTask CloseAsync(CancellationToken ct = default) => _record.Manager.CloseAsync(_record, CloseReason.UserAction, ct);
        public void Close() => _record.Manager.CloseAsync(_record, CloseReason.UserAction, CancellationToken.None).Forget();
    }
}
