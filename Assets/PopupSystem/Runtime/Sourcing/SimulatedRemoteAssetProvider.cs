using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace PopupSystem
{
    /// <summary>
    /// In-memory remote provider used by the demo + tests. Simulates configurable
    /// latency and an injectable failure rate without taking on real network I/O.
    /// Real CDN-backed providers can adopt the same interface.
    /// </summary>
    public sealed class SimulatedRemoteAssetProvider : IPopupAssetProvider
    {
        public const string Tag = "Remote";

        private readonly Dictionary<string, GameObject> _remotePrefabs;
        private readonly HashSet<string> _alwaysFailKeys = new HashSet<string>();
        private readonly System.Random _rng;
        private int _minLatencyMs;
        private int _maxLatencyMs;
        private float _failureRate;

        public int MinLatencyMs { get => _minLatencyMs; set => _minLatencyMs = Mathf.Max(0, value); }
        public int MaxLatencyMs { get => _maxLatencyMs; set => _maxLatencyMs = Mathf.Max(0, value); }
        public float FailureRate { get => _failureRate; set => _failureRate = Mathf.Clamp01(value); }

        public SimulatedRemoteAssetProvider(IDictionary<string, GameObject> remotePrefabs = null,
                                            int minLatencyMs = 200,
                                            int maxLatencyMs = 800,
                                            int seed = 0)
        {
            _remotePrefabs = remotePrefabs != null
                ? new Dictionary<string, GameObject>(remotePrefabs)
                : new Dictionary<string, GameObject>();
            _minLatencyMs = Mathf.Max(0, minLatencyMs);
            _maxLatencyMs = Mathf.Max(_minLatencyMs, maxLatencyMs);
            _rng = seed != 0 ? new System.Random(seed) : new System.Random();
        }

        public void Register(string remoteKey, GameObject prefab)
        {
            if (string.IsNullOrEmpty(remoteKey)) throw new ArgumentException("Key required", nameof(remoteKey));
            _remotePrefabs[remoteKey] = prefab;
        }

        public void AlwaysFailFor(string remoteKey) => _alwaysFailKeys.Add(remoteKey);

        public bool CanHandle(PopupSourceDescriptor source)
        {
            if (!source.HasRemote) return false;
            var tag = source.ProviderTag;
            if (!string.IsNullOrEmpty(tag) && !string.Equals(tag, Tag, StringComparison.OrdinalIgnoreCase))
                return false;
            return _remotePrefabs.ContainsKey(source.RemoteKey);
        }

        public async UniTask<PopupAsset> LoadAsync(PopupSourceDescriptor source, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            if (_maxLatencyMs > 0)
            {
                int latency = _rng.Next(_minLatencyMs, _maxLatencyMs + 1);
                if (latency > 0)
                    await UniTask.Delay(latency, DelayType.Realtime, PlayerLoopTiming.Update, ct);
            }

            ct.ThrowIfCancellationRequested();

            if (_alwaysFailKeys.Contains(source.RemoteKey) || _rng.NextDouble() < _failureRate)
                throw new PopupAssetLoadException($"Simulated remote failure for '{source.RemoteKey}'");

            if (!_remotePrefabs.TryGetValue(source.RemoteKey, out var prefab) || prefab == null)
                throw new PopupAssetNotFoundException(source.RemoteKey);

            return new PopupAsset(prefab, this);
        }

        public void Release(PopupAsset asset) { /* nothing to free for in-memory simulated remote */ }
    }
}
