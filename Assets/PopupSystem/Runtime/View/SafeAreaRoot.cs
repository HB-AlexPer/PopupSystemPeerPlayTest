using UnityEngine;

namespace PopupSystem
{
    [DisallowMultipleComponent]
    public sealed class SafeAreaRoot : MonoBehaviour
    {
        [SerializeField] private RectTransform _target;
        [SerializeField] private bool _applyHorizontal = true;
        [SerializeField] private bool _applyVertical = true;

        private Rect _lastSafeArea;
        private Vector2Int _lastResolution;
        private ScreenOrientation _lastOrientation;

        private void OnEnable()
        {
            if (_target == null) _target = transform as RectTransform;
            Apply(force: true);
        }

        private void Update()
        {
            if (HasChanged()) Apply(force: false);
        }

        private bool HasChanged()
        {
            return Screen.safeArea != _lastSafeArea
                || Screen.orientation != _lastOrientation
                || Screen.width != _lastResolution.x
                || Screen.height != _lastResolution.y;
        }

        private void Apply(bool force)
        {
            if (_target == null) return;

            var safe = Screen.safeArea;
            var w = Mathf.Max(1, Screen.width);
            var h = Mathf.Max(1, Screen.height);

            var min = safe.position;
            var max = safe.position + safe.size;
            var anchorMin = new Vector2(_applyHorizontal ? min.x / w : 0f,
                                        _applyVertical ? min.y / h : 0f);
            var anchorMax = new Vector2(_applyHorizontal ? max.x / w : 1f,
                                        _applyVertical ? max.y / h : 1f);

            _target.anchorMin = anchorMin;
            _target.anchorMax = anchorMax;
            _target.offsetMin = Vector2.zero;
            _target.offsetMax = Vector2.zero;

            _lastSafeArea = safe;
            _lastOrientation = Screen.orientation;
            _lastResolution = new Vector2Int(Screen.width, Screen.height);
        }
    }
}
