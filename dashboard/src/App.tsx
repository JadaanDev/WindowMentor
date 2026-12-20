import { useCallback, useEffect, useRef, useState } from "react";
import {
  LayoutGrid,
  Globe,
  AppWindow,
  Monitor,
  Palette,
  Save,
  Undo2,
  CheckCircle2,
  AlertCircle,
  Info,
  Languages,
} from "lucide-react";
import { fetchDashboardState, saveDashboardConfig } from "./api";
import { I18N } from "./i18n";
import type { DashboardState, DockConfig, Lang, TabId, ToastMessage } from "./types";
import { DeckLayoutTab } from "./components/DeckLayoutTab";
import { BraveTab } from "./components/BraveTab";
import { WindowsPrivacyTab } from "./components/WindowsPrivacyTab";
import { MonitorsControlsTab } from "./components/MonitorsControlsTab";
import { AppearanceTab } from "./components/AppearanceTab";
import { StyleJsonEditorPage } from "./components/StyleJsonEditorPage";

const DEFAULT_CONFIG: DockConfig = {
  leftDisplay: "auto",
  middleDisplay: "auto",
  rightDisplay: "auto",
  pollIntervalMs: 300,
  longPressMinimizeMs: 550,
  doubleTapWindowMs: 400,
  showMinimized: true,
  enableDashboard: true,
  dashboardPort: 29055,
  language: "ar",
  cssPreset: "obsidian",
  customCss: "",
  styleProfileId: "window-mentor",
  leftAccentHex: "#22D3EE",
  midAccentHex: "#3B82F6",
  rightAccentHex: "#FBBF24",
  keyboardArabicHex: "#E11D48",
  keyboardOtherHex: "#22D3EE",
  keyBgHex: "#11151E",
  keyFocusBgHex: "#182235",
  textHex: "#F5F8FC",
  secondaryTextHex: "#A0B4CD",
  keyRadius: 14,
  keyBorderWidth: 4,
  keySafeInset: 8,
  keyBorderStyle: "full",
  keyBgStyle: "gradient",
  headerAlpha: 34,
  focusGlow: true,
  keyLayout: "standard",
  keyFontFamily: "Segoe UI",
  keyFontScale: 100,
  keyTextAlign: "start",
  iconSize: 22,
  uppercaseBadge: false,
  minimizedOpacity: 45,
  showAppIcon: true,
  showAppBadge: true,
  showSecondaryLine: true,
  showSlotTag: false,
  showFocusDot: true,
  showFooterScreen: true,
  hiddenProcesses: [],
  hiddenTitleKeywords: [],
};

export function App() {
  const isJsonSdkView =
    typeof window !== "undefined" &&
    (new URLSearchParams(window.location.search).get("view") === "style-sdk" ||
      window.location.hash === "#style-sdk");

  if (isJsonSdkView) {
    return <StyleJsonEditorPage />;
  }

  return <DashboardShell />;
}

function DashboardShell() {
  const [tab, setTab] = useState<TabId>(() =>
    typeof window !== "undefined" && window.location.hash === "#brave" ? "brave" : "deck"
  );
  const [braveCount, setBraveCount] = useState<number | undefined>(undefined);
  const [state, setState] = useState<DashboardState | null>(null);

  useEffect(() => {
    const onHash = () => {
      if (window.location.hash === "#brave") setTab("brave");
    };
    window.addEventListener("hashchange", onHash);
    return () => window.removeEventListener("hashchange", onHash);
  }, []);
  const [draft, setDraft] = useState<DockConfig>(DEFAULT_CONFIG);
  const [isDirty, setIsDirty] = useState(false);
  const [saving, setSaving] = useState(false);
  const [toast, setToast] = useState<ToastMessage | null>(null);
  const isDirtyRef = useRef(false);
  const initializedRef = useRef(false);

  useEffect(() => {
    isDirtyRef.current = isDirty;
  }, [isDirty]);

  const lang: Lang = draft.language === "en" ? "en" : "ar";
  const t = I18N[lang];

  useEffect(() => {
    document.documentElement.lang = lang;
    document.documentElement.dir = t.dir;
  }, [lang, t.dir]);

  const showToast = useCallback((text: string, tone: "success" | "error" | "info" = "success") => {
    const id = Date.now();
    setToast({ id, text, tone });
    setTimeout(() => {
      setToast((curr) => (curr?.id === id ? null : curr));
    }, 2800);
  }, []);

  const refreshState = useCallback(async (forceSyncDraft = false) => {
    try {
      const data = await fetchDashboardState();
      setState(data);
      if (data.config && (!initializedRef.current || forceSyncDraft || !isDirtyRef.current)) {
        initializedRef.current = true;
        setDraft({ ...DEFAULT_CONFIG, ...data.config });
        if (forceSyncDraft) setIsDirty(false);
      }
    } catch {
      // Backend might be restarting; keep last known state
    }
  }, []);

  useEffect(() => {
    refreshState(true);
    const timer = setInterval(() => refreshState(false), 2500);
    return () => clearInterval(timer);
  }, [refreshState]);

  const updateDraft = useCallback((patch: Partial<DockConfig>) => {
    setDraft((prev) => ({ ...prev, ...patch }));
    setIsDirty(true);
  }, []);

  const handleLanguageToggle = async (nextLang: Lang) => {
    const nextConfig: DockConfig = { ...draft, language: nextLang };
    setDraft(nextConfig);
    try {
      await saveDashboardConfig(nextConfig);
      if (!isDirty) {
        setState((prev) => (prev ? { ...prev, config: nextConfig } : prev));
      }
      showToast(I18N[nextLang].saved, "success");
    } catch {
      showToast(I18N[nextLang].errorSave, "error");
    }
  };

  const handleSave = async () => {
    setSaving(true);
    try {
      await saveDashboardConfig(draft);
      setIsDirty(false);
      await refreshState(true);
      showToast(t.saved, "success");
    } catch {
      showToast(t.errorSave, "error");
    } finally {
      setSaving(false);
    }
  };

  const handleDiscard = () => {
    if (state?.config) {
      setDraft({ ...DEFAULT_CONFIG, ...state.config });
    }
    setIsDirty(false);
  };

  const navItems: Array<{ id: TabId; label: string; icon: typeof LayoutGrid; badge?: number }> = [
    { id: "deck", label: t.tabs.deck, icon: LayoutGrid },
    { id: "brave", label: t.tabs.brave, icon: Globe, badge: braveCount },
    { id: "windows", label: t.tabs.windows, icon: AppWindow, badge: state?.windows?.length },
    { id: "monitors", label: t.tabs.monitors, icon: Monitor, badge: state?.monitors?.length },
    { id: "appearance", label: t.tabs.appearance, icon: Palette },
  ];

  return (
    <div className="min-h-screen pb-24 text-text">
      {/* Signature Window Mentor Brand Top Accent Line (Shemagh Crimson → Glowing Eyes Cyan/Blue) */}
      <div className="h-1 w-full bg-gradient-to-r from-crimson via-cyan to-blue" />

      <div className="mx-auto max-w-6xl px-4 py-5 sm:px-6">
        {/* Branded Header */}
        <header className="mb-5 flex flex-wrap items-center justify-between gap-4 border-b border-border pb-4">
          <div className="flex items-center gap-3.5">
            <div className="relative h-12 w-12 shrink-0 overflow-hidden rounded-2xl border border-white/10 bg-bg shadow-[0_0_20px_rgba(34,211,238,0.18)]">
              <img src="./logo.png" alt="Window Mentor" className="h-full w-full object-cover" />
            </div>
            <div>
              <div className="flex items-center gap-2">
                <h1 className="text-lg font-extrabold tracking-tight text-text">{t.appTitle}</h1>
                <span className="rounded-full border border-crimson/40 bg-crimson/15 px-2 py-0.5 font-mono text-[10px] font-bold text-rose-300">
                  v2.0.0
                </span>
              </div>
              <p className="text-xs text-muted">{t.appSub}</p>
            </div>
          </div>

          <div className="flex items-center gap-1.5 rounded-xl border border-border bg-card p-1">
            <Languages className="ms-1.5 h-3.5 w-3.5 text-muted" />
            {(["ar", "en"] as const).map((code) => (
              <button
                key={code}
                type="button"
                onClick={() => handleLanguageToggle(code)}
                className={`rounded-lg px-2.5 py-1 text-xs font-semibold transition ${
                  lang === code
                    ? "bg-gradient-to-r from-cyan to-blue text-bg"
                    : "text-muted hover:text-text"
                }`}
              >
                {code === "ar" ? "العربية" : "English"}
              </button>
            ))}
          </div>
        </header>

        {/* Tab Navigation */}
        <nav className="mb-6 flex flex-wrap gap-2 rounded-2xl border border-border bg-card/90 p-1.5 backdrop-blur-sm">
          {navItems.map(({ id, label, icon: Icon, badge }) => {
            const active = tab === id;
            return (
              <button
                key={id}
                type="button"
                onClick={() => setTab(id)}
                className={`flex flex-1 items-center justify-center gap-2 rounded-xl px-4 py-2.5 text-xs font-bold transition sm:flex-none ${
                  active
                    ? "bg-gradient-to-r from-cyan to-blue text-bg shadow-sm"
                    : "text-muted hover:bg-surface hover:text-text"
                }`}
              >
                <Icon className="h-4 w-4" />
                <span>{label}</span>
                {typeof badge === "number" && (
                  <span
                    className={`rounded-full px-1.5 py-0.5 font-mono text-[10px] ${
                      active ? "bg-bg/25 text-bg" : "bg-bg text-muted"
                    }`}
                  >
                    {badge}
                  </span>
                )}
              </button>
            );
          })}
        </nav>

        <main>
          {tab === "deck" && <DeckLayoutTab lang={lang} config={draft} onToast={showToast} />}
          {tab === "brave" && (
            <BraveTab
              lang={lang}
              onToast={showToast}
              onTabCountChange={(count) => setBraveCount(count)}
            />
          )}
          {tab === "windows" && (
            <WindowsPrivacyTab
              lang={lang}
              windows={state?.windows || []}
              resolved={state?.resolved || {}}
              config={draft}
              onUpdateConfig={updateDraft}
              onRefreshState={() => refreshState(false)}
              onToast={showToast}
            />
          )}
          {tab === "monitors" && (
            <MonitorsControlsTab
              lang={lang}
              monitors={state?.monitors || []}
              resolved={state?.resolved || {}}
              config={draft}
              onUpdateConfig={updateDraft}
            />
          )}
          {tab === "appearance" && (
            <AppearanceTab lang={lang} config={draft} onUpdateConfig={updateDraft} onToast={showToast} />
          )}
        </main>
      </div>

      {/* Sticky Unsaved Changes Bar */}
      {isDirty && (
        <div className="fixed inset-x-0 bottom-4 z-40 mx-auto max-w-xl px-4">
          <div className="flex items-center justify-between gap-3 rounded-2xl border border-cyan/40 bg-card/95 px-4 py-3 shadow-2xl backdrop-blur-md">
            <span className="text-xs font-semibold text-text">{t.unsavedTitle}</span>
            <div className="flex items-center gap-2">
              <button
                type="button"
                onClick={handleDiscard}
                disabled={saving}
                className="inline-flex items-center gap-1 rounded-xl border border-border bg-surface px-3 py-1.5 text-xs font-semibold text-muted transition hover:text-text disabled:opacity-50"
              >
                <Undo2 className="h-3.5 w-3.5" />
                {t.discard}
              </button>
              <button
                type="button"
                onClick={handleSave}
                disabled={saving}
                className="inline-flex items-center gap-1.5 rounded-xl bg-gradient-to-r from-cyan to-blue px-4 py-1.5 text-xs font-bold text-bg transition hover:brightness-110 disabled:opacity-50"
              >
                <Save className="h-3.5 w-3.5" />
                {t.saveAll}
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Floating Toast */}
      {toast && (
        <div className="fixed bottom-20 left-1/2 z-50 -translate-x-1/2">
          <div
            className={`inline-flex items-center gap-2 rounded-full border px-4 py-2 text-xs font-bold shadow-xl backdrop-blur-md ${
              toast.tone === "success"
                ? "border-green/40 bg-card/95 text-green"
                : toast.tone === "error"
                  ? "border-crimson/40 bg-card/95 text-rose-300"
                  : "border-cyan/40 bg-card/95 text-cyan"
            }`}
          >
            {toast.tone === "success" && <CheckCircle2 className="h-4 w-4" />}
            {toast.tone === "error" && <AlertCircle className="h-4 w-4" />}
            {toast.tone === "info" && <Info className="h-4 w-4" />}
            <span>{toast.text}</span>
          </div>
        </div>
      )}
    </div>
  );
}

export default App;
