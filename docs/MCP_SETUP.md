# AI & Stream Deck 8.0 MCP Setup Guide

**ScreenDock** is built to work seamlessly with **Elgato Stream Deck 8.0's built-in MCP server** and any MCP-compatible AI assistant (**Antigravity**, **Claude Desktop**, **ChatGPT**, **Cursor**, **Windsurf**, **Gemini CLI**).

Instead of dragging 15 buttons onto your Stream Deck one by one, your AI assistant can inspect your Stream Deck model, detect your monitors, place the exact layout for your hardware, and configure your OBS privacy blocklist in one prompt.

---

## 1. Enable MCP in Stream Deck 8.0

1. Open the **Stream Deck** app (`v8.0+`).
2. Go to **Preferences → AI**.
3. Click **Set Up** next to your AI client (or turn on **HTTP** for `http://127.0.0.1:29001/mcp`).

---

## 2. Copy-Paste Prompt for Your AI Assistant

Once ScreenDock is installed and Stream Deck is running, paste this into your AI assistant:

> **Prompt (Layout + Styling):**
> *"Read `llms.txt`, connect to my Stream Deck MCP (`http://127.0.0.1:29001/mcp`), and check `http://127.0.0.1:29055/api/state`. Arrange Window Mentor keys (`com.mdj.screendock.key` + `com.mdj.screendock.my-keyboard`) cleanly on my active page, make sure `1Password` and `Discord` are hidden, and create a sleek high-contrast button style pack via `POST /api/styles/save`."*

---

## 3. Recommended Layouts by Hardware

| Stream Deck Model | Grid | Suggested ScreenDock Layout |
|---|---|---|
| **Stream Deck Mini** | 3 × 2 (6 keys) | 2 Left (`S1, R1`) + 2 Middle (`S1, R1`) + `maximize.toggle` + `throw.mid.right` |
| **Stream Deck MK.2 / Classic** | 5 × 3 (15 keys) | 3 Left (`S1, S2, R1`) + 3 Middle (`S1, S2, R1`) + `maximize.toggle` + `throw.mid.right` + `throw.left.right` |
| **Stream Deck XL** | 8 × 4 (32 keys) | Full 6 Left + 6 Middle (`S1–S3, R1–R3`) + both Throw keys + `maximize.toggle` |
| **Stream Deck Mobile** | 6 × 8 (48 keys) | Full 15-key right-hand command block alongside your OBS / Audio controls |

---

## 4. Local JSON API for Custom Agents & Scripts

When `enableDashboard` is `true` (default), ScreenDock exposes a local-only HTTP API at `http://127.0.0.1:29055`:

| Endpoint | Method | Purpose |
|---|---|---|
| `/api/state` | `GET` | Current config, connected monitors, resolved Left/Mid/Right, and live candidate windows |
| `/api/monitors` | `GET` | Connected monitors sorted left-to-right + resolved role mapping |
| `/api/config` | `POST` | Update and hot-reload `config.json` |
| `/api/privacy/toggle` | `POST` | Toggle a process name in `hiddenProcesses` (`{"process": "WhatsApp"}`) |
| `/api/focus` | `POST` | Focus a window by HWND (`{"hwnd": 123456}`) |
| `/api/styles` | `GET` | List all Button Style SDK v1 profiles (built-in + `styles/*.json`) |
| `/api/styles/save` | `POST` | Validate & save a custom `ButtonStyleProfile` to `styles/<id>.json` |
| `/api/styles/delete` | `POST` | Delete a custom profile (`{"id": "my-style"}`) |
| `/api/styles/render-preview` | `POST` | Render exact `144×144` PNG previews (`window_focused`, `window_idle`, `keyboard`, `throw`) |

You can also open the standalone auto-saving JSON SDK Editor directly in a browser tab at `http://127.0.0.1:29055/?view=style-sdk`.
