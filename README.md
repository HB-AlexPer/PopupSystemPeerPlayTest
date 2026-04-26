# Unity Popup System

A reusable, data-driven popup framework for Unity. Priority-based queue, modal / non-modal layers, async lifecycle with cancellation, pluggable asset sources (local + remote), pooling, and zero external dependencies beyond UniTask.

- **Unity:** 6000.2.15f1 (URP 2D template)
- **Targets:** Android, iOS
- **Async runtime:** [UniTask](https://github.com/Cysharp/UniTask) (added via UPM git URL in `Packages/manifest.json`)
- **Tests:** Unity Test Framework — EditMode + PlayMode coverage

---

## Features

- **Priority queue with interrupt control.** Popups declare `WaitInQueue` / `SuspendCurrent` / `ReplaceCurrent`; FIFO within a priority. Engine is pure C# (no `UnityEngine`), unit-testable in milliseconds.
- **Strict lifecycle.** `Pending → Loading → Initializing → Opening → Active → Closing → Closed`, plus terminal `Failed` / `Cancelled` and side-state `Suspended`. Five typed view hooks.
- **Type-safe payloads.** `ShowAsync<TPayload>(config, payload)` constrained to `IPopupPayload`; controllers see strongly-typed `Config` and `Payload` properties — no manual casts in user code.
- **Pluggable asset sourcing.** `IPopupAssetProvider` ships with local prefab, simulated-remote (configurable latency + failure injection), and composite chaining. Addressables / CDN providers drop in without touching the core.
- **Layered canvases.** Separate `Canvas` + `GraphicRaycaster` per layer (`NonModal` / `Modal` / `System`). Backdrop is raycast-blocking, persists across consecutive modals to avoid flicker, supports tap-outside-to-close.
- **Built-in transitions.** `Fade`, `Scale`, `Slide` strategies with `AnimationCurve` easing. Run on `Time.unscaledDeltaTime` so popups animate during a paused game. No DOTween dependency.
- **Pooling per-config.** `MaxPooled` cap; overflow destroys, asset handle is released back to its provider. `MaxPooled = 0` means destroy-on-close.
- **Cancellation everywhere.** Every async API takes `CancellationToken`; closing mid-load cancels the in-flight provider call and frame-yielding transitions.
- **Hardware back / Escape routing.** Gated by `config.Cancellable`.
- **Lifecycle event bus.** `Events.{Opening, Opened, Closing, Closed, Failed, Any}` for analytics or instrumentation.
- **Safe-area aware.** `SafeAreaRoot` re-applies on rotation / resolution change.

---

## Quick start

```csharp
// 1. Define a payload
public readonly struct ConfirmPayload : IPopupPayload
{
    public readonly string Title;
    public readonly string Body;
    public ConfirmPayload(string title, string body) { Title = title; Body = body; }
}

// 2. Subclass PopupView<TConfig, TPayload>
public sealed class ConfirmPopupView : PopupView<PopupConfig, ConfirmPayload>
{
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _body;
    [SerializeField] private Button _confirm;

    protected override UniTask OnPayloadAppliedAsync()
    {
        _title.text = Payload.Title;
        _body.text  = Payload.Body;
        return UniTask.CompletedTask;
    }

    protected override UniTask OnOpenedAsync()
    {
        _confirm.onClick.AddListener(() => Handle.Close());
        return UniTask.CompletedTask;
    }
}

// 3. Show it
await PopupServiceLocator.Service.ShowAsync(
    confirmConfig,
    new ConfirmPayload("Delete account?", "This cannot be undone."));
```

`await ShowAsync(...)` resolves when the popup is **first Active** (after the open transition). The handle exposes `Status`, `CloseReason`, `Completion` (resolves on terminal close / fail / cancel), plus `CloseAsync()` / `Close()`.

The full "how to add a popup" walkthrough — payload, view, prefab, registry, config SO — lives in [`Assets/PopupSystem/README.md`](Assets/PopupSystem/README.md).

---

## Running the demo

1. Open the project in Unity 6000.2.15f1. The Package Manager will resolve UniTask the first time it imports.
2. Open `Assets/Scenes/SampleScene.unity`.
3. Press **Play**. A vertical button panel appears on the left with the demo flows:
   - **Show Toast** — non-modal popup; doesn't block input or queue.
   - **Show Modal Alert** — local modal popup; backdrop blocks input, tap-outside-to-close enabled.
   - **System Alert (suspends modal)** — high-priority popup that closes the active modal, opens itself, and resumes the original after it closes.
   - **Remote Content (success / failure)** — local prefab; content fetched asynchronously from a fake remote backend; demonstrates loading state, error path, and the `Failed` lifecycle event.
   - **Remote Prefab** — popup whose prefab itself is served by `SimulatedRemoteAssetProvider` after a simulated network delay.
   - **Stress Test (50 popups)** — rapid-fire mix of priorities; verifies the queue stays consistent and there are no leaked instances or stuck backdrops.
   - **Close All** — drains everything.

---

## Running the tests

**Inside Unity:** open *Window → General → Test Runner*, switch between **EditMode** and **PlayMode** tabs, click **Run All**.

**From CLI (headless):**
```
"C:\Program Files\Unity\Hub\Editor\6000.2.15f1\Editor\Unity.exe" ^
  -batchmode -nographics -quit -projectPath . ^
  -runTests -testPlatform EditMode -testResults TestResults-edit.xml -logFile -

"C:\Program Files\Unity\Hub\Editor\6000.2.15f1\Editor\Unity.exe" ^
  -batchmode -projectPath . ^
  -runTests -testPlatform PlayMode -testResults TestResults-play.xml -logFile -
```

**EditMode coverage** (pure C# / Unity-component logic):
- `PopupQueueTests` — every branch of priority + interrupt model; FIFO within priority; suspend/resume ordering; rapid-fire drain.
- `LocalPrefabAssetProviderTests` — registry resolution, provider-tag filtering, cancellation, missing-key.
- `CompositePopupAssetProviderTests` — first-match dispatch, release routing back to origin provider.
- `SimulatedRemoteAssetProviderTests` — happy path, failure injection, cancellation.
- `PopupInstancePoolTests` — `MaxPooled` cap, overflow destruction, reparenting / clear-on-return.

**PlayMode coverage** (full lifecycle in a scene):
- `PopupLifecyclePlayModeTests` — open → active → close, backdrop activation/deactivation, non-modal layer, pool reuse across shows, suspend-current with auto-resume, back-button routing for cancellable / non-cancellable popups.

---

## Architecture

The system separates **decision logic** from **UI orchestration** from **asset sourcing**, so each layer is independently testable and replaceable.

```
┌──────────────────────────────────────────────────────────────┐
│ Consumer code                                                │
│   service.ShowAsync(config, payload)  →  IPopupHandle        │
└────┬─────────────────────────────────────────────────────────┘
     ↓
┌─────────────────────┐    ┌────────────────────────────────┐
│ PopupManager        │───▶│ PopupQueue (pure C#)           │
│ (UniTask lifecycle) │    │   priority + interrupt engine  │
└─────┬───────────────┘    └────────────────────────────────┘
      │   ┌──────────────────────────┐
      ├──▶│ IPopupAssetProvider      │  Local / SimulatedRemote /
      │   │   (Composite dispatcher) │  Composite — pluggable
      │   └──────────────────────────┘
      │   ┌──────────────────────────┐
      ├──▶│ PopupInstancePool        │  per-config pool, MaxPooled
      │   └──────────────────────────┘
      │   ┌──────────────────────────┐
      ├──▶│ ITransition              │  Fade / Scale / Slide,
      │   │   (SO factories)         │  no DOTween dependency
      │   └──────────────────────────┘
      │   ┌──────────────────────────┐
      └──▶│ PopupCanvasRoot          │  layered canvases:
          │   System > Modal > Toast │  backdrop, safe-area
          └──────────────────────────┘
```

### Lifecycle

```
Pending ──► Loading ──► Initializing ──► Opening ──► Active
                                                      │
                                ┌─────────────────────┤
                                ▼                     ▼
                            Suspended             Closing ──► Closed
                                │                     ▲
                                └── (re-dequeued) ────┘
                                                ┌──► Failed
                                                └──► Cancelled
```

Every transition raises a `PopupLifecycleEvent` carrying `Id`, `Layer`, `Status`, and `CloseReason`. The handle's `Completion` resolves on terminal states (`Closed` / `Failed` / `Cancelled`).

### Design notes

- **`PopupQueue` is pure C# with no Unity references.** Priority, interrupt, FIFO-within-priority, and suspend/resume — the highest-risk logic — are unit-testable without scene setup or coroutines. The manager wraps this engine with the async / UI side.
- **Custom `IPopupAssetProvider` instead of locking to Addressables.** A small interface ships local + simulated-remote + composite. Real CDN / Addressables providers drop in; nothing in the core changes.
- **Generic typed payloads (`PopupView<TConfig, TPayload>`).** The single runtime cast lives in `sealed BindAsync` — caller code never casts. Mismatched payload type fails fast at the boundary.
- **One modal at a time + non-modal layer.** Multiple toasts coexist on the non-modal layer; only one popup owns the backdrop. Higher-priority `SuspendCurrent` closes the active popup (with full close transition) and re-opens it from saved payload after the intruder closes — never two views holding state at once.
- **`ITransition` strategy with built-in implementations.** Avoids a DOTween dependency. Tiny implementations, run on `Time.unscaledDeltaTime`, yield via `UniTask.Yield(PlayerLoopTiming.Update)`. SO factories let designers pick per-popup with an `AnimationCurve`.
- **`CancellationToken` on every async API + `IPopupHandle` as the consumer's view of a popup.** Loading slow remote content is cooperative — calling `Close()` on a handle cancels the in-flight load; failing assets transition the handle to `Failed` and advance the queue without leaving stuck UI.
- **Pooling per-config with `MaxPooled` from the SO.** `MaxPooled = 0` destroys on close (good for one-shot system errors). `MaxPooled = n > 0` keeps `n` warm instances. Overflow destroys, the underlying asset handle is released, and on scene unload the pool is flushed.
- **Lifecycle event bus, localization hook, hardware-back, safe-area.** All four extension hooks the brief implies: `Events.{Opening, Opened, Closing, Closed, Failed, Any}` for analytics; payloads can carry localization-key strings (default resolver returns raw); `BackButtonRouter` listens to InputSystem `<Keyboard>/escape` (Android back maps here in Unity 6); `SafeAreaRoot` re-applies on resolution / orientation changes.

---

## Requirements coverage

### Core Requirements

**1. Management & Sequencing**
- *Queue Logic — priority-based, interrupt or wait.* `Core/PopupQueue.cs` — `Submit` dispatches on `InterruptBehavior` (`WaitInQueue` / `SuspendCurrent` / `ReplaceCurrent`); incoming preempts only when `entry.Priority > _active.Priority`. `InsertSorted` preserves FIFO within a priority and keeps suspended entries in their slot. Pure C#, zero `UnityEngine` dependency. Non-modal popups skip the queue entirely.
- *Lifecycle Control — strict & predictable.* 10-state enum in `Core/PopupStatus.cs` (`Pending → Loading → Initializing → Opening → Active → Closing → Closed`, plus terminal `Failed` / `Cancelled` and side-state `Suspended`). `Core/PopupManager.cs` `OpenRecordAsync` and `CloseViewAsync` walk the states in order; five typed view hooks in `View/PopupView.cs` (`OnInitializeAsync`, `OnPayloadAppliedAsync`, `OnOpenedAsync`, `OnClosingAsync`, `OnDisposed`). `IsTerminal` guards prevent double-close.

**2. Sourcing & Data**
- *Local Popups.* `Sourcing/LocalPrefabAssetProvider.cs` resolves keys against `Configuration/PopupPrefabRegistry.cs` (SO with key → prefab dictionary, runtime `Register` / `Unregister`). Synchronous `UniTask.FromResult` — no allocation on the hot path.
- *Remote Popups.* `Sourcing/SimulatedRemoteAssetProvider.cs` simulates network with configurable `MinLatencyMs` / `MaxLatencyMs`, an injectable `FailureRate`, and an always-fail set; throws `PopupAssetLoadException` / `PopupAssetNotFoundException` and respects the cancellation token. `Sourcing/CompositePopupAssetProvider.cs` fans out across providers in registration order and routes `Release` back to the asset's origin provider. A real CDN / Addressables provider drops in by implementing `IPopupAssetProvider` — nothing in the core changes.
- *Type-safe Data Injection.* `Core/IPopupService.cs` exposes `ShowAsync<TPayload>(PopupConfig, TPayload, ...)` constrained to `IPopupPayload`. The single runtime cast happens in `sealed View/PopupView.Generic.cs#BindAsync`; user controllers see strongly-typed `Config` and `Payload` properties. `Payload/IPopupRequest.cs` is the alternative bundle entry point.

**3. Visuals & Interaction**
- *Transition System.* `Transitions/ITransition.cs` strategy with `TransitionDirection.In/Out`. Built-in `FadeTransition`, `ScaleTransition`, `SlideTransition` run on `Time.unscaledDeltaTime` and respect cancellation each frame. SO factories (`Configuration/Transitions/*TransitionAsset.cs`) let designers pick per-popup with a custom `AnimationCurve`; each `CreateTransition()` call returns a fresh instance, so concurrent popups don't share state.
- *Input & Modality.* `Core/PopupLayer.cs` defines `NonModal` / `Modal` / `System`; `View/PopupCanvasRoot.cs` gives each layer its own `Canvas` + `GraphicRaycaster`. Backdrop is a raycast-blocking `Image` (`View/BackdropView.cs`) created only on the Modal layer, fades in parallel with the popup, and persists across consecutive modals to avoid flicker (`PopupManager.HasAnotherModalNeedingBackdrop`). Tap-outside-to-close gated by `config.TapOutsideToClose`; hardware back / Escape routed through `Input/BackButtonRouter.cs` and gated by `config.Cancellable`.

### Technical Expectations

- *Architectural Integrity.* `PopupQueue` has zero `UnityEngine` references — every priority / interrupt / suspend branch is unit-testable in EditMode. Everything crossing layers is an interface (`IPopupAssetProvider`, `ITransition`, `IPopupHandle`, `IPopupService`). `Bootstrap/PopupSystemBootstrapper.cs#ConfigureProviders` is an extension point for injecting providers without touching the framework.
- *Asynchronous Operations.* Every public API returns `UniTask` / `UniTask<T>` and accepts a `CancellationToken` — no `async void` anywhere. Each open creates a linked CTS stored on the record, so `CloseAsync` mid-load cancels the in-flight provider call and frame-yielding transitions. Queued popups are awaitable and cancellable from the caller's side.
- *Memory & Performance.* Per-config `Pooling/PopupInstancePool.cs` with a `MaxPooled` cap; overflow destroys, the asset handle is released back through the originating provider, and the hidden pool root keeps pooled instances inactive. A private `ListPool<UniTask>` is reused across shows when batching transition awaits. Pooled views null their references in `ClearForReuse` so they don't keep payloads alive.
- *Robustness.* Typed exceptions (`PopupAssetNotFoundException`, `PopupAssetLoadException`); the open path's try/catch routes failure → `Events.Failed` (carries the exception) → `CompleteFailed` → pool return → asset release, so the queue advances even when a load blows up. `IsTerminal` guards make double-close idempotent. `CloseAsync` handles all three lifecycle slots (pending, in-flight, active). `View/SafeAreaRoot.cs` re-applies on rotation / resolution change.

---

## Folder layout

```
Assets/
├── PopupSystem/                  ← reusable framework (drop into other projects)
│   ├── Runtime/
│   │   ├── Core/                 ← PopupManager, queue, handle, status enums, IPopupService
│   │   ├── Configuration/        ← PopupConfig, registry, source descriptor, transition SOs
│   │   ├── Payload/              ← payload + request interfaces, EmptyPayload
│   │   ├── Sourcing/             ← IPopupAssetProvider + Local + SimulatedRemote + Composite
│   │   ├── Transitions/          ← ITransition + Fade/Scale/Slide + Easing
│   │   ├── View/                 ← PopupView base, PopupCanvasRoot, BackdropView, SafeAreaRoot
│   │   ├── Pooling/              ← PopupInstancePool
│   │   ├── Input/                ← BackButtonRouter
│   │   ├── Events/               ← lifecycle event bus
│   │   ├── Bootstrap/            ← PopupSystemBootstrapper, PopupServiceLocator
│   │   └── PopupSystem.asmdef
│   └── Tests/
│       ├── EditMode/             ← queue, providers, pool tests
│       └── PlayMode/             ← full-lifecycle tests in a scene
└── Demo/
    ├── Scripts/                  ← demo views, payloads, FakeRemoteBackend, scene builder
    └── Demo.asmdef
```

See [`Assets/PopupSystem/README.md`](Assets/PopupSystem/README.md) for the package-level walkthrough — adding popups, extending providers, writing custom transitions, integration patterns.

---
