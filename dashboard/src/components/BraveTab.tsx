import { useCallback, useEffect, useState } from "react";
import {
  Globe,
  Wifi,
  WifiOff,
  Copy,
  RefreshCw,
  Volume2,
  VolumeX,
  Pin,
  X,
  ShieldAlert,
  ShieldCheck,
  Search,
  Plus,
  Trash2,
  ExternalLink,
  Layers,
  Undo2,
  Play,
} from "lucide-react";
import {
  fetchBraveState,
  rotateBraveToken,
  saveBraveSettings,
  saveBraveWorkspaces,
  sendBraveCommand,
} from "../api";
import type { BraveSettings, BraveState, BraveWorkspace, Lang } from "../types";

interface Props {
  lang: Lang;
  onToast: (text: string, tone?: "success" | "error" | "info") => void;
  onTabCountChange?: (count: number, connected: boolean) => void;
}

const COPY = {
  ar: {
    title: "جسر متصفح Brave — Window Mentor Extension",
    sub: "تحكم فوري بالتبويبات والصوت ومساحات العمل ودرع خصوصية OBS عبر WebSocket محلي (<50ms).",
    connected: "متصل عبر WebSocket",
    offline: "بانتظار الإضافة",
    copyToken: "نسخ الرمز",
    rotateToken: "توليد رمز جديد",
    copied: "تم نسخ رمز الاقتران",
    installExt: "مستودع الإضافة الرسمية على GitHub",
    muteAll: "كتم كل التبويبات",
    unmuteAll: "إلغاء الكتم",
    panicHide: "إخفاء المواقع الحساسة (OBS)",
    reopenTab: "استعادة آخر تبويب مغلق",
    searchPlaceholder: "ابحث بعنوان التبويب أو الموقع...",
    filterAll: "الكل",
    filterAudible: "صوت نشط",
    filterPinned: "المثبّتة",
    noTabs: "لا توجد تبويبات متزامنة بعد. ثبّت إضافة Window Mentor Extension على Brave وستظهر فوراً.",
    focus: "فتح",
    hideDomain: "إخفاء الموقع",
    displayPrivacyTitle: "إعدادات العرض والخصوصية (متزامنة مع نافذة الإضافة)",
    faviconMode: "أيقونات المواقع على أزرار Stream Deck",
    favReal: "الأيقونات الحقيقية (افتراضي)",
    favMonogram: "شارة الحروف (Monogram)",
    favText: "نص فقط (بدون أيقونة)",
    incognitoMode: "خصوصية نوافذ التصفح الخفي (Incognito)",
    incHide: "إخفاء كامل (افتراضي)",
    incMask: "إخفاء العنوان فقط (Private Tab)",
    incShow: "عرض طبيعي",
    hideIncAudio: "إخفاء مؤشر صوت التصفح الخفي",
    blockIncCmds: "منع أوامر Stream Deck على التصفح الخفي",
    obsSafe: "وضع أمان التسجيل (OBS Safe Mode)",
    hiddenDomains: "النطاقات المخفية (حماية OBS)",
    addDomainPh: "مثال: mail.google.com أو web.whatsapp.com",
    add: "إضافة",
    workspacesTitle: "منشئ مساحات العمل (Brave Workspaces)",
    wsNamePh: "اسم مساحة العمل (مثال: تجهيز البث)",
    wsUrlsPh: "رابط في كل سطر (https://studio.youtube.com ...)",
    saveFromOpen: "حفظ التبويبات المفتوحة كمساحة عمل",
    createWs: "إنشاء مساحة عمل",
    launchWs: "تشغيل",
    saved: "تم الحفظ والمزامنة مع الإضافة",
    cmdSent: "تم تنفيذ الأمر",
    extOfflineErr: "الإضافة غير متصلة حالياً",
  },
  en: {
    title: "Brave Browser Bridge — Window Mentor Extension",
    sub: "Sub-50ms local WebSocket control for tabs, audio, Tab Groups, Workspaces & OBS Privacy Shield.",
    connected: "WebSocket Connected",
    offline: "Waiting for Extension",
    copyToken: "Copy Token",
    rotateToken: "Rotate Token",
    copied: "Pairing token copied",
    installExt: "Official Extension Repo on GitHub",
    muteAll: "Mute All Tabs",
    unmuteAll: "Unmute All",
    panicHide: "OBS Panic Hide",
    reopenTab: "Reopen Closed Tab",
    searchPlaceholder: "Search tab title or domain...",
    filterAll: "All",
    filterAudible: "Audible",
    filterPinned: "Pinned",
    noTabs: "No synced Brave tabs yet. Load Window Mentor Extension in Brave and tabs will appear instantly.",
    focus: "Focus",
    hideDomain: "Hide Domain",
    displayPrivacyTitle: "Display & Privacy Settings (Synced with Extension Popup)",
    faviconMode: "Stream Deck Key Favicons",
    favReal: "Real Favicons (Default)",
    favMonogram: "Domain Monograms",
    favText: "Minimal Text Only",
    incognitoMode: "Incognito / Private Windows Policy",
    incHide: "Hide Completely (Default)",
    incMask: "Mask as Private Tab",
    incShow: "Show Normally",
    hideIncAudio: "Hide Incognito Audio Indicator",
    blockIncCmds: "Block Stream Deck Commands on Private Windows",
    obsSafe: "OBS Recording Safe Mode",
    hiddenDomains: "Hidden Domains (OBS Shield)",
    addDomainPh: "e.g. mail.google.com or web.whatsapp.com",
    add: "Add",
    workspacesTitle: "Workspace Builder (1-Tap brave_workspace Keys)",
    wsNamePh: "Workspace name (e.g. Stream Prep)",
    wsUrlsPh: "One URL per line (https://studio.youtube.com ...)",
    saveFromOpen: "Snapshot Open Tabs as Workspace",
    createWs: "Create Workspace",
    launchWs: "Launch",
    saved: "Saved & synced with extension",
    cmdSent: "Command executed",
    extOfflineErr: "Brave Extension is offline",
  },
};

export function BraveTab({ lang, onToast, onTabCountChange }: Props) {
  const t = COPY[lang];
  const [state, setState] = useState<BraveState | null>(null);
  const [query, setQuery] = useState("");
  const [filter, setFilter] = useState<"all" | "audible" | "pinned">("all");
  const [newDomain, setNewDomain] = useState("");
  const [wsName, setWsName] = useState("");
  const [wsUrls, setWsUrls] = useState("");

  const refresh = useCallback(async () => {
    try {
      const data = await fetchBraveState();
      setState(data);
      onTabCountChange?.(data.tabs?.length || 0, Boolean(data.connected));
    } catch {
      // ignore transient error
    }
  }, [onTabCountChange]);

  useEffect(() => {
    refresh();
    const id = setInterval(refresh, 1500);
    return () => clearInterval(id);
  }, [refresh]);

  const runCmd = async (action: string, payload: Record<string, unknown> = {}) => {
    const res = await sendBraveCommand(action, payload);
    if (res.ok) {
      onToast(t.cmdSent, "success");
      setTimeout(refresh, 250);
    } else {
      onToast(t.extOfflineErr, "error");
    }
  };

  const updateSettings = async (patch: Partial<BraveSettings>) => {
    const res = await saveBraveSettings(patch);
    if (res.ok) {
      if (res.state) setState(res.state);
      onToast(t.saved, "success");
    }
  };

  const handleAddDomain = async () => {
    const clean = newDomain.trim().toLowerCase();
    if (!clean || !state) return;
    const list = Array.from(new Set([...(state.settings.hiddenDomains || []), clean]));
    setNewDomain("");
    await updateSettings({ hiddenDomains: list });
  };

  const handleRemoveDomain = async (domain: string) => {
    if (!state) return;
    const list = (state.settings.hiddenDomains || []).filter((d) => d !== domain);
    await updateSettings({ hiddenDomains: list });
  };

  const handleSaveWorkspace = async (urlsOverride?: string[]) => {
    if (!state) return;
    const urls =
      urlsOverride ||
      wsUrls
        .split(/\r?\n/)
        .map((u) => u.trim())
        .filter((u) => u.startsWith("http://") || u.startsWith("https://"));
    if (!urls.length) return;
    const name = wsName.trim() || `Workspace ${(state.workspaces?.length || 0) + 1}`;
    const next: BraveWorkspace[] = [
      ...(state.workspaces || []),
      { id: "ws-" + Date.now().toString(36), name, accentHex: "#22D3EE", urls },
    ];
    const res = await saveBraveWorkspaces(next);
    if (res.ok) {
      setWsName("");
      setWsUrls("");
      onToast(t.saved, "success");
      refresh();
    }
  };

  const handleDeleteWorkspace = async (id: string) => {
    if (!state) return;
    const next = (state.workspaces || []).filter((w) => w.id !== id);
    await saveBraveWorkspaces(next);
    onToast(t.saved, "info");
    refresh();
  };

  const tabs = (state?.tabs || []).filter((tab) => {
    if (filter === "audible" && !tab.audible) return false;
    if (filter === "pinned" && !tab.pinned) return false;
    if (!query.trim()) return true;
    const q = query.trim().toLowerCase();
    return (tab.title || "").toLowerCase().includes(q) || (tab.domain || "").toLowerCase().includes(q);
  });

  const s = state?.settings;

  return (
    <div className="space-y-5">
      {/* Hero Connection & Pairing Card */}
      <section className="rounded-2xl border border-border bg-card p-5">
        <div className="flex flex-wrap items-start justify-between gap-4">
          <div className="flex items-start gap-3">
            <div className="flex h-11 w-11 items-center justify-center rounded-xl border border-cyan/30 bg-cyan/10 text-cyan">
              <Globe className="h-5 w-5" />
            </div>
            <div>
              <div className="flex flex-wrap items-center gap-2">
                <h2 className="text-base font-extrabold text-text">{t.title}</h2>
                <span
                  className={`inline-flex items-center gap-1.5 rounded-full border px-2.5 py-0.5 text-[11px] font-bold ${
                    state?.connected
                      ? "border-green/40 bg-green/10 text-green"
                      : "border-crimson/40 bg-crimson/10 text-rose-300"
                  }`}
                >
                  {state?.connected ? <Wifi className="h-3 w-3" /> : <WifiOff className="h-3 w-3" />}
                  {state?.connected
                    ? `${t.connected}${state.latencyMs ? ` (${state.latencyMs}ms)` : ""}`
                    : t.offline}
                </span>
              </div>
              <p className="mt-1 text-xs text-muted">{t.sub}</p>
            </div>
          </div>

          <a
            href="https://github.com/JadaanDev/Window-Mentor-Extension"
            target="_blank"
            rel="noopener noreferrer"
            className="inline-flex items-center gap-1.5 rounded-xl border border-border bg-surface px-3 py-2 text-xs font-bold text-cyan transition hover:border-cyan"
          >
            <ExternalLink className="h-3.5 w-3.5" />
            {t.installExt}
          </a>
        </div>

        {/* Pairing Token & Quick Global Actions */}
        <div className="mt-4 flex flex-wrap items-center justify-between gap-3 border-t border-border pt-4">
          <div className="flex flex-wrap items-center gap-2">
            <code className="rounded-lg border border-border bg-bg px-2.5 py-1.5 font-mono text-[11px] text-cyan">
              {state?.wsUrl || "ws://127.0.0.1:29055/ws/brave"}
            </code>
            <code className="rounded-lg border border-border bg-bg px-2.5 py-1.5 font-mono text-[11px] text-muted">
              Token: {state?.token ? state.token.slice(0, 8) + "••••••••" : "..."}
            </code>
            <button
              type="button"
              onClick={() => {
                if (state?.token) {
                  navigator.clipboard.writeText(state.token);
                  onToast(t.copied, "success");
                }
              }}
              className="inline-flex items-center gap-1 rounded-lg border border-border bg-surface px-2.5 py-1.5 text-[11px] font-bold text-text hover:border-cyan"
            >
              <Copy className="h-3 w-3" /> {t.copyToken}
            </button>
            <button
              type="button"
              onClick={async () => {
                await rotateBraveToken();
                refresh();
                onToast(t.saved, "info");
              }}
              className="inline-flex items-center gap-1 rounded-lg border border-border bg-surface px-2.5 py-1.5 text-[11px] font-bold text-muted hover:text-text"
            >
              <RefreshCw className="h-3 w-3" /> {t.rotateToken}
            </button>
          </div>

          <div className="flex flex-wrap items-center gap-2">
            <button
              type="button"
              onClick={() => runCmd("mute_all")}
              className="inline-flex items-center gap-1.5 rounded-xl border border-border bg-surface px-3 py-1.5 text-xs font-bold text-text hover:border-cyan"
            >
              <VolumeX className="h-3.5 w-3.5 text-rose-400" /> {t.muteAll}
            </button>
            <button
              type="button"
              onClick={() => runCmd("unmute_all")}
              className="inline-flex items-center gap-1.5 rounded-xl border border-border bg-surface px-3 py-1.5 text-xs font-bold text-text hover:border-cyan"
            >
              <Volume2 className="h-3.5 w-3.5 text-green" /> {t.unmuteAll}
            </button>
            <button
              type="button"
              onClick={() => runCmd("reopen_closed")}
              className="inline-flex items-center gap-1.5 rounded-xl border border-border bg-surface px-3 py-1.5 text-xs font-bold text-text hover:border-cyan"
            >
              <Undo2 className="h-3.5 w-3.5 text-cyan" /> {t.reopenTab}
            </button>
            <button
              type="button"
              onClick={() => runCmd("panic_hide")}
              className={`inline-flex items-center gap-1.5 rounded-xl border px-3 py-1.5 text-xs font-bold transition ${
                state?.sensitiveExposed
                  ? "border-crimson bg-crimson/20 text-rose-200 animate-pulse"
                  : "border-green/40 bg-green/10 text-green hover:bg-green/20"
              }`}
            >
              {state?.sensitiveExposed ? <ShieldAlert className="h-3.5 w-3.5" /> : <ShieldCheck className="h-3.5 w-3.5" />}
              {t.panicHide}
            </button>
          </div>
        </div>
      </section>

      <div className="grid grid-cols-1 gap-5 lg:grid-cols-12">
        {/* Live Tabs Manager */}
        <section className="rounded-2xl border border-border bg-card p-5 lg:col-span-7">
          <div className="mb-3 flex flex-wrap items-center justify-between gap-2">
            <div className="relative flex-1 min-w-[200px]">
              <Search className="pointer-events-none absolute start-3 top-2.5 h-3.5 w-3.5 text-muted" />
              <input
                type="text"
                value={query}
                onChange={(e) => setQuery(e.target.value)}
                placeholder={t.searchPlaceholder}
                className="w-full rounded-xl border border-border bg-bg py-2 pe-3 ps-8 text-xs text-text outline-none focus:border-cyan"
              />
            </div>
            <div className="flex gap-1 rounded-xl border border-border bg-bg p-1">
              {(["all", "audible", "pinned"] as const).map((f) => (
                <button
                  key={f}
                  type="button"
                  onClick={() => setFilter(f)}
                  className={`rounded-lg px-2.5 py-1 text-[11px] font-bold transition ${
                    filter === f ? "bg-cyan text-bg" : "text-muted hover:text-text"
                  }`}
                >
                  {f === "all" ? t.filterAll : f === "audible" ? t.filterAudible : t.filterPinned}
                </button>
              ))}
            </div>
          </div>

          <div className="max-h-[460px] space-y-2 overflow-y-auto pe-1">
            {tabs.length === 0 ? (
              <div className="rounded-xl border border-dashed border-border bg-bg/50 p-8 text-center text-xs text-muted">
                {t.noTabs}
              </div>
            ) : (
              tabs.map((tab) => (
                <div
                  key={tab.id}
                  className={`flex items-center justify-between gap-3 rounded-xl border p-2.5 transition ${
                    tab.active
                      ? "border-cyan/50 bg-surface"
                      : "border-border bg-bg/60 hover:border-white/15"
                  }`}
                >
                  <div className="flex min-w-0 items-center gap-2.5">
                    {tab.favIconDataUrl ? (
                      <img src={tab.favIconDataUrl} alt="" className="h-5 w-5 shrink-0 rounded" />
                    ) : (
                      <div className="flex h-5 w-5 shrink-0 items-center justify-center rounded bg-surface text-[10px] font-bold text-cyan">
                        {(tab.domain || "B").slice(0, 1).toUpperCase()}
                      </div>
                    )}
                    <div className="min-w-0">
                      <div className="truncate text-xs font-bold text-text">{tab.title}</div>
                      <div className="flex items-center gap-2 text-[10.5px] text-muted">
                        <span className="truncate">{tab.domain}</span>
                        {tab.audible && <span className="font-bold text-green">● AUDIO</span>}
                        {tab.muted && <span className="font-bold text-rose-400">MUTED</span>}
                        {tab.pinned && <span className="font-bold text-amber-400">PINNED</span>}
                      </div>
                    </div>
                  </div>

                  <div className="flex shrink-0 items-center gap-1">
                    <button
                      type="button"
                      onClick={() => runCmd("activate_tab", { tabId: tab.id })}
                      className="rounded-lg border border-border bg-surface px-2 py-1 text-[11px] font-bold text-cyan hover:border-cyan"
                    >
                      {t.focus}
                    </button>
                    <button
                      type="button"
                      title="Mute / Unmute"
                      onClick={() => runCmd("toggle_mute", { tabId: tab.id })}
                      className="rounded-lg border border-border bg-surface p-1.5 text-muted hover:text-text"
                    >
                      {tab.muted ? <VolumeX className="h-3.5 w-3.5 text-rose-400" /> : <Volume2 className="h-3.5 w-3.5" />}
                    </button>
                    <button
                      type="button"
                      title="Pin / Unpin"
                      onClick={() => runCmd("toggle_pin", { tabId: tab.id })}
                      className="rounded-lg border border-border bg-surface p-1.5 text-muted hover:text-amber-400"
                    >
                      <Pin className="h-3.5 w-3.5" />
                    </button>
                    {tab.domain && !tab.masked && (
                      <button
                        type="button"
                        title={t.hideDomain}
                        onClick={async () => {
                          const list = Array.from(new Set([...(s?.hiddenDomains || []), tab.domain]));
                          await updateSettings({ hiddenDomains: list });
                        }}
                        className="rounded-lg border border-border bg-surface p-1.5 text-muted hover:text-rose-400"
                      >
                        <ShieldAlert className="h-3.5 w-3.5" />
                      </button>
                    )}
                    <button
                      type="button"
                      title="Close Tab"
                      onClick={() => runCmd("close_tab", { tabId: tab.id })}
                      className="rounded-lg border border-border bg-surface p-1.5 text-muted hover:text-rose-400"
                    >
                      <X className="h-3.5 w-3.5" />
                    </button>
                  </div>
                </div>
              ))
            )}
          </div>
        </section>

        {/* Settings & Workspace Builder Column */}
        <div className="space-y-5 lg:col-span-5">
          {/* Display & Incognito Privacy Settings */}
          <section className="rounded-2xl border border-border bg-card p-5 space-y-3.5">
            <h3 className="text-sm font-extrabold text-cyan">{t.displayPrivacyTitle}</h3>

            <div>
              <label className="mb-1 block text-xs font-semibold text-muted">{t.faviconMode}</label>
              <select
                value={s?.faviconMode || "real"}
                onChange={(e) => updateSettings({ faviconMode: e.target.value as BraveSettings["faviconMode"] })}
                className="w-full rounded-xl border border-border bg-bg px-3 py-2 text-xs text-text outline-none focus:border-cyan"
              >
                <option value="real">{t.favReal}</option>
                <option value="monogram">{t.favMonogram}</option>
                <option value="text">{t.favText}</option>
              </select>
            </div>

            <div>
              <label className="mb-1 block text-xs font-semibold text-muted">{t.incognitoMode}</label>
              <select
                value={s?.incognitoMode || "hide"}
                onChange={(e) => updateSettings({ incognitoMode: e.target.value as BraveSettings["incognitoMode"] })}
                className="w-full rounded-xl border border-border bg-bg px-3 py-2 text-xs text-text outline-none focus:border-cyan"
              >
                <option value="hide">{t.incHide}</option>
                <option value="mask">{t.incMask}</option>
                <option value="show">{t.incShow}</option>
              </select>
            </div>

            <div className="space-y-2 pt-1">
              <label className="flex cursor-pointer items-center gap-2 text-xs text-text">
                <input
                  type="checkbox"
                  checked={s?.hideIncognitoAudio !== false}
                  onChange={(e) => updateSettings({ hideIncognitoAudio: e.target.checked })}
                  className="accent-cyan"
                />
                <span>{t.hideIncAudio}</span>
              </label>
              <label className="flex cursor-pointer items-center gap-2 text-xs text-text">
                <input
                  type="checkbox"
                  checked={s?.blockIncognitoCommands !== false}
                  onChange={(e) => updateSettings({ blockIncognitoCommands: e.target.checked })}
                  className="accent-cyan"
                />
                <span>{t.blockIncCmds}</span>
              </label>
              <label className="flex cursor-pointer items-center gap-2 text-xs text-text">
                <input
                  type="checkbox"
                  checked={Boolean(s?.obsSafeMode)}
                  onChange={(e) => updateSettings({ obsSafeMode: e.target.checked })}
                  className="accent-cyan"
                />
                <span>{t.obsSafe}</span>
              </label>
            </div>

            <div className="border-t border-border pt-3">
              <label className="mb-1.5 block text-xs font-semibold text-muted">{t.hiddenDomains}</label>
              <div className="flex gap-2">
                <input
                  type="text"
                  value={newDomain}
                  onChange={(e) => setNewDomain(e.target.value)}
                  onKeyDown={(e) => e.key === "Enter" && handleAddDomain()}
                  placeholder={t.addDomainPh}
                  className="flex-1 rounded-xl border border-border bg-bg px-3 py-1.5 text-xs text-text outline-none focus:border-cyan"
                />
                <button
                  type="button"
                  onClick={handleAddDomain}
                  className="inline-flex items-center gap-1 rounded-xl bg-cyan px-3 py-1.5 text-xs font-bold text-bg"
                >
                  <Plus className="h-3.5 w-3.5" /> {t.add}
                </button>
              </div>
              <div className="mt-2.5 flex flex-wrap gap-1.5">
                {(s?.hiddenDomains || []).map((dom) => (
                  <span
                    key={dom}
                    className="inline-flex items-center gap-1.5 rounded-full border border-crimson/35 bg-crimson/10 px-2.5 py-1 text-[11px] font-semibold text-rose-200"
                  >
                    {dom}
                    <button type="button" onClick={() => handleRemoveDomain(dom)} className="hover:text-white">
                      <X className="h-3 w-3" />
                    </button>
                  </span>
                ))}
              </div>
            </div>
          </section>

          {/* Workspace Builder */}
          <section className="rounded-2xl border border-border bg-card p-5 space-y-3">
            <div className="flex items-center justify-between gap-2">
              <h3 className="flex items-center gap-1.5 text-sm font-extrabold text-cyan">
                <Layers className="h-4 w-4" /> {t.workspacesTitle}
              </h3>
            </div>

            <div className="space-y-2">
              <input
                type="text"
                value={wsName}
                onChange={(e) => setWsName(e.target.value)}
                placeholder={t.wsNamePh}
                className="w-full rounded-xl border border-border bg-bg px-3 py-2 text-xs text-text outline-none focus:border-cyan"
              />
              <textarea
                rows={3}
                value={wsUrls}
                onChange={(e) => setWsUrls(e.target.value)}
                placeholder={t.wsUrlsPh}
                className="w-full rounded-xl border border-border bg-bg px-3 py-2 font-mono text-[11px] text-text outline-none focus:border-cyan"
              />
              <div className="flex flex-wrap gap-2">
                <button
                  type="button"
                  onClick={() => handleSaveWorkspace()}
                  className="rounded-xl bg-gradient-to-r from-cyan to-blue px-3 py-1.5 text-xs font-bold text-bg"
                >
                  {t.createWs}
                </button>
                <button
                  type="button"
                  onClick={() => {
                    const openUrls = (state?.tabs || [])
                      .map((x) => x.url)
                      .filter((u) => u && (u.startsWith("http://") || u.startsWith("https://")));
                    handleSaveWorkspace(Array.from(new Set(openUrls)).slice(0, 10));
                  }}
                  className="rounded-xl border border-border bg-surface px-3 py-1.5 text-xs font-bold text-text hover:border-cyan"
                >
                  {t.saveFromOpen}
                </button>
              </div>
            </div>

            {(state?.workspaces || []).length > 0 && (
              <div className="space-y-2 border-t border-border pt-3">
                {(state?.workspaces || []).map((ws) => (
                  <div
                    key={ws.id}
                    className="flex items-center justify-between gap-2 rounded-xl border border-border bg-bg/70 px-3 py-2"
                  >
                    <div className="min-w-0">
                      <div className="truncate text-xs font-bold text-text">{ws.name}</div>
                      <div className="text-[10.5px] text-muted">{ws.urls.length} URLs · ID: {ws.id}</div>
                    </div>
                    <div className="flex items-center gap-1">
                      <button
                        type="button"
                        onClick={() => runCmd("open_workspace", { urls: ws.urls })}
                        className="inline-flex items-center gap-1 rounded-lg border border-cyan/40 bg-cyan/10 px-2.5 py-1 text-[11px] font-bold text-cyan"
                      >
                        <Play className="h-3 w-3" /> {t.launchWs}
                      </button>
                      <button
                        type="button"
                        onClick={() => handleDeleteWorkspace(ws.id)}
                        className="rounded-lg border border-border bg-surface p-1.5 text-muted hover:text-rose-400"
                      >
                        <Trash2 className="h-3.5 w-3.5" />
                      </button>
                    </div>
                  </div>
                ))}
              </div>
            )}
          </section>
        </div>
      </div>
    </div>
  );
}
