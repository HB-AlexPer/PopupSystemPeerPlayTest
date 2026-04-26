using System;
using System.Collections;
using System.Reflection;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace PopupSystem.Tests.PlayMode
{
    public class PopupLifecyclePlayModeTests
    {
        private sealed class TestConfig : PopupConfig { }
        private sealed class TestView : PopupView<PopupConfig, EmptyPayload>
        {
            public int OpenedCount;
            public int ClosingCount;
            public int DisposedCount;
            protected override UniTask OnOpenedAsync()
            {
                OpenedCount++;
                return UniTask.CompletedTask;
            }
            protected override UniTask OnClosingAsync()
            {
                ClosingCount++;
                return UniTask.CompletedTask;
            }
            protected override void OnDisposed() => DisposedCount++;
        }

        private GameObject _canvasGo;
        private PopupCanvasRoot _canvasRoot;
        private GameObject _prefab;
        private PopupPrefabRegistry _registry;
        private PopupManager _manager;

        [SetUp]
        public void Setup()
        {
            _canvasGo = new GameObject("CanvasRoot", typeof(RectTransform));
            _canvasRoot = _canvasGo.AddComponent<PopupCanvasRoot>();

            _prefab = new GameObject("Prefab", typeof(RectTransform), typeof(CanvasGroup), typeof(TestView));
            _prefab.SetActive(false); // prefab template

            _registry = ScriptableObject.CreateInstance<PopupPrefabRegistry>();
            _registry.Register("test", _prefab);

            var provider = new LocalPrefabAssetProvider(_registry);
            _manager = new PopupManager(provider, _canvasRoot);
        }

        [TearDown]
        public void Teardown()
        {
            _manager?.Dispose();
            if (_canvasGo != null) Object.Destroy(_canvasGo);
            if (_prefab != null) Object.Destroy(_prefab);
            if (_registry != null) Object.Destroy(_registry);
        }

        private TestConfig CreateConfig(int maxPooled = 1, PopupLayer layer = PopupLayer.Modal,
                                        bool tapOutsideToClose = true, bool cancellable = true)
        {
            var c = ScriptableObject.CreateInstance<TestConfig>();
            SetField(c, "_id", "test");
            SetField(c, "_priority", 0);
            SetField(c, "_layer", layer);
            SetField(c, "_maxPooled", maxPooled);
            SetField(c, "_tapOutsideToClose", tapOutsideToClose);
            SetField(c, "_cancellable", cancellable);
            SetField(c, "_source", new PopupSourceDescriptor("test"));
            return c;
        }

        private static void SetField(object target, string name, object value)
        {
            var t = target.GetType();
            while (t != null)
            {
                var f = t.GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
                if (f != null) { f.SetValue(target, value); return; }
                t = t.BaseType;
            }
            throw new MissingFieldException(target.GetType().FullName, name);
        }

        // ------------------------------------------------------------------

        [UnityTest]
        public IEnumerator ShowAsync_ReachesActive() => UniTask.ToCoroutine(async () =>
        {
            var config = CreateConfig();
            var handle = await _manager.ShowAsync(config, default(EmptyPayload));

            Assert.AreEqual(PopupStatus.Active, handle.Status);
            var view = _canvasRoot.GetParentFor(PopupLayer.Modal).GetComponentInChildren<PopupView>(true);
            Assert.IsNotNull(view, "view must be parented under modal canvas");
            Assert.IsTrue(view.gameObject.activeSelf);

            Object.Destroy(config);
        });

        [UnityTest]
        public IEnumerator CloseAsync_TransitionsToClosed() => UniTask.ToCoroutine(async () =>
        {
            var config = CreateConfig();
            var handle = await _manager.ShowAsync(config, default(EmptyPayload));
            await handle.CloseAsync();

            Assert.AreEqual(PopupStatus.Closed, handle.Status);
            Assert.AreEqual(CloseReason.UserAction, handle.CloseReason);
            // Backdrop deactivates after fade-out.
            Assert.IsFalse(_canvasRoot.ModalBackdrop.gameObject.activeSelf);

            Object.Destroy(config);
        });

        [UnityTest]
        public IEnumerator BackdropActivatesForModal() => UniTask.ToCoroutine(async () =>
        {
            var config = CreateConfig();
            var handle = await _manager.ShowAsync(config, default(EmptyPayload));

            Assert.IsTrue(_canvasRoot.ModalBackdrop.gameObject.activeSelf);
            Assert.IsTrue(_canvasRoot.ModalBackdrop.CanvasGroup.blocksRaycasts);

            await handle.CloseAsync();
            Object.Destroy(config);
        });

        [UnityTest]
        public IEnumerator NonModal_DoesNotShowBackdrop() => UniTask.ToCoroutine(async () =>
        {
            var config = CreateConfig(layer: PopupLayer.NonModal);
            var handle = await _manager.ShowAsync(config, default(EmptyPayload));

            Assert.IsFalse(_canvasRoot.ModalBackdrop.gameObject.activeSelf);

            await handle.CloseAsync();
            Object.Destroy(config);
        });

        [UnityTest]
        public IEnumerator PoolReusesInstanceAcrossShows() => UniTask.ToCoroutine(async () =>
        {
            var config = CreateConfig(maxPooled: 1);

            var h1 = await _manager.ShowAsync(config, default(EmptyPayload));
            var view1 = _canvasRoot.GetParentFor(PopupLayer.Modal).GetComponentInChildren<TestView>(true);
            int id = view1.GetInstanceID();
            await h1.CloseAsync();

            var h2 = await _manager.ShowAsync(config, default(EmptyPayload));
            var view2 = _canvasRoot.GetParentFor(PopupLayer.Modal).GetComponentInChildren<TestView>(true);
            Assert.AreEqual(id, view2.GetInstanceID(), "second show must reuse pooled instance");

            await h2.CloseAsync();
            Object.Destroy(config);
        });

        [UnityTest]
        public IEnumerator SuspendCurrent_ClosesActiveOpensIntruderResumesOriginal() => UniTask.ToCoroutine(async () =>
        {
            var lo = CreateConfig();
            SetField(lo, "_priority", 10);

            var hi = CreateConfig();
            SetField(hi, "_priority", 100);
            SetField(hi, "_interrupt", InterruptBehavior.SuspendCurrent);

            var handleLow = await _manager.ShowAsync(lo, default(EmptyPayload));
            Assert.AreEqual(PopupStatus.Active, handleLow.Status);

            var handleHi = await _manager.ShowAsync(hi, default(EmptyPayload));
            Assert.AreEqual(PopupStatus.Active, handleHi.Status);
            Assert.AreEqual(PopupStatus.Suspended, handleLow.Status, "lower-pri must be suspended");

            await handleHi.CloseAsync();
            // Wait for the auto-resume of the suspended popup to finish.
            await UniTask.WaitUntil(() => handleLow.Status == PopupStatus.Active || handleLow.Status == PopupStatus.Closed);

            Assert.AreEqual(PopupStatus.Active, handleLow.Status, "suspended popup must resume after intruder closes");

            await handleLow.CloseAsync();
            Object.Destroy(lo);
            Object.Destroy(hi);
        });

        [UnityTest]
        public IEnumerator BackButton_ClosesCancellableActive() => UniTask.ToCoroutine(async () =>
        {
            var config = CreateConfig(cancellable: true);
            var handle = await _manager.ShowAsync(config, default(EmptyPayload));

            Assert.IsTrue(_manager.TryRequestBack());
            await handle.Completion;

            Assert.AreEqual(PopupStatus.Closed, handle.Status);
            Assert.AreEqual(CloseReason.BackButton, handle.CloseReason);

            Object.Destroy(config);
        });

        [UnityTest]
        public IEnumerator BackButton_DoesNotCloseNonCancellable() => UniTask.ToCoroutine(async () =>
        {
            var config = CreateConfig(cancellable: false);
            var handle = await _manager.ShowAsync(config, default(EmptyPayload));

            Assert.IsFalse(_manager.TryRequestBack());
            Assert.AreEqual(PopupStatus.Active, handle.Status);

            await handle.CloseAsync();
            Object.Destroy(config);
        });
    }
}
