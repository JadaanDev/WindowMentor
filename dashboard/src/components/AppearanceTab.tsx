import { useEffect, useRef, useState } from "react";
import { Palette, Download, Upload, Sparkles, Sliders, Type, Eye, Save, Trash2, Layers, Braces, ExternalLink } from "lucide-react";
import { I18N } from "../i18n";
import {
  BUTTON_STYLE_SDK_VERSION,
  configToStyleProfile,
  deleteStyleProfile,
  exportStyleProfile,
  fetchStyleProfiles,
  renderHardwarePreviews,
  saveStyleProfile,
  styleProfileToConfigPatch,
  type ButtonStyleProfile,
  type HardwarePreviewSet,
} from "../sdk/buttonStyleSdk";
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
  const [profiles, setProfiles] = useState<ButtonStyleProfile[]>([]);
  const [previews, setPreviews] = useState<HardwarePreviewSet | null>(null);
  const [newProfileName, setNewProfileName] = useState("");
  const [savingProfile, setSavingProfile] = useState(false);

  // Load SDK profiles on mount
  useEffect(() => {
    fetchStyleProfiles()
      .then((res) => setProfiles(res.profiles || []))
      .catch(() => {});
  }, []);

  // Debounced pixel-exact C# 144x144 PNG preview from Button Style SDK
  useEffect(() => {
    const profile = configToStyleProfile(config);
    const timer = setTimeout(() => {
      renderHardwarePreviews(profile)
        .then((p) => setPreviews(p))
        .catch(() => {});
    }, 120);
    return () => clearTimeout(timer);
  }, [config]);

  const handleApplyProfile = (p: ButtonStyleProfile) => {
    onUpdateConfig(styleProfileToConfigPatch(p));
  };

  const handleSaveAsProfile = async () => {
    const name = newProfileName.trim();
    if (!name) return;
    setSavingProfile(true);
    try {
      const id = name
        .toLowerCase()
        .replace(/[^a-z0-9\-_]+/g, "-")
        .replace(/^-+|-+$/g, "") || `style-${Date.now()}`;
      const profile = configToStyleProfile(config, { id, name, author: "User" });
      const res = await saveStyleProfile(profile);
      setProfiles(res.profiles || []);
      onUpdateConfig({ styleProfileId: res.profile.id });
      setNewProfileName("");
      onToast(t.saved, "success");
    } catch {
      onToast(t.errorSave, "error");
    } finally {
      setSavingProfile(false);
    }
  };

  const handleDeleteProfile = async (id: string) => {
    try {
      const res = await deleteStyleProfile(id);
      setProfiles(res.profiles || []);
      onToast(t.saved, "info");
    } catch {
      onToast(t.errorSave, "error");
    }
  };

  const handleImportStyle = (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;
    const reader = new FileReader();
    reader.onload = () => {
      try {
        const data = JSON.parse(String(reader.result)) as ButtonStyleProfile;
        if (data && typeof data === "object") {
          onUpdateConfig(styleProfileToConfigPatch(data));
          onToast(t.saved, "success");
        }
      } catch {
        onToast(t.errorSave, "error");
      }
    };
    reader.readAsText(file);
  };

  const previewItems: Array<{ key: keyof HardwarePreviewSet; label: string }> = [
    { key: "window_focused", label: "Active (S2)" },
    { key: "window_idle", label: "Window (S1)" },
    { key: "keyboard", label: "My Keyboard" },
    { key: "throw", label: "Throw" },
  ];

  return (
    <div className="space-y-5">
      {/* Live Exact C# 144x144 PNG Preview + SDK Profile Manager */}
      <div className="rounded-2xl border border-border bg-card/90 p-5 shadow-sm backdrop-blur-sm">
        <div className="mb-4 flex flex-wrap items-start justify-between gap-3">
          <div>
            <div className="flex items-center gap-2">
              <Layers className="h-4 w-4 text-cyan" />
              <h2 className="text-sm font-bold tracking-wide text-cyan uppercase">{t.hwStyleTitle}</h2>
              <span className="rounded-full border border-cyan/30 bg-cyan/10 px-2 py-0.5 font-mono text-[10px] font-bold text-cyan">
                SDK v{BUTTON_STYLE_SDK_VERSION}
              </span>
            </div>
            <p className="mt-1 text-xs text-muted">{t.hwStyleDesc}</p>
          </div>
          <div className="flex flex-wrap items-center gap-2">
            <a
              href="?view=style-sdk"
              target="_blank"
              rel="noopener noreferrer"
              className="inline-flex items-center gap-1.5 rounded-lg border border-cyan/40 bg-cyan/10 px-3 py-1.5 text-xs font-bold text-cyan transition hover:bg-cyan/20"
            >
              <Braces className="h-3.5 w-3.5" />
              {t.openJsonEditor}
              <ExternalLink className="h-3 w-3 opacity-80" />
            </a>
            <button
              type="button"
              onClick={() => exportStyleProfile(configToStyleProfile(config))}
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
            <input ref={fileRef} type="file" accept=".json" className="hidden" onChange={handleImportStyle} />
          </div>
        </div>

        {/* Exact C# Engine 144x144 PNG Preview Strip */}
        <div className="rounded-2xl border border-border bg-bg p-5">
          <div className="mb-3 flex flex-wrap items-center justify-between gap-2">
            <span className="text-xs font-semibold text-text">{t.livePreview}</span>
            <span className="text-[11px] text-muted">{t.bezelHint}</span>
          </div>

          <div dir="ltr" className="flex flex-wrap items-center justify-center gap-5 py-2">
            {previewItems.map(({ key, label }) => (
              <div key={key} className="flex flex-col items-center gap-2">
                <div className="relative h-[120px] w-[120px] overflow-hidden rounded-[22px] bg-black shadow-2xl ring-2 ring-white/10">
                  {previews?.[key] ? (
                    <img
                      src={previews[key]}
                      alt={label}
                      className="h-full w-full object-contain"
                    />
                  ) : (
                    <div className="flex h-full w-full items-center justify-center text-[10px] text-muted">
                      144×144
                    </div>
                  )}
                  {/* Physical Stream Deck bezel crop guide */}
                  <div className="pointer-events-none absolute inset-[6px] rounded-[16px] border border-dashed border-white/15" />
                </div>
                <span className="font-mono text-[10px] text-muted">{label}</span>
              </div>
            ))}
          </div>
        </div>

        {/* SDK Style Profiles (Built-in + Custom styles/*.json) */}
        <div className="mt-4 space-y-3">
          <div className="flex flex-wrap items-center justify-between gap-2">
            <div className="flex items-center gap-1.5 text-xs font-semibold text-muted">
              <Sparkles className="h-3.5 w-3.5 text-crimson" />
              <span>{t.presetsTitle}</span>
            </div>

            <div className="flex items-center gap-2">
              <input
                type="text"
                value={newProfileName}
                onChange={(e) => setNewProfileName(e.target.value)}
                onKeyDown={(e) => e.key === "Enter" && handleSaveAsProfile()}
                placeholder={t.saveProfilePlaceholder}
                className="w-44 rounded-lg border border-border bg-bg px-3 py-1.5 text-xs text-text focus:border-cyan focus:outline-none"
              />
              <button
                type="button"
                onClick={handleSaveAsProfile}
                disabled={savingProfile || !newProfileName.trim()}
                className="inline-flex items-center gap-1.5 rounded-lg bg-gradient-to-r from-cyan to-blue px-3 py-1.5 text-xs font-bold text-bg transition hover:brightness-110 disabled:opacity-50"
              >
                <Save className="h-3.5 w-3.5" />
                {t.saveProfileBtn}
              </button>
            </div>
          </div>

          <div className="grid grid-cols-2 gap-2.5 sm:grid-cols-3 md:grid-cols-5">
            {profiles.map((p) => {
              const active = config.styleProfileId === p.id;
              return (
                <div
                  key={p.id}
                  className={`group relative flex flex-col justify-between rounded-xl border p-3 transition ${
                    active
                      ? "border-cyan bg-cyan/10 ring-1 ring-cyan/30"
                      : "border-border bg-surface hover:border-cyan/50"
                  }`}
                >
                  <button
                    type="button"
                    onClick={() => handleApplyProfile(p)}
                    className="flex flex-col items-start gap-2 text-start"
                  >
                    <div className="flex items-center gap-1.5">
                      {[p.keyBgHex, p.leftAccentHex, p.midAccentHex, p.keyboardArabicHex].map((hex, i) => (
                        <span
                          key={i}
                          className="h-3.5 w-3.5 rounded-full border border-white/15"
                          style={{ backgroundColor: hex }}
                        />
                      ))}
                    </div>
                    <span className="truncate text-xs font-bold text-text">{p.name}</span>
                    <span className="font-mono text-[10px] text-muted">
                      {p.isBuiltin ? "built-in" : `styles/${p.id}.json`}
                    </span>
                  </button>

                  {!p.isBuiltin && (
                    <button
                      type="button"
                      onClick={() => handleDeleteProfile(p.id)}
                      title={t.deleteProfile}
                      className="absolute top-2 end-2 rounded-md p-1 text-muted opacity-0 transition hover:bg-crimson/20 hover:text-rose-300 group-hover:opacity-100"
                    >
                      <Trash2 className="h-3.5 w-3.5" />
                    </button>
                  )}
                </div>
              );
            })}
          </div>
        </div>
      </div>

      {/* Detailed SDK Controls Grid */}
      <div className="grid grid-cols-1 gap-5 lg:grid-cols-2">
        {/* Colors & Geometry */}
        <div className="space-y-5 rounded-2xl border border-border bg-card/90 p-5">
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
                  ["keyboardArabicHex", t.colKbAr, "#E11D48"],
                  ["keyboardOtherHex", t.colKbOther, "#22D3EE"],
                  ["keyBgHex", t.colBg, "#11151E"],
                  ["keyFocusBgHex", t.colFocusBg, "#182235"],
                  ["textHex", t.colText, "#F5F8FC"],
                  ["secondaryTextHex", t.colSecText, "#A0B4CD"],
                ] as const
              ).map(([field, label, fallback]) => (
                <label
                  key={field}
                  className="flex items-center justify-between gap-2 rounded-xl border border-border bg-surface px-2.5 py-2 text-[11.5px] font-medium text-text"
                >
                  <span className="truncate">{label}</span>
                  <input
                    type="color"
                    value={config[field] || fallback}
                    onChange={(e) => onUpdateConfig({ [field]: e.target.value })}
                    className="h-6 w-8 shrink-0 cursor-pointer rounded border border-border bg-bg p-0.5"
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

              <div className="grid grid-cols-3 gap-2.5">
                <div className="rounded-xl border border-border bg-surface p-2.5">
                  <div className="mb-1 flex items-center justify-between text-[11px]">
                    <span className="truncate text-text">{t.cornerRadius}</span>
                    <span className="font-mono text-cyan">{config.keyRadius ?? 14}px</span>
                  </div>
                  <input
                    type="range"
                    min={0}
                    max={32}
                    value={config.keyRadius ?? 14}
                    onChange={(e) => onUpdateConfig({ keyRadius: Number(e.target.value) })}
                    className="w-full cursor-pointer"
                  />
                </div>

                <div className="rounded-xl border border-border bg-surface p-2.5">
                  <div className="mb-1 flex items-center justify-between text-[11px]">
                    <span className="truncate text-text">{t.borderWidth}</span>
                    <span className="font-mono text-cyan">{config.keyBorderWidth ?? 4}px</span>
                  </div>
                  <input
                    type="range"
                    min={1}
                    max={10}
                    value={config.keyBorderWidth ?? 4}
                    onChange={(e) => onUpdateConfig({ keyBorderWidth: Number(e.target.value) })}
                    className="w-full cursor-pointer"
                  />
                </div>

                <div className="rounded-xl border border-border bg-surface p-2.5">
                  <div className="mb-1 flex items-center justify-between text-[11px]">
                    <span className="truncate text-text">{t.headerAlpha}</span>
                    <span className="font-mono text-cyan">{config.headerAlpha ?? 34}%</span>
                  </div>
                  <input
                    type="range"
                    min={0}
                    max={100}
                    step={2}
                    value={config.headerAlpha ?? 34}
                    onChange={(e) => onUpdateConfig({ headerAlpha: Number(e.target.value) })}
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
                    {(["full", "top_bar", "bottom_bar", "left_bar", "focus_only", "double_ring", "none"] as const).map((st) => (
                      <option key={st} value={st}>
                        {t.borderStyles[st]}
                      </option>
                    ))}
                  </select>
                </div>

                <div>
                  <label className="mb-1 block text-xs text-muted">{t.bgStyle}</label>
                  <select
                    value={config.keyBgStyle || "gradient"}
                    onChange={(e) => onUpdateConfig({ keyBgStyle: e.target.value as KeyBgStyle })}
                    className="w-full rounded-lg border border-border bg-bg px-3 py-2 text-xs text-text focus:border-cyan focus:outline-none"
                  >
                    {(["solid", "gradient", "tinted", "radial_glow"] as const).map((st) => (
                      <option key={st} value={st}>
                        {t.bgStyles[st]}
                      </option>
                    ))}
                  </select>
                </div>
              </div>

              <label className="flex cursor-pointer items-center justify-between rounded-xl border border-border bg-surface px-3.5 py-2.5 text-xs font-medium text-text">
                <span>{t.focusGlow}</span>
                <input
                  type="checkbox"
                  checked={config.focusGlow !== false}
                  onChange={(e) => onUpdateConfig({ focusGlow: e.target.checked })}
                  className="h-4 w-4 accent-cyan"
                />
              </label>
            </div>
          </div>
        </div>

        {/* Layout, Typography & Visible Elements */}
        <div className="space-y-5 rounded-2xl border border-border bg-card/90 p-5">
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
                    {(["standard", "icon_focus", "compact", "split_badge"] as const).map((m) => (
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

              <div className="grid grid-cols-3 gap-2.5">
                <div className="rounded-xl border border-border bg-surface p-2.5">
                  <div className="mb-1 flex items-center justify-between text-[11px]">
                    <span className="truncate text-text">{t.fontScale}</span>
                    <span className="font-mono text-cyan">{config.keyFontScale ?? 100}%</span>
                  </div>
                  <input
                    type="range"
                    min={75}
                    max={135}
                    step={5}
                    value={config.keyFontScale ?? 100}
                    onChange={(e) => onUpdateConfig({ keyFontScale: Number(e.target.value) })}
                    className="w-full cursor-pointer"
                  />
                </div>

                <div className="rounded-xl border border-border bg-surface p-2.5">
                  <div className="mb-1 flex items-center justify-between text-[11px]">
                    <span className="truncate text-text">{t.iconSize}</span>
                    <span className="font-mono text-cyan">{config.iconSize ?? 22}px</span>
                  </div>
                  <input
                    type="range"
                    min={16}
                    max={48}
                    step={2}
                    value={config.iconSize ?? 22}
                    onChange={(e) => onUpdateConfig({ iconSize: Number(e.target.value) })}
                    className="w-full cursor-pointer"
                  />
                </div>

                <div className="rounded-xl border border-border bg-surface p-2.5">
                  <div className="mb-1 flex items-center justify-between text-[11px]">
                    <span className="truncate text-text">{t.minOpacity}</span>
                    <span className="font-mono text-cyan">{config.minimizedOpacity ?? 45}%</span>
                  </div>
                  <input
                    type="range"
                    min={20}
                    max={85}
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

              <label className="flex cursor-pointer items-center justify-between rounded-xl border border-border bg-surface px-3.5 py-2.5 text-xs font-medium text-text">
                <span>{t.uppercaseBadge}</span>
                <input
                  type="checkbox"
                  checked={Boolean(config.uppercaseBadge)}
                  onChange={(e) => onUpdateConfig({ uppercaseBadge: e.target.checked })}
                  className="h-4 w-4 accent-cyan"
                />
              </label>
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
