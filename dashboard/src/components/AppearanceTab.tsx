import { useRef, useState } from "react";
import { Palette, Download, Upload, RotateCcw, Code2, Star, ChevronDown } from "lucide-react";
import { BUILTIN_PRESETS, I18N } from "../i18n";
import type { DockConfig, Lang } from "../types";

interface Props {
  lang: Lang;
  config: DockConfig;
  onUpdateConfig: (patch: Partial<DockConfig>) => void;
  onToast: (text: string, tone?: "success" | "error" | "info") => void;
}

export function AppearanceTab({ lang, config, onUpdateConfig, onToast }: Props) {
  const t = I18N[lang];
  const fileRef = useRef<HTMLInputElement>(null);
  const [presetName, setPresetName] = useState("");
  const [userLibrary, setUserLibrary] = useState<Record<string, string>>(() => {
    try {
      return JSON.parse(localStorage.getItem("wm_css_library") || "{}");
    } catch {
      return {};
    }
  });

  const selectPreset = (presetId: string, css: string) => {
    onUpdateConfig({ cssPreset: presetId, customCss: css });
  };

  const saveToLibrary = () => {
    const name = presetName.trim();
    if (!name) return;
    const next = { ...userLibrary, [name]: config.customCss || "" };
    setUserLibrary(next);
    localStorage.setItem("wm_css_library", JSON.stringify(next));
    onUpdateConfig({ cssPreset: `user:${name}` });
    setPresetName("");
    onToast(t.saved, "success");
  };

  const exportLibrary = () => {
    const blob = new Blob(
      [JSON.stringify({ currentPreset: config.cssPreset, customCss: config.customCss, library: userLibrary }, null, 2)],
      { type: "application/json" }
    );
    const a = document.createElement("a");
    a.href = URL.createObjectURL(blob);
    a.download = "window-mentor-css-library.json";
    a.click();
  };

  const importLibrary = (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;
    const reader = new FileReader();
    reader.onload = () => {
      try {
        const data = JSON.parse(String(reader.result));
        if (data.library && typeof data.library === "object") {
          const merged = { ...userLibrary, ...data.library };
          setUserLibrary(merged);
          localStorage.setItem("wm_css_library", JSON.stringify(merged));
        }
        if (typeof data.customCss === "string") {
          onUpdateConfig({ customCss: data.customCss });
        }
        onToast(t.saved, "success");
      } catch {
        onToast(t.errorSave, "error");
      }
    };
    reader.readAsText(file);
  };

  const previewKeys = [
    {
      title: "VS Code",
      sub: "ScreenDock",
      footer: "Screen 2 · S1",
      accent: config.leftAccentHex || "#22D3EE",
    },
    {
      title: "Chrome",
      sub: "Dashboard",
      footer: "Screen 1 · S1",
      accent: config.midAccentHex || "#60A5FA",
    },
    {
      title: "THROW",
      sub: "Mid ↔ Right",
      footer: "Screen 3",
      accent: config.rightAccentHex || "#FBBF24",
    },
  ];

  return (
    <div className="space-y-5">
      {/* Hardware Button Styling + Live 144x144 Preview */}
      <div className="glass-card rounded-2xl border border-border bg-card p-5">
        <div className="mb-1 flex items-center gap-2">
          <Palette className="h-4 w-4 text-cyan" />
          <h2 className="text-sm font-bold tracking-wide text-cyan uppercase">{t.hwStyleTitle}</h2>
        </div>
        <p className="mb-5 text-xs text-muted">{t.hwStyleDesc}</p>

        <div className="grid grid-cols-1 gap-6 lg:grid-cols-[1fr_auto]">
          {/* Controls */}
          <div className="space-y-4">
            <div className="grid grid-cols-2 gap-3 sm:grid-cols-4">
              {(
                [
                  ["leftAccentHex", t.colLeft, "#22D3EE"],
                  ["midAccentHex", t.colMid, "#60A5FA"],
                  ["rightAccentHex", t.colRight, "#FBBF24"],
                  ["keyBgHex", t.colBg, "#14171D"],
                ] as const
              ).map(([field, label, fallback]) => (
                <label
                  key={field}
                  className="flex items-center justify-between gap-2 rounded-xl border border-border bg-surface px-3 py-2.5 text-xs font-medium text-text"
                >
                  <span className="truncate">{label}</span>
                  <input
                    type="color"
                    value={config[field] || fallback}
                    onChange={(e) => onUpdateConfig({ [field]: e.target.value })}
                    className="h-7 w-9 cursor-pointer rounded border border-border bg-bg p-0.5"
                  />
                </label>
              ))}
            </div>

            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <div className="rounded-xl border border-border bg-surface p-3.5">
                <div className="mb-1.5 flex items-center justify-between text-xs">
                  <span className="font-medium text-text">{t.cornerRadius}</span>
                  <span className="font-mono text-cyan">{config.keyRadius ?? 14}px</span>
                </div>
                <input
                  type="range"
                  min={2}
                  max={28}
                  value={config.keyRadius ?? 14}
                  onChange={(e) => onUpdateConfig({ keyRadius: Number(e.target.value) })}
                  className="w-full cursor-pointer"
                />
              </div>

              <div className="rounded-xl border border-border bg-surface p-3.5">
                <div className="mb-1.5 flex items-center justify-between text-xs">
                  <span className="font-medium text-text">{t.borderWidth}</span>
                  <span className="font-mono text-cyan">{config.keyBorderWidth ?? 5}px</span>
                </div>
                <input
                  type="range"
                  min={1}
                  max={9}
                  value={config.keyBorderWidth ?? 5}
                  onChange={(e) => onUpdateConfig({ keyBorderWidth: Number(e.target.value) })}
                  className="w-full cursor-pointer"
                />
              </div>
            </div>

            <label className="inline-flex cursor-pointer items-center gap-2.5 rounded-xl border border-border bg-surface px-4 py-2.5 text-xs font-medium text-text">
              <input
                type="checkbox"
                checked={config.showFooterScreen !== false}
                onChange={(e) => onUpdateConfig({ showFooterScreen: e.target.checked })}
                className="h-4 w-4 accent-cyan"
              />
              {t.showFooter}
            </label>
          </div>

          {/* Live Stream Deck Key Preview */}
          <div className="flex flex-col items-center justify-center rounded-2xl border border-border bg-bg p-4">
            <span className="mb-3 text-[11px] font-semibold text-muted">{t.livePreview}</span>
            <div dir="ltr" className="flex flex-wrap items-center justify-center gap-3">
              {previewKeys.map((k) => (
                <div
                  key={k.title}
                  className="flex h-24 w-24 flex-col items-center justify-between p-2.5 text-center shadow-lg transition-all"
                  style={{
                    backgroundColor: config.keyBgHex || "#14171D",
                    borderColor: k.accent,
                    borderWidth: `${Math.max(1, Math.round((config.keyBorderWidth ?? 5) * 0.65))}px`,
                    borderStyle: "solid",
                    borderRadius: `${Math.round((config.keyRadius ?? 14) * 0.7)}px`,
                  }}
                >
                  <span
                    className="rounded px-1.5 py-0.5 text-[9px] font-bold"
                    style={{ backgroundColor: `${k.accent}25`, color: k.accent }}
                  >
                    {k.title}
                  </span>
                  <span className="text-[11px] font-bold text-white">{k.sub}</span>
                  <span className="h-3 text-[9px] font-medium text-muted">
                    {config.showFooterScreen !== false ? k.footer : ""}
                  </span>
                </div>
              ))}
            </div>
          </div>
        </div>
      </div>

      {/* Dashboard Theme Cards */}
      <div className="glass-card rounded-2xl border border-border bg-card p-5">
        <h2 className="mb-4 text-sm font-bold tracking-wide text-cyan uppercase">{t.themesTitle}</h2>

        <div className="grid grid-cols-2 gap-3 sm:grid-cols-3 md:grid-cols-5">
          {BUILTIN_PRESETS.map((p) => {
            const active = (config.cssPreset || "obsidian") === p.id;
            return (
              <button
                key={p.id}
                type="button"
                onClick={() => selectPreset(p.id, p.css)}
                className={`flex flex-col items-start gap-2.5 rounded-xl border p-3 text-start transition ${
                  active
                    ? "border-cyan bg-cyan/10 ring-1 ring-cyan/40"
                    : "border-border bg-surface hover:border-cyan/50"
                }`}
              >
                <div className="flex items-center gap-1.5">
                  {p.swatches.map((hex, i) => (
                    <span
                      key={i}
                      className="h-4 w-4 rounded-full border border-white/15"
                      style={{ backgroundColor: hex }}
                    />
                  ))}
                </div>
                <span className="text-xs font-semibold text-text">{p.label[lang]}</span>
              </button>
            );
          })}

          {Object.entries(userLibrary).map(([name, css]) => {
            const active = config.cssPreset === `user:${name}`;
            return (
              <button
                key={name}
                type="button"
                onClick={() => selectPreset(`user:${name}`, css)}
                className={`flex flex-col items-start gap-2.5 rounded-xl border p-3 text-start transition ${
                  active
                    ? "border-cyan bg-cyan/10 ring-1 ring-cyan/40"
                    : "border-border bg-surface hover:border-cyan/50"
                }`}
              >
                <Star className="h-4 w-4 text-amber" />
                <span className="truncate text-xs font-semibold text-text">{name}</span>
              </button>
            );
          })}
        </div>

        {/* Collapsible Advanced CSS */}
        <details className="group mt-5 rounded-xl border border-border bg-surface">
          <summary className="flex cursor-pointer list-none items-center justify-between px-4 py-3 text-xs font-semibold text-muted transition hover:text-text">
            <span className="inline-flex items-center gap-2">
              <Code2 className="h-4 w-4 text-cyan" />
              {t.advancedCss}
            </span>
            <ChevronDown className="h-4 w-4 transition group-open:rotate-180" />
          </summary>

          <div className="border-t border-border p-4">
            <textarea
              dir="ltr"
              value={config.customCss || ""}
              onChange={(e) => onUpdateConfig({ customCss: e.target.value })}
              placeholder={t.cssPlaceholder}
              className="min-h-36 w-full rounded-xl border border-border bg-bg p-3 font-mono text-xs text-text focus:border-cyan focus:outline-none"
            />

            <div className="mt-3 flex flex-wrap items-center justify-between gap-2">
              <div className="flex flex-wrap items-center gap-2">
                <input
                  type="text"
                  value={presetName}
                  onChange={(e) => setPresetName(e.target.value)}
                  placeholder={t.presetNamePlaceholder}
                  className="w-44 rounded-lg border border-border bg-bg px-3 py-1.5 text-xs text-text focus:border-cyan focus:outline-none"
                />
                <button
                  onClick={saveToLibrary}
                  className="rounded-lg border border-border bg-card px-3 py-1.5 text-xs font-semibold text-text hover:border-cyan"
                >
                  {t.saveToLibrary}
                </button>
              </div>

              <div className="flex flex-wrap items-center gap-2">
                <button
                  onClick={exportLibrary}
                  className="inline-flex items-center gap-1 rounded-lg border border-border bg-card px-3 py-1.5 text-xs font-semibold text-text hover:border-cyan"
                >
                  <Download className="h-3.5 w-3.5" />
                  {t.exportJson}
                </button>
                <button
                  onClick={() => fileRef.current?.click()}
                  className="inline-flex items-center gap-1 rounded-lg border border-border bg-card px-3 py-1.5 text-xs font-semibold text-text hover:border-cyan"
                >
                  <Upload className="h-3.5 w-3.5" />
                  {t.importJson}
                </button>
                <input ref={fileRef} type="file" accept=".json" className="hidden" onChange={importLibrary} />
                <button
                  onClick={() => selectPreset("obsidian", "")}
                  className="inline-flex items-center gap-1 rounded-lg border border-red/40 bg-red/10 px-3 py-1.5 text-xs font-semibold text-red hover:bg-red/20"
                >
                  <RotateCcw className="h-3.5 w-3.5" />
                  {t.resetCss}
                </button>
              </div>
            </div>
          </div>
        </details>
      </div>
    </div>
  );
}
