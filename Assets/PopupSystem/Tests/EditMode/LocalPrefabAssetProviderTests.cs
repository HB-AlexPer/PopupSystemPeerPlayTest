using System.Threading;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PopupSystem.Tests.EditMode
{
    public class LocalPrefabAssetProviderTests
    {
        private GameObject _prefab;
        private PopupPrefabRegistry _registry;
        private LocalPrefabAssetProvider _provider;

        [SetUp]
        public void Setup()
        {
            _prefab = new GameObject("TestPrefab");
            _registry = ScriptableObject.CreateInstance<PopupPrefabRegistry>();
            _registry.Register("alert", _prefab);
            _provider = new LocalPrefabAssetProvider(_registry);
        }

        [TearDown]
        public void Teardown()
        {
            if (_prefab != null) Object.DestroyImmediate(_prefab);
            if (_registry != null) Object.DestroyImmediate(_registry);
        }

        [Test]
        public void CanHandle_LocalKeyExists_ReturnsTrue()
        {
            var src = new PopupSourceDescriptor(localKey: "alert");
            Assert.IsTrue(_provider.CanHandle(src));
        }

        [Test]
        public void CanHandle_KeyMissingFromRegistry_ReturnsFalse()
        {
            var src = new PopupSourceDescriptor(localKey: "missing");
            Assert.IsFalse(_provider.CanHandle(src));
        }

        [Test]
        public void CanHandle_NoLocalKey_ReturnsFalse()
        {
            var src = new PopupSourceDescriptor(localKey: null, remoteKey: "url");
            Assert.IsFalse(_provider.CanHandle(src));
        }

        [Test]
        public void CanHandle_ProviderTagMismatch_ReturnsFalse()
        {
            var src = new PopupSourceDescriptor(localKey: "alert", providerTag: "Remote");
            Assert.IsFalse(_provider.CanHandle(src));
        }

        [Test]
        public void CanHandle_ProviderTagLocal_ReturnsTrue()
        {
            var src = new PopupSourceDescriptor(localKey: "alert", providerTag: "local");
            Assert.IsTrue(_provider.CanHandle(src));
        }

        [Test]
        public void LoadAsync_KeyExists_ReturnsPrefabAsset()
        {
            var src = new PopupSourceDescriptor(localKey: "alert");
            var asset = _provider.LoadAsync(src, default).GetAwaiter().GetResult();

            Assert.IsNotNull(asset);
            Assert.AreSame(_prefab, asset.Prefab);
            Assert.AreSame(_provider, asset.Origin);
        }

        [Test]
        public void LoadAsync_KeyMissing_Throws()
        {
            var src = new PopupSourceDescriptor(localKey: "missing");

            Assert.Throws<PopupAssetNotFoundException>(() =>
            {
                _provider.LoadAsync(src, default).GetAwaiter().GetResult();
            });
        }

        [Test]
        public void LoadAsync_AlreadyCancelled_Throws()
        {
            var src = new PopupSourceDescriptor(localKey: "alert");
            var cts = new CancellationTokenSource();
            cts.Cancel();

            Assert.Throws<System.OperationCanceledException>(() =>
            {
                _provider.LoadAsync(src, cts.Token).GetAwaiter().GetResult();
            });
        }

        [Test]
        public void Register_OverridesExistingKey()
        {
            var newPrefab = new GameObject("Replacement");
            try
            {
                _registry.Register("alert", newPrefab);
                Assert.IsTrue(_registry.TryGet("alert", out var actual));
                Assert.AreSame(newPrefab, actual);
            }
            finally
            {
                Object.DestroyImmediate(newPrefab);
            }
        }

        [Test]
        public void Unregister_RemovesEntry()
        {
            Assert.IsTrue(_registry.Unregister("alert"));
            Assert.IsFalse(_registry.TryGet("alert", out _));
        }
    }
}