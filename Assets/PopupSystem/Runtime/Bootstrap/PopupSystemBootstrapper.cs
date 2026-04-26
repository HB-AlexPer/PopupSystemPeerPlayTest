using System;
using System.Collections.Generic;
using UnityEngine;

namespace PopupSystem
{
    /// <summary>
    /// Convenience MonoBehaviour that wires up a default PopupManager. Drop into
    /// a scene, optionally assign a PopupCanvasRoot prefab and a PopupPrefabRegistry,
    /// and the popup system is available via <see cref="Service"/> or
    /// <see cref="PopupServiceLocator"/>.
    /// For richer setups (multiple providers, custom canvas), construct PopupManager
    /// directly instead.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PopupSystemBootstrapper : MonoBehaviour
    {
        [Header("Visual")]
        [SerializeField] private PopupCanvasRoot _canvasRootPrefab;

        [Header("Asset Sourcing")]
        [SerializeField] private PopupPrefabRegistry _prefabRegistry;

        [Header("Behavior")]
        [SerializeField] private bool _registerAsServiceLocator = true;
        [SerializeField] private bool _enableBackRouter = true;
        [SerializeField] private bool _persistAcrossScenes;

        private PopupCanvasRoot _canvasRoot;
        private PopupManager _manager;
        private BackButtonRouter _backRouter;
        private bool _built;

        public IPopupService Service
        {
            get
            {
                if (!_built) Build();
                return _manager;
            }
        }

        /// <summary>Subscribe before Awake to inject extra providers (remote, addressables, etc).</summary>
        public event Action<List<IPopupAssetProvider>> ConfigureProviders;

        private void Awake() => Build();

        private void OnDestroy()
        {
            if (_registerAsServiceLocator) PopupServiceLocator.Unregister(_manager);
            _manager?.Dispose();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            // Cancellation of in-flight loads is delegated to the per-record CTS the manager owns.
            // Hook left as an extension point for future projects that need explicit pause behavior.
        }

        private void Build()
        {
            if (_built) return;
            _built = true;

            if (_persistAcrossScenes) DontDestroyOnLoad(gameObject);

            BuildCanvas();
            BuildManager();
            if (_enableBackRouter) BuildBackRouter();
            if (_registerAsServiceLocator) PopupServiceLocator.Register(_manager);
        }

        private void BuildCanvas()
        {
            if (_canvasRootPrefab != null)
            {
                _canvasRoot = Instantiate(_canvasRootPrefab);
                _canvasRoot.name = _canvasRootPrefab.name;
            }
            else
            {
                var go = new GameObject("PopupCanvasRoot", typeof(RectTransform));
                _canvasRoot = go.AddComponent<PopupCanvasRoot>();
            }

            if (_persistAcrossScenes) DontDestroyOnLoad(_canvasRoot.gameObject);
        }

        private void BuildManager()
        {
            var providers = new List<IPopupAssetProvider>(2);
            if (_prefabRegistry != null)
                providers.Add(new LocalPrefabAssetProvider(_prefabRegistry));

            ConfigureProviders?.Invoke(providers);

            if (providers.Count == 0)
                throw new InvalidOperationException(
                    "PopupSystemBootstrapper has no IPopupAssetProvider configured. " +
                    "Assign a PopupPrefabRegistry or subscribe to ConfigureProviders before Awake.");

            IPopupAssetProvider assetProvider = providers.Count == 1
                ? providers[0]
                : new CompositePopupAssetProvider(providers.ToArray());

            _manager = new PopupManager(assetProvider, _canvasRoot);
        }

        private void BuildBackRouter()
        {
            _backRouter = gameObject.AddComponent<BackButtonRouter>();
            _backRouter.Initialize(_manager);
        }
    }
}
