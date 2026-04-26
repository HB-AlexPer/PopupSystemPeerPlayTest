using UnityEngine;
using UnityEngine.UI;

namespace PopupSystem
{
    [CreateAssetMenu(menuName = "Popup System/Popup Canvas Config", fileName = "PopupCanvasConfig", order = 0)]
    public sealed class PopupCanvasConfig : ScriptableObject
    {
        [Header("Sorting")]
        [SerializeField] private int _baseSortingOrder = 1000;
        [SerializeField] private int _sortingOrderStride = 100;
        [SerializeField, SortingLayerName] private string _sortingLayerName = "Default";

        [Header("Canvas Scaler")]
        [SerializeField] private Vector2 _referenceResolution = new Vector2(1080, 1920);
        [SerializeField] private CanvasScaler.ScreenMatchMode _matchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        [SerializeField, Range(0f, 1f)] private float _matchWidthOrHeight = 0.5f;

        public int BaseSortingOrder => _baseSortingOrder;
        public int SortingOrderStride => _sortingOrderStride;
        public string SortingLayerName => _sortingLayerName;
        public Vector2 ReferenceResolution => _referenceResolution;
        public CanvasScaler.ScreenMatchMode MatchMode => _matchMode;
        public float MatchWidthOrHeight => _matchWidthOrHeight;
    }
}
