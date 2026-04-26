using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace PopupSystem
{
    public sealed class ScaleTransition : ITransition
    {
        private readonly float _duration;
        private readonly AnimationCurve _curve;
        private readonly float _fromScale;

        public ScaleTransition(float duration, AnimationCurve curve, float fromScale = 0.85f)
        {
            _duration = Mathf.Max(0f, duration);
            _curve = curve;
            _fromScale = fromScale;
        }

        public async UniTask PlayAsync(RectTransform root, CanvasGroup canvasGroup, TransitionDirection direction, CancellationToken ct)
        {
            float fromAlpha = direction == TransitionDirection.In ? 0f : 1f;
            float toAlpha = direction == TransitionDirection.In ? 1f : 0f;
            float fromScale = direction == TransitionDirection.In ? _fromScale : 1f;
            float toScale = direction == TransitionDirection.In ? 1f : _fromScale;

            canvasGroup.alpha = fromAlpha;
            root.localScale = Vector3.one * fromScale;

            if (_duration <= 0f)
            {
                canvasGroup.alpha = toAlpha;
                root.localScale = Vector3.one * toScale;
                return;
            }

            float t = 0f;
            while (t < _duration)
            {
                ct.ThrowIfCancellationRequested();
                t += Time.unscaledDeltaTime;
                float u = Easing.Evaluate(_curve, t / _duration);
                canvasGroup.alpha = Mathf.Lerp(fromAlpha, toAlpha, u);
                root.localScale = Vector3.one * Mathf.Lerp(fromScale, toScale, u);
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }
            canvasGroup.alpha = toAlpha;
            root.localScale = Vector3.one * toScale;
        }
    }
}
