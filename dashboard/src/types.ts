export type Lang = "ar" | "en";
export type TabId = "deck" | "windows" | "monitors" | "appearance";

export type KeyBorderStyle = "full" | "top_bar" | "bottom_bar" | "left_bar" | "focus_only" | "double_ring" | "none";
export type KeyBgStyle = "solid" | "gradient" | "tinted" | "radial_glow";
export type KeyLayout = "standard" | "icon_focus" | "compact" | "split_badge";
export type KeyTextAlign = "start" | "center";

export interface DockConfig {
  leftDisplay: string;
  middleDisplay: string;
  rightDisplay: string;
  pollIntervalMs: number;
  longPressMinimizeMs: number;
  doubleTapWindowMs: number;
  showMinimized: boolean;
  enableDashboard: boolean;
  dashboardPort: number;
  language: Lang;
  cssPreset: string;
  customCss: string;
  styleProfileId: string;
  leftAccentHex: string;
  midAccentHex: string;
  rightAccentHex: string;
  keyboardArabicHex: string;
  keyboardOtherHex: string;
  keyBgHex: string;
  keyFocusBgHex: string;
  textHex: string;
  secondaryTextHex: string;
  keyRadius: number;
  keyBorderWidth: number;
  keySafeInset: number;
  keyBorderStyle: KeyBorderStyle;
  keyBgStyle: KeyBgStyle;
  headerAlpha: number;
  focusGlow: boolean;
  keyLayout: KeyLayout;
  keyFontFamily: string;
  keyFontScale: number;
  keyTextAlign: KeyTextAlign;
  iconSize: number;
  uppercaseBadge: boolean;
  minimizedOpacity: number;
  showAppIcon: boolean;
  showAppBadge: boolean;
  showSecondaryLine: boolean;
  showSlotTag: boolean;
  showFocusDot: boolean;
  showFooterScreen: boolean;
  hiddenProcesses: string[];
  hiddenTitleKeywords: string[];
}

export interface MonitorSnapshot {
  deviceName: string;
  left: number;
  top: number;
  width: number;
  height: number;
  isPrimary: boolean;
}

export interface WindowItem {
  hwnd: number;
  process: string;
  badge: string;
  title: string;
  primary: string;
  secondary: string;
  display: string;
  minimized: boolean;
  focused: boolean;
}

export interface ResolvedMonitors {
  left?: string;
  mid?: string;
  right?: string;
}

export interface DashboardState {
  config: DockConfig;
  monitors: MonitorSnapshot[];
  resolved: ResolvedMonitors;
  windows: WindowItem[];
}

export interface McpDevice {
  id: string;
  name: string;
  button_layout: {
    columns: number;
    rows: number;
  };
}

export interface McpProfile {
  id: string;
  name: string;
}

export interface McpLayer {
  id: string;
  name?: string;
  page_index: number;
  is_folder?: boolean;
  is_pinned?: boolean;
  is_visible?: boolean;
}

export type KeyRole = "slot" | "throw_mid_right" | "throw_left_right" | "maximize" | "my-keyboard";
export type KeyScreen = "left" | "mid";
export type KeyMode = "stable" | "recent";

export interface KeySettings {
  role?: KeyRole;
  screen?: KeyScreen;
  mode?: KeyMode;
  slot?: number;
  customAccent?: string;
}

export interface McpAction {
  id: string;
  col: number;
  row: number;
  plugin_id?: string;
  type_name?: string;
  title?: string;
  settings?: KeySettings;
}

export interface ToastMessage {
  id: number;
  text: string;
  tone: "success" | "error" | "info";
}
