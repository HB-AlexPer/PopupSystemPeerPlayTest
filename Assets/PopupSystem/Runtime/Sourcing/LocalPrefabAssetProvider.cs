using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace PopupSystem
{
    public sealed class LocalPrefabAssetProvider : IPopupAssetProvider
    {
        public const string Tag = "Local";

        private readonly PopupPrefabRegistry _registry;

        public LocalPrefabAssetProvider(PopupPrefabRegistry registry)
        {
            _registry = registry != null ? registry : throw new ArgumentNullException(nameof(registry));
        }

        public bool CanHandle(PopupSourceDescriptor source)
        {
            if (!source.HasLocal) return false;
            if (!IsTagMatch(source.ProviderTag)) return false;
            return _registry.TryGet(source.LocalKey, out _);
        }

        public UniTask<PopupAsset> LoadAsync(PopupSourceDescriptor source, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            if (!_registry.TryGet(source.LocalKey, out var prefab))
                throw new PopupAssetNotFoundException(source.LocalKey);
            return UniTask.FromResult(new PopupAsset(prefab, this));
        }

        public void Release(PopupAsset asset)
        {
            // No-op: registry holds strong references; nothing to release.
        }

        private static bool IsTagMatch(string providerTag)
        {
            if (string.IsNullOrEmpty(providerTag)) return true;
            return string.Equals(providerTag, Tag, StringComparison.OrdinalIgnoreCase);
        }
    }
}