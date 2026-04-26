using System.Threading;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PopupSystem.Tests.EditMode
{
    public class SimulatedRemoteAssetProviderTests
    {
        private GameObject _prefab;

        [SetUp]
        public void Setup() => _prefab = new GameObject("RemotePrefab");

        [TearDown]
        public void Teardown() { if (_prefab != null) Object.DestroyImmediate(_prefab); }

        private SimulatedRemoteAssetProvider NewInstantProvider()
        {
            var p = new SimulatedRemoteAssetProvider(minLatencyMs: 0, maxLatencyMs: 0, seed: 12345);
            p.Register("remote://alert", _prefab);
            return p;
        }

        [Test]
        public void CanHandle_RemoteKeyKnown_ReturnsTrue()
        {
            var p = NewInstantProvider();
            var src = new PopupSourceDescriptor(localKey: null, remoteKey: "remote://alert");
            Assert.IsTrue(p.CanHandle(src));
        }

        [Test]
        public void CanHandle_RemoteKeyUnknown_ReturnsFalse()
        {
            var p = NewInstantProvider();
            var src = new PopupSourceDescriptor(localKey: null, remoteKey: "remote://missing");
            Assert.IsFalse(p.CanHandle(src));
        }

        [Test]
        public void CanHandle_ProviderTagMismatch_ReturnsFalse()
        {
            var p = NewInstantProvider();
            var src = new PopupSourceDescriptor(localKey: null, remoteKey: "remote://alert", providerTag: "Local");
            Assert.IsFalse(p.CanHandle(src));
        }

        [Test]
        public void LoadAsync_KnownKey_ReturnsAsset()
        {
            var p = NewInstantProvider();
            var src = new PopupSourceDescriptor(localKey: null, remoteKey: "remote://alert");

            var asset = p.LoadAsync(src, default).GetAwaiter().GetResult();

            Assert.IsNotNull(asset);
            Assert.AreSame(_prefab, asset.Prefab);
            Assert.AreSame(p, asset.Origin);
        }

        [Test]
        public void LoadAsync_AlwaysFailKey_ThrowsLoadException()
        {
            var p = NewInstantProvider();
            p.AlwaysFailFor("remote://alert");

            Assert.Throws<PopupAssetLoadException>(() =>
                p.LoadAsync(new PopupSourceDescriptor(null, "remote://alert"), default).GetAwaiter().GetResult());
        }

        [Test]
        public void LoadAsync_FullFailureRate_AlwaysThrows()
        {
            var p = NewInstantProvider();
            p.FailureRate = 1f;

            Assert.Throws<PopupAssetLoadException>(() =>
                p.LoadAsync(new PopupSourceDescriptor(null, "remote://alert"), default).GetAwaiter().GetResult());
        }

        [Test]
        public void LoadAsync_AlreadyCancelled_Throws()
        {
            var p = NewInstantProvider();
            var cts = new CancellationTokenSource();
            cts.Cancel();

            Assert.Throws<System.OperationCanceledException>(() =>
                p.LoadAsync(new PopupSourceDescriptor(null, "remote://alert"), cts.Token).GetAwaiter().GetResult());
        }

        [Test]
        public void LoadAsync_UnknownKey_ThrowsNotFound()
        {
            var p = NewInstantProvider();
            // Bypass CanHandle gate by calling load directly with an unknown key.
            Assert.Throws<PopupAssetNotFoundException>(() =>
                p.LoadAsync(new PopupSourceDescriptor(null, "remote://missing"), default).GetAwaiter().GetResult());
        }
    }
}
