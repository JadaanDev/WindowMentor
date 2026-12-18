---
name: window-mentor-style-sdk
description: Design, preview, save, and apply custom 144x144 Elgato Stream Deck hardware button styles and layouts using the Window Mentor Button Style SDK v1 and local REST API.
---

# Window Mentor — Button Style SDK Skill

Use this skill whenever the user asks to customize, theme, generate, fix, or share their physical Stream Deck button styles, or automate Window Mentor layouts (`com.mdj.screendock.key` and `com.mdj.screendock.my-keyboard`).

## Quick Reference
- **Live Local Server:** `http://127.0.0.1:29055`
- **Live Auto-Save JSON SDK Editor Tab:** `http://127.0.0.1:29055/?view=style-sdk`
- **Full Schema Docs:** `docs/BUTTON_STYLE_SDK.md` and `llms.txt`

## Workflow
1. **Inspect current state & profiles**
   - `GET http://127.0.0.1:29055/api/state` (current `config`, `monitors`, `windows`)
   - `GET http://127.0.0.1:29055/api/styles` (built-in + user `styles/*.json` profiles)
2. **Design a `ButtonStyleProfile` (`schemaVersion: 1`)**
   - Always set `keySafeInset` to `7–10` (default `8`) so physical Stream Deck bezels never clip corners.
   - Choose `keyBorderStyle` (`full | top_bar | bottom_bar | left_bar | focus_only | double_ring | none`), `keyBgStyle` (`solid | gradient | tinted | radial_glow`), and `keyLayout` (`standard | icon_focus | compact | split_badge`).
   - Customize `leftAccentHex`, `midAccentHex`, `rightAccentHex`, `keyboardArabicHex`, `keyboardOtherHex`, `keyBgHex`, `keyFocusBgHex`, `textHex`, `secondaryTextHex`, `headerAlpha`, `iconSize`, `keyFontFamily`, `keyFontScale`, `focusGlow`, `uppercaseBadge`, and element toggles.
3. **Render & Verify**
   - Call `POST http://127.0.0.1:29055/api/styles/render-preview` with the JSON profile to confirm the C# `KeyRenderer` renders clean `144×144` PNGs (`window_focused`, `window_idle`, `keyboard`, `throw`).
4. **Save & Apply Live**
   - Save reusable pack: `POST http://127.0.0.1:29055/api/styles/save` (writes `styles/<id>.json`).
   - Apply immediately to physical keys: merge the profile fields + `styleProfileId` into the existing `config` from `/api/state` and `POST http://127.0.0.1:29055/api/config`.
5. **Hand Off for Live Tweaking**
   - Give the user `http://127.0.0.1:29055/?view=style-sdk` if they want to edit the raw SDK JSON with instant live preview and auto-save.
