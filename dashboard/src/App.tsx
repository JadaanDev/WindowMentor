import { useCallback, useEffect, useRef, useState } from "react";
import {
  LayoutGrid,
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
import { WindowsPrivacyTab } from "./components/WindowsPrivacyTab";
import { MonitorsControlsTab } from "./components/MonitorsControlsTab";
import { AppearanceTab } from "./components/AppearanceTab";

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
  leftAccentHex: "#22D3EE",
  midAccentHex: "#60A5FA",
  rightAccentHex: "#FBBF24",
  keyBgHex: "#14171D",
  keyRadius: 14,
  keyBorderWidth: 5,
  showFooterScreen: true,
  hiddenProcesses: [],
  hiddenTitleKeywords: [],
};

export function App() {
  const [tab, setTab] = useState<TabId>("deck");
  const [state, setState] = useState<DashboardState | null>(null);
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

  // Sync HTML dir/lang and live custom CSS
  useEffect(() => {
    document.documentElement.lang = lang;
    document.documentElement.dir = t.dir;
  }, [lang, t.dir]);

  useEffect(() => {
    const styleEl = document.getElementById("userCustomCss");
    if (styleEl) styleEl.textContent = draft.customCss || "";
  }, [draft.customCss]);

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
    { id: "windows", label: t.tabs.windows, icon: AppWindow, badge: state?.windows?.length },
    { id: "monitors", label: t.tabs.monitors, icon: Monitor, badge: state?.monitors?.length },
    { id: "appearance", label: t.tabs.appearance, icon: Palette },
  ];

  return (
    <div className="min-h-screen bg-bg pb-24 text-text">
      <div className="mx-auto max-w-6xl px-4 py-5 sm:px-6">
        {/* Header */}
        <header className="mb-5 flex flex-wrap items-center justify-between gap-4 border-b border-border pb-4">
          <div className="flex items-center gap-3">
            <div className="flex h-10 w-10 items-center justify-center rounded-xl border border-cyan/40 bg-cyan/10 font-mono text-sm font-black text-cyan">
              SD
            </div>
            <div>
              <div className="flex items-center gap-2">
                <h1 className="text-lg font-extrabold tracking-tight text-text">{t.appTitle}</h1>
                <span className="rounded-full border border-cyan/30 bg-cyan/10 px-2 py-0.5 font-mono text-[10px] font-bold text-cyan">
                  v1.2.0
                </span>
              </div>
              <p className="text-xs text-muted">{t.appSub}</p>
            </div>
          </div>

          {/* Language Switcher */}
          <div className="flex items-center gap-1.5 rounded-xl border border-border bg-card p-1">
            <Languages className="ms-1.5 h-3.5 w-3.5 text-muted" />
            {(["ar", "en"] as const).map((code) => (
              <button
                key={code}
                type="button"
                onClick={() => handleLanguageToggle(code)}
                className={`rounded-lg px-2.5 py-1 text-xs font-semibold transition ${
                  lang === code ? "bg-cyan text-bg" : "text-muted hover:text-text"
                }`}
              >
                {code === "ar" ? "العربية" : "English"}
              </button>
            ))}
          </div>
        </header>

        {/* Tab Navigation */}
        <nav className="mb-6 flex flex-wrap gap-2 rounded-2xl border border-border bg-card p-1.5">
          {navItems.map(({ id, label, icon: Icon, badge }) => {
            const active = tab === id;
            return (
              <button
                key={id}
                type="button"
                onClick={() => setTab(id)}
                className={`flex flex-1 items-center justify-center gap-2 rounded-xl px-4 py-2.5 text-xs font-bold transition sm:flex-none ${
                  active
                    ? "bg-sky-600 text-white shadow-sm"
                    : "text-muted hover:bg-surface hover:text-text"
                }`}
              >
                <Icon className="h-4 w-4" />
                <span>{label}</span>
                {typeof badge === "number" && (
                  <span
                    className={`rounded-full px-1.5 py-0.5 font-mono text-[10px] ${
                      active ? "bg-white/20 text-white" : "bg-bg text-muted"
                    }`}
                  >
                    {badge}
                  </span>
                )}
              </button>
            );
          })}
        </nav>

        {/* Active Tab Content */}
        <main>
          {tab === "deck" && <DeckLayoutTab lang={lang} config={draft} onToast={showToast} />}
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
                className="inline-flex items-center gap-1.5 rounded-xl bg-sky-600 px-4 py-1.5 text-xs font-bold text-white transition hover:bg-sky-500 disabled:opacity-50"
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
                  ? "border-red/40 bg-card/95 text-red"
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
