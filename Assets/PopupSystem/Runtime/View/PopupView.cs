using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace PopupSystem
{
    public abstract class PopupView : MonoBehaviour
    {
        [SerializeField] private RectTransform _root;
        [SerializeField] private CanvasGroup _canvasGroup;

        public RectTransform Root
        {
            get
            {
                if (_root == null) _root = transform as RectTransform;
                return _root;
            }
        }

        public CanvasGroup CanvasGroup
        {
            get
            {
                if (_canvasGroup != null) return _canvasGroup;
                if (!TryGetComponent(out _canvasGroup))
                    _canvasGroup = gameObject.AddComponent<CanvasGroup>();
                return _canvasGroup;
            }
        }

        public PopupConfig BoundConfig { get; private set; }
        public IPopupHandle Handle { get; internal set; }

        internal abstract UniTask BindAsync(PopupConfig config, IPopupPayload payload, CancellationToken ct);
        internal abstract void ClearForReuse();

        protected void RecordBinding(PopupConfig config) => BoundConfig = config;

        protected virtual UniTask OnInitializeAsync() => UniTask.CompletedTask;
        protected virtual UniTask OnPayloadAppliedAsync() => UniTask.CompletedTask;
        protected virtual UniTask OnOpenedAsync() => UniTask.CompletedTask;
        protected virtual UniTask OnClosingAsync() => UniTask.CompletedTask;
        protected virtual void OnDisposed() { }

        internal UniTask InvokeOpenedAsync() => OnOpenedAsync();
        internal UniTask InvokeClosingAsync() => OnClosingAsync();
        internal void InvokeDisposed() => OnDisposed();
        internal UniTask InvokeInitializeAsync() => OnInitializeAsync();
        internal UniTask InvokePayloadAppliedAsync() => OnPayloadAppliedAsync();
    }
}
