# حكيم النوافذ — Window Mentor (v1.3.0)

<p align="center">
  <img src="assets/window-mentor-logo.jpg" alt="حكيم النوافذ — Window Mentor Logo" width="180" />
</p>

**A zero-dependency, real-time, unlimited multi-monitor window command center for Elgato Stream Deck (Windows).**

Turn any number of Stream Deck keys into a live, OBS-safe window dock across **unlimited monitors and slots** — with **Stable ("stay put") + Most-Recent (MRU)** slots per monitor, **0ms single-tap focus**, **double-tap cross-monitor throwing**, **custom bidirectional `Screen A ↔ Screen B` Throw pairs**, **long-press minimize**, **100% Maximize/Restore toggle**, **smart IDE & browser title parsing**, **Arabic-first RTL + English UI**, **live hardware button styling**, **Custom CSS Library**, and **Stream Deck 8.0 MCP support**.

> Built for developers, YouTubers, and streamers who multitask across multiple screens and can't afford `Alt+Tab` flashing private windows during OBS recordings or livestreams.

---

## Features (v1.3.0)

- **1 Unified Stream Deck Action (`Window Mentor Key`):** Drag a single action anywhere on any Stream Deck model and configure it right inside Stream Deck's native settings UI (Arabic RTL default + English toggle).
- **Unlimited Multi-Monitor & Multi-Slot SDK:**
  - Works on 1, 2, 3, 4+ monitors (`auto` left-to-right detection or explicit `\\.\DISPLAYx`).
  - Dynamic **Stable (`S1–SN`)** + **Most-Recent (`R1–RN`)** slots per monitor (up to 50 slots per screen, zero duplicates).
- **3 Gestures on Every Window Key (0ms Lag):**
  - **Single Tap:** Instant focus & restore.
  - **Double Tap (`≤ 400ms`):** Throws the window to the opposite monitor preserving its exact size (or 100% maximized state).
  - **Long Press (`≥ 550ms`):** Minimizes the window.
- **Custom Bidirectional Throw Pairs (`throw_pair`):** Throw the active window between **any two screens** (`Screen A ↔ Screen B`) keeping its exact size and position.
- **100% Maximize / Restore Toggle:** Normal Windows maximize (not F11) with a live glowing state indicator.
- **Live Visual Dashboard (`http://127.0.0.1:29055/`):**
  - **Stream Deck Page Controller** via Stream Deck 8.0 MCP (`POST /api/mcp`).
  - **Live Hardware Button Styling** (Left/Mid/Right accent colors, background, corner radius, border width, `Screen #` footer toggle).
  - **Custom CSS & Preset Library** with 5 built-in presets, named theme saving, and JSON Export/Import.
  - **1-Click Privacy Filter** (hides `1Password` by default so private windows never appear on stream).
- **Tiny Native C# Engine:** Compiles directly with Windows' built-in `.NET Framework 4.x` (`csc.exe`) into a single ~45 KB `.exe` — zero Node/Electron bloat.

---

## Quick Start

### Option A — 1-Click Install (Recommended)
1. Download `WindowMentor.streamDeckPlugin` from **[Releases](https://github.com/JadaanDev/WindowMentor/releases)**.
2. Double-click it — Elgato Stream Deck installs it automatically.
3. Click any placed **Window Mentor Key** in Stream Deck to pick its Role, Monitor, Slot Type, and Slot #.

### Option B — Build from Source
```powershell
.\build.ps1            # Compile src\*.cs, install, and restart Stream Deck
.\build.ps1 -Package   # Also create dist\WindowMentor.streamDeckPlugin
```

---

## Documentation

- [AI & Stream Deck 8.0 MCP Setup](docs/MCP_SETUP.md) & [`llms.txt`](llms.txt)
- [Architecture & Internals](docs/ARCHITECTURE.md)
- [Developer SDK & Optimization Guide](docs/SDK.md)

## Modular Architecture

```text
src/
  Program.cs         # Entry point, WebSocket lifecycle, event routing
  Models.cs          # Config, WindowInfo, SlotContext, MonitorSnapshot
  ConfigService.cs   # Hot-reload, JSON persistence, auto/dynamic monitor resolver
  Win32Native.cs     # P/Invoke declarations & Win32 constants
  WindowManager.cs   # Enumeration, focus, cross-monitor throw, maximize toggle
  TitleParser.cs     # Smart IDE/browser/app title parsing & privacy blocklist
  SlotAssigner.cs    # Dynamic N-monitor / N-slot assignment & diff refresh
  KeyRenderer.cs     # 144×144 PNG rendering, live style options & icon cache
  DashboardServer.cs # Local HTTP server (127.0.0.1:29055) + MCP proxy
ui/
  dashboard.{html,css,js}  # Page Controller, Hardware Style Studio & CSS Library
  inspector.{html,css,js}  # Native SDPI Stream Deck settings UI (Arabic/English)
```

---

## License

MIT License — see [LICENSE](LICENSE).
