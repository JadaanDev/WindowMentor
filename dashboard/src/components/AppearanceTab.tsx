import { useRef } from "react";
import { Palette, Download, Upload, Sparkles, Sliders, Type, Eye } from "lucide-react";
import { HARDWARE_STYLE_PRESETS, I18N } from "../i18n";
import type { DockConfig, KeyBgStyle, KeyBorderStyle, KeyLayout, KeyTextAlign, Lang } from "../types";

interface Props {
  lang: Lang;
  config: DockConfig;
  onUpdateConfig: (patch: Partial<DockConfig>) => void;
  onToast: (text: string, tone?: "success" | "error" | "info") => void;
}

const FONT_OPTIONS = ["Segoe UI", "Cascadia Code", "Tahoma", "Arial", "Consolas", "Verdana"];

export function AppearanceTab({ lang, config, onUpdateConfig, onToast }: Props) {
  const t = I18N[lang];
  const fileRef = useRef<HTMLInputElement>(null);

  const exportHardwareStyle = () => {
    const stylePayload = {
      leftAccentHex: config.leftAccentHex,
      midAccentHex: config.midAccentHex,
      rightAccentHex: config.rightAccentHex,
      keyBgHex: config.keyBgHex,
      keyFocusBgHex: config.keyFocusBgHex,
      keySafeInset: config.keySafeInset,
      keyRadius: config.keyRadius,
      keyBorderWidth: config.keyBorderWidth,
      keyBorderStyle: config.keyBorderStyle,
      keyBgStyle: config.keyBgStyle,
      keyLayout: config.keyLayout,
      keyFontFamily: config.keyFontFamily,
      keyFontScale: config.keyFontScale,
      keyTextAlign: config.keyTextAlign,
      minimizedOpacity: config.minimizedOpacity,
      showAppIcon: config.showAppIcon,
      showAppBadge: config.showAppBadge,
      showSecondaryLine: config.showSecondaryLine,
      showSlotTag: config.showSlotTag,
      showFocusDot: config.showFocusDot,
      showFooterScreen: config.showFooterScreen,
    };
    const blob = new Blob([JSON.stringify(stylePayload, null, 2)], { type: "application/json" });
    const a = document.createElement("a");
    a.href = URL.createObjectURL(blob);
    a.download = "window-mentor-hardware-style.json";
    a.click();
  };

  const importHardwareStyle = (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;
    const reader = new FileReader();
    reader.onload = () => {
      try {
        const data = JSON.parse(String(reader.result));
        if (data && typeof data === "object") {
          onUpdateConfig(data);
          onToast(t.saved, "success");
        }
      } catch {
        onToast(t.errorSave, "error");
      }
    };
    reader.readAsText(file);
  };

  const insetPx = Math.round(((config.keySafeInset ?? 8) / 144) * 116);
  const borderPx = Math.max(1, Math.round(((config.keyBorderWidth ?? 5) / 144) * 116));
  const radiusPx = Math.round(((config.keyRadius ?? 14) / 144) * 116);
  const scaleFactor = (config.keyFontScale || 100) / 100;
  const borderStyle = config.keyBorderStyle || "full";
  const bgStyle = config.keyBgStyle || "solid";
  const layout = config.keyLayout || "standard";
  const alignCenter = config.keyTextAlign === "center";

  const getCardBgStyle = (baseHex: string, accentHex: string): React.CSSProperties => {
    if (bgStyle === "gradient") {
      return { background: `linear-gradient(180deg, ${baseHex}ee 0%, #05070b 100%)` };
    }
    if (bgStyle === "tinted") {
      return { background: `linear-gradient(180deg, ${accentHex}2a 0%, ${baseHex} 100%)` };
    }
    return { backgroundColor: baseHex };
  };

  const getBorderProps = (accentHex: string, focused: boolean): React.CSSProperties => {
    if (borderStyle === "none") return {};
    if (borderStyle === "focus_only" && !focused) return {};
    if (borderStyle === "top_bar") {
      return {
        borderTop: `${Math.max(3, borderPx + 1)}px solid ${accentHex}`,
        borderLeft: `1px solid ${accentHex}33`,
        borderRight: `1px solid ${accentHex}33`,
        borderBottom: `1px solid ${accentHex}33`,
      };
    }
    if (borderStyle === "bottom_bar") {
      return {
        borderBottom: `${Math.max(3, borderPx + 1)}px solid ${accentHex}`,
        borderLeft: `1px solid ${accentHex}33`,
        borderRight: `1px solid ${accentHex}33`,
        borderTop: `1px solid ${accentHex}33`,
      };
    }
    return {
      border: `${focused ? borderPx : Math.max(1, borderPx - 1)}px solid ${focused ? accentHex : `${accentHex}70`}`,
    };
  };

  const footerSample = (scr: number, slot: string) => {
    if (config.showFooterScreen && config.showSlotTag) return `Scr ${scr} · ${slot}`;
    if (config.showFooterScreen) return `Screen ${scr}`;
    if (config.showSlotTag) return slot;
    return "";
  };

  return (
    <div className="space-y-5">
      {/* Live 144x144 Hardware Keycap Preview + Hardware Style Presets */}
      <div className="rounded-2xl border border-border bg-card/90 p-5 shadow-sm backdrop-blur-sm">
        <div className="mb-4 flex flex-wrap items-start justify-between gap-3">
          <div>
            <div className="flex items-center gap-2">
              <Palette className="h-4 w-4 text-cyan" />
              <h2 className="text-sm font-bold tracking-wide text-cyan uppercase">{t.hwStyleTitle}</h2>
            </div>
            <p className="mt-1 text-xs text-muted">{t.hwStyleDesc}</p>
          </div>
          <div className="flex items-center gap-2">
            <button
              type="button"
              onClick={exportHardwareStyle}
              className="inline-flex items-center gap-1.5 rounded-lg border border-border bg-surface px-3 py-1.5 text-xs font-semibold text-text hover:border-cyan"
            >
              <Download className="h-3.5 w-3.5" />
              {t.exportStyle}
            </button>
            <button
              type="button"
              onClick={() => fileRef.current?.click()}
              className="inline-flex items-center gap-1.5 rounded-lg border border-border bg-surface px-3 py-1.5 text-xs font-semibold text-text hover:border-cyan"
            >
              <Upload className="h-3.5 w-3.5" />
              {t.importStyle}
            </button>
            <input ref={fileRef} type="file" accept=".json" className="hidden" onChange={importHardwareStyle} />
          </div>
        </div>

        {/* Live Preview Strip inside Simulated Physical Stream Deck Keycaps */}
        <div className="rounded-2xl border border-border bg-bg p-5">
          <div className="mb-3 flex flex-wrap items-center justify-between gap-2">
            <span className="text-xs font-semibold text-text">{t.livePreview}</span>
            <span className="text-[11px] text-muted">{t.bezelHint}</span>
          </div>

          <div dir="ltr" className="flex flex-wrap items-center justify-center gap-5 py-2">
            {/* Key 1: Focused Window (Left Screen) */}
            {[
              {
                kind: "window" as const,
                badge: "VS Code",
                primary: "ScreenDock",
                secondary: "KeyRenderer.cs",
                scr: 2,
                slot: "S1",
                focused: true,
                accent: config.leftAccentHex || "#22D3EE",
              },
              {
                kind: "window" as const,
                badge: "Chrome",
                primary: "Window Mentor",
                secondary: "GitHub Releases",
                scr: 1,
                slot: "S1",
                focused: false,
                accent: config.midAccentHex || "#3B82F6",
              },
            ].map((k, idx) => (
              <div
                key={idx}
                className="relative h-[116px] w-[116px] overflow-hidden rounded-[20px] bg-black shadow-2xl ring-2 ring-white/10"
                style={{ padding: `${insetPx}px`, fontFamily: config.keyFontFamily || "Segoe UI" }}
              >
                {/* Physical bezel crop guide */}
                <div className="pointer-events-none absolute inset-[5px] rounded-[16px] border border-dashed border-white/15" />

                <div
                  className="flex h-full w-full flex-col justify-between overflow-hidden transition-all"
                  style={{
                    borderRadius: `${radiusPx}px`,
                    ...getCardBgStyle(
                      k.focused ? config.keyFocusBgHex || "#1A2434" : config.keyBgHex || "#11151E",
                      k.accent
                    ),
                    ...getBorderProps(k.accent, k.focused),
                  }}
                >
                  {layout === "icon_focus" ? (
                    <div className="relative flex flex-1 flex-col items-center justify-center p-1.5 text-center">
                      {k.focused && config.showFocusDot && (
                        <span
                          className="absolute top-1.5 right-1.5 h-2 w-2 rounded-full"
                          style={{ backgroundColor: k.accent }}
                        />
                      )}
                      {config.showAppIcon && (
                        <div
                          className="mb-1.5 flex h-9 w-9 items-center justify-center rounded-lg text-xs font-black"
                          style={{ backgroundColor: `${k.accent}25`, color: k.accent }}
                        >
                          {k.badge.slice(0, 2)}
                        </div>
                      )}
                      <span
                        className="line-clamp-2 font-bold leading-tight text-white"
                        style={{ fontSize: `${Math.round(10 * scaleFactor)}px` }}
                      >
                        {k.primary}
                      </span>
                    </div>
                  ) : (
                    <>
                      {layout === "standard" && (config.showAppIcon || config.showAppBadge || config.showFocusDot) && (
                        <div
                          className="flex items-center justify-between px-1.5 py-1"
                          style={{ backgroundColor: `${k.accent}${k.focused ? "33" : "1c"}` }}
                        >
                          <div className="flex min-w-0 items-center gap-1">
                            {config.showAppIcon && (
                              <span
                                className="flex h-3.5 w-3.5 shrink-0 items-center justify-center rounded text-[7px] font-black"
                                style={{ backgroundColor: `${k.accent}35`, color: k.accent }}
                              >
                                {k.badge[0]}
                              </span>
                            )}
                            {config.showAppBadge && (
                              <span className="truncate text-[8px] font-bold text-slate-200">{k.badge}</span>
                            )}
                          </div>
                          {k.focused && config.showFocusDot && (
                            <span
                              className="h-2 w-2 shrink-0 rounded-full shadow"
                              style={{ backgroundColor: k.accent }}
                            />
                          )}
                        </div>
                      )}

                      <div className={`flex flex-1 flex-col justify-center px-2 ${alignCenter ? "text-center" : "text-left"}`}>
                        <div
                          className="line-clamp-2 font-bold leading-tight text-white"
                          style={{ fontSize: `${Math.round((layout === "compact" ? 11 : 10) * scaleFactor)}px` }}
                        >
                          {k.primary}
                        </div>
                        {config.showSecondaryLine && (
                          <div
                            className="mt-0.5 truncate text-slate-400"
                            style={{ fontSize: `${Math.round(7.5 * scaleFactor)}px` }}
                          >
                            {k.secondary}
                          </div>
                        )}
                      </div>
                    </>
                  )}

                  {footerSample(k.scr, k.slot) && (
                    <div
                      className={`px-2 pb-1 text-[7.5px] font-bold ${alignCenter ? "text-center" : "text-right"}`}
                      style={{ color: k.accent }}
                    >
                      {footerSample(k.scr, k.slot)}
                    </div>
                  )}
                </div>
              </div>
            ))}

            {/* Key 3: My Keyboard Preview */}
            <div
              className="relative h-[116px] w-[116px] overflow-hidden rounded-[20px] bg-black shadow-2xl ring-2 ring-white/10"
              style={{ padding: `${insetPx}px`, fontFamily: config.keyFontFamily || "Segoe UI" }}
            >
              <div className="pointer-events-none absolute inset-[5px] rounded-[16px] border border-dashed border-white/15" />
              <div
                className="flex h-full w-full flex-col items-center justify-between overflow-hidden text-center"
                style={{
                  borderRadius: `${radiusPx}px`,
                  ...getCardBgStyle(config.keyBgHex || "#11151E", "#E11D48"),
                  ...getBorderProps("#E11D48", true),
                }}
              >
                <div className="w-full bg-crimson/20 py-0.5 text-[7px] font-bold tracking-wider text-rose-400">
                  KEYBOARD
                </div>
                <div className="font-black leading-none text-white" style={{ fontSize: `${Math.round(24 * scaleFactor)}px` }}>
                  AR
                </div>
                <div className="text-[9px] font-bold text-rose-400">العربية</div>
                <div className="pb-1 text-[7px] text-muted">{config.showFooterScreen ? "ar-SA" : ""}</div>
              </div>
            </div>

            {/* Key 4: Throw Key Preview */}
            <div
              className="relative h-[116px] w-[116px] overflow-hidden rounded-[20px] bg-black shadow-2xl ring-2 ring-white/10"
              style={{ padding: `${insetPx}px`, fontFamily: config.keyFontFamily || "Segoe UI" }}
            >
              <div className="pointer-events-none absolute inset-[5px] rounded-[16px] border border-dashed border-white/15" />
              <div
                className="flex h-full w-full flex-col items-center justify-between overflow-hidden py-2 text-center"
                style={{
                  borderRadius: `${radiusPx}px`,
                  ...getCardBgStyle(config.keyBgHex || "#11151E", config.rightAccentHex || "#FBBF24"),
                  ...getBorderProps(config.rightAccentHex || "#FBBF24", false),
                }}
              >
                <div
                  className="font-black"
                  style={{ color: config.rightAccentHex || "#FBBF24", fontSize: `${Math.round(17 * scaleFactor)}px` }}
                >
                  1 → 3
                </div>
                <div className="text-[9px] font-bold text-slate-200">TO RIGHT</div>
                <div className="text-[7px] text-muted">KEEP SIZE</div>
              </div>
            </div>
          </div>
        </div>

        {/* Hardware Style Presets */}
        <div className="mt-4">
          <div className="mb-2 flex items-center gap-1.5 text-xs font-semibold text-muted">
            <Sparkles className="h-3.5 w-3.5 text-crimson" />
            <span>{t.presetsTitle}</span>
          </div>
          <div className="grid grid-cols-2 gap-2.5 sm:grid-cols-4">
            {HARDWARE_STYLE_PRESETS.map((p) => (
              <button
                key={p.id}
                type="button"
                onClick={() => onUpdateConfig(p.patch)}
                className="rounded-xl border border-border bg-surface px-3 py-2.5 text-start text-xs font-semibold text-text transition hover:border-cyan hover:bg-cyan/5"
              >
                {p.label[lang]}
              </button>
            ))}
          </div>
        </div>
      </div>

      {/* Detailed Controls Grid */}
      <div className="grid grid-cols-1 gap-5 lg:grid-cols-2">
        {/* Colors & Geometry */}
        <div className="rounded-2xl border border-border bg-card/90 p-5 space-y-5">
          <div>
            <h3 className="mb-3 flex items-center gap-2 text-xs font-bold tracking-wide text-cyan uppercase">
              <Palette className="h-3.5 w-3.5" />
              {t.secColors}
            </h3>
            <div className="grid grid-cols-2 gap-2.5 sm:grid-cols-3">
              {(
                [
                  ["leftAccentHex", t.colLeft, "#22D3EE"],
                  ["midAccentHex", t.colMid, "#3B82F6"],
                  ["rightAccentHex", t.colRight, "#FBBF24"],
                  ["keyBgHex", t.colBg, "#11151E"],
                  ["keyFocusBgHex", t.colFocusBg, "#182235"],
                ] as const
              ).map(([field, label, fallback]) => (
                <label
                  key={field}
                  className="flex items-center justify-between gap-2 rounded-xl border border-border bg-surface px-3 py-2 text-xs font-medium text-text"
                >
                  <span className="truncate">{label}</span>
                  <input
                    type="color"
                    value={config[field] || fallback}
                    onChange={(e) => onUpdateConfig({ [field]: e.target.value })}
                    className="h-7 w-9 shrink-0 cursor-pointer rounded border border-border bg-bg p-0.5"
                  />
                </label>
              ))}
            </div>
          </div>

          <div className="border-t border-border pt-4">
            <h3 className="mb-3 flex items-center gap-2 text-xs font-bold tracking-wide text-cyan uppercase">
              <Sliders className="h-3.5 w-3.5" />
              {t.secGeometry}
            </h3>
            <div className="space-y-3">
              {/* Safe Inset Slider */}
              <div className="rounded-xl border border-crimson/30 bg-crimson/5 p-3">
                <div className="mb-1 flex items-center justify-between text-xs">
                  <span className="font-semibold text-text">{t.safeInset}</span>
                  <span className="font-mono font-bold text-rose-300">{config.keySafeInset ?? 8}px</span>
                </div>
                <input
                  type="range"
                  min={0}
                  max={16}
                  value={config.keySafeInset ?? 8}
                  onChange={(e) => onUpdateConfig({ keySafeInset: Number(e.target.value) })}
                  className="w-full cursor-pointer"
                />
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div className="rounded-xl border border-border bg-surface p-3">
                  <div className="mb-1 flex items-center justify-between text-xs">
                    <span className="text-text">{t.cornerRadius}</span>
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

                <div className="rounded-xl border border-border bg-surface p-3">
                  <div className="mb-1 flex items-center justify-between text-xs">
                    <span className="text-text">{t.borderWidth}</span>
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

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="mb-1 block text-xs text-muted">{t.borderStyle}</label>
                  <select
                    value={config.keyBorderStyle || "full"}
                    onChange={(e) => onUpdateConfig({ keyBorderStyle: e.target.value as KeyBorderStyle })}
                    className="w-full rounded-lg border border-border bg-bg px-3 py-2 text-xs text-text focus:border-cyan focus:outline-none"
                  >
                    {(["full", "top_bar", "bottom_bar", "focus_only", "none"] as const).map((st) => (
                      <option key={st} value={st}>
                        {t.borderStyles[st]}
                      </option>
                    ))}
                  </select>
                </div>

                <div>
                  <label className="mb-1 block text-xs text-muted">{t.bgStyle}</label>
                  <select
                    value={config.keyBgStyle || "solid"}
                    onChange={(e) => onUpdateConfig({ keyBgStyle: e.target.value as KeyBgStyle })}
                    className="w-full rounded-lg border border-border bg-bg px-3 py-2 text-xs text-text focus:border-cyan focus:outline-none"
                  >
                    {(["solid", "gradient", "tinted"] as const).map((st) => (
                      <option key={st} value={st}>
                        {t.bgStyles[st]}
                      </option>
                    ))}
                  </select>
                </div>
              </div>
            </div>
          </div>
        </div>

        {/* Layout, Typography & Visible Elements */}
        <div className="rounded-2xl border border-border bg-card/90 p-5 space-y-5">
          <div>
            <h3 className="mb-3 flex items-center gap-2 text-xs font-bold tracking-wide text-cyan uppercase">
              <Type className="h-3.5 w-3.5" />
              {t.secLayout}
            </h3>

            <div className="space-y-3">
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="mb-1 block text-xs text-muted">{t.layoutMode}</label>
                  <select
                    value={config.keyLayout || "standard"}
                    onChange={(e) => onUpdateConfig({ keyLayout: e.target.value as KeyLayout })}
                    className="w-full rounded-lg border border-border bg-bg px-3 py-2 text-xs text-text focus:border-cyan focus:outline-none"
                  >
                    {(["standard", "icon_focus", "compact"] as const).map((m) => (
                      <option key={m} value={m}>
                        {t.layoutModes[m]}
                      </option>
                    ))}
                  </select>
                </div>

                <div>
                  <label className="mb-1 block text-xs text-muted">{t.fontFamily}</label>
                  <select
                    value={config.keyFontFamily || "Segoe UI"}
                    onChange={(e) => onUpdateConfig({ keyFontFamily: e.target.value })}
                    className="w-full rounded-lg border border-border bg-bg px-3 py-2 text-xs text-text focus:border-cyan focus:outline-none"
                  >
                    {FONT_OPTIONS.map((f) => (
                      <option key={f} value={f}>
                        {f}
                      </option>
                    ))}
                  </select>
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div className="rounded-xl border border-border bg-surface p-3">
                  <div className="mb-1 flex items-center justify-between text-xs">
                    <span className="text-text">{t.fontScale}</span>
                    <span className="font-mono text-cyan">{config.keyFontScale ?? 100}%</span>
                  </div>
                  <input
                    type="range"
                    min={80}
                    max={130}
                    step={5}
                    value={config.keyFontScale ?? 100}
                    onChange={(e) => onUpdateConfig({ keyFontScale: Number(e.target.value) })}
                    className="w-full cursor-pointer"
                  />
                </div>

                <div className="rounded-xl border border-border bg-surface p-3">
                  <div className="mb-1 flex items-center justify-between text-xs">
                    <span className="text-text">{t.minOpacity}</span>
                    <span className="font-mono text-cyan">{config.minimizedOpacity ?? 45}%</span>
                  </div>
                  <input
                    type="range"
                    min={25}
                    max={80}
                    step={5}
                    value={config.minimizedOpacity ?? 45}
                    onChange={(e) => onUpdateConfig({ minimizedOpacity: Number(e.target.value) })}
                    className="w-full cursor-pointer"
                  />
                </div>
              </div>

              <div className="flex items-center justify-between rounded-xl border border-border bg-surface px-3.5 py-2.5">
                <span className="text-xs text-text">{t.textAlign}</span>
                <div className="flex gap-1.5">
                  {(
                    [
                      ["start", t.alignStart],
                      ["center", t.alignCenter],
                    ] as const
                  ).map(([val, label]) => (
                    <button
                      key={val}
                      type="button"
                      onClick={() => onUpdateConfig({ keyTextAlign: val as KeyTextAlign })}
                      className={`rounded-lg px-3 py-1 text-xs font-semibold transition ${
                        (config.keyTextAlign || "start") === val
                          ? "bg-cyan text-bg"
                          : "bg-bg text-muted hover:text-text"
                      }`}
                    >
                      {label}
                    </button>
                  ))}
                </div>
              </div>
            </div>
          </div>

          <div className="border-t border-border pt-4">
            <h3 className="mb-3 flex items-center gap-2 text-xs font-bold tracking-wide text-cyan uppercase">
              <Eye className="h-3.5 w-3.5" />
              {t.secElements}
            </h3>
            <div className="grid grid-cols-2 gap-2.5">
              {(
                [
                  ["showAppIcon", t.togAppIcon, true],
                  ["showAppBadge", t.togAppBadge, true],
                  ["showSecondaryLine", t.togSecondary, true],
                  ["showSlotTag", t.togSlotTag, false],
                  ["showFocusDot", t.togFocusDot, true],
                  ["showFooterScreen", t.togFooter, true],
                ] as const
              ).map(([field, label, defVal]) => (
                <label
                  key={field}
                  className="flex cursor-pointer items-center justify-between gap-2 rounded-xl border border-border bg-surface px-3 py-2.5 text-xs font-medium text-text hover:border-cyan/40"
                >
                  <span>{label}</span>
                  <input
                    type="checkbox"
                    checked={config[field] ?? defVal}
                    onChange={(e) => onUpdateConfig({ [field]: e.target.checked })}
                    className="h-4 w-4 accent-cyan"
                  />
                </label>
              ))}
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
