import { useCallback, useEffect, useRef, useState } from "react";
import {
  Braces,
  CheckCircle2,
  AlertCircle,
  Loader2,
  Copy,
  Download,
  Wand2,
  Save,
  ArrowLeft,
  Languages,
} from "lucide-react";
import { fetchDashboardState, saveDashboardConfig } from "../api";
import {
  BUTTON_STYLE_SDK_VERSION,
  configToStyleProfile,
  exportStyleProfile,
  fetchStyleProfiles,
  renderHardwarePreviews,
  saveStyleProfile,
  styleProfileToConfigPatch,
  type ButtonStyleProfile,
  type HardwarePreviewSet,
} from "../sdk/buttonStyleSdk";
import type { DockConfig, Lang } from "../types";

export function StyleJsonEditorPage() {
  const [lang, setLang] = useState<Lang>("ar");
  const [baseConfig, setBaseConfig] = useState<DockConfig | null>(null);
  const [profiles, setProfiles] = useState<ButtonStyleProfile[]>([]);
  const [selectedId, setSelectedId] = useState<string>("active");
  const [jsonText, setJsonText] = useState<string>("");
  const [parseError, setParseError] = useState<string | null>(null);
  const [saveState, setSaveState] = useState<"idle" | "saving" | "saved" | "error">("idle");
  const [previews, setPreviews] = useState<HardwarePreviewSet | null>(null);
  const [copied, setCopied] = useState(false);
  const [newProfileName, setNewProfileName] = useState("");
  const isInitialLoadRef = useRef(true);
  const baseConfigRef = useRef<DockConfig | null>(null);

  const isAr = lang === "ar";

  useEffect(() => {
    document.documentElement.lang = lang;
    document.documentElement.dir = isAr ? "rtl" : "ltr";
  }, [lang, isAr]);

  useEffect(() => {
    baseConfigRef.current = baseConfig;
  }, [baseConfig]);

  // Initial load: active config + all SDK profiles
  useEffect(() => {
    Promise.all([fetchDashboardState(), fetchStyleProfiles()])
      .then(([state, styleRes]) => {
        if (state.config) {
          setBaseConfig(state.config);
          setLang(state.config.language === "en" ? "en" : "ar");
          const activeProfile = configToStyleProfile(state.config);
          setJsonText(JSON.stringify(activeProfile, null, 2));
          renderHardwarePreviews(activeProfile)
            .then(setPreviews)
            .catch(() => {});
        }
        setProfiles(styleRes.profiles || []);
        setTimeout(() => {
          isInitialLoadRef.current = false;
        }, 250);
      })
      .catch(() => {});
  }, []);

  // Live preview + Auto-Save on JSON changes
  useEffect(() => {
    if (!jsonText.trim()) return;

    let parsed: ButtonStyleProfile;
    try {
      parsed = JSON.parse(jsonText) as ButtonStyleProfile;
      if (!parsed || typeof parsed !== "object" || Array.isArray(parsed)) {
        throw new Error(isAr ? "يجب أن يكون الملف كائن JSON صالح" : "Root must be a JSON object");
      }
      setParseError(null);
    } catch (err) {
      setParseError(err instanceof Error ? err.message : "Invalid JSON");
      setSaveState("error");
      return;
    }

    // Debounced live C# 144x144 PNG preview
    const previewTimer = setTimeout(() => {
      renderHardwarePreviews(parsed)
        .then(setPreviews)
        .catch(() => {});
    }, 150);

    // Debounced Auto-Save to /api/config (+ styles/<id>.json if custom profile)
    const saveTimer = setTimeout(async () => {
      if (isInitialLoadRef.current || !baseConfigRef.current) return;
      setSaveState("saving");
      try {
        const merged: DockConfig = {
          ...baseConfigRef.current,
          ...styleProfileToConfigPatch(parsed),
        };
        await saveDashboardConfig(merged);
        setBaseConfig(merged);

        // If editing a custom user profile, persist it to styles/<id>.json too
        if (parsed.id && !parsed.isBuiltin && selectedId !== "active") {
          const res = await saveStyleProfile(parsed);
          setProfiles(res.profiles || []);
        }
        setSaveState("saved");
      } catch {
        setSaveState("error");
      }
    }, 600);

    return () => {
      clearTimeout(previewTimer);
      clearTimeout(saveTimer);
    };
  }, [jsonText, selectedId, isAr]);

  const handleLoadProfile = useCallback(
    (id: string) => {
      setSelectedId(id);
      if (id === "active" && baseConfig) {
        setJsonText(JSON.stringify(configToStyleProfile(baseConfig), null, 2));
        return;
      }
      const found = profiles.find((p) => p.id === id);
      if (found) {
        setJsonText(JSON.stringify(found, null, 2));
      }
    },
    [baseConfig, profiles]
  );

  const handleFormat = () => {
    try {
      const parsed = JSON.parse(jsonText);
      setJsonText(JSON.stringify(parsed, null, 2));
      setParseError(null);
    } catch (err) {
      setParseError(err instanceof Error ? err.message : "Invalid JSON");
    }
  };

  const handleCopy = async () => {
    try {
      await navigator.clipboard.writeText(jsonText);
      setCopied(true);
      setTimeout(() => setCopied(false), 1600);
    } catch {}
  };

  const handleSaveAsNew = async () => {
    const name = newProfileName.trim();
    if (!name || parseError) return;
    try {
      const parsed = JSON.parse(jsonText) as ButtonStyleProfile;
      const id =
        name
          .toLowerCase()
          .replace(/[^a-z0-9\-_]+/g, "-")
          .replace(/^-+|-+$/g, "") || `style-${Date.now()}`;
      const next: ButtonStyleProfile = { ...parsed, id, name, isBuiltin: false, schemaVersion: BUTTON_STYLE_SDK_VERSION };
      const res = await saveStyleProfile(next);
      setProfiles(res.profiles || []);
      setSelectedId(res.profile.id);
      setJsonText(JSON.stringify(res.profile, null, 2));
      setNewProfileName("");
      setSaveState("saved");
    } catch {
      setSaveState("error");
    }
  };

  const handleExport = () => {
    try {
      const parsed = JSON.parse(jsonText) as ButtonStyleProfile;
      exportStyleProfile(parsed);
    } catch {}
  };

  const previewItems: Array<{ key: keyof HardwarePreviewSet; label: string }> = [
    { key: "window_focused", label: "Active (S2)" },
    { key: "window_idle", label: "Window (S1)" },
    { key: "keyboard", label: "My Keyboard" },
    { key: "throw", label: "Throw" },
  ];

  return (
    <div className="min-h-screen bg-bg text-text">
      <div className="h-1 w-full bg-gradient-to-r from-crimson via-cyan to-blue" />

      <div className="mx-auto max-w-6xl px-4 py-5 sm:px-6">
        {/* Top Bar */}
        <header className="mb-5 flex flex-wrap items-center justify-between gap-3 border-b border-border pb-4">
          <div className="flex items-center gap-3">
            <div className="h-10 w-10 shrink-0 overflow-hidden rounded-xl border border-white/10 bg-bg">
              <img src="./logo.png" alt="Window Mentor" className="h-full w-full object-cover" />
            </div>
            <div>
              <div className="flex items-center gap-2">
                <Braces className="h-4 w-4 text-cyan" />
                <h1 className="text-base font-extrabold text-text">
                  {isAr ? "محرر JSON لحزمة تصميم الأزرار (SDK)" : "Button Style SDK — JSON Editor"}
                </h1>
                <span className="rounded-full border border-cyan/30 bg-cyan/10 px-2 py-0.5 font-mono text-[10px] font-bold text-cyan">
                  SDK v{BUTTON_STYLE_SDK_VERSION}
                </span>
              </div>
              <p className="text-xs text-muted">
                {isAr
                  ? "حفظ تلقائي فوري + معاينة حية 144×144 مباشرة من محرك C#"
                  : "Auto-save enabled + exact live 144×144 C# PNG hardware preview"}
              </p>
            </div>
          </div>

          <div className="flex flex-wrap items-center gap-2">
            {/* Live Auto-Save Status Pill */}
            <div
              className={`inline-flex items-center gap-1.5 rounded-full border px-3 py-1 text-xs font-semibold ${
                parseError || saveState === "error"
                  ? "border-crimson/40 bg-crimson/15 text-rose-300"
                  : saveState === "saving"
                    ? "border-blue/40 bg-blue/15 text-blue"
                    : "border-green/40 bg-green/10 text-green"
              }`}
            >
              {parseError || saveState === "error" ? (
                <>
                  <AlertCircle className="h-3.5 w-3.5" />
                  <span>{isAr ? "خطأ في JSON" : "JSON Error"}</span>
                </>
              ) : saveState === "saving" ? (
                <>
                  <Loader2 className="h-3.5 w-3.5 animate-spin" />
                  <span>{isAr ? "جاري الحفظ التلقائي..." : "Auto-saving..."}</span>
                </>
              ) : (
                <>
                  <CheckCircle2 className="h-3.5 w-3.5" />
                  <span>{isAr ? "محفوظ تلقائياً" : "Auto-saved"}</span>
                </>
              )}
            </div>

            <button
              type="button"
              onClick={() => setLang(isAr ? "en" : "ar")}
              className="inline-flex items-center gap-1 rounded-lg border border-border bg-card px-2.5 py-1.5 text-xs font-semibold text-muted hover:text-text"
            >
              <Languages className="h-3.5 w-3.5" />
              {isAr ? "EN" : "عربي"}
            </button>

            <a
              href="./"
              className="inline-flex items-center gap-1.5 rounded-lg border border-border bg-card px-3 py-1.5 text-xs font-semibold text-text hover:border-cyan"
            >
              <ArrowLeft className="h-3.5 w-3.5" />
              {isAr ? "لوحة التحكم" : "Dashboard"}
            </a>
          </div>
        </header>

        {/* LIVE PREVIEW PINNED ABOVE EDITOR SECTION */}
        <section className="mb-5 rounded-2xl border border-border bg-card/90 p-5 shadow-sm backdrop-blur-sm">
          <div className="mb-3 flex flex-wrap items-center justify-between gap-2">
            <span className="text-xs font-bold tracking-wide text-cyan uppercase">
              {isAr ? "المعاينة الحية للأزرار (144×144 PNG مباشر)" : "Live Hardware Key Preview (Exact 144×144 PNG)"}
            </span>
            <span className="font-mono text-[11px] text-muted">
              POST /api/styles/render-preview
            </span>
          </div>

          <div dir="ltr" className="flex flex-wrap items-center justify-center gap-6 rounded-xl border border-border bg-bg py-5 px-4">
            {previewItems.map(({ key, label }) => (
              <div key={key} className="flex flex-col items-center gap-2">
                <div className="relative h-[124px] w-[124px] overflow-hidden rounded-[22px] bg-black shadow-2xl ring-2 ring-white/10">
                  {previews?.[key] ? (
                    <img src={previews[key]} alt={label} className="h-full w-full object-contain" />
                  ) : (
                    <div className="flex h-full w-full items-center justify-center text-[10px] text-muted">
                      144×144
                    </div>
                  )}
                  <div className="pointer-events-none absolute inset-[6px] rounded-[16px] border border-dashed border-white/15" />
                </div>
                <span className="font-mono text-[10.5px] text-muted">{label}</span>
              </div>
            ))}
          </div>
        </section>

        {/* JSON SDK EDITOR SECTION */}
        <section className="rounded-2xl border border-border bg-card/90 p-5 shadow-sm backdrop-blur-sm">
          {/* Toolbar */}
          <div className="mb-3.5 flex flex-wrap items-center justify-between gap-3">
            <div className="flex flex-wrap items-center gap-2">
              <select
                value={selectedId}
                onChange={(e) => handleLoadProfile(e.target.value)}
                className="rounded-lg border border-border bg-bg px-3 py-1.5 text-xs font-semibold text-text focus:border-cyan focus:outline-none"
              >
                <option value="active">{isAr ? "الإعداد النشط حالياً" : "Current Active Style"}</option>
                {profiles.map((p) => (
                  <option key={p.id} value={p.id}>
                    {p.name} ({p.isBuiltin ? "built-in" : `styles/${p.id}.json`})
                  </option>
                ))}
              </select>

              <button
                type="button"
                onClick={handleFormat}
                className="inline-flex items-center gap-1 rounded-lg border border-border bg-surface px-3 py-1.5 text-xs font-semibold text-text hover:border-cyan"
              >
                <Wand2 className="h-3.5 w-3.5 text-cyan" />
                {isAr ? "تنسيق" : "Format"}
              </button>

              <button
                type="button"
                onClick={handleCopy}
                className="inline-flex items-center gap-1 rounded-lg border border-border bg-surface px-3 py-1.5 text-xs font-semibold text-text hover:border-cyan"
              >
                <Copy className="h-3.5 w-3.5" />
                {copied ? (isAr ? "تم النسخ ✓" : "Copied ✓") : isAr ? "نسخ" : "Copy"}
              </button>

              <button
                type="button"
                onClick={handleExport}
                disabled={Boolean(parseError)}
                className="inline-flex items-center gap-1 rounded-lg border border-border bg-surface px-3 py-1.5 text-xs font-semibold text-text hover:border-cyan disabled:opacity-40"
              >
                <Download className="h-3.5 w-3.5" />
                {isAr ? "تصدير" : "Export"}
              </button>
            </div>

            <div className="flex items-center gap-2">
              <input
                type="text"
                value={newProfileName}
                onChange={(e) => setNewProfileName(e.target.value)}
                onKeyDown={(e) => e.key === "Enter" && handleSaveAsNew()}
                placeholder={isAr ? "حفظ كقالب جديد..." : "Save as new profile..."}
                className="w-44 rounded-lg border border-border bg-bg px-3 py-1.5 text-xs text-text focus:border-cyan focus:outline-none"
              />
              <button
                type="button"
                onClick={handleSaveAsNew}
                disabled={!newProfileName.trim() || Boolean(parseError)}
                className="inline-flex items-center gap-1.5 rounded-lg bg-gradient-to-r from-cyan to-blue px-3 py-1.5 text-xs font-bold text-bg transition hover:brightness-110 disabled:opacity-40"
              >
                <Save className="h-3.5 w-3.5" />
                {isAr ? "حفظ قالب" : "Save Pack"}
              </button>
            </div>
          </div>

          {parseError && (
            <div dir="ltr" className="mb-3 flex items-center gap-2 rounded-xl border border-crimson/40 bg-crimson/10 px-3.5 py-2 font-mono text-xs text-rose-300">
              <AlertCircle className="h-4 w-4 shrink-0" />
              <span>{parseError}</span>
            </div>
          )}

          <textarea
            dir="ltr"
            spellCheck={false}
            value={jsonText}
            onChange={(e) => setJsonText(e.target.value)}
            className="min-h-[460px] w-full rounded-xl border border-border bg-bg p-4 font-mono text-[13px] leading-relaxed text-slate-100 focus:border-cyan focus:outline-none"
          />
        </section>
      </div>
    </div>
  );
}
