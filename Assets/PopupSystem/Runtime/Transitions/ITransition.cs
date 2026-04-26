using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace PopupSystem
{
    public enum TransitionDirection : byte
    {
        In,
        Out
    }

    public interface ITransition
    {
        UniTask PlayAsync(
            RectTransform root,
            CanvasGroup canvasGroup,
            TransitionDirection direction,
            CancellationToken ct);
    }
}