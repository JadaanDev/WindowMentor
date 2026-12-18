# حكيم النوافذ — Window Mentor (v1.4.0-beta.1)

<p align="center">
  <img src="assets/window-mentor-logo.jpg" alt="حكيم النوافذ — Window Mentor Logo" width="180" />
</p>

**A zero-dependency native C# multi-monitor window command center & keyboard language switcher for Elgato Stream Deck (Windows), paired with a modern React + Tailwind v4 local dashboard.**

Turn any number of Stream Deck keys into a live, OBS-safe window dock across **unlimited monitors and slots** — with **Stable ("stay put") + Most-Recent (MRU)** slots per monitor, **0ms single-tap focus**, **double-tap cross-monitor throwing**, **custom bidirectional `Screen A ↔ Screen B` Throw pairs**, **long-press minimize**, **100% Maximize/Restore toggle**, **`my-keyboard` live keyboard language indicator & switcher**, **anti-clipping Hardware Key Studio**, **smart IDE & browser title parsing**, **Arabic-first RTL + English UI**, and **Stream Deck 8.0 MCP support**.

> Built for developers, YouTubers, and streamers who multitask across multiple screens and can't afford `Alt+Tab` flashing private windows during OBS recordings or livestreams.

---

## Features (v1.4.0-beta.1)

- **2 Native Stream Deck Actions (`Window Mentor Key` + `My Keyboard`):**
  - **Window Mentor Key:** Drag one unified action anywhere on any Stream Deck model and configure its Role, Monitor, Slot Type, Slot #, and Per-Key Accent Color right inside Stream Deck's branded Property Inspector (Arabic RTL default + English toggle).
  - **My Keyboard (`my-keyboard`):** Shows the active window's live keyboard language (`AR` / `EN` / etc. + native name + locale) and switches keyboard layouts with a single tap.
- **Unlimited Multi-Monitor & Multi-Slot SDK:**
  - Works on 1, 2, 3, 4+ monitors (`auto` left-to-right detection or explicit `\\.\DISPLAYx`).
  - Dynamic **Stable (`S1–SN`)** + **Most-Recent (`R1–RN`)** slots per monitor (up to 50 slots per screen, zero duplicates).
- **3 Gestures on Every Window Key (0ms Lag):**
  - **Single Tap:** Instant focus & restore.
  - **Double Tap (`≤ 400ms`):** Throws the window to the opposite monitor preserving its exact size (or 100% maximized state).
  - **Long Press (`≥ 550ms`):** Minimizes the window.
- **Custom Bidirectional Throw Pairs (`throw_pair`):** Throw the active window between **any two screens** (`Screen A ↔ Screen B`) keeping its exact size and position.
- **100% Maximize / Restore Toggle:** Normal Windows maximize (not F11) with a live glowing state indicator.
- **Branded Local Dashboard (`http://127.0.0.1:29055/` — React + Vite + TypeScript + Tailwind CSS v4):**
  - **Deck Layout Tab:** Visual Stream Deck Page Controller via Stream Deck 8.0 MCP (`POST /api/mcp`), color-coded keys, pre-filled inspector, per-key accent color override, and 1-click **Auto-Fill Page**.
  - **Windows & Privacy Tab:** Searchable & screen-filterable live open windows + clickable removable **Hidden Apps** chips (hides `1Password` by default for OBS privacy).
  - **Monitors & Controls Tab:** Click-to-assign visual monitor cards + smooth ms range sliders for Double-Tap and Long-Press timings.
  - **Hardware Key Studio:** Live 4-key `144×144` physical Stream Deck keycap preview with **Bezel Safe Inset (`keySafeInset`)** anti-clipping protection, border & background styles, layout modes (`Standard`, `Icon Focus`, `Compact`), font family & scale, text alignment, minimized opacity, element visibility toggles, hardware presets, and JSON Export/Import.
- **Tiny Native C# Engine:** Compiles directly with Windows' built-in `.NET Framework 4.x` (`csc.exe`) into a single lightweight `.exe` — end users need zero Node/Electron runtime installed.

---

## Quick Start

### Option A — 1-Click Install (Recommended)
1. Download `WindowMentor.streamDeckPlugin` from **[Releases (v1.3.0)](https://github.com/JadaanDev/WindowMentor/releases/latest)**.
2. Double-click it — Elgato Stream Deck installs it automatically.
3. Drag **Window Mentor Key** or **My Keyboard** onto your Stream Deck and open `http://127.0.0.1:29055/` for the full dashboard.

### Option B — Build from Source
```powershell
.\build.ps1                # Build React dashboard, compile src\*.cs, install, and restart Stream Deck
.\build.ps1 -Package       # Also create dist\WindowMentor.streamDeckPlugin
.\build.ps1 -SkipUiBuild   # Rebuild C# engine only without rebuilding dashboard/
```

---

## Documentation

- [Button Style SDK (v1)](docs/BUTTON_STYLE_SDK.md) — Custom JSON style packs & live `144×144` render API
- [AI & Stream Deck 8.0 MCP Setup](docs/MCP_SETUP.md) & [`llms.txt`](llms.txt)
- [Architecture & Internals](docs/ARCHITECTURE.md)
- [Developer SDK & Optimization Guide](docs/SDK.md)

## Modular Architecture

```text
src/
  Program.cs         # Entry point, WebSocket lifecycle, event routing
  Models.cs          # Config (incl. Hardware Key Studio fields), WindowInfo, SlotContext
  ConfigService.cs   # Hot-reload, JSON persistence, auto/dynamic monitor resolver
  Win32Native.cs     # P/Invoke declarations (Win32 windows, monitors, keyboard layouts)
  WindowManager.cs   # Enumeration, focus, cross-monitor throw, maximize toggle
  TitleParser.cs     # Smart IDE/browser/app title parsing & privacy blocklist
  SlotAssigner.cs    # Dynamic N-monitor / N-slot assignment, my-keyboard & diff refresh
  ButtonStyleSdk.cs  # Button Style SDK v1 (schema, built-in & styles/*.json profiles)
  KeyRenderer.cs     # Anti-clipping 144×144 PNG rendering, Hardware Key Studio & icon cache
  DashboardServer.cs # Local HTTP server (127.0.0.1:29055) + static UI & MCP proxy
dashboard/
  src/               # React 19 + TypeScript + Tailwind CSS v4 branded 4-tab dashboard
ui/
  dashboard/         # Built static dashboard bundle served by DashboardServer.cs
  inspector.{html,css,js}  # Branded native SDPI Stream Deck settings UI (Arabic/English)
```

---

## License

MIT License — see [LICENSE](LICENSE).
