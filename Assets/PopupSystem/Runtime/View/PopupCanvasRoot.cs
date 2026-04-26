using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PopupSystem
{
    public sealed class PopupCanvasRoot : MonoBehaviour
    {
        [SerializeField] private int _baseSortingOrder = 1000;
        [SerializeField] private int _sortingOrderStride = 100;
        [SerializeField] private string _sortingLayerName = "Default";
        [SerializeField] private Vector2 _referenceResolution = new Vector2(1080, 1920);
        [SerializeField] private CanvasScaler.ScreenMatchMode _matchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        [SerializeField, Range(0f, 1f)] private float _matchWidthOrHeight = 0.5f;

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
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            go.transform.SetParent(transform, false);
        }

        private void Awake() => Build();

        private PopupCanvasRoot Build()
        {
            if (_built) return this;
            _built = true;

            _nonModalParent = BuildLayer("NonModalCanvas", PopupLayer.NonModal, addBackdrop: false, out _);
            _modalParent = BuildLayer("ModalCanvas", PopupLayer.Modal, addBackdrop: true, out _modalBackdrop);
            _systemParent = BuildLayer("SystemCanvas", PopupLayer.System, addBackdrop: false, out _);
            EnsureEventSystem();
            return this;
        }

        private RectTransform BuildLayer(string layerName, PopupLayer layer, bool addBackdrop, out BackdropView backdrop)
        {
            backdrop = null;

            var canvasGo = new GameObject(layerName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingLayerName = _sortingLayerName;
            canvas.sortingOrder = _baseSortingOrder + (int)layer * _sortingOrderStride;

            ConfigureCanvasScaler(canvasGo);

            if (addBackdrop)
            {
                CreateBackdrop(canvasGo, out backdrop);
            }

            var sa = CreateSafeArea(canvasGo);

            return sa;
        }

        private void ConfigureCanvasScaler(GameObject canvasGo)
        {
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = _referenceResolution;
            scaler.screenMatchMode = _matchMode;
            scaler.matchWidthOrHeight = _matchWidthOrHeight;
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
