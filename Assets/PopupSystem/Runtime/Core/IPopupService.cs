using System.Threading;
using Cysharp.Threading.Tasks;

namespace PopupSystem
{
    public interface IPopupService
    {
        IPopupLifecycleEvents Events { get; }

        UniTask<IPopupHandle<TPayload>> ShowAsync<TPayload>(
            PopupConfig config,
            TPayload payload,
            ShowOptions options = default,
            CancellationToken ct = default)
            where TPayload : IPopupPayload;

        UniTask<IPopupHandle> ShowAsync(IPopupRequest request, CancellationToken ct = default);

        UniTask CloseAllAsync(CancellationToken ct = default);

        bool TryRequestBack();
    }
}