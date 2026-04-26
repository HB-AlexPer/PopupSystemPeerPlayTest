using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace PopupSystem
{
    public sealed class PopupCanvasRoot : MonoBehaviour
    {
        [SerializeField] private PopupCanvasConfig _config;

        [Header("Existing layers (optional - leave null to auto-build)")]
        
        [Header("Non modal layer")]
        [SerializeField] private Canvas _nonModalCanvas;
        [SerializeField] private RectTransform _nonModalContent;
        
        [Header("Modal layer")]
        [SerializeField] private Canvas _modalCanvas;
        [SerializeField] private RectTransform _modalContent;
        [SerializeField] private BackdropView _modalBackdropRef;
        
        [Header("System layer")]
        [SerializeField] private Canvas _systemCanvas;
        [SerializeField] private RectTransform _systemContent;

        private RectTransform _nonModalParent;
        private RectTransform _modalParent;
        private RectTransform _systemParent;
        private BackdropView _modalBackdrop;
        private bool _built;

        public BackdropView ModalBackdrop => Build()._modalBackdrop;

        public RectTransform GetParentFor(PopupLayer layer)
        {
            Build();
            return layer switch
            {
                PopupLayer.NonModal => _nonModalParent,
                PopupLayer.Modal => _modalParent,
                PopupLayer.System => _systemParent,
                _ => _modalParent
            };
        }

        public void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            go.transform.SetParent(transform, false);
        }

        private void Awake() => Build();

        private PopupCanvasRoot Build()
        {
            if (_built) return this;
            _built = true;

            if (_config == null) _config = ScriptableObject.CreateInstance<PopupCanvasConfig>();

            _nonModalParent = ResolveLayer("NonModalCanvas", PopupLayer.NonModal,
                _nonModalCanvas, _nonModalContent, addBackdrop: false, null, out _);
            _modalParent = ResolveLayer("ModalCanvas", PopupLayer.Modal,
                _modalCanvas, _modalContent, addBackdrop: true, _modalBackdropRef, out _modalBackdrop);
            _systemParent = ResolveLayer("SystemCanvas", PopupLayer.System,
                _systemCanvas, _systemContent, addBackdrop: false, null, out _);

            EnsureEventSystem();
            return this;
        }

        private RectTransform ResolveLayer(string layerName, PopupLayer layer,
            Canvas existing, RectTransform existingContent,
            bool addBackdrop, BackdropView existingBackdrop, out BackdropView backdrop)
        {
            if (existing != null)
            {
                ApplyConfig(existing, layer);
                backdrop = addBackdrop ? (existingBackdrop != null ? existingBackdrop : FindOrCreateBackdrop(existing.gameObject)) : null;
                return existingContent != null ? existingContent : FindOrCreateSafeArea(existing.gameObject);
            }
            return BuildLayer(layerName, layer, addBackdrop, out backdrop);
        }

        private RectTransform BuildLayer(string layerName, PopupLayer layer, bool addBackdrop, out BackdropView backdrop)
        {
            backdrop = null;

            var canvasGo = new GameObject(layerName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            ApplyConfig(canvas, layer);

            if (addBackdrop) CreateBackdrop(canvasGo, out backdrop);

            return CreateSafeArea(canvasGo);
        }

        private void ApplyConfig(Canvas canvas, PopupLayer layer)
        {
            canvas.sortingLayerName = _config.SortingLayerName;
            canvas.sortingOrder = _config.BaseSortingOrder + (int)layer * _config.SortingOrderStride;

            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) return;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = _config.ReferenceResolution;
            scaler.screenMatchMode = _config.MatchMode;
            scaler.matchWidthOrHeight = _config.MatchWidthOrHeight;
        }

        private static BackdropView FindOrCreateBackdrop(GameObject canvasGo)
        {
            var existing = canvasGo.GetComponentInChildren<BackdropView>(includeInactive: true);
            if (existing != null) return existing;
            CreateBackdrop(canvasGo, out var bd);
            return bd;
        }

        private static RectTransform FindOrCreateSafeArea(GameObject canvasGo)
        {
            var existing = canvasGo.GetComponentInChildren<SafeAreaRoot>(includeInactive: true);
            if (existing != null) return (RectTransform)existing.transform;
            return CreateSafeArea(canvasGo);
        }

        private static void CreateBackdrop(GameObject canvasGo, out BackdropView backdrop)
        {
            var backdropGo = new GameObject("Backdrop", typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(BackdropView));
            backdropGo.transform.SetParent(canvasGo.transform, false);
            var rt = (RectTransform)backdropGo.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var image = backdropGo.GetComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 1f);
            image.raycastTarget = true;
            backdrop = backdropGo.GetComponent<BackdropView>();
        }

        private static RectTransform CreateSafeArea(GameObject canvasGo)
        {
            var safeAreaGo = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeAreaRoot));
            safeAreaGo.transform.SetParent(canvasGo.transform, false);
            var sa = (RectTransform)safeAreaGo.transform;
            sa.anchorMin = Vector2.zero;
            sa.anchorMax = Vector2.one;
            sa.offsetMin = Vector2.zero;
            sa.offsetMax = Vector2.zero;
            return sa;
        }
    }
}