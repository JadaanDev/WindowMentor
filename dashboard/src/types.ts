export type Lang = "ar" | "en";
export type TabId = "deck" | "windows" | "monitors" | "appearance";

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
  leftAccentHex: string;
  midAccentHex: string;
  rightAccentHex: string;
  keyBgHex: string;
  keyRadius: number;
  keyBorderWidth: number;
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

export type KeyRole = "slot" | "throw_mid_right" | "throw_left_right" | "maximize";
export type KeyScreen = "left" | "mid";
export type KeyMode = "stable" | "recent";

export interface KeySettings {
  role?: KeyRole;
  screen?: KeyScreen;
  mode?: KeyMode;
  slot?: number;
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
