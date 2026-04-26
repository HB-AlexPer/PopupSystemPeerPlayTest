using System;
using System.Collections.Generic;
using UnityEngine;

namespace PopupSystem
{
    [CreateAssetMenu(menuName = "Popup System/Popup Prefab Registry", fileName = "PopupPrefabRegistry")]
    public sealed class PopupPrefabRegistry : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string Key;
            public GameObject Prefab;
        }

        [SerializeField] private List<Entry> _entries = new List<Entry>();

        private Dictionary<string, GameObject> _byKey;

        public bool TryGet(string key, out GameObject prefab)
        {
            if (string.IsNullOrEmpty(key))
            {
                prefab = null;
                return false;
            }
            EnsureIndex();
            return _byKey.TryGetValue(key, out prefab);
        }

        public void Register(string key, GameObject prefab)
        {
            if (string.IsNullOrEmpty(key)) throw new ArgumentException("Key required", nameof(key));
            if (prefab == null) throw new ArgumentNullException(nameof(prefab));

            EnsureIndex();
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].Key == key)
                {
                    _entries[i] = new Entry { Key = key, Prefab = prefab };
                    _byKey[key] = prefab;
                    return;
                }
            }
            _entries.Add(new Entry { Key = key, Prefab = prefab });
            _byKey[key] = prefab;
        }

        public bool Unregister(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            EnsureIndex();
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].Key == key)
                {
                    _entries.RemoveAt(i);
                    _byKey.Remove(key);
                    return true;
                }
            }
            return false;
        }

        private void EnsureIndex()
        {
            if (_byKey != null) return;
            _byKey = new Dictionary<string, GameObject>(_entries.Count);
            for (int i = 0; i < _entries.Count; i++)
                _byKey[_entries[i].Key] = _entries[i].Prefab;
        }

        private void OnValidate() => _byKey = null;
    }
}
