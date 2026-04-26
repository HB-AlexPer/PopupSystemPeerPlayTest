using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace PopupSystem
{
    public sealed class FadeTransition : ITransition
    {
        private readonly float _duration;
        private readonly AnimationCurve _curve;

        public FadeTransition(float duration, AnimationCurve curve)
        {
            _duration = Mathf.Max(0f, duration);
            _curve = curve;
        }

        public async UniTask PlayAsync(RectTransform root, CanvasGroup canvasGroup, TransitionDirection direction, CancellationToken ct)
        {
            float from = direction == TransitionDirection.In ? 0f : 1f;
            float to = direction == TransitionDirection.In ? 1f : 0f;

            canvasGroup.alpha = from;
            if (_duration <= 0f)
            {
                canvasGroup.alpha = to;
                return;
            }

            float t = 0f;
            while (t < _duration)
            {
                ct.ThrowIfCancellationRequested();
                t += Time.unscaledDeltaTime;
                float u = Easing.Evaluate(_curve, t / _duration);
                canvasGroup.alpha = Mathf.Lerp(from, to, u);
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }
            canvasGroup.alpha = to;
        }
    }
}
