using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace PopupSystem
{
    public interface IPopupAssetProvider
    {
        bool CanHandle(PopupSourceDescriptor source);
        UniTask<PopupAsset> LoadAsync(PopupSourceDescriptor source, CancellationToken ct);
        void Release(PopupAsset asset);
    }

    public sealed class PopupAssetNotFoundException : Exception
    {
        public string Key { get; }

        public PopupAssetNotFoundException(string key)
            : base($"Popup asset not found: '{key}'")
        {
            Key = key;
        }
    }

    public sealed class PopupAssetLoadException : Exception
    {
        public PopupAssetLoadException(string message, Exception inner = null) : base(message, inner) { }
    }
}
