import { useEffect, useState, useCallback } from "react";
import { RefreshCw, Sparkles, Trash2, Plus, Wifi, WifiOff, Sliders, RotateCcw } from "lucide-react";
import { mcpClient } from "../api";
import { I18N } from "../i18n";
import type {
  DockConfig,
  KeyMode,
  KeyRole,
  KeyScreen,
  Lang,
  McpAction,
  McpDevice,
  McpLayer,
  McpProfile,
} from "../types";

interface Props {
  lang: Lang;
  config: DockConfig;
  onToast: (text: string, tone?: "success" | "error" | "info") => void;
}

interface SelectedSlot {
  col: number;
  row: number;
  action: McpAction | null;
}

export function DeckLayoutTab({ lang, config, onToast }: Props) {
  const t = I18N[lang];
  const [status, setStatus] = useState<"connecting" | "connected" | "offline">("connecting");
  const [genId, setGenId] = useState<string | null>(null);
  const [devices, setDevices] = useState<McpDevice[]>([]);
  const [profiles, setProfiles] = useState<McpProfile[]>([]);
  const [layers, setLayers] = useState<McpLayer[]>([]);
  const [deviceId, setDeviceId] = useState("");
  const [profileId, setProfileId] = useState("");
  const [layerId, setLayerId] = useState("");
  const [actions, setActions] = useState<McpAction[]>([]);
  const [selected, setSelected] = useState<SelectedSlot | null>(null);
  const [busy, setBusy] = useState(false);

  const [edRole, setEdRole] = useState<KeyRole>("slot");
  const [edScreen, setEdScreen] = useState<KeyScreen>("left");
  const [edMode, setEdMode] = useState<KeyMode>("stable");
  const [edSlot, setEdSlot] = useState<number>(1);
  const [edAccent, setEdAccent] = useState<string>("");
  const [edBraveFilter, setEdBraveFilter] = useState<string>("all");
  const [edBraveTarget, setEdBraveTarget] = useState<string>("");

  const loadPage = useCallback(async (pid: string, lid: string, gid: string) => {
    if (!pid || !lid || !gid) return;
    await mcpClient.tool("profile_switch", { profile_id: pid, layer_id: lid, generation_id: gid });
    const aRes = await mcpClient.tool<{ actions?: McpAction[] }>("layer_list_actions", {
      layer_id: lid,
      generation_id: gid,
    });
    setActions(aRes.actions || []);
  }, []);

  const loadProfile = useCallback(
    async (pid: string, gid: string) => {
      if (!pid || !gid) return;
      const lRes = await mcpClient.tool<{ layers?: McpLayer[] }>("layer_list", {
        profile_id: pid,
        generation_id: gid,
      });
      const visibleLayers = (lRes.layers || []).filter((l) => !l.is_pinned);
      setLayers(visibleLayers);
      const active = visibleLayers.find((l) => l.is_visible) || visibleLayers[0];
      if (active) {
        setLayerId(active.id);
        await loadPage(pid, active.id, gid);
      } else {
        setLayerId("");
        setActions([]);
      }
    },
    [loadPage]
  );

  const loadDevice = useCallback(
    async (did: string, gid: string) => {
      if (!did || !gid) return;
      const pRes = await mcpClient.tool<{ profiles?: McpProfile[] }>("profile_list", {
        device_id: did,
        generation_id: gid,
      });
      const list = pRes.profiles || [];
      setProfiles(list);
      if (list[0]) {
        setProfileId(list[0].id);
        await loadProfile(list[0].id, gid);
      } else {
        setProfileId("");
        setLayers([]);
        setActions([]);
      }
    },
    [loadProfile]
  );

  const connectMcp = useCallback(async () => {
    setStatus("connecting");
    setSelected(null);
    try {
      mcpClient.reset();
      await mcpClient.call("initialize", {
        protocolVersion: "2025-03-26",
        capabilities: {},
        clientInfo: { name: "window-mentor-dashboard", version: "1.3.0" },
      });
      const gen = await mcpClient.tool<{ generation_id: string }>("generation_start", {
        task_description: "Manage Window Mentor layout via dashboard",
      });
      setGenId(gen.generation_id);
      const devRes = await mcpClient.tool<{ devices?: McpDevice[] }>("device_list", {
        generation_id: gen.generation_id,
      });
      const list = devRes.devices || [];
      setDevices(list);
      setStatus("connected");
      if (list[0]) {
        setDeviceId(list[0].id);
        await loadDevice(list[0].id, gen.generation_id);
      }
    } catch {
      setStatus("offline");
    }
  }, [loadDevice]);

  useEffect(() => {
    connectMcp();
  }, [connectMcp]);

  const handleSelectCell = (col: number, row: number, action: McpAction | null) => {
    setSelected({ col, row, action });
    if (action?.plugin_id === "com.mdj.screendock") {
      const s = action.settings || {};
      const isKbUuid = (action.type_name || "").toLowerCase().includes("keyboard");
      setEdRole(isKbUuid ? "my-keyboard" : (s.role as KeyRole) || "slot");
      setEdScreen((s.screen as KeyScreen) || "left");
      setEdMode((s.mode as KeyMode) || "stable");
      setEdSlot(Number(s.slot) || 1);
      setEdAccent(s.customAccent || "");
      setEdBraveFilter(s.braveFilter || "all");
      setEdBraveTarget(s.braveTarget || "");
    } else {
      setEdAccent("");
      setEdBraveFilter("all");
      setEdBraveTarget("");
    }
  };

  const handleApplyKey = async () => {
    if (!selected || !genId || !layerId) return;
    setBusy(true);
    try {
      if (selected.action) {
        await mcpClient.tool("action_delete", { action_id: selected.action.id, generation_id: genId });
      }
      const actionType = edRole === "my-keyboard" ? "com.mdj.screendock.my-keyboard" : "com.mdj.screendock.key";
      const settings: Record<string, unknown> = {
        role: edRole,
        screen: edScreen,
        mode: edMode,
        slot: edSlot,
      };
      if (edAccent) settings.customAccent = edAccent;
      if (edRole.startsWith("brave_")) {
        settings.braveFilter = edBraveFilter;
        if (edBraveTarget.trim()) settings.braveTarget = edBraveTarget.trim();
      }

      await mcpClient.tool("action_place", {
        generation_id: genId,
        layer_id: layerId,
        col: selected.col,
        row: selected.row,
        action_type: actionType,
        settings,
      });
      await loadPage(profileId, layerId, genId);
      setSelected(null);
      onToast(t.saved, "success");
    } catch {
      onToast(t.errorSave, "error");
    } finally {
      setBusy(false);
    }
  };

  const handleDeleteKey = async () => {
    if (!selected?.action || !genId) return;
    setBusy(true);
    try {
      await mcpClient.tool("action_delete", { action_id: selected.action.id, generation_id: genId });
      await loadPage(profileId, layerId, genId);
      setSelected(null);
      onToast(t.keyRemoved, "info");
    } catch {
      onToast(t.errorSave, "error");
    } finally {
      setBusy(false);
    }
  };

  const handleAutoFill = async () => {
    const dev = devices.find((d) => d.id === deviceId);
    if (!dev || !genId || !layerId) return;
    if (!window.confirm(t.autoFillConfirm)) return;

    const occupied = new Set(actions.map((a) => `${a.col},${a.row}`));
    const presetKeys: Array<{ role: KeyRole; screen: KeyScreen; mode: KeyMode; slot: number }> = [
      { role: "slot", screen: "left", mode: "stable", slot: 1 },
      { role: "slot", screen: "left", mode: "stable", slot: 2 },
      { role: "slot", screen: "left", mode: "stable", slot: 3 },
      { role: "slot", screen: "mid", mode: "stable", slot: 1 },
      { role: "slot", screen: "mid", mode: "stable", slot: 2 },
      { role: "slot", screen: "mid", mode: "stable", slot: 3 },
      { role: "throw_mid_right", screen: "mid", mode: "stable", slot: 1 },
      { role: "throw_left_right", screen: "left", mode: "stable", slot: 1 },
      { role: "maximize", screen: "mid", mode: "stable", slot: 1 },
      { role: "my-keyboard", screen: "mid", mode: "stable", slot: 1 },
    ];

    setBusy(true);
    try {
      let idx = 0;
      const { columns, rows } = dev.button_layout;
      for (let r = 0; r < rows && idx < presetKeys.length; r++) {
        for (let c = 0; c < columns && idx < presetKeys.length; c++) {
          if (occupied.has(`${c},${r}`)) continue;
          const k = presetKeys[idx++];
          await mcpClient.tool("action_place", {
            generation_id: genId,
            layer_id: layerId,
            col: c,
            row: r,
            action_type: k.role === "my-keyboard" ? "com.mdj.screendock.my-keyboard" : "com.mdj.screendock.key",
            settings: k,
          });
        }
      }
      await loadPage(profileId, layerId, genId);
      onToast(t.autoFillDone, "success");
    } catch {
      onToast(t.errorSave, "error");
    } finally {
      setBusy(false);
    }
  };

  const currentDevice = devices.find((d) => d.id === deviceId);
  const actionMap = new Map<string, McpAction>();
  actions.forEach((a) => actionMap.set(`${a.col},${a.row}`, a));

  const getKeyAccent = (a?: McpAction) => {
    if (!a || a.plugin_id !== "com.mdj.screendock") return undefined;
    if (a.settings?.customAccent) return a.settings.customAccent;
    const role = a.settings?.role;
    if (role === "my-keyboard" || (a.type_name || "").toLowerCase().includes("keyboard")) {
      return "#E11D48";
    }
    if (role === "throw_mid_right" || role === "throw_left_right" || role === "maximize") {
      return config.rightAccentHex || "#FBBF24";
    }
    return a.settings?.screen === "mid"
      ? config.midAccentHex || "#3B82F6"
      : config.leftAccentHex || "#22D3EE";
  };

  const getKeySubtitle = (a: McpAction) => {
    if (a.plugin_id !== "com.mdj.screendock") return a.type_name || "";
    const s = a.settings;
    if ((a.type_name || "").toLowerCase().includes("keyboard") || s?.role === "my-keyboard") {
      return "AR / EN";
    }
    if (!s || !s.role || s.role === "slot") {
      const scr = s?.screen === "mid" ? "S1" : "S2";
      const mod = s?.mode === "recent" ? "R" : "S";
      return `${scr} · ${mod}${s?.slot ?? 1}`;
    }
    return t.roles[s.role] || a.type_name || "";
  };

  return (
    <div className="rounded-2xl border border-border bg-card/90 p-5 shadow-sm backdrop-blur-sm">
      <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
        <div className="flex items-center gap-2.5">
          <h2 className="text-sm font-bold tracking-wide text-cyan uppercase">{t.deckTitle}</h2>
          <span
            className={`inline-flex items-center gap-1.5 rounded-full px-2.5 py-0.5 text-xs font-medium ${
              status === "connected"
                ? "bg-green/15 text-green"
                : status === "connecting"
                  ? "bg-blue/15 text-blue"
                  : "bg-amber/15 text-amber"
            }`}
          >
            {status === "connected" ? <Wifi className="h-3.5 w-3.5" /> : <WifiOff className="h-3.5 w-3.5" />}
            {status === "connected" ? t.mcpConnected : status === "connecting" ? t.mcpConnecting : "Offline"}
          </span>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          {status === "connected" && (
            <button
              onClick={handleAutoFill}
              disabled={busy}
              className="inline-flex items-center gap-1.5 rounded-lg border border-crimson/40 bg-crimson/10 px-3 py-1.5 text-xs font-semibold text-rose-300 transition hover:bg-crimson/20 disabled:opacity-50"
            >
              <Sparkles className="h-3.5 w-3.5" />
              {t.autoFillPage}
            </button>
          )}
          <button
            onClick={connectMcp}
            disabled={busy}
            className="inline-flex items-center gap-1.5 rounded-lg border border-border bg-surface px-3 py-1.5 text-xs font-semibold text-text transition hover:border-cyan/60 disabled:opacity-50"
          >
            <RefreshCw className={`h-3.5 w-3.5 ${status === "connecting" ? "animate-spin" : ""}`} />
            {t.reconnect}
          </button>
        </div>
      </div>

      {status === "offline" ? (
        <div className="flex flex-col items-center justify-center rounded-xl border border-dashed border-amber/40 bg-amber/5 px-6 py-10 text-center">
          <WifiOff className="mb-3 h-8 w-8 text-amber" />
          <h3 className="text-base font-bold text-text">{t.mcpOfflineTitle}</h3>
          <p className="mt-1.5 max-w-lg text-sm text-muted">{t.mcpOfflineDesc}</p>
          <button
            onClick={connectMcp}
            className="mt-4 inline-flex items-center gap-2 rounded-lg bg-gradient-to-r from-cyan to-blue px-4 py-2 text-xs font-bold text-bg transition hover:brightness-110"
          >
            <RefreshCw className="h-3.5 w-3.5" />
            {t.retry}
          </button>
        </div>
      ) : (
        <>
          <div className="mb-4 flex flex-wrap items-center gap-2.5">
            <select
              value={deviceId}
              onChange={(e) => {
                setDeviceId(e.target.value);
                if (genId) loadDevice(e.target.value, genId);
              }}
              className="rounded-lg border border-border bg-surface px-3 py-2 text-xs text-text focus:border-cyan focus:outline-none"
            >
              {devices.map((d) => (
                <option key={d.id} value={d.id}>
                  {d.name} ({d.button_layout.columns}×{d.button_layout.rows})
                </option>
              ))}
            </select>

            <select
              value={profileId}
              onChange={(e) => {
                setProfileId(e.target.value);
                if (genId) loadProfile(e.target.value, genId);
              }}
              className="rounded-lg border border-border bg-surface px-3 py-2 text-xs text-text focus:border-cyan focus:outline-none"
            >
              {profiles.map((p) => (
                <option key={p.id} value={p.id}>
                  {p.name}
                </option>
              ))}
            </select>

            <select
              value={layerId}
              onChange={(e) => {
                setLayerId(e.target.value);
                if (genId) loadPage(profileId, e.target.value, genId);
              }}
              className="rounded-lg border border-border bg-surface px-3 py-2 text-xs text-text focus:border-cyan focus:outline-none"
            >
              {layers.map((l) => (
                <option key={l.id} value={l.id}>
                  {l.is_folder ? `Folder: ${l.name || "Unnamed"}` : `Page ${l.page_index + 1}`}
                  {l.is_visible ? " ★" : ""}
                </option>
              ))}
            </select>
          </div>

          <div className="grid grid-cols-1 items-start gap-5 lg:grid-cols-[1fr_310px]">
            <div
              dir="ltr"
              className="grid gap-2.5 rounded-xl border border-border bg-bg p-3.5"
              style={{
                gridTemplateColumns: `repeat(${currentDevice?.button_layout.columns || 5}, minmax(64px, 1fr))`,
              }}
            >
              {currentDevice &&
                Array.from({ length: currentDevice.button_layout.rows }).map((_, r) =>
                  Array.from({ length: currentDevice.button_layout.columns }).map((__, c) => {
                    const a = actionMap.get(`${c},${r}`) || null;
                    const isSd = a?.plugin_id === "com.mdj.screendock";
                    const isSel = selected?.col === c && selected?.row === r;
                    const accent = getKeyAccent(a || undefined);

                    return (
                      <button
                        type="button"
                        key={`${c}-${r}`}
                        onClick={() => handleSelectCell(c, r, a)}
                        style={
                          isSd && accent
                            ? {
                                borderColor: isSel ? "var(--amber)" : accent,
                                backgroundColor: config.keyBgHex || "#11151E",
                              }
                            : undefined
                        }
                        className={`group relative flex aspect-square flex-col justify-between overflow-hidden rounded-xl border p-2 text-left transition ${
                          !a
                            ? "border-dashed border-border/80 bg-surface/50 text-muted hover:border-cyan/60"
                            : isSd
                              ? "border-2 text-text hover:-translate-y-0.5"
                              : "border-border bg-surface text-text hover:border-cyan/60"
                        } ${isSel ? "ring-2 ring-amber/40" : ""}`}
                      >
                        <span className="text-[10px] font-mono text-muted/80">
                          {c},{r}
                        </span>
                        {!a ? (
                          <span className="flex flex-1 items-center justify-center text-muted/40 transition group-hover:text-cyan">
                            <Plus className="h-5 w-5" />
                          </span>
                        ) : (
                          <>
                            <span className="line-clamp-2 text-[11px] font-bold leading-tight">
                              {(a.title || a.type_name || "Action").replace(/\n/g, " ")}
                            </span>
                            <span
                              className="truncate text-[10px] font-medium"
                              style={{ color: accent || "var(--cyan)" }}
                            >
                              {getKeySubtitle(a)}
                            </span>
                          </>
                        )}
                      </button>
                    );
                  })
                )}
            </div>

            <div className="rounded-xl border border-border bg-surface p-4">
              {!selected ? (
                <div className="flex flex-col items-center py-6 text-center">
                  <Sliders className="mb-2.5 h-6 w-6 text-muted/60" />
                  <p className="text-sm font-semibold text-cyan">{t.selectKeyPrompt}</p>
                  <p className="mt-1 text-xs leading-relaxed text-muted">{t.selectKeyHint}</p>
                </div>
              ) : (
                <div>
                  <div className="mb-3 flex items-center justify-between border-b border-border pb-2.5">
                    <span className="text-sm font-bold text-cyan">
                      ({selected.col}, {selected.row})
                    </span>
                    <span className="truncate text-xs text-muted">
                      {selected.action?.type_name || (lang === "ar" ? "خانة فارغة" : "Empty Slot")}
                    </span>
                  </div>

                  {!selected.action || selected.action.plugin_id === "com.mdj.screendock" ? (
                    <div className="space-y-3">
                      <div>
                        <label className="mb-1 block text-xs font-medium text-muted">{t.actionRole}</label>
                        <select
                          value={edRole}
                          onChange={(e) => setEdRole(e.target.value as KeyRole)}
                          className="w-full rounded-lg border border-border bg-bg px-3 py-2 text-xs text-text focus:border-cyan focus:outline-none"
                        >
                          <optgroup label={lang === "ar" ? "النوافذ والشاشات" : "Windows & Monitors"}>
                            <option value="slot">{t.roles.slot}</option>
                            <option value="my-keyboard">{t.roles["my-keyboard"]}</option>
                            <option value="throw_mid_right">{t.roles.throw_mid_right}</option>
                            <option value="throw_left_right">{t.roles.throw_left_right}</option>
                            <option value="maximize">{t.roles.maximize}</option>
                            <option value="close_window">{t.roles.close_window}</option>
                            <option value="minimize_window">{t.roles.minimize_window}</option>
                            <option value="strip_cycle">{t.roles.strip_cycle}</option>
                          </optgroup>
                          <optgroup label={lang === "ar" ? "متصفح Brave (الإضافة)" : "Brave Browser Extension"}>
                            <option value="brave_tab">{t.roles.brave_tab}</option>
                            <option value="brave_audible_tab">{t.roles.brave_audible_tab}</option>
                            <option value="brave_mute_active">{t.roles.brave_mute_active}</option>
                            <option value="brave_media_ctrl">{t.roles.brave_media_ctrl}</option>
                            <option value="brave_close_tab">{t.roles.brave_close_tab}</option>
                            <option value="brave_pin_tab">{t.roles.brave_pin_tab}</option>
                            <option value="brave_new_tab">{t.roles.brave_new_tab}</option>
                            <option value="brave_nav">{t.roles.brave_nav}</option>
                            <option value="brave_cycle_group">{t.roles.brave_cycle_group}</option>
                            <option value="brave_workspace">{t.roles.brave_workspace}</option>
                            <option value="brave_panic_hide">{t.roles.brave_panic_hide}</option>
                            <option value="brave_privacy_toggle">{t.roles.brave_privacy_toggle}</option>
                          </optgroup>
                        </select>
                      </div>

                      {edRole === "brave_tab" && (
                        <div className="grid grid-cols-2 gap-2.5">
                          <div>
                            <label className="mb-1 block text-xs font-medium text-muted">
                              {lang === "ar" ? "تصفية التبويبات" : "Tab Filter"}
                            </label>
                            <select
                              value={edBraveFilter}
                              onChange={(e) => setEdBraveFilter(e.target.value)}
                              className="w-full rounded-lg border border-border bg-bg px-3 py-2 text-xs text-text focus:border-cyan focus:outline-none"
                            >
                              <option value="all">{lang === "ar" ? "كل التبويبات" : "All Tabs"}</option>
                              <option value="pinned">{lang === "ar" ? "المثبّتة فقط" : "Pinned Only"}</option>
                              <option value="domain">{lang === "ar" ? "موقع محدد" : "Domain / URL"}</option>
                              <option value="group">{lang === "ar" ? "مجموعة تبويبات" : "Tab Group"}</option>
                            </select>
                          </div>
                          <div>
                            <label className="mb-1 block text-xs font-medium text-muted">{t.slotNumber}</label>
                            <input
                              type="number"
                              min={1}
                              max={50}
                              value={edSlot}
                              onChange={(e) => setEdSlot(Math.max(1, Math.min(50, Number(e.target.value) || 1)))}
                              className="w-full rounded-lg border border-border bg-bg px-3 py-2 text-xs text-text focus:border-cyan focus:outline-none"
                            />
                          </div>
                        </div>
                      )}

                      {(edRole === "brave_tab" ||
                        edRole === "brave_new_tab" ||
                        edRole === "brave_nav" ||
                        edRole === "brave_cycle_group" ||
                        edRole === "brave_workspace") && (
                        <div>
                          <label className="mb-1 block text-xs font-medium text-muted">
                            {edRole === "brave_workspace"
                              ? lang === "ar"
                                ? "اسم أو معرّف مساحة العمل"
                                : "Workspace Name or ID"
                              : edRole === "brave_cycle_group"
                                ? lang === "ar"
                                  ? "اسم أو لون المجموعة (اختياري)"
                                  : "Group Name or Color (Optional)"
                                : edRole === "brave_nav"
                                  ? lang === "ar"
                                    ? "الوضع (reload / back / forward)"
                                    : "Mode (reload / back / forward)"
                                  : lang === "ar"
                                    ? "النطاق أو الرابط (اختياري)"
                                    : "Domain or URL (Optional)"}
                          </label>
                          <input
                            type="text"
                            value={edBraveTarget}
                            onChange={(e) => setEdBraveTarget(e.target.value)}
                            placeholder={
                              edRole === "brave_nav"
                                ? "reload"
                                : edRole === "brave_workspace"
                                  ? "Stream Prep"
                                  : "github.com"
                            }
                            className="w-full rounded-lg border border-border bg-bg px-3 py-2 text-xs text-text focus:border-cyan focus:outline-none"
                          />
                        </div>
                      )}

                      {edRole === "slot" && (
                        <>
                          <div>
                            <label className="mb-1 block text-xs font-medium text-muted">{t.screen}</label>
                            <select
                              value={edScreen}
                              onChange={(e) => setEdScreen(e.target.value as KeyScreen)}
                              className="w-full rounded-lg border border-border bg-bg px-3 py-2 text-xs text-text focus:border-cyan focus:outline-none"
                            >
                              <option value="left">{t.screens.left}</option>
                              <option value="mid">{t.screens.mid}</option>
                              <option value="right">{t.screens.right}</option>
                              <option value="dynamic_strip">{t.screens.dynamic_strip}</option>
                            </select>
                          </div>

                          <div className="grid grid-cols-2 gap-2.5">
                            <div>
                              <label className="mb-1 block text-xs font-medium text-muted">{t.slotType}</label>
                              <select
                                value={edMode}
                                onChange={(e) => setEdMode(e.target.value as KeyMode)}
                                className="w-full rounded-lg border border-border bg-bg px-3 py-2 text-xs text-text focus:border-cyan focus:outline-none"
                              >
                                <option value="stable">{t.modes.stable}</option>
                                <option value="recent">{t.modes.recent}</option>
                              </select>
                            </div>

                            <div>
                              <label className="mb-1 block text-xs font-medium text-muted">{t.slotNumber}</label>
                              <select
                                value={edSlot}
                                onChange={(e) => setEdSlot(Number(e.target.value))}
                                className="w-full rounded-lg border border-border bg-bg px-3 py-2 text-xs text-text focus:border-cyan focus:outline-none"
                              >
                                {[1, 2, 3, 4, 5, 6].map((n) => (
                                  <option key={n} value={n}>
                                    {n}
                                  </option>
                                ))}
                              </select>
                            </div>
                          </div>
                        </>
                      )}

                      <div>
                        <label className="mb-1 block text-xs font-medium text-muted">{t.customAccent}</label>
                        <div className="flex items-center gap-2">
                          <input
                            type="color"
                            value={edAccent || "#22D3EE"}
                            onChange={(e) => setEdAccent(e.target.value)}
                            className="h-8 w-10 cursor-pointer rounded border border-border bg-bg p-0.5"
                          />
                          <span className="flex-1 font-mono text-xs text-muted">
                            {edAccent || t.resetAuto}
                          </span>
                          {edAccent && (
                            <button
                              type="button"
                              onClick={() => setEdAccent("")}
                              className="inline-flex items-center gap-1 rounded-md border border-border bg-bg px-2 py-1 text-[11px] text-muted hover:text-text"
                            >
                              <RotateCcw className="h-3 w-3" />
                              {t.resetAuto}
                            </button>
                          )}
                        </div>
                      </div>

                      <div className="flex items-center gap-2 pt-2">
                        <button
                          onClick={handleApplyKey}
                          disabled={busy}
                          className="flex-1 rounded-lg bg-gradient-to-r from-cyan to-blue px-3 py-2 text-xs font-bold text-bg transition hover:brightness-110 disabled:opacity-50"
                        >
                          {selected.action ? t.updateKey : t.placeKey}
                        </button>
                        {selected.action && (
                          <button
                            onClick={handleDeleteKey}
                            disabled={busy}
                            className="inline-flex items-center gap-1 rounded-lg border border-crimson/40 bg-crimson/10 px-3 py-2 text-xs font-semibold text-rose-300 transition hover:bg-crimson/20 disabled:opacity-50"
                          >
                            <Trash2 className="h-3.5 w-3.5" />
                            {t.removeKey}
                          </button>
                        )}
                      </div>
                    </div>
                  ) : (
                    <div className="space-y-3">
                      <p className="text-xs leading-relaxed text-muted">{t.otherPluginHint}</p>
                      <button
                        onClick={handleDeleteKey}
                        disabled={busy}
                        className="inline-flex w-full items-center justify-center gap-1.5 rounded-lg border border-crimson/40 bg-crimson/10 px-3 py-2 text-xs font-semibold text-rose-300 transition hover:bg-crimson/20 disabled:opacity-50"
                      >
                        <Trash2 className="h-3.5 w-3.5" />
                        {t.removeKey}
                      </button>
                    </div>
                  )}
                </div>
              )}
            </div>
          </div>
        </>
      )}
    </div>
  );
}
