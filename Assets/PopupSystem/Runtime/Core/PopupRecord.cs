using System.Threading;
using Cysharp.Threading.Tasks;

namespace PopupSystem
{
    internal sealed class PopupRecord
    {
        public PopupManager Manager { get; }
        public PopupConfig Config { get; }
        public IPopupPayload Payload { get; }
        public ShowOptions Options { get; }
        public QueueEntry Entry { get; set; }

        public PopupView ActiveView { get; set; }
        public PopupAsset LoadedAsset { get; set; }
        public IPopupAssetProvider AssetProvider { get; set; }

        public PopupStatus Status { get; set; } = PopupStatus.Pending;
        public CloseReason CloseReason { get; set; } = CloseReason.Unknown;

        public CancellationTokenSource OperationCts { get; set; }

        private readonly UniTaskCompletionSource _completion = new UniTaskCompletionSource();
        private readonly UniTaskCompletionSource _firstActive = new UniTaskCompletionSource();

        public UniTask CompletionTask => _completion.Task;
        public UniTask FirstActiveTask => _firstActive.Task;

        public PopupRecord(PopupManager manager, PopupConfig config, IPopupPayload payload, ShowOptions options)
        {
            Manager = manager;
            Config = config;
            Payload = payload;
            Options = options;
        }

        public void MarkFirstActive() => _firstActive.TrySetResult();

        public void Complete()
        {
            _firstActive.TrySetResult();
            _completion.TrySetResult();
        }

        public void CompleteFailed(System.Exception ex)
        {
            _firstActive.TrySetException(ex);
            _completion.TrySetException(ex);
        }

        public void CompleteCancelled()
        {
            _firstActive.TrySetCanceled();
            _completion.TrySetCanceled();
        }
    }
}
