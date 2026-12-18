# Button Style SDK (v1) — Window Mentor

Window Mentor v1.4 introduces a dedicated **Button Style SDK** (`src/ButtonStyleSdk.cs` + `dashboard/src/sdk/buttonStyleSdk.ts`) for authoring, previewing, and sharing hardware `144×144` Stream Deck button styles without recompiling the plugin.

---

## 1. Style Profile JSON Schema (`schemaVersion: 1`)

Drop any `*.json` file into the plugin's `styles/` directory (or save/import directly from the Dashboard **Hardware Key Studio** tab):

```json
{
  "schemaVersion": 1,
  "id": "neon-studio",
  "name": "Neon Studio",
  "author": "JadaanDev",
  "leftAccentHex": "#00F0FF",
  "midAccentHex": "#60A5FA",
  "rightAccentHex": "#F43F5E",
  "keyboardArabicHex": "#F43F5E",
  "keyboardOtherHex": "#00F0FF",
  "keyBgHex": "#090B10",
  "keyFocusBgHex": "#10192A",
  "textHex": "#F5F8FC",
  "secondaryTextHex": "#A0B4CD",
  "keyBgStyle": "radial_glow",
  "headerAlpha": 34,
  "minimizedOpacity": 45,
  "keySafeInset": 9,
  "keyRadius": 16,
  "keyBorderWidth": 4,
  "keyBorderStyle": "double_ring",
  "focusGlow": true,
  "keyLayout": "split_badge",
  "keyFontFamily": "Segoe UI",
  "keyFontScale": 100,
  "keyTextAlign": "start",
  "iconSize": 22,
  "uppercaseBadge": true,
  "showAppIcon": true,
  "showAppBadge": true,
  "showSecondaryLine": true,
  "showSlotTag": true,
  "showFocusDot": true,
  "showFooterScreen": true
}
```

### Supported Enum Values
| Field | Values |
|---|---|
| `keyBorderStyle` | `full`, `top_bar`, `bottom_bar`, `left_bar`, `focus_only`, `double_ring`, `none` |
| `keyBgStyle` | `solid`, `gradient`, `tinted`, `radial_glow` |
| `keyLayout` | `standard`, `icon_focus`, `compact`, `split_badge` |
| `keyTextAlign` | `start`, `center` |

### Anti-Clipping Hardware Safe Area
- **`keySafeInset`** (`0–16px`, default `8px`) insets the card cleanly inside physical Stream Deck keycap bezels so corners and thick borders never get cropped.
- All card backgrounds, gradients, radial glows, and header bars are clipped to the rounded rectangle path (`g.SetClip`).

---

## 2. Built-In Profiles

1. `window-mentor` — Signature Obsidian + Shemagh Crimson + Cyan/Blue
2. `icon-focus` — Large centered icon + focus-only border
3. `compact-pro` — High-density IDE/project titles + top accent bar
4. `neon-studio` — Radial glow + double ring + split header line
5. `ultra-minimal` — Bottom hairline accent + clean flat surface

---

## 3. Local HTTP REST API (`http://127.0.0.1:29055`)

| Method & Route | Description |
|---|---|
| `GET /api/styles` | Returns `{ schemaVersion, activeProfileId, profiles[] }` (built-in + `styles/*.json`). |
| `POST /api/styles/save` | Validates, normalizes, and writes a custom `ButtonStyleProfile` to `styles/<id>.json`. |
| `POST /api/styles/delete` | Deletes a custom profile `{ "id": "..." }` from `styles/`. |
| `POST /api/styles/render-preview` | Renders exact `144×144` PNG data URIs (`window_focused`, `window_idle`, `keyboard`, `throw`) using the live C# `KeyRenderer` engine. |
