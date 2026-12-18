import { Monitor, Star, SlidersHorizontal } from "lucide-react";
import { I18N } from "../i18n";
import type { DockConfig, Lang, MonitorSnapshot, ResolvedMonitors } from "../types";

interface Props {
  lang: Lang;
  monitors: MonitorSnapshot[];
  resolved: ResolvedMonitors;
  config: DockConfig;
  onUpdateConfig: (patch: Partial<DockConfig>) => void;
}

export function MonitorsControlsTab({ lang, monitors, resolved, config, onUpdateConfig }: Props) {
  const t = I18N[lang];

  const cleanName = (dev: string) => dev.replace(/^\\\\\.\\/, "");

  return (
    <div className="grid grid-cols-1 gap-5 lg:grid-cols-2">
      {/* Visual Monitor Assignment */}
      <div className="glass-card rounded-2xl border border-border bg-card p-5">
        <div className="mb-1 flex items-center gap-2">
          <Monitor className="h-4 w-4 text-cyan" />
          <h2 className="text-sm font-bold tracking-wide text-cyan uppercase">{t.monitorsTitle}</h2>
        </div>
        <p className="mb-4 text-xs text-muted">{t.monitorsDesc}</p>

        <div className="mb-5 grid grid-cols-1 gap-3 sm:grid-cols-3">
          {monitors.map((m) => {
            const isLeft = resolved.left === m.deviceName;
            const isMid = resolved.mid === m.deviceName;
            const isRight = resolved.right === m.deviceName;

            return (
              <div
                key={m.deviceName}
                className="flex flex-col justify-between rounded-xl border border-border bg-surface p-3.5"
              >
                <div>
                  <div className="flex items-center justify-between gap-1">
                    <span className="font-mono text-xs font-bold text-text">{cleanName(m.deviceName)}</span>
                    {m.isPrimary && (
                      <span className="inline-flex items-center gap-0.5 rounded-full bg-amber/15 px-2 py-0.5 text-[10px] font-semibold text-amber">
                        <Star className="h-2.5 w-2.5 fill-amber" />
                        {t.primaryBadge}
                      </span>
                    )}
                  </div>
                  <div className="mt-1 text-[11px] text-muted">
                    {m.width} × {m.height}
                  </div>
                </div>

                <div className="mt-3 flex flex-wrap gap-1.5">
                  <button
                    type="button"
                    onClick={() => onUpdateConfig({ leftDisplay: m.deviceName })}
                    className={`rounded-lg px-2 py-1 text-[10.5px] font-bold transition ${
                      isLeft
                        ? "bg-cyan text-bg"
                        : "border border-border bg-bg text-muted hover:border-cyan hover:text-cyan"
                    }`}
                  >
                    {t.assignLeft}
                  </button>
                  <button
                    type="button"
                    onClick={() => onUpdateConfig({ middleDisplay: m.deviceName })}
                    className={`rounded-lg px-2 py-1 text-[10.5px] font-bold transition ${
                      isMid
                        ? "bg-blue text-bg"
                        : "border border-border bg-bg text-muted hover:border-blue hover:text-blue"
                    }`}
                  >
                    {t.assignMid}
                  </button>
                  <button
                    type="button"
                    onClick={() => onUpdateConfig({ rightDisplay: m.deviceName })}
                    className={`rounded-lg px-2 py-1 text-[10.5px] font-bold transition ${
                      isRight
                        ? "bg-amber text-bg"
                        : "border border-border bg-bg text-muted hover:border-amber hover:text-amber"
                    }`}
                  >
                    {t.assignRight}
                  </button>
                </div>
              </div>
            );
          })}
        </div>

        {/* Fallback Dropdowns */}
        <div className="space-y-3 border-t border-border pt-4">
          {(
            [
              ["leftDisplay", t.assignLeft, "text-cyan"],
              ["middleDisplay", t.assignMid, "text-blue"],
              ["rightDisplay", t.assignRight, "text-amber"],
            ] as const
          ).map(([field, label, colorClass]) => (
            <div key={field} className="flex items-center justify-between gap-3">
              <label className={`w-28 text-xs font-semibold ${colorClass}`}>{label}</label>
              <select
                value={config[field] || "auto"}
                onChange={(e) => onUpdateConfig({ [field]: e.target.value })}
                className="flex-1 rounded-lg border border-border bg-bg px-3 py-2 text-xs text-text focus:border-cyan focus:outline-none"
              >
                <option value="auto">{t.autoOption}</option>
                {monitors.map((m) => (
                  <option key={m.deviceName} value={m.deviceName}>
                    {cleanName(m.deviceName)} ({m.width}×{m.height}
                    {m.isPrimary ? " ★" : ""})
                  </option>
                ))}
              </select>
            </div>
          ))}
        </div>
      </div>

      {/* Tap & Behavior Controls */}
      <div className="glass-card rounded-2xl border border-border bg-card p-5">
        <div className="mb-4 flex items-center gap-2">
          <SlidersHorizontal className="h-4 w-4 text-cyan" />
          <h2 className="text-sm font-bold tracking-wide text-cyan uppercase">{t.controlsTitle}</h2>
        </div>

        <div className="space-y-6">
          {/* Show Minimized Toggle */}
          <label className="flex cursor-pointer items-start justify-between gap-4 rounded-xl border border-border bg-surface p-4">
            <div>
              <div className="text-xs font-bold text-text">{t.showMinimized}</div>
              <div className="mt-0.5 text-[11px] text-muted">{t.showMinimizedDesc}</div>
            </div>
            <input
              type="checkbox"
              checked={config.showMinimized !== false}
              onChange={(e) => onUpdateConfig({ showMinimized: e.target.checked })}
              className="mt-1 h-4 w-4 rounded accent-cyan"
            />
          </label>

          {/* Double Tap Slider */}
          <div className="rounded-xl border border-border bg-surface p-4">
            <div className="mb-2 flex items-center justify-between">
              <label className="text-xs font-semibold text-text">{t.doubleTapLabel}</label>
              <span className="rounded-md bg-cyan/15 px-2 py-0.5 font-mono text-xs font-bold text-cyan">
                {config.doubleTapWindowMs || 400} ms
              </span>
            </div>
            <input
              type="range"
              min={150}
              max={1000}
              step={25}
              value={config.doubleTapWindowMs || 400}
              onChange={(e) => onUpdateConfig({ doubleTapWindowMs: Number(e.target.value) })}
              className="w-full cursor-pointer"
            />
            <div className="mt-1 flex justify-between font-mono text-[10px] text-muted">
              <span>150ms</span>
              <span>400ms</span>
              <span>1000ms</span>
            </div>
          </div>

          {/* Long Press Slider */}
          <div className="rounded-xl border border-border bg-surface p-4">
            <div className="mb-2 flex items-center justify-between">
              <label className="text-xs font-semibold text-text">{t.longPressLabel}</label>
              <span className="rounded-md bg-blue/15 px-2 py-0.5 font-mono text-xs font-bold text-blue">
                {config.longPressMinimizeMs || 550} ms
              </span>
            </div>
            <input
              type="range"
              min={250}
              max={2000}
              step={50}
              value={config.longPressMinimizeMs || 550}
              onChange={(e) => onUpdateConfig({ longPressMinimizeMs: Number(e.target.value) })}
              className="w-full cursor-pointer"
            />
            <div className="mt-1 flex justify-between font-mono text-[10px] text-muted">
              <span>250ms</span>
              <span>550ms</span>
              <span>2000ms</span>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
