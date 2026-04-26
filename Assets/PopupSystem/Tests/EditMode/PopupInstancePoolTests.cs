using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PopupSystem.Tests.EditMode
{
    public class PopupInstancePoolTests
    {
        private GameObject _hidden;
        private GameObject _prefab;
        private PopupInstancePool _pool;
        private TestSupport.TestPopupConfig _config;

        [SetUp]
        public void Setup()
        {
            _hidden = new GameObject("Hidden");
            _hidden.SetActive(false);
            _prefab = new GameObject("Prefab", typeof(RectTransform), typeof(CanvasGroup), typeof(TestSupport.TestPopupView));
            _config = TestSupport.CreateConfig<TestSupport.TestPopupConfig>(maxPooled: 2);
            _pool = new PopupInstancePool(_hidden.transform);
        }

        [TearDown]
        public void Teardown()
        {
            _pool.Dispose();
            if (_prefab != null) Object.DestroyImmediate(_prefab);
            if (_hidden != null) Object.DestroyImmediate(_hidden);
            if (_config != null) Object.DestroyImmediate(_config);
        }

        [Test]
        public void TryRent_EmptyPool_ReturnsFalse()
        {
            Assert.IsFalse(_pool.TryRent(_config, out var view));
            Assert.IsNull(view);
        }

        [Test]
        public void Instantiate_PrefabWithoutPopupView_Throws()
        {
            var bad = new GameObject("NoView", typeof(RectTransform));
            try
            {
                Assert.Throws<System.InvalidOperationException>(() =>
                    _pool.Instantiate(_config, bad, _hidden.transform));
            }
            finally
            {
                Object.DestroyImmediate(bad);
            }
        }

        [Test]
        public void TryReturn_MaxPooledZero_DestroysImmediately()
        {
            var noPool = TestSupport.CreateConfig<TestSupport.TestPopupConfig>(maxPooled: 0);
            try
            {
                var view = _pool.Instantiate(noPool, _prefab, _hidden.transform);
                Assert.IsTrue(_pool.TryReturn(noPool, view) == false);
                Assert.AreEqual(0, _pool.CountPooled(noPool));
            }
            finally { Object.DestroyImmediate(noPool); }
        }

        [Test]
        public void TryReturn_PoolsUpToMax()
        {
            var v1 = _pool.Instantiate(_config, _prefab, _hidden.transform);
            var v2 = _pool.Instantiate(_config, _prefab, _hidden.transform);

            Assert.IsTrue(_pool.TryReturn(_config, v1));
            Assert.IsTrue(_pool.TryReturn(_config, v2));
            Assert.AreEqual(2, _pool.CountPooled(_config));
        }

        [Test]
        public void TryReturn_OverflowsAreDestroyed()
        {
            var v1 = _pool.Instantiate(_config, _prefab, _hidden.transform);
            var v2 = _pool.Instantiate(_config, _prefab, _hidden.transform);
            var v3 = _pool.Instantiate(_config, _prefab, _hidden.transform);

            _pool.TryReturn(_config, v1);
            _pool.TryReturn(_config, v2);
            Assert.IsFalse(_pool.TryReturn(_config, v3), "third return must overflow");
            Assert.AreEqual(2, _pool.CountPooled(_config));
        }

        [Test]
        public void TryRent_ReusesPooledInstance()
        {
            var v = _pool.Instantiate(_config, _prefab, _hidden.transform);
            _pool.TryReturn(_config, v);

            Assert.IsTrue(_pool.TryRent(_config, out var rented));
            Assert.AreSame(v, rented);
        }

        [Test]
        public void TryReturn_DisablesAndReparentsToHidden()
        {
            var v = _pool.Instantiate(_config, _prefab, _hidden.transform);
            v.gameObject.SetActive(true);
            v.transform.SetParent(null, false);

            _pool.TryReturn(_config, v);

            Assert.IsFalse(v.gameObject.activeSelf);
            Assert.AreSame(_hidden.transform, v.transform.parent);
        }

        [Test]
        public void TryReturn_ClearsForReuse()
        {
            var v = (TestSupport.TestPopupView)_pool.Instantiate(_config, _prefab, _hidden.transform);
            // Bind to give it state, then return.
            v.BindAsync(_config, default(EmptyPayload), default).GetAwaiter().GetResult();
            Assert.AreEqual(1, v.OnInitializeCount);

            _pool.TryReturn(_config, v);

            Assert.IsNull(v.Config, "ClearForReuse must null out generic Config");
        }

        [Test]
        public void Clear_DestroysAllPooled()
        {
            var v1 = _pool.Instantiate(_config, _prefab, _hidden.transform);
            var v2 = _pool.Instantiate(_config, _prefab, _hidden.transform);
            _pool.TryReturn(_config, v1);
            _pool.TryReturn(_config, v2);

            _pool.Clear();

            Assert.AreEqual(0, _pool.CountPooled(_config));
        }
    }
}
