using UnityEngine;

namespace PopupSystem
{
    public sealed class PopupAsset
    {
        public GameObject Prefab { get; }
        public IPopupAssetProvider Origin { get; }
        public object NativeHandle { get; }

        public PopupAsset(GameObject prefab, IPopupAssetProvider origin, object nativeHandle = null)
        {
            Prefab = prefab;
            Origin = origin;
            NativeHandle = nativeHandle;
        }
    }
}
