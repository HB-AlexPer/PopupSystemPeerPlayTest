using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PopupSystem.Tests.EditMode
{
    public class CompositePopupAssetProviderTests
    {
        private sealed class StubProvider : IPopupAssetProvider
        {
            public string AcceptedTag;
            public PopupAsset Asset;
            public int ReleaseCount;

            public bool CanHandle(PopupSourceDescriptor source)
                => string.Equals(source.ProviderTag, AcceptedTag, System.StringComparison.OrdinalIgnoreCase);

            public UniTask<PopupAsset> LoadAsync(PopupSourceDescriptor source, CancellationToken ct)
                => UniTask.FromResult(Asset);

            public void Release(PopupAsset asset) => ReleaseCount++;
        }

        private GameObject _prefab;

        [SetUp]
        public void Setup() => _prefab = new GameObject("Prefab");

        [TearDown]
        public void Teardown() { if (_prefab != null) Object.DestroyImmediate(_prefab); }

        [Test]
        public void CanHandle_AnyChildMatches_ReturnsTrue()
        {
            var a = new StubProvider { AcceptedTag = "X" };
            var b = new StubProvider { AcceptedTag = "Y" };
            var composite = new CompositePopupAssetProvider(a, b);

            Assert.IsTrue(composite.CanHandle(new PopupSourceDescriptor("k", providerTag: "Y")));
        }

        [Test]
        public void CanHandle_NoChildMatches_ReturnsFalse()
        {
            var a = new StubProvider { AcceptedTag = "X" };
            var composite = new CompositePopupAssetProvider(a);

            Assert.IsFalse(composite.CanHandle(new PopupSourceDescriptor("k", providerTag: "Z")));
        }

        [Test]
        public void LoadAsync_DispatchesToFirstMatchingProvider()
        {
            var a = new StubProvider { AcceptedTag = "X", Asset = new PopupAsset(_prefab, null) };
            var b = new StubProvider { AcceptedTag = "Y", Asset = new PopupAsset(_prefab, null) };
            var composite = new CompositePopupAssetProvider(a, b);

            var asset = composite.LoadAsync(new PopupSourceDescriptor("k", providerTag: "Y"), default).GetAwaiter().GetResult();

            Assert.AreSame(b.Asset, asset);
        }

        [Test]
        public void LoadAsync_NoMatch_Throws()
        {
            var a = new StubProvider { AcceptedTag = "X" };
            var composite = new CompositePopupAssetProvider(a);

            Assert.Throws<PopupAssetNotFoundException>(() =>
                composite.LoadAsync(new PopupSourceDescriptor("k", providerTag: "Z"), default).GetAwaiter().GetResult());
        }

        [Test]
        public void Release_DispatchesToOriginProvider()
        {
            var origin = new StubProvider { AcceptedTag = "X" };
            var other = new StubProvider { AcceptedTag = "Y" };
            var composite = new CompositePopupAssetProvider(origin, other);

            var asset = new PopupAsset(_prefab, origin);
            composite.Release(asset);

            Assert.AreEqual(1, origin.ReleaseCount, "origin must be released");
            Assert.AreEqual(0, other.ReleaseCount, "other providers untouched");
        }
    }
}
