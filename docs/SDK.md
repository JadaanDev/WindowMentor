# Developer SDK & Optimization Guide

This guide shows how to extend **ScreenDock** with new actions, custom title parsers, visual themes, 3rd-monitor support, and lower-latency Win32 event hooks.

---

## 1. Adding a New Action

Actions are defined in two places:

### Step A — Register the Action UUID in `manifest.json`
Add a new entry under `"Actions"`:
```json
{
  "UUID": "com.mdj.screendock.right.recent.1",
  "Name": "Right • Recent 1",
  "Tooltip": "Right screen most-recent window slot 1",
  "Icon": "imgs/mid",
  "DisableAutomaticStates": true,
  "UserTitleEnabled": false,
  "States": [{ "Image": "imgs/slot-empty" }]
}
```

### Step B — Handle the UUID in `ScreenDock.cs`
1. Parse it in `ParseActionContext(string contextId, string actionUuid)`.
2. Render its dynamic state in `RefreshAllSlotsAsync()` (using `LastRenderSignature` diffing so you only call `setImage` on change).
3. Handle `keyUp` (or `keyDown` for instant-fire actions) in `HandleEvent()`.

### Step C — Rebuild & Deploy
```powershell
.\build.ps1
```

---

## 2. Adding a Custom Title Parser

All title cleanup lives in `ParseFriendlyTitle(string procName, string rawTitle, out string badge, out string primary, out string secondary)`.

Example — adding a custom rule for **Figma** or **Notion**:
```csharp
if (p == "figma")
{
    badge = "Figma";
    primary = Regex.Replace(clean, @"\s*[–—-]\s*Figma$", "", RegexOptions.IgnoreCase).Trim();
    return;
}
```

**Design guidelines for readable 144×144 keys:**
- Keep `badge` ≤ 11 characters (renders in the top header next to the 24×24 app icon).
- Put the **most distinguishing identifier** (project name, tab title, scene name) in `primary`.
- Use `secondary` only when a second line adds real context (e.g., active file inside an IDE).

---

## 3. Customizing Key Visuals & Themes

All key artwork is drawn procedurally in `RenderKeyImageDataUri()` and `RenderMaximizeToggleDataUri()` using `System.Drawing` (`144×144` RGBA PNG):

- **Screen accent colors:**
  - Left screen: `Color.FromArgb(255, 34, 211, 238)` (Cyan)
  - Middle screen: `Color.FromArgb(255, 96, 165, 250)` (Electric Blue)
- **Visual states:**
  - `win.IsFocused` → 5px glowing accent border + active status dot
  - `win.IsTopVisibleOnDisplay` → 2.5px muted-white border
  - `win.IsMinimized` → dimmed icon (0.45 alpha `ColorMatrix`) + dashed border + `—` glyph

To make themes configurable without recompiling, add hex color fields to `DockConfig` and parse them with `ColorTranslator.FromHtml(...)`.

---

## 4. Stream Deck 8.0 MCP Automation

If you use **Stream Deck 8.0's built-in HTTP MCP server** (`http://127.0.0.1:29001/mcp`), you can programmatically place all 13 keys onto any device/page using `action_place` without dragging them manually:

```json
{
  "action_type": "com.mdj.screendock.left.stable.1",
  "layer_id": "<your-layer-id>",
  "col": 4,
  "row": 0,
  "generation_id": "<from-generation_start>"
}
```

---

## 5. Optimization Roadmap (For Contributors)

1. **Event-Driven Win32 Hooks (`SetWinEventHook`):**
   - Currently `PollLoopAsync` polls every `300ms` (with signature diffing).
   - Adding a hidden message loop with `SetWinEventHook` for `EVENT_SYSTEM_FOREGROUND`, `EVENT_OBJECT_CREATE`, `EVENT_OBJECT_DESTROY`, and `EVENT_SYSTEM_MOVESIZEEND` can cut focus-highlight latency from `~150ms` avg to `< 10ms` while dropping idle polling to `1–2s`.
2. **Dynamic Property Inspector (`propertyInspector.html`):**
   - Expose per-key monitor selection, custom throw target (`Left → Right`), and custom accent color directly inside Stream Deck's inspector UI via `setSettings` / `didReceiveSettings`.
3. **3rd Monitor & Multi-Throw Targets:**
   - Extend `DockConfig` with `rightDisplay` and cycle throw targets (`Left → Middle → Right → Left`) or configure pair-swapping per screen.
4. **Icon Cache Eviction & UWP App Icon Support:**
   - Add `AppUserModelId` / `IShellItemImageFactory` fallback for Microsoft Store / UWP apps whose `ExtractAssociatedIcon` returns a generic icon.
5. **Pin/Unpin Override:**
   - Allow a configurable gesture (e.g., triple-tap) to explicitly pin a window into `S1–S3` or release a Stable slot on demand.
