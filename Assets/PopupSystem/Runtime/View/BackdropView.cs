using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PopupSystem
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class BackdropView : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private Image _image;
        [SerializeField, Range(0f, 1f)] private float _targetAlpha = 0.6f;
        [SerializeField] private float _defaultFadeDuration = 0.18f;

        public event Action Tapped;

        public bool TapToCloseEnabled { get; set; }

        public CanvasGroup CanvasGroup => _canvasGroup;

        private void Reset()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            _image = GetComponent<Image>();
        }

        private void Awake()
        {
            if (_canvasGroup == null) _canvasGroup = GetComponent<CanvasGroup>();
            if (_image == null) _image = GetComponent<Image>();
            HideImmediate();
        }

        public void HideImmediate()
        {
            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;
            gameObject.SetActive(false);
        }

        public void ShowImmediate()
        {
            gameObject.SetActive(true);
            _canvasGroup.alpha = _targetAlpha;
            _canvasGroup.blocksRaycasts = true;
            _canvasGroup.interactable = true;
        }
        
        public async UniTask FadeInAsync(CancellationToken ct)
        {
            await FadeInAsync(_defaultFadeDuration, ct);
        }
        
        public async UniTask FadeOutAsync(CancellationToken ct)
        {
            await FadeOutAsync(_defaultFadeDuration, ct);
        }

        public async UniTask FadeInAsync(float duration, CancellationToken ct)
        {
            gameObject.SetActive(true);
            _canvasGroup.blocksRaycasts = true;
            _canvasGroup.interactable = true;

            await FadeAsync(_canvasGroup.alpha, _targetAlpha,
                            duration > 0 ? duration : _defaultFadeDuration, ct);
        }

        public async UniTask FadeOutAsync(float duration, CancellationToken ct)
        {
            await FadeAsync(_canvasGroup.alpha, 0f,
                            duration > 0 ? duration : _defaultFadeDuration, ct);
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;
            gameObject.SetActive(false);
        }

        private async UniTask FadeAsync(float from, float to, float duration, CancellationToken ct)
        {
            if (duration <= 0f)
            {
                _canvasGroup.alpha = to;
                return;
            }
            float t = 0f;
            while (t < duration)
            {
                ct.ThrowIfCancellationRequested();
                t += Time.unscaledDeltaTime;
                _canvasGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }
            _canvasGroup.alpha = to;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!TapToCloseEnabled) return;
            Tapped?.Invoke();
        }
    }
}
