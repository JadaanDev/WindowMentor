# Brave Browser Integration Plan — Window Mentor Extension Bridge

A complete architecture and rollout plan to bring **tab-level, audio-level, and OBS-safe privacy control for Brave Browser** directly into **Window Mentor (`حكيم النوافذ`)** using a lightweight **Manifest V3 Brave Extension** communicating locally with `ScreenDock.exe`.

---

## 1. Why a Browser Extension?

Windows Win32 APIs (`EnumWindows`, `GetWindowText`) can only see the **active tab title** of a Brave window — they cannot see background tabs, tab favicons, mute states, pinned tabs, or switch to a specific tab inside a multi-tab window.

A tiny **Manifest V3 companion extension** gives Window Mentor full, instant, zero-focus-loss control over Brave without touching CDP debugging flags or cloud services.

---

## 2. High-Level Architecture

```mermaid
flowchart LR
    SD["Elgato Stream Deck\n(Window Mentor Keys)"] <-->|"WebSocket SDK v2"| Core["ScreenDock.exe\n(127.0.0.1:29055)"]
    Ext["Window Mentor\nBrave Extension (MV3)"] <-->|"Local HTTP/WS\n(Pairing Token)"| Core
    Ext <-->|"chrome.tabs\nchrome.tabGroups\nchrome.windows"| Brave["Brave Browser\n(Tabs, Audio, Windows, Favicons)"]
```

- **Localhost-only:** Strictly bound to `127.0.0.1:29055`. Zero external servers, zero telemetry.
- **Auth pairing:** One-time random local token saved in `config.json` and pasted once into the extension popup so arbitrary websites cannot send commands.
- **Zero-lag state sync:** Extension listens to `tabs.onActivated`, `tabs.onUpdated`, `tabs.onRemoved`, `tabs.onCreated`, and `windows.onFocusChanged`, pushing compact diffs to `/api/brave/sync`.

---

## 3. New Stream Deck Key Roles (Inside Existing `com.mdj.screendock.key`)

All roles reuse **`ButtonStyleSdk.cs`** and **`keySafeInset`** bezel-safe rendering — no sidebar clutter!

| Role | What It Shows on Stream Deck | Short Tap | Double Tap | Long Press |
|---|---|---|---|---|
| `brave_tab` | Favicon + clean tab title + domain badge + active/audible dot | Focus Brave window & activate exact tab | Move tab to a new window on the opposite monitor | Mute/unmute tab (or close if configured) |
| `brave_mute_active` | Active/audible tab icon + `MUTED` / `LIVE AUDIO` state | Toggle mute on the audible/active tab | Mute **all** Brave tabs | Jump to the audible tab |
| `brave_cycle_group` | Tab Group color + name + count | Cycle to next tab in that group | Open group overview / switch group | Collapse/expand group |
| `brave_pin_tab` | Current tab title + pin icon | Toggle Pin / Unpin active tab | Duplicate active tab | Move tab to separate window |
| `brave_close_tab` | Clean `× TAB` key (crimson accent) | Close active Brave tab (`chrome.tabs.remove`) | Reopen last closed tab (`chrome.sessions.restore`) | Close all unpinned tabs in window |
| `brave_workspace` | Workspace icon + custom label | Open/focus saved set of URLs/tabs in one tap | Arrange window to target screen | Close workspace tabs |

---

## 4. OBS Recording-Safe Privacy Shield (Domain & Tab Level)

Extends Window Mentor's existing `hiddenProcesses` / `hiddenTitleKeywords` to **Brave tabs**:
- **`hiddenDomains`** (e.g., `mail.google.com`, `web.whatsapp.com`, `1password.com`, `bank.*`):
  - Never shown on Stream Deck keys (or masked as `Private Tab`).
  - Optional **"Panic Hide Private Tabs"** key: instantly minimizes/moves any window showing a blocked domain before or during an OBS recording.
- **Incognito / Private Window Rule:** Option `hideIncognitoTabs: true` (default) so private browsing tabs never leak onto Stream Deck keys.

---

## 5. Extension & Backend File Structure

```text
brave-extension/
  manifest.json        # Manifest V3 (tabs, tabGroups, windows, sessions, storage)
  background.js        # Service worker: event listeners + WebSocket/HTTP sync to 127.0.0.1:29055
  popup.html           # Connection status, pairing token input, domain privacy quick-toggle
  popup.css
  popup.js
  icons/               # Official Window Mentor Saudi shemagh icons (16/48/128)

src/
  BraveBridge.cs       # In-memory tab/window/group snapshot + command queue
  DashboardServer.cs   # New endpoints: POST /api/brave/sync, GET /api/brave/state, POST /api/brave/command
```

### REST / Bridge Endpoints
| Endpoint | Method | Purpose |
|---|---|---|
| `/api/brave/sync` | `POST` | Extension pushes tab list, active tab, audible flags, tab groups, and favicon data URIs |
| `/api/brave/state` | `GET` | Dashboard & Stream Deck read live sanitized tabs (privacy rules applied) |
| `/api/brave/command` | `POST` | Queues/sends actions (`activate`, `close`, `reopen`, `mute`, `pin`, `move_to_window`, `open_workspace`) |
| `/api/brave/pair` | `GET/POST` | Reads or rotates the local pairing token |

---

## 6. Security & Minimum Permissions

- **Manifest V3 permissions:** `["tabs", "tabGroups", "windows", "sessions", "storage"]`
- **Host permissions:** `["http://127.0.0.1:29055/*"]` only — **no `<all_urls>`**, **no content scripts**, cannot read page HTML, cookies, passwords, or form data.
- **Token header:** Every `/api/brave/*` write requires `X-WM-Token: <local-token>`.

---

## 7. Dashboard UI Additions (`dashboard/`)

Add a new **Brave Tabs** tab inside the existing React + Tailwind v4 dashboard:
- Live searchable list of all open Brave tabs grouped by Window & Tab Group.
- 1-click **Focus Tab**, **Mute**, **Pin**, **Hide Domain**, and **Assign to Stream Deck Key**.
- **Extension Connection Badge** (`Connected` / `Waiting for pairing token` / `Install instructions`).
- **Workspace Builder:** Save a snapshot of open URLs as a 1-tap Stream Deck workspace key.

---

## 8. Phased Rollout Plan

| Phase | Deliverable | Scope |
|---|---|---|
| **Phase 1 — MVP Bridge** | `brave-extension/` + `src/BraveBridge.cs` + `/api/brave/*` | Live tab sync, pairing token, domain privacy filter, `brave_tab` & `brave_close_tab` keys |
| **Phase 2 — Audio & Groups** | `brave_mute_active`, `brave_cycle_group`, `brave_pin_tab` | One-tap audio control, tab group cycling, favicon caching inside `KeyRenderer.cs` |
| **Phase 3 — Dashboard & Workspaces** | React **Brave Tabs** tab + `brave_workspace` | Visual tab manager, 1-click domain privacy chips, multi-tab workspace launchers |
| **Phase 4 — Packaging & Release** | Unpacked zip + Chrome Web Store / Brave install guide | Ship as **Window Mentor `v2.0.0`** |

---

## 9. Open Decisions Before Starting Implementation
1. Should `brave_tab` keys show **real tab favicons** (slightly more memory, cleaner recognition) or **domain monogram badges**?
2. Default privacy rule: hide **Incognito/Private windows** completely (`true` recommended) or show them blurred/masked?
3. Do you want **command polling** (HTTP long-poll, ultra-simple) or a persistent **local WebSocket** for sub-50ms tab activation?
