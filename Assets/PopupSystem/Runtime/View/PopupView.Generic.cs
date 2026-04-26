using System.Threading;
using Cysharp.Threading.Tasks;

namespace PopupSystem
{
    public abstract class PopupView<TConfig, TPayload> : PopupView
        where TConfig : PopupConfig
        where TPayload : IPopupPayload
    {
        public TConfig Config { get; private set; }
        public TPayload Payload { get; private set; }

        internal sealed override async UniTask BindAsync(PopupConfig config, IPopupPayload payload, CancellationToken ct)
        {
            Config = (TConfig)config;
            Payload = (TPayload)payload;
            RecordBinding(config);
            ct.ThrowIfCancellationRequested();
            await OnInitializeAsync();
            ct.ThrowIfCancellationRequested();
            await OnPayloadAppliedAsync();
        }

        internal sealed override void ClearForReuse()
        {
            Config = null;
            Payload = default;
            Handle = null;
        }
    }
}
