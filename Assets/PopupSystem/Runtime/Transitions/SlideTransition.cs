using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace PopupSystem
{
    public enum SlideEdge : byte { Top, Bottom, Left, Right }

    public sealed class SlideTransition : ITransition
    {
        private readonly float _duration;
        private readonly AnimationCurve _curve;
        private readonly SlideEdge _edge;
        private readonly bool _fade;

        public SlideTransition(float duration, AnimationCurve curve, SlideEdge edge, bool fade = true)
        {
            _duration = Mathf.Max(0f, duration);
            _curve = curve;
            _edge = edge;
            _fade = fade;
        }

        public async UniTask PlayAsync(RectTransform root, CanvasGroup canvasGroup, TransitionDirection direction, CancellationToken ct)
        {
            var rest = root.anchoredPosition;
            var offset = ComputeOffset(root);
            Vector2 from = direction == TransitionDirection.In ? rest + offset : rest;
            Vector2 to = direction == TransitionDirection.In ? rest : rest + offset;

            float fromAlpha = direction == TransitionDirection.In ? (_fade ? 0f : 1f) : 1f;
            float toAlpha = direction == TransitionDirection.In ? 1f : (_fade ? 0f : 1f);

            root.anchoredPosition = from;
            canvasGroup.alpha = fromAlpha;

            if (_duration <= 0f)
            {
                root.anchoredPosition = to;
                canvasGroup.alpha = toAlpha;
                return;
            }

            float t = 0f;
            while (t < _duration)
            {
                ct.ThrowIfCancellationRequested();
                t += Time.unscaledDeltaTime;
                float u = Easing.Evaluate(_curve, t / _duration);
                root.anchoredPosition = Vector2.LerpUnclamped(from, to, u);
                canvasGroup.alpha = Mathf.Lerp(fromAlpha, toAlpha, u);
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }
            root.anchoredPosition = to;
            canvasGroup.alpha = toAlpha;
        }

        private Vector2 ComputeOffset(RectTransform root)
        {
            var canvas = root.GetComponentInParent<Canvas>();
            var size = canvas != null
                ? ((RectTransform)canvas.transform).rect.size
                : new Vector2(Screen.width, Screen.height);

            return _edge switch
            {
                SlideEdge.Top => new Vector2(0f, size.y),
                SlideEdge.Bottom => new Vector2(0f, -size.y),
                SlideEdge.Left => new Vector2(-size.x, 0f),
                SlideEdge.Right => new Vector2(size.x, 0f),
                _ => Vector2.zero
            };
        }
    }
}