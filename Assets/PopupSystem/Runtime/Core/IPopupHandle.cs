using System.Threading;
using Cysharp.Threading.Tasks;

namespace PopupSystem
{
    public interface IPopupHandle
    {
        string Id { get; }
        PopupStatus Status { get; }
        CloseReason CloseReason { get; }
        UniTask Completion { get; }
        UniTask CloseAsync(CancellationToken ct = default);
        void Close();
    }

    public interface IPopupHandle<TPayload> : IPopupHandle where TPayload : IPopupPayload
    {
        TPayload Payload { get; }
    }
}