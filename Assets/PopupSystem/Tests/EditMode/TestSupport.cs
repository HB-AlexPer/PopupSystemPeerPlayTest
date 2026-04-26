using System;
using System.Reflection;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace PopupSystem.Tests.EditMode
{
    internal static class TestSupport
    {
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;

        public static void SetPrivateField(object target, string fieldName, object value)
        {
            var t = target.GetType();
            while (t != null)
            {
                var f = t.GetField(fieldName, PrivateInstance);
                if (f != null) { f.SetValue(target, value); return; }
                t = t.BaseType;
            }
            throw new MissingFieldException(target.GetType().FullName, fieldName);
        }

        public static TConfig CreateConfig<TConfig>(int maxPooled = 0,
                                                    int priority = 0,
                                                    InterruptBehavior interrupt = InterruptBehavior.WaitInQueue,
                                                    PopupLayer layer = PopupLayer.Modal,
                                                    string id = "test")
            where TConfig : PopupConfig
        {
            var c = ScriptableObject.CreateInstance<TConfig>();
            SetPrivateField(c, "_id", id);
            SetPrivateField(c, "_maxPooled", maxPooled);
            SetPrivateField(c, "_priority", priority);
            SetPrivateField(c, "_interrupt", interrupt);
            SetPrivateField(c, "_layer", layer);
            return c;
        }

        public sealed class TestPopupConfig : PopupConfig { }

        public sealed class TestPopupView : PopupView<PopupConfig, EmptyPayload>
        {
            public int OnInitializeCount;
            public int OnPayloadAppliedCount;
            public int OnOpenedCount;
            public int OnClosingCount;
            public int OnDisposedCount;

            protected override UniTask OnInitializeAsync()
            {
                OnInitializeCount++;
                return UniTask.CompletedTask;
            }

            protected override UniTask OnPayloadAppliedAsync()
            {
                OnPayloadAppliedCount++;
                return UniTask.CompletedTask;
            }

            protected override UniTask OnOpenedAsync()
            {
                OnOpenedCount++;
                return UniTask.CompletedTask;
            }

            protected override UniTask OnClosingAsync()
            {
                OnClosingCount++;
                return UniTask.CompletedTask;
            }

            protected override void OnDisposed() => OnDisposedCount++;
        }
    }
}
