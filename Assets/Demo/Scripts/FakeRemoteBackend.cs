using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace PopupSystem.Demo
{
    /// <summary>Stand-in for a CDN/REST backend. Returns string content keyed by id with simulated latency.</summary>
    public sealed class FakeRemoteBackend
    {
        private static readonly (string TitleKey, string BodyKey)[] _pairs =
        {
            ("title.welcome", "body.welcome"),
            ("title.event",   "body.event"),
            ("title.update",  "body.update"),
        };

        private readonly Dictionary<string, string> _content = new Dictionary<string, string>
        {
            ["title.welcome"]  = "Welcome back!",
            ["title.event"]    = "Limited Time Event",
            ["title.update"]   = "App Update Available",
            ["body.welcome"]   = "We've added new features since your last visit. Take a look around.",
            ["body.event"]     = "Spring Festival is live for the next 48 hours. Tap below to participate.",
            ["body.update"]    = "Version 2.1 is now ready. Restart to apply.",
        };

        private readonly System.Random _rng = new System.Random();

        /// <summary>Returns one of the three matched (title, body) key pairs at random.</summary>
        public (string TitleKey, string BodyKey) RandomPair() => _pairs[_rng.Next(_pairs.Length)];

        public async UniTask<string> FetchAsync(string key, int latencyMs, CancellationToken ct)
        {
            if (latencyMs > 0)
                await UniTask.Delay(latencyMs, DelayType.Realtime, PlayerLoopTiming.Update, ct);

            ct.ThrowIfCancellationRequested();

            if (!_content.TryGetValue(key, out var value))
                throw new System.IO.FileNotFoundException($"Remote key '{key}' not in backend");
            return value;
        }
    }
}
