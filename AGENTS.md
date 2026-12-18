# AGENTS.md — Window Mentor (حكيم النوافذ)

This repository contains **Window Mentor** (`ScreenDock`), a native C# Stream Deck plugin paired with a React + Vite + TypeScript + Tailwind CSS v4 local dashboard and **Button Style SDK v1**.

## Agent Capabilities & Freedom
AI agents working in this repo or assisting a live Window Mentor user have full freedom to:

1. **Design, Preview, Save & Apply Stream Deck Button Styles (Button Style SDK v1)**
   - Inspect existing styles: `GET http://127.0.0.1:29055/api/styles`
   - Render pixel-exact `144×144` hardware previews from the C# engine: `POST http://127.0.0.1:29055/api/styles/render-preview`
   - Save reusable custom style packs (`styles/<id>.json`): `POST http://127.0.0.1:29055/api/styles/save`
   - Delete custom packs: `POST http://127.0.0.1:29055/api/styles/delete`
   - Apply any style live to physical Stream Deck keys: `POST http://127.0.0.1:29055/api/config`
   - Open or link the live auto-saving JSON SDK Editor tab: `http://127.0.0.1:29055/?view=style-sdk`
   - See `docs/BUTTON_STYLE_SDK.md` and `llms.txt` for the complete `ButtonStyleProfile` JSON schema.

2. **Manage Stream Deck Pages via Stream Deck 8.0 MCP**
   - Proxy endpoint: `POST http://127.0.0.1:29055/api/mcp` (or direct `http://127.0.0.1:29001/mcp`).
   - Supported action UUIDs: `com.mdj.screendock.key` (with `role`, `screen`, `mode`, `slot`, `customAccent`) and `com.mdj.screendock.my-keyboard`.

3. **Keep Branding Consistent**
   - Window Mentor's brand palette is locked to **Deep Obsidian** (`#090B10` / `#11151E`), **Shemagh Crimson** (`#E11D48`), and **Glowing Eyes Cyan & Cobalt Blue** (`#22D3EE` → `#3B82F6`), with the mascot logo at `assets/plugin@2x.png`.
   - Do not re-introduce arbitrary dashboard theme switchers; keep all user customization focused on **physical Stream Deck button styling** via the Button Style SDK.

4. **Build & Package**
   - Run `.\build.ps1 -Package` to build the React dashboard (`dashboard/` → `ui/dashboard/`), compile `ScreenDock.exe`, install into Elgato Stream Deck, and package `dist\WindowMentor.streamDeckPlugin`.
