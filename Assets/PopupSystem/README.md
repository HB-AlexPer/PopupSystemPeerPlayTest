# PopupSystem (package)

Reusable popup framework for Unity. The runtime lives entirely under
`Assets/PopupSystem/Runtime/` so it can be lifted into another project as-is
(plus the UniTask dependency in your `manifest.json`).

The top-level `README.md` covers the *why* behind the design choices and how
to run the demo + tests. This file is the *how* — a short tour for a developer
adding a new popup type.

---

## Public API at a glance

```csharp
public interface IPopupService
{
    IPopupLifecycleEvents Events { get; }

    UniTask<IPopupHandle<TPayload>> ShowAsync<TPayload>(
        PopupConfig config, TPayload payload,
        ShowOptions options = default,
        CancellationToken ct = default)
        where TPayload : IPopupPayload;

    UniTask<IPopupHandle> ShowAsync(IPopupRequest request, CancellationToken ct = default);
    UniTask CloseAllAsync(CancellationToken ct = default);
    bool TryRequestBack();
}
```

`await ShowAsync(...)` resolves when the popup is **first Active** (after the
open transition). The returned handle exposes `Status`, `CloseReason`, `Completion`
(resolves on terminal close/fail/cancel), plus `CloseAsync()` / `Close()`.

---

## How to add a new popup

### 1. Define the payload (immutable, struct-friendly)

```csharp
public readonly struct ConfirmPayload : IPopupPayload
{
    public readonly string Title;
    public readonly string Body;
    public ConfirmPayload(string title, string body) { Title = title; Body = body; }
}
```

### 2. Subclass `PopupView<TConfig, TPayload>` for the controller

```csharp
public sealed class ConfirmPopupView : PopupView<PopupConfig, ConfirmPayload>
{
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _body;
    [SerializeField] private Button _confirm;

    protected override UniTask OnPayloadAppliedAsync()
    {
        _title.text = Payload.Title;
        _body.text = Payload.Body;
        return UniTask.CompletedTask;
    }

    protected override UniTask OnOpenedAsync()
    {
        _confirm.onClick.AddListener(() => Handle.Close());
        return UniTask.CompletedTask;
    }

    protected override UniTask OnClosingAsync()
    {
        _confirm.onClick.RemoveAllListeners();
        return UniTask.CompletedTask;
    }
}
```

Available lifecycle hooks:

| Hook | Called when |
|---|---|
| `OnInitializeAsync` | After binding, before payload is applied. Pre-load assets, wire static UI. |
| `OnPayloadAppliedAsync` | Apply payload data. Awaitable — use for content fetches. |
| `OnOpenedAsync` | Open transition complete. Wire interactive listeners here. |
| `OnClosingAsync` | Close transition starting. Tear down listeners. |
| `OnDisposed` | View has been returned to the pool / destroyed. Synchronous. |

### 3. Build a prefab

A popup prefab is a UI hierarchy with **one `PopupView`-derived component on its root**. The root needs a `RectTransform`; if it doesn't have a `CanvasGroup`, the manager will add one. Wire the inspector references on the view.

### 4. Register the prefab

```csharp
var registry = ScriptableObject.CreateInstance<PopupPrefabRegistry>();
registry.Register("confirm", confirmPrefab);
```

Or add it via the inspector if the registry is a project asset.

### 5. Create a `PopupConfig` SO

Subclass `PopupConfig` (or use any concrete subclass) and set in the inspector:

| Field | Purpose |
|---|---|
| `Id` | Optional override — defaults to asset name. |
| `Priority` | Higher = preempts lower (when interrupt allows). |
| `Interrupt` | `WaitInQueue` / `SuspendCurrent` / `ReplaceCurrent`. |
| `Layer` | `NonModal` / `Modal` / `System`. |
| `TapOutsideToClose` | Enables backdrop close. |
| `Cancellable` | Whether back-button / Escape closes it. |
| `MaxPooled` | `0` = destroy on close, `n > 0` = keep up to `n` warm instances. |
| `OpenTransition` / `CloseTransition` | `TransitionAsset` SOs (Fade / Scale / Slide). |
| `Source` | `PopupSourceDescriptor` — local key, remote key, or both. |

### 6. Show it

```csharp
await PopupServiceLocator.Service.ShowAsync(
    confirmConfig,
    new ConfirmPayload("Delete account?", "This cannot be undone."));
```

---

## Extending the asset provider

The default `LocalPrefabAssetProvider` resolves prefabs from a `PopupPrefabRegistry`. To add a new source (e.g. Addressables, an in-house CDN, AssetBundle):

```csharp
public sealed class AddressablesPopupAssetProvider : IPopupAssetProvider
{
    public bool CanHandle(PopupSourceDescriptor source) => /* match descriptor */;
    public UniTask<PopupAsset> LoadAsync(PopupSourceDescriptor source, CancellationToken ct) => /* ... */;
    public void Release(PopupAsset asset) => /* refcount decrement */;
}

// Wire it
var assetProvider = new CompositePopupAssetProvider(
    new LocalPrefabAssetProvider(registry),
    new AddressablesPopupAssetProvider(...));
var manager = new PopupManager(assetProvider, canvasRoot);
```

Providers are tried in registration order. The first whose `CanHandle` returns true is used.

---

## Extending transitions

Implement `ITransition` and `TransitionAsset`:

```csharp
public sealed class BounceTransition : ITransition { /* ... */ }

[CreateAssetMenu(menuName = "PopupSystem/Transitions/Bounce")]
public sealed class BounceTransitionAsset : TransitionAsset
{
    public override ITransition CreateTransition() => new BounceTransition(Duration, Curve);
}
```

---

## Integration patterns

**Service Locator (default):** `PopupSystemBootstrapper` registers itself on `PopupServiceLocator`. Consumers do `PopupServiceLocator.Service.ShowAsync(...)`.

**Direct construction (full control / DI):** instantiate `PopupManager` directly with your providers and canvas root. The bootstrapper is a convenience, not a requirement.

**Lifecycle observation:** subscribe to `IPopupService.Events` for analytics, FTUE, or A/B-test instrumentation:

```csharp
service.Events.Opened   += e => analytics.Track("popup_open",  e.Id);
service.Events.Closed   += e => analytics.Track("popup_close", e.Id, e.Reason.ToString());
service.Events.Failed   += (e, ex) => crash.Report(ex, "popup_load_failed");
```

---

## Folder layout

```
Runtime/
├── Core/             PopupManager, PopupQueue, IPopupService, IPopupHandle, ShowOptions, enums
├── Configuration/    PopupConfig, PopupPrefabRegistry, PopupSourceDescriptor, TransitionAsset (+SOs)
├── Payload/          IPopupPayload, IPopupRequest, EmptyPayload
├── Sourcing/         IPopupAssetProvider, LocalPrefabAssetProvider, SimulatedRemoteAssetProvider, CompositePopupAssetProvider
├── Transitions/      ITransition, FadeTransition, ScaleTransition, SlideTransition, Easing
├── View/             PopupView, PopupView<,>, PopupCanvasRoot, BackdropView, SafeAreaRoot
├── Pooling/          PopupInstancePool
├── Input/            BackButtonRouter
├── Events/           IPopupLifecycleEvents, PopupLifecycleEvents, PopupLifecycleEvent
└── Bootstrap/        PopupSystemBootstrapper, PopupServiceLocator
```
