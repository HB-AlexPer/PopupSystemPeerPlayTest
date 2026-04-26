using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PopupSystem
{
    public sealed class PopupInstancePool : IDisposable
    {
        private readonly Dictionary<PopupConfig, Stack<PopupView>> _pools = new Dictionary<PopupConfig, Stack<PopupView>>();
        private readonly Transform _hiddenRoot;

        public PopupInstancePool(Transform hiddenRoot)
        {
            _hiddenRoot = hiddenRoot != null ? hiddenRoot : throw new ArgumentNullException(nameof(hiddenRoot));
        }

        public bool TryRent(PopupConfig config, out PopupView view)
        {
            if (_pools.TryGetValue(config, out var stack))
            {
                while (stack.Count > 0)
                {
                    view = stack.Pop();
                    if (view != null) return true; // skip destroyed entries
                }
            }
            view = null;
            return false;
        }

        public PopupView Instantiate(PopupConfig config, GameObject prefab, Transform parent)
        {
            if (prefab == null) throw new ArgumentNullException(nameof(prefab));
            var go = Object.Instantiate(prefab, parent, false);
            go.name = config.Id;
            if (!go.TryGetComponent<PopupView>(out var view))
            {
                Object.DestroyImmediate(go);
                throw new InvalidOperationException(
                    $"Popup prefab '{prefab.name}' for config '{config.Id}' has no PopupView-derived component on its root.");
            }
            return view;
        }

        public bool TryReturn(PopupConfig config, PopupView view)
        {
            if (view == null) return false;

            if (config.MaxPooled <= 0)
            {
                Object.DestroyImmediate(view.gameObject);
                return false;
            }

            if (!_pools.TryGetValue(config, out var stack))
            {
                stack = new Stack<PopupView>(capacity: config.MaxPooled);
                _pools[config] = stack;
            }

            if (stack.Count >= config.MaxPooled)
            {
                Object.DestroyImmediate(view.gameObject);
                return false;
            }

            view.transform.SetParent(_hiddenRoot, false);
            view.gameObject.SetActive(false);
            view.ClearForReuse();
            stack.Push(view);
            return true;
        }

        public int CountPooled(PopupConfig config)
        {
            if (config == null || !_pools.TryGetValue(config, out var stack)) return 0;
            return stack.Count;
        }

        public void Clear()
        {
            foreach (var stack in _pools.Values)
            {
                while (stack.Count > 0)
                {
                    var view = stack.Pop();
                    if (view != null) Object.DestroyImmediate(view.gameObject);
                }
            }
            _pools.Clear();
        }

        public void Dispose() => Clear();
    }
}
