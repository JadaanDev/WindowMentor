import type { DockConfig, KeyBgStyle, KeyBorderStyle, KeyLayout, KeyTextAlign } from "../types";

export const BUTTON_STYLE_SDK_VERSION = 1;

export interface ButtonStyleProfile {
  schemaVersion: number;
  id: string;
  name: string;
  author?: string;
  isBuiltin?: boolean;
  leftAccentHex: string;
  midAccentHex: string;
  rightAccentHex: string;
  keyboardArabicHex: string;
  keyboardOtherHex: string;
  keyBgHex: string;
  keyFocusBgHex: string;
  textHex: string;
  secondaryTextHex: string;
  keyBgStyle: KeyBgStyle;
  headerAlpha: number;
  minimizedOpacity: number;
  keySafeInset: number;
  keyRadius: number;
  keyBorderWidth: number;
  keyBorderStyle: KeyBorderStyle;
  focusGlow: boolean;
  keyLayout: KeyLayout;
  keyFontFamily: string;
  keyFontScale: number;
  keyTextAlign: KeyTextAlign;
  iconSize: number;
  uppercaseBadge: boolean;
  showAppIcon: boolean;
  showAppBadge: boolean;
  showSecondaryLine: boolean;
  showSlotTag: boolean;
  showFocusDot: boolean;
  showFooterScreen: boolean;
}

export interface StyleListResponse {
  schemaVersion: number;
  activeProfileId: string;
  profiles: ButtonStyleProfile[];
}

export interface HardwarePreviewSet {
  window_focused: string;
  window_idle: string;
  keyboard: string;
  throw: string;
}

export function configToStyleProfile(cfg: DockConfig, overrides?: Partial<ButtonStyleProfile>): ButtonStyleProfile {
  return {
    schemaVersion: BUTTON_STYLE_SDK_VERSION,
    id: cfg.styleProfileId || "window-mentor",
    name: cfg.styleProfileId || "Custom Style",
    author: "User",
    leftAccentHex: cfg.leftAccentHex || "#22D3EE",
    midAccentHex: cfg.midAccentHex || "#3B82F6",
    rightAccentHex: cfg.rightAccentHex || "#FBBF24",
    keyboardArabicHex: cfg.keyboardArabicHex || "#E11D48",
    keyboardOtherHex: cfg.keyboardOtherHex || "#22D3EE",
    keyBgHex: cfg.keyBgHex || "#11151E",
    keyFocusBgHex: cfg.keyFocusBgHex || "#182235",
    textHex: cfg.textHex || "#F5F8FC",
    secondaryTextHex: cfg.secondaryTextHex || "#A0B4CD",
    keyBgStyle: cfg.keyBgStyle || "gradient",
    headerAlpha: cfg.headerAlpha ?? 34,
    minimizedOpacity: cfg.minimizedOpacity ?? 45,
    keySafeInset: cfg.keySafeInset ?? 8,
    keyRadius: cfg.keyRadius ?? 14,
    keyBorderWidth: cfg.keyBorderWidth ?? 4,
    keyBorderStyle: cfg.keyBorderStyle || "full",
    focusGlow: cfg.focusGlow !== false,
    keyLayout: cfg.keyLayout || "standard",
    keyFontFamily: cfg.keyFontFamily || "Segoe UI",
    keyFontScale: cfg.keyFontScale ?? 100,
    keyTextAlign: cfg.keyTextAlign || "start",
    iconSize: cfg.iconSize ?? 22,
    uppercaseBadge: Boolean(cfg.uppercaseBadge),
    showAppIcon: cfg.showAppIcon !== false,
    showAppBadge: cfg.showAppBadge !== false,
    showSecondaryLine: cfg.showSecondaryLine !== false,
    showSlotTag: Boolean(cfg.showSlotTag),
    showFocusDot: cfg.showFocusDot !== false,
    showFooterScreen: cfg.showFooterScreen !== false,
    ...overrides,
  };
}

export function styleProfileToConfigPatch(p: ButtonStyleProfile): Partial<DockConfig> {
  return {
    styleProfileId: p.id,
    leftAccentHex: p.leftAccentHex,
    midAccentHex: p.midAccentHex,
    rightAccentHex: p.rightAccentHex,
    keyboardArabicHex: p.keyboardArabicHex,
    keyboardOtherHex: p.keyboardOtherHex,
    keyBgHex: p.keyBgHex,
    keyFocusBgHex: p.keyFocusBgHex,
    textHex: p.textHex,
    secondaryTextHex: p.secondaryTextHex,
    keyBgStyle: p.keyBgStyle,
    headerAlpha: p.headerAlpha,
    minimizedOpacity: p.minimizedOpacity,
    keySafeInset: p.keySafeInset,
    keyRadius: p.keyRadius,
    keyBorderWidth: p.keyBorderWidth,
    keyBorderStyle: p.keyBorderStyle,
    focusGlow: p.focusGlow,
    keyLayout: p.keyLayout,
    keyFontFamily: p.keyFontFamily,
    keyFontScale: p.keyFontScale,
    keyTextAlign: p.keyTextAlign,
    iconSize: p.iconSize,
    uppercaseBadge: p.uppercaseBadge,
    showAppIcon: p.showAppIcon,
    showAppBadge: p.showAppBadge,
    showSecondaryLine: p.showSecondaryLine,
    showSlotTag: p.showSlotTag,
    showFocusDot: p.showFocusDot,
    showFooterScreen: p.showFooterScreen,
  };
}

export async function fetchStyleProfiles(): Promise<StyleListResponse> {
  const res = await fetch("/api/styles");
  if (!res.ok) throw new Error(`HTTP ${res.status}`);
  return res.json();
}

export async function saveStyleProfile(profile: ButtonStyleProfile): Promise<{ ok: boolean; profile: ButtonStyleProfile; profiles: ButtonStyleProfile[] }> {
  const res = await fetch("/api/styles/save", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(profile),
  });
  if (!res.ok) throw new Error(`HTTP ${res.status}`);
  return res.json();
}

export async function deleteStyleProfile(id: string): Promise<{ ok: boolean; profiles: ButtonStyleProfile[] }> {
  const res = await fetch("/api/styles/delete", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ id }),
  });
  if (!res.ok) throw new Error(`HTTP ${res.status}`);
  return res.json();
}

export async function renderHardwarePreviews(profile: ButtonStyleProfile): Promise<HardwarePreviewSet> {
  const res = await fetch("/api/styles/render-preview", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(profile),
  });
  if (!res.ok) throw new Error(`HTTP ${res.status}`);
  const data = await res.json();
  return data.previews as HardwarePreviewSet;
}

export function exportStyleProfile(profile: ButtonStyleProfile) {
  const blob = new Blob([JSON.stringify(profile, null, 2)], { type: "application/json" });
  const a = document.createElement("a");
  a.href = URL.createObjectURL(blob);
  a.download = `${profile.id || "window-mentor-style"}.style.json`;
  a.click();
}
