using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PopupSystem.Demo
{
    /// <summary>
    /// Scene-wired demo. All dependencies are assigned in the inspector — wire up the
    /// canvas root, prefab registry, popup configs, and demo buttons before pressing Play.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PopupDemoSceneRunner : MonoBehaviour
    {
        [Header("Popup System")]
        [SerializeField] private PopupCanvasRoot _canvasRoot;
        [SerializeField] private PopupPrefabRegistry _localPrefabRegistry;

        [Header("Remote Provider (optional)")]
        [SerializeField] private bool _enableRemoteProvider = true;
        [SerializeField] private GameObject _remoteAlertPrefab;
        [SerializeField] private string _remoteAlertKey = "remote://alert";
        [SerializeField, Min(0)] private int _remoteMinLatencyMs = 350;
        [SerializeField, Min(0)] private int _remoteMaxLatencyMs = 750;
        [SerializeField] private int _remoteSeed = 7;

        [Header("Configs")]
        [SerializeField] private PopupConfig _toastConfig;
        [SerializeField] private PopupConfig _modalAlertConfig;
        [SerializeField] private PopupConfig _systemAlertConfig;
        [SerializeField] private PopupConfig _remoteContentSuccessConfig;
        [SerializeField] private PopupConfig _remoteContentFailureConfig;
        [SerializeField] private PopupConfig _remotePrefabConfig;

        [Header("Buttons")]
        [SerializeField] private Button _showToastButton;
        [SerializeField] private Button _showModalAlertButton;
        [SerializeField] private Button _showSystemAlertButton;
        [SerializeField] private Button _showRemoteContentOkButton;
        [SerializeField] private Button _showRemoteContentFailButton;
        [SerializeField] private Button _showRemotePrefabButton;
        [SerializeField] private Button _stressTestButton;
        [SerializeField] private Button _closeAllButton;

        private PopupManager _manager;
        private FakeRemoteBackend _backend;
        private bool _ready;

        private void Awake()
        {
            if (!ValidateReferences()) return;

            BuildBackend();
            BuildManager();
            WireButtons();
            _ready = true;
        }

        private void OnDestroy()
        {
            if (!_ready) return;
            UnwireButtons();
            PopupServiceLocator.Unregister(_manager);
            _manager?.Dispose();
        }

        // ----------------------------------------------------------------- setup

        private bool ValidateReferences()
        {
            bool ok = true;
            ok &= Require(_canvasRoot, nameof(_canvasRoot));
            ok &= Require(_localPrefabRegistry, nameof(_localPrefabRegistry));
            ok &= Require(_toastConfig, nameof(_toastConfig));
            ok &= Require(_modalAlertConfig, nameof(_modalAlertConfig));
            ok &= Require(_systemAlertConfig, nameof(_systemAlertConfig));
            ok &= Require(_remoteContentSuccessConfig, nameof(_remoteContentSuccessConfig));
            ok &= Require(_remoteContentFailureConfig, nameof(_remoteContentFailureConfig));
            ok &= Require(_remotePrefabConfig, nameof(_remotePrefabConfig));
            return ok;
        }

        private bool Require(Object reference, string fieldName)
        {
            if (reference != null) return true;
            Debug.LogError($"[PopupDemoSceneBuilder] Missing reference: {fieldName}", this);
            return false;
        }

        private void BuildBackend()
        {
            _backend = new FakeRemoteBackend();
            RemoteContentPopupView.Backend = _backend;
        }

        private void BuildManager()
        {
            var localProvider = new LocalPrefabAssetProvider(_localPrefabRegistry);
            IPopupAssetProvider provider;

            if (_enableRemoteProvider)
            {
                var remoteProvider = new SimulatedRemoteAssetProvider(
                    minLatencyMs: _remoteMinLatencyMs,
                    maxLatencyMs: _remoteMaxLatencyMs,
                    seed: _remoteSeed);
                if (_remoteAlertPrefab != null && !string.IsNullOrEmpty(_remoteAlertKey))
                    remoteProvider.Register(_remoteAlertKey, _remoteAlertPrefab);
                provider = new CompositePopupAssetProvider(localProvider, remoteProvider);
            }
            else
            {
                provider = localProvider;
            }

            _manager = new PopupManager(provider, _canvasRoot);
            _manager.Events.Failed += (e, ex) => Debug.LogWarning($"[PopupSystem] '{e.Id}' failed: {ex.Message}");
            PopupServiceLocator.Register(_manager);
        }

        // --------------------------------------------------------------- buttons

        private void WireButtons()
        {
            Bind(_showToastButton, OnShowToast);
            Bind(_showModalAlertButton, OnShowModal);
            Bind(_showSystemAlertButton, OnShowSystemAlert);
            Bind(_showRemoteContentOkButton, OnShowRemoteContentOk);
            Bind(_showRemoteContentFailButton, OnShowRemoteContentFail);
            Bind(_showRemotePrefabButton, OnShowRemotePrefab);
            Bind(_stressTestButton, OnStressTest);
            Bind(_closeAllButton, OnCloseAll);
        }

        private void UnwireButtons()
        {
            Unbind(_showToastButton, OnShowToast);
            Unbind(_showModalAlertButton, OnShowModal);
            Unbind(_showSystemAlertButton, OnShowSystemAlert);
            Unbind(_showRemoteContentOkButton, OnShowRemoteContentOk);
            Unbind(_showRemoteContentFailButton, OnShowRemoteContentFail);
            Unbind(_showRemotePrefabButton, OnShowRemotePrefab);
            Unbind(_stressTestButton, OnStressTest);
            Unbind(_closeAllButton, OnCloseAll);
        }

        private static void Bind(Button button, UnityAction handler)
        {
            if (button != null) button.onClick.AddListener(handler);
        }

        private static void Unbind(Button button, UnityAction handler)
        {
            if (button != null) button.onClick.RemoveListener(handler);
        }

        // -------------------------------------------------------------- handlers

        private void OnShowToast() =>
            _manager.ShowAsync(_toastConfig, new ToastPayload("Local toast shown.")).Forget();

        private void OnShowModal() =>
            _manager.ShowAsync(_modalAlertConfig,
                new AlertPayload("Hello", "This is a local modal popup. Tap OK or outside to close.")).Forget();

        private void OnShowSystemAlert() =>
            _manager.ShowAsync(_systemAlertConfig,
                new AlertPayload("System Alert", "I just preempted whatever was on screen.", "Got it")).Forget();

        private void OnShowRemoteContentOk()
        {
            var (titleKey, bodyKey) = _backend.RandomPair();
            _manager.ShowAsync(_remoteContentSuccessConfig,
                new RemoteContentPayload(titleKey, bodyKey, latencyMs: 600)).Forget();
        }

        private void OnShowRemoteContentFail() =>
            _manager.ShowAsync(_remoteContentFailureConfig,
                new RemoteContentPayload("title.event", "body.event", latencyMs: 400, shouldFail: true)).Forget();

        private void OnShowRemotePrefab() =>
            _manager.ShowAsync(_remotePrefabConfig,
                new AlertPayload("Remote Prefab", "This popup's prefab came from the simulated remote provider after a network delay.", "Cool")).Forget();

        private void OnStressTest() => StressTestAsync().Forget();

        private void OnCloseAll() => _manager.CloseAllAsync().Forget();

        private async UniTaskVoid StressTestAsync()
        {
            var rng = new System.Random(42);
            for (int i = 0; i < 50; i++)
            {
                int kind = rng.Next(0, 4);
                switch (kind)
                {
                    case 0: _manager.ShowAsync(_toastConfig, new ToastPayload($"Toast #{i}", 1.5f)).Forget(); break;
                    case 1: _manager.ShowAsync(_modalAlertConfig, new AlertPayload($"Modal #{i}", "Stress entry.")).Forget(); break;
                    case 2: _manager.ShowAsync(_systemAlertConfig, new AlertPayload($"System #{i}", "High priority interrupter.")).Forget(); break;
                    case 3:
                        var (titleKey, bodyKey) = _backend.RandomPair();
                        _manager.ShowAsync(_remoteContentSuccessConfig, new RemoteContentPayload(titleKey, bodyKey, 200)).Forget();
                        break;
                }
                await UniTask.Delay(40, DelayType.Realtime);
            }
        }
    }
}