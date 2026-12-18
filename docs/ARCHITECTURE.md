# Architecture & Internals

This document explains how **ScreenDock** works under the hood so contributors can debug, optimize, or extend it cleanly.

---

## 1. Stream Deck WebSocket Protocol (SDK v2)

When Stream Deck starts, it launches `ScreenDock.exe` with command-line flags:

```text
ScreenDock.exe -port <wsPort> -pluginUUID <uuid> -registerEvent registerPlugin -info <json>
```

`ScreenDock` connects to `ws://127.0.0.1:<port>` via `System.Net.WebSockets.ClientWebSocket` and registers itself with `{ "event": "registerPlugin", "uuid": "<uuid>" }`.

### Handled Inbound Events
| Event | Behavior |
|---|---|
| `willAppear` | Parses the action UUID (`com.mdj.screendock.<screen>.<mode>.<1..3>` or `maximize.toggle`) and registers the key's `context` in `ActiveContexts`. |
| `willDisappear` | Removes the `context` from `ActiveContexts` so off-screen pages consume zero rendering/network work. |
| `keyDown` | Records `KeyDownUtc` for long-press detection. |
| `keyUp` | Dispatches **Long Press** (minimize), **Double Tap** (throw Left ↔ Middle), or **Single Tap** (0ms focus/restore). |

### Outbound Events
- `setImage`: Sends a `144×144` base64 PNG data URI (`data:image/png;base64,...`) **only when a slot's render signature changes**.

---

## 2. Win32 Window Discovery & Filtering

`EnumerateCandidateWindows()` calls `EnumWindows` (which returns windows in Z-order from frontmost to backmost) and filters strictly to real user windows:

1. `IsWindowVisible(hWnd) == true`
2. Minimized check (`IsIconic`): included when `showMinimized == true`
3. Non-empty title (`GetWindowTextLength > 0`)
4. Class exclusion (`Progman`, `WorkerW`, `Shell_TrayWnd`, `Shell_SecondaryTrayWnd`, `Windows.UI.Core.CoreWindow`, etc.)
5. Extended styles: skips `WS_EX_NOACTIVATE`, skips `WS_EX_TOOLWINDOW` unless `WS_EX_APPWINDOW` is set, skips owned popups (`GW_OWNER != 0`) unless `WS_EX_APPWINDOW` is set
6. Cloaked check via `DwmGetWindowAttribute(hWnd, DWMWA_CLOAKED)` to exclude hidden UWP/virtual-desktop windows
7. Privacy blocklist check against `hiddenProcesses` and `hiddenTitleKeywords`

### Accurate Monitor Mapping for Minimized Windows
Windows moves minimized windows to `(-32000, -32000)`, which breaks `MonitorFromWindow`. ScreenDock solves this by calling `GetWindowPlacement(hWnd)` when `IsIconic(hWnd)` is true and resolving `MonitorFromRect(wp.rcNormalPosition)` so minimized windows always stay assigned to their true monitor.

---

## 3. Hybrid Slot Assignment (3 Stable + 3 MRU)

Per monitor (`leftDisplay` and `middleDisplay`):

1. **Preserve Stable Slots (`S1–S3`):** Any `HWND` already in `StableSlotsByScreen[screen]` that is still alive on that monitor keeps its exact index.
2. **Backfill Empty Stable Slots:** Unoccupied Stable slots are filled in order from remaining windows on that monitor (non-minimized first, then Z-order).
3. **Fill Most-Recent Slots (`R1–R3`):** All remaining windows on that monitor (excluding any `HWND` already in `S1–S3` so duplicates never appear) are sorted by `LastActiveTicks` descending (updated whenever `GetForegroundWindow()` changes or a new window appears).

---

## 4. Zero-Latency Tap & Cross-Monitor Throw Math

### Why Single Tap Has 0ms Delay
Instead of delaying single-tap execution by `400ms` to wait for a potential second tap:
- **Tap 1** immediately calls `FocusWindow(hWnd)` (using `AttachThreadInput` + `BringWindowToTop` + `SetForegroundWindow` so Windows never blocks focus transfer).
- **Tap 2** (if within `doubleTapWindowMs` on the same `HWND`) immediately calls `MoveWindowToOppositeScreen(hWnd, screenKey)`.

### Lossless Cross-Monitor Geometry
`MoveWindowToOppositeScreen` queries the source and destination monitor work areas (`rcWork` via `EnumDisplayMonitors` + `GetMonitorInfo`):
- Preserves relative `(relX, relY)` offset and exact `(width, height)`, clamping only if destination monitor is smaller.
- If `IsZoomed(hWnd)` is true (100% maximized, non-F11): restores → moves normal bounds to destination work area → re-maximizes (`SW_MAXIMIZE`) on the destination monitor.

---

## 5. Differential Rendering Pipeline

Each active key computes a compact state signature:
```text
HWND | AppBadge | PrimaryLine | SecondaryLine | Focused | TopVisible | Minimized | SlotTag
```
`RenderKeyImageDataUri` and WebSocket `setImage` are **skipped completely** whenever the signature matches `LastRenderSignature`, keeping idle CPU near 0% and preventing UI flicker. App icons are extracted once per executable path and cached in `IconCache`.
