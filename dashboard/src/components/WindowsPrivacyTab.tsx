import { useState } from "react";
import { Search, EyeOff, Focus, ShieldAlert, X, Plus } from "lucide-react";
import { focusWindow, togglePrivacyProcess } from "../api";
import { I18N } from "../i18n";
import type { DockConfig, Lang, ResolvedMonitors, WindowItem } from "../types";

interface Props {
  lang: Lang;
  windows: WindowItem[];
  resolved: ResolvedMonitors;
  config: DockConfig;
  onUpdateConfig: (patch: Partial<DockConfig>) => void;
  onRefreshState: () => void;
  onToast: (text: string, tone?: "success" | "error" | "info") => void;
}

export function WindowsPrivacyTab({
  lang,
  windows,
  resolved,
  config,
  onUpdateConfig,
  onRefreshState,
  onToast,
}: Props) {
  const t = I18N[lang];
  const [query, setQuery] = useState("");
  const [screenFilter, setScreenFilter] = useState<"all" | "left" | "mid" | "right">("all");
  const [newProc, setNewProc] = useState("");

  const getScreenTag = (display: string) => {
    if (display && display === resolved.left) return { key: "left" as const, label: t.screenLeftShort, color: "bg-cyan/15 text-cyan" };
    if (display && display === resolved.mid) return { key: "mid" as const, label: t.screenMidShort, color: "bg-blue/15 text-blue" };
    if (display && display === resolved.right) return { key: "right" as const, label: t.screenRightShort, color: "bg-amber/15 text-amber" };
    return { key: "other" as const, label: "", color: "" };
  };

  const filtered = windows.filter((w) => {
    const tag = getScreenTag(w.display);
    if (screenFilter !== "all" && tag.key !== screenFilter) return false;
    if (!query.trim()) return true;
    const q = query.toLowerCase();
    return (
      (w.badge || "").toLowerCase().includes(q) ||
      (w.primary || "").toLowerCase().includes(q) ||
      (w.process || "").toLowerCase().includes(q) ||
      (w.title || "").toLowerCase().includes(q)
    );
  });

  const handleFocus = async (hwnd: number) => {
    await focusWindow(hwnd);
    setTimeout(onRefreshState, 250);
  };

  const handleQuickHide = async (proc: string) => {
    if (!proc) return;
    await togglePrivacyProcess(proc);
    onToast(`${t.hide}: ${proc}`, "info");
    onRefreshState();
  };

  const handleAddHidden = () => {
    const cleaned = newProc.trim();
    if (!cleaned) return;
    const current = config.hiddenProcesses || [];
    if (!current.some((p) => p.toLowerCase() === cleaned.toLowerCase())) {
      onUpdateConfig({ hiddenProcesses: [...current, cleaned] });
    }
    setNewProc("");
  };

  const handleRemoveHidden = (proc: string) => {
    const current = config.hiddenProcesses || [];
    onUpdateConfig({
      hiddenProcesses: current.filter((p) => p.toLowerCase() !== proc.toLowerCase()),
    });
  };

  return (
    <div className="grid grid-cols-1 gap-5 lg:grid-cols-[1.35fr_0.9fr]">
      {/* Live Open Windows */}
      <div className="glass-card rounded-2xl border border-border bg-card p-5">
        <div className="mb-4 flex flex-wrap items-center justify-between gap-2">
          <h2 className="text-sm font-bold tracking-wide text-cyan uppercase">
            {t.windowsTitle} ({filtered.length})
          </h2>
          <div className="flex flex-wrap gap-1.5">
            {(
              [
                ["all", t.filterAll],
                ["left", t.screenLeftShort],
                ["mid", t.screenMidShort],
                ["right", t.screenRightShort],
              ] as const
            ).map(([id, label]) => (
              <button
                key={id}
                onClick={() => setScreenFilter(id)}
                className={`rounded-full px-2.5 py-1 text-[11px] font-semibold transition ${
                  screenFilter === id
                    ? "bg-cyan/20 text-cyan ring-1 ring-cyan/40"
                    : "bg-surface text-muted hover:text-text"
                }`}
              >
                {label}
              </button>
            ))}
          </div>
        </div>

        <div className="relative mb-3.5">
          <Search className="pointer-events-none absolute top-1/2 start-3 h-4 w-4 -translate-y-1/2 text-muted" />
          <input
            type="text"
            value={query}
            onChange={(e) => setQuery(e.target.value)}
            placeholder={t.searchWindows}
            className="w-full rounded-xl border border-border bg-bg py-2 ps-9 pe-3 text-xs text-text placeholder:text-muted/70 focus:border-cyan focus:outline-none"
          />
        </div>

        <div className="max-h-[420px] space-y-2 overflow-y-auto pe-1">
          {filtered.length === 0 ? (
            <div className="rounded-xl border border-dashed border-border py-10 text-center text-xs text-muted">
              {t.noWindows}
            </div>
          ) : (
            filtered.map((w) => {
              const tag = getScreenTag(w.display);
              return (
                <div
                  key={w.hwnd}
                  className={`flex items-center justify-between gap-3 rounded-xl border p-3 transition ${
                    w.focused ? "border-blue bg-blue/5" : "border-border bg-surface hover:border-border/80"
                  }`}
                >
                  <div className="min-w-0 flex-1">
                    <div className="flex items-center gap-2">
                      <span className="truncate text-xs font-bold text-text">
                        {w.badge}: {w.primary}
                      </span>
                      {w.focused && (
                        <span className="shrink-0 rounded-full bg-blue/20 px-2 py-0.5 text-[10px] font-semibold text-blue">
                          {t.focused}
                        </span>
                      )}
                      {w.minimized && (
                        <span className="shrink-0 rounded-full bg-muted/20 px-2 py-0.5 text-[10px] font-medium text-muted">
                          {t.minimized}
                        </span>
                      )}
                    </div>
                    <div className="mt-1 flex items-center gap-2 text-[11px] text-muted">
                      {tag.label && (
                        <span className={`rounded-full px-2 py-0.5 text-[10px] font-semibold ${tag.color}`}>
                          {tag.label}
                        </span>
                      )}
                      <span className="truncate font-mono">{w.process || "app"}</span>
                    </div>
                  </div>

                  <div className="flex shrink-0 items-center gap-1.5">
                    <button
                      onClick={() => handleFocus(w.hwnd)}
                      className="inline-flex items-center gap-1 rounded-lg border border-border bg-card px-2.5 py-1.5 text-[11px] font-semibold text-text transition hover:border-cyan hover:text-cyan"
                    >
                      <Focus className="h-3.5 w-3.5" />
                      {t.focus}
                    </button>
                    <button
                      onClick={() => handleQuickHide(w.process)}
                      className="inline-flex items-center gap-1 rounded-lg border border-red/30 bg-red/10 px-2.5 py-1.5 text-[11px] font-semibold text-red transition hover:bg-red/20"
                    >
                      <EyeOff className="h-3.5 w-3.5" />
                      {t.hide}
                    </button>
                  </div>
                </div>
              );
            })
          )}
        </div>
      </div>

      {/* Hidden Apps Privacy Blocklist */}
      <div className="glass-card rounded-2xl border border-border bg-card p-5">
        <div className="mb-1.5 flex items-center gap-2">
          <ShieldAlert className="h-4 w-4 text-amber" />
          <h2 className="text-sm font-bold tracking-wide text-cyan uppercase">{t.hiddenAppsTitle}</h2>
        </div>
        <p className="mb-4 text-xs leading-relaxed text-muted">{t.hiddenAppsDesc}</p>

        <div className="mb-4 flex gap-2">
          <input
            type="text"
            value={newProc}
            onChange={(e) => setNewProc(e.target.value)}
            onKeyDown={(e) => e.key === "Enter" && handleAddHidden()}
            placeholder={t.addHiddenPlaceholder}
            className="flex-1 rounded-xl border border-border bg-bg px-3 py-2 text-xs text-text placeholder:text-muted/70 focus:border-cyan focus:outline-none"
          />
          <button
            onClick={handleAddHidden}
            className="inline-flex items-center gap-1 rounded-xl bg-sky-600 px-3.5 py-2 text-xs font-semibold text-white transition hover:bg-sky-500"
          >
            <Plus className="h-3.5 w-3.5" />
            {t.addBtn}
          </button>
        </div>

        {(config.hiddenProcesses || []).length === 0 ? (
          <div className="rounded-xl border border-dashed border-border py-8 text-center text-xs text-muted">
            {t.noHiddenApps}
          </div>
        ) : (
          <div className="flex flex-wrap gap-2">
            {(config.hiddenProcesses || []).map((proc) => (
              <span
                key={proc}
                className="inline-flex items-center gap-1.5 rounded-full border border-red/30 bg-red/10 px-3 py-1.5 text-xs font-medium text-text"
              >
                <span className="font-mono">{proc}</span>
                <button
                  onClick={() => handleRemoveHidden(proc)}
                  title={t.unhideTooltip}
                  className="rounded-full p-0.5 text-red transition hover:bg-red/20"
                >
                  <X className="h-3.5 w-3.5" />
                </button>
              </span>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}
