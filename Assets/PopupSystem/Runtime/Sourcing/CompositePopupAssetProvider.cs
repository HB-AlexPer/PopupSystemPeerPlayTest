using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace PopupSystem
{
    public sealed class CompositePopupAssetProvider : IPopupAssetProvider
    {
        private readonly IPopupAssetProvider[] _providers;

        public CompositePopupAssetProvider(params IPopupAssetProvider[] providers)
        {
            _providers = providers ?? throw new ArgumentNullException(nameof(providers));
        }

        public bool CanHandle(PopupSourceDescriptor source)
        {
            for (int i = 0; i < _providers.Length; i++)
                if (_providers[i] != null && _providers[i].CanHandle(source))
                    return true;
            return false;
        }

        public UniTask<PopupAsset> LoadAsync(PopupSourceDescriptor source, CancellationToken ct)
        {
            for (int i = 0; i < _providers.Length; i++)
            {
                var p = _providers[i];
                if (p != null && p.CanHandle(source))
                    return p.LoadAsync(source, ct);
            }
            var key = !string.IsNullOrEmpty(source.LocalKey) ? source.LocalKey
                    : !string.IsNullOrEmpty(source.RemoteKey) ? source.RemoteKey
                    : "<unknown>";
            throw new PopupAssetNotFoundException(key);
        }

        public void Release(PopupAsset asset)
        {
            if (asset == null) return;
            // Asset records its origin provider; route Release back to it for ref-count fidelity.
            asset.Origin?.Release(asset);
        }
    }
}
