const BUILTIN_PRESETS = {
  obsidian: { label: { ar: "الافتراضي", en: "Obsidian" }, css: "" },
  neon_cyan: {
    label: { ar: "نيون سماوي", en: "Neon Cyan" },
    css: ":root { --bg:#060a10; --card:#0b1320; --border:#16344a; --cyan:#00f0ff; --blue:#38bdf8; }\n.deck-key { border-radius: 12px; }\n.deck-key.screendock { border-color: #00f0ff; box-shadow: 0 0 12px rgba(0,240,255,0.2); }"
  },
  desert_amber: {
    label: { ar: "عنبري دافئ", en: "Desert Amber" },
    css: ":root { --bg:#120f0b; --card:#1b1610; --border:#3a2f22; --cyan:#fbbf24; --blue:#f59e0b; --amber:#fde047; }\n.deck-key.screendock { background:#261d12; border-color:#fbbf24; }"
  },
  minimal_mono: {
    label: { ar: "أبيض وأسود", en: "Minimal Mono" },
    css: ":root { --bg:#0a0a0a; --card:#141414; --border:#2a2a2a; --cyan:#e5e5e5; --blue:#ffffff; --amber:#d4d4d4; }\n.deck-key { border-radius: 4px; }"
  },
  glass_soft: {
    label: { ar: "زجاجي ناعم", en: "Soft Glass" },
    css: ".card { background: rgba(19,24,34,0.82); backdrop-filter: blur(10px); border-radius: 16px; }\n.deck-key { border-radius: 14px; border-width: 1.5px; }\nbutton { border-radius: 99px; }"
  }
};

const I18N = {
  ar: {
    dir: "rtl", title: "حكيم النوافذ — لوحة التحكم",
    sub: "إدارة صفحات ستريم ديك، تصميم الأزرار الحقيقية، الشاشات، الخصوصية، والـ CSS المخصّص",
    deckHead: "التحكم في صفحات ستريم ديك (MCP)", reconnect: "إعادة الاتصال",
    selEmpty: "اختر أي زر من الشبكة", edRole: "الوظيفة", edScreen: "الشاشة",
    edMode: "النوع", edSlot: "الرقم", placeBtn: "حفظ / وضع الزر", delBtn: "حذف",
    btnStyleHead: "تصميم أزرار الستريم ديك (تحديث مباشر)",
    colLeft: "لون اليسار (2)", colMid: "لون الوسط (1)", colRight: "لون اليمين (3)",
    colBg: "خلفية الزر", radius: "استدارة الحواف", borderW: "سمك الإطار",
    footerToggle: "إظهار Screen #", applyBtnStyle: "تطبيق على الأزرار",
    winHead: "النوافذ المفتوحة حالياً", monHead: "الشاشات والإعدادات العامة",
    left: "اليسار (2)", mid: "الوسط (1)", right: "اليمين (3)", min: "إظهار المصغّرة",
    dbl: "ضغط مزدوج (ms)", long: "ضغط مطوّل (ms)", hide: "إخفاء تطبيقات",
    saveCfg: "حفظ الإعدادات", cssHead: "مكتبة الـ CSS المخصّصة (الأزرار والواجهة)",
    exportCss: "تصدير", importCss: "استيراد", applyCss: "تطبيق وحفظ الـ CSS",
    savePreset: "حفظ في مكتبتي", resetCss: "إعادة تعيين", focus: "تركيز", hideBtn: "إخفاء",
    saved: "تم الحفظ!"
  },
  en: {
    dir: "ltr", title: "Window Mentor — Dashboard",
    sub: "Manage Stream Deck pages, hardware button styling, monitors, OBS privacy & custom CSS",
    deckHead: "Stream Deck Page Controller (MCP)", reconnect: "Reconnect MCP",
    selEmpty: "Select any key on the grid", edRole: "Action", edScreen: "Screen",
    edMode: "Type", edSlot: "Slot #", placeBtn: "Place / Update Key", delBtn: "Remove",
    btnStyleHead: "Stream Deck Hardware Button Styling (Live)",
    colLeft: "Left Color (2)", colMid: "Middle Color (1)", colRight: "Right Color (3)",
    colBg: "Key Background", radius: "Corner Radius", borderW: "Border Width",
    footerToggle: "Show Screen #", applyBtnStyle: "Apply to Buttons",
    winHead: "Live Open Windows", monHead: "Monitors & Global Config",
    left: "Left (2)", mid: "Middle (1)", right: "Right (3)", min: "Show Minimized",
    dbl: "Double-Tap (ms)", long: "Long-Press (ms)", hide: "Hide Apps",
    saveCfg: "Save Config", cssHead: "Custom CSS Library (Buttons & UI)",
    exportCss: "Export", importCss: "Import", applyCss: "Apply & Save CSS",
    savePreset: "Save to Library", resetCss: "Reset", focus: "Focus", hideBtn: "Hide",
    saved: "Saved!"
  }
};

let lang = "ar";
let latestState = null;
let currentPreset = "obsidian";
let userLibrary = JSON.parse(localStorage.getItem("wm_css_library") || "{}");
let mcpSessionId = null, mcpGenId = null, mcpIdCounter = 1;
let devices = [], profiles = [], layers = [], currentActions = [], selectedCoord = null;

function showToast(msg) {
  const el = document.getElementById("toast");
  el.textContent = msg;
  setTimeout(() => { if (el.textContent === msg) el.textContent = ""; }, 2600);
}

function applyLanguageUI(code) {
  lang = (code === "en") ? "en" : "ar";
  const t = I18N[lang];
  document.documentElement.lang = lang;
  document.documentElement.dir = t.dir;
  document.getElementById("langSelect").value = lang;
  const map = {
    tTitle: t.title, tSub: t.sub, tDeckHead: t.deckHead, tReconnect: t.reconnect,
    tEdRole: t.edRole, tEdScreen: t.edScreen, tEdMode: t.edMode, tEdSlot: t.edSlot,
    tPlaceBtn: t.placeBtn, delKeyBtn: t.delBtn, tBtnStyleHead: t.btnStyleHead,
    tColLeft: t.colLeft, tColMid: t.colMid, tColRight: t.colRight, tColBg: t.colBg,
    tRadius: t.radius, tBorderW: t.borderW, tFooterToggle: t.footerToggle,
    tApplyBtnStyle: t.applyBtnStyle, tWinHead: t.winHead, tMonHead: t.monHead,
    tLeft: t.left, tMid: t.mid, tRight: t.right, tMin: t.min, tDbl: t.dbl,
    tLong: t.long, tHide: t.hide, tSaveCfg: t.saveCfg, tCssHead: t.cssHead,
    tExportCss: t.exportCss, tImportCss: t.importCss, tApplyCss: t.applyCss,
    tSavePreset: t.savePreset, tResetCss: t.resetCss
  };
  Object.entries(map).forEach(([id, txt]) => {
    const el = document.getElementById(id);
    if (el) el.textContent = txt;
  });
  if (!selectedCoord) document.getElementById("selLabel").textContent = t.selEmpty;
  renderPresetPills();
}

async function changeLanguage(code) {
  applyLanguageUI(code);
  if (latestState && latestState.config) {
    const updated = Object.assign({}, latestState.config, { language: lang });
    await fetch("/api/config", { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(updated) });
    latestState.config = updated;
    showToast(I18N[lang].saved);
  }
}

function renderPresetPills() {
  const box = document.getElementById("presetPills");
  box.innerHTML = "";
  Object.entries(BUILTIN_PRESETS).forEach(([key, p]) => {
    const btn = document.createElement("button");
    btn.className = "preset-pill" + (currentPreset === key ? " active" : "");
    btn.textContent = p.label[lang] || p.label.en;
    btn.onclick = () => selectPreset(key, p.css);
    box.appendChild(btn);
  });
  Object.entries(userLibrary).forEach(([name, css]) => {
    const btn = document.createElement("button");
    btn.className = "preset-pill" + (currentPreset === "user:" + name ? " active" : "");
    btn.textContent = "★ " + name;
    btn.onclick = () => selectPreset("user:" + name, css);
    box.appendChild(btn);
  });
}

function selectPreset(key, css) {
  currentPreset = key;
  document.getElementById("customCssInput").value = css || "";
  previewCustomCss();
  renderPresetPills();
}

function previewCustomCss() {
  document.getElementById("userCustomCss").textContent = document.getElementById("customCssInput").value || "";
}

async function saveCssToConfig() {
  previewCustomCss();
  await saveConfig();
}

function saveCustomPreset() {
  const name = document.getElementById("newPresetName").value.trim();
  if (!name) return;
  userLibrary[name] = document.getElementById("customCssInput").value || "";
  localStorage.setItem("wm_css_library", JSON.stringify(userLibrary));
  currentPreset = "user:" + name;
  document.getElementById("newPresetName").value = "";
  renderPresetPills();
  showToast(I18N[lang].saved);
}

async function resetCss() {
  currentPreset = "obsidian";
  document.getElementById("customCssInput").value = "";
  await saveCssToConfig();
  renderPresetPills();
}

function exportCssLibrary() {
  const blob = new Blob([JSON.stringify({ currentPreset, customCss: document.getElementById("customCssInput").value, library: userLibrary }, null, 2)], { type: "application/json" });
  const a = document.createElement("a");
  a.href = URL.createObjectURL(blob);
  a.download = "window-mentor-css-library.json";
  a.click();
}

function importCssLibrary(evt) {
  const file = evt.target.files[0];
  if (!file) return;
  const reader = new FileReader();
  reader.onload = async () => {
    try {
      const data = JSON.parse(reader.result);
      if (data.library && typeof data.library === "object") {
        userLibrary = Object.assign({}, userLibrary, data.library);
        localStorage.setItem("wm_css_library", JSON.stringify(userLibrary));
      }
      if (typeof data.customCss === "string") {
        document.getElementById("customCssInput").value = data.customCss;
        await saveCssToConfig();
      }
      renderPresetPills();
      showToast(I18N[lang].saved);
    } catch {}
  };
  reader.readAsText(file);
}

async function mcpCall(method, params) {
  const headers = { "Content-Type": "application/json" };
  if (mcpSessionId) headers["Mcp-Session-Id"] = mcpSessionId;
  const res = await fetch("/api/mcp", { method: "POST", headers, body: JSON.stringify({ jsonrpc: "2.0", id: mcpIdCounter++, method, params }) });
  const sid = res.headers.get("Mcp-Session-Id");
  if (sid) mcpSessionId = sid;
  const text = await res.text();
  const match = text.match(/^data:\s*(\{.*\})/m);
  const parsed = match ? JSON.parse(match[1]) : JSON.parse(text);
  if (parsed.result && parsed.result.structuredContent) return parsed.result.structuredContent;
  if (parsed.result && parsed.result.content && parsed.result.content[0]) return JSON.parse(parsed.result.content[0].text);
  return parsed.result || parsed;
}

async function mcpTool(name, args) { return mcpCall("tools/call", { name, arguments: args }); }

async function initMcp() {
  const status = document.getElementById("mcpStatus");
  try {
    mcpSessionId = null;
    await mcpCall("initialize", { protocolVersion: "2025-03-26", capabilities: {}, clientInfo: { name: "window-mentor-dashboard", version: "1.0.0" } });
    const gen = await mcpTool("generation_start", { task_description: "Manage Window Mentor layout via dashboard" });
    mcpGenId = gen.generation_id;
    const devRes = await mcpTool("device_list", { generation_id: mcpGenId });
    devices = devRes.devices || [];
    const devSel = document.getElementById("deviceSel");
    devSel.innerHTML = "";
    devices.forEach(d => {
      const opt = document.createElement("option");
      opt.value = d.id;
      opt.textContent = `${d.name} (${d.button_layout.columns}×${d.button_layout.rows})`;
      devSel.appendChild(opt);
    });
    status.textContent = "MCP Connected";
    status.style.color = "var(--green)";
    await onDeviceChange();
  } catch (e) {
    status.textContent = "MCP Offline (enable HTTP in Stream Deck → Preferences → AI)";
    status.style.color = "var(--amber)";
  }
}

async function onDeviceChange() {
  const did = document.getElementById("deviceSel").value;
  if (!did) return;
  const pRes = await mcpTool("profile_list", { device_id: did, generation_id: mcpGenId });
  profiles = pRes.profiles || [];
  const pSel = document.getElementById("profileSel");
  pSel.innerHTML = "";
  profiles.forEach(p => {
    const opt = document.createElement("option"); opt.value = p.id; opt.textContent = p.name; pSel.appendChild(opt);
  });
  await onProfileChange();
}

async function onProfileChange() {
  const pid = document.getElementById("profileSel").value;
  if (!pid) return;
  const lRes = await mcpTool("layer_list", { profile_id: pid, generation_id: mcpGenId });
  layers = lRes.layers || [];
  const lSel = document.getElementById("pageSel");
  lSel.innerHTML = "";
  let visibleId = null;
  layers.forEach(l => {
    if (l.is_pinned) return;
    const opt = document.createElement("option"); opt.value = l.id;
    opt.textContent = (l.is_folder ? `Folder: ${l.name || "Unnamed"}` : `Page ${l.page_index + 1}`) + (l.is_visible ? " ★" : "");
    if (l.is_visible) visibleId = l.id;
    lSel.appendChild(opt);
  });
  if (visibleId) lSel.value = visibleId;
  await onPageChange();
}

async function onPageChange() {
  const pid = document.getElementById("profileSel").value;
  const lid = document.getElementById("pageSel").value;
  if (!pid || !lid) return;
  await mcpTool("profile_switch", { profile_id: pid, layer_id: lid, generation_id: mcpGenId });
  const aRes = await mcpTool("layer_list_actions", { layer_id: lid, generation_id: mcpGenId });
  currentActions = aRes.actions || [];
  renderDeckGrid();
}

function renderDeckGrid() {
  const dev = devices.find(d => d.id === document.getElementById("deviceSel").value);
  if (!dev) return;
  const cols = dev.button_layout.columns, rows = dev.button_layout.rows;
  const grid = document.getElementById("deckGrid");
  grid.style.gridTemplateColumns = `repeat(${cols}, minmax(72px, 1fr))`;
  grid.innerHTML = "";
  const map = {};
  currentActions.forEach(a => { map[`${a.col},${a.row}`] = a; });
  for (let r = 0; r < rows; r++) {
    for (let c = 0; c < cols; c++) {
      const a = map[`${c},${r}`];
      const cell = document.createElement("div");
      const isSd = a && a.plugin_id === "com.mdj.screendock";
      const isSel = selectedCoord && selectedCoord.col === c && selectedCoord.row === r;
      cell.className = "deck-key" + (!a ? " empty" : (isSd ? " screendock" : "")) + (isSel ? " selected" : "");
      cell.onclick = () => selectGridSlot(c, r, a || null);
      cell.innerHTML = !a
        ? `<span class="key-coord">${c},${r}</span><span style="text-align:center;">+</span><span></span>`
        : `<span class="key-coord">${c},${r}</span><span class="key-title">${escapeHtml((a.title || a.type_name || "Action").replace(/\n/g, " "))}</span><span class="key-type">${escapeHtml(a.type_name || "")}</span>`;
      grid.appendChild(cell);
    }
  }
}

function selectGridSlot(col, row, existingAction) {
  selectedCoord = { col, row, existingAction };
  renderDeckGrid();
  document.getElementById("selLabel").textContent = `(${col}, ${row})` + (existingAction ? ` — ${existingAction.type_name}` : "");
  const canEdit = !existingAction || existingAction.plugin_id === "com.mdj.screendock";
  document.getElementById("slotEditor").style.display = canEdit ? "block" : "none";
  document.getElementById("slotHint").style.display = canEdit ? "none" : "block";
  if (!canEdit) document.getElementById("slotHint").textContent = existingAction.type_name;
  document.getElementById("delKeyBtn").style.display = existingAction ? "inline-block" : "none";
}

function toggleEdSlot() {
  document.getElementById("edSlotFields").style.display = document.getElementById("edRole").value === "slot" ? "block" : "none";
}

async function applySelectedKey() {
  if (!selectedCoord || !mcpGenId) return;
  const lid = document.getElementById("pageSel").value;
  if (selectedCoord.existingAction) {
    await mcpTool("action_delete", { action_id: selectedCoord.existingAction.id, generation_id: mcpGenId });
  }
  await mcpTool("action_place", {
    generation_id: mcpGenId, layer_id: lid, col: selectedCoord.col, row: selectedCoord.row,
    action_type: "com.mdj.screendock.key",
    settings: {
      role: document.getElementById("edRole").value,
      screen: document.getElementById("edScreen").value,
      mode: document.getElementById("edMode").value,
      slot: parseInt(document.getElementById("edSlot").value, 10) || 1
    }
  });
  showToast(I18N[lang].saved);
  await onPageChange();
}

async function deleteSelectedKey() {
  if (!selectedCoord || !selectedCoord.existingAction || !mcpGenId) return;
  await mcpTool("action_delete", { action_id: selectedCoord.existingAction.id, generation_id: mcpGenId });
  selectedCoord = null;
  await onPageChange();
}

function populateSelect(id, monitors, val) {
  const sel = document.getElementById(id);
  sel.innerHTML = "";
  const auto = document.createElement("option"); auto.value = "auto"; auto.textContent = lang === "ar" ? "تلقائي" : "Auto"; sel.appendChild(auto);
  (monitors || []).forEach(m => {
    const opt = document.createElement("option"); opt.value = m.deviceName;
    opt.textContent = `${m.deviceName.replace("\\\\.\\", "")} (${m.width}×${m.height}${m.isPrimary ? " ★" : ""})`;
    sel.appendChild(opt);
  });
  sel.value = val || "auto";
}

async function loadState(skipForm) {
  const res = await fetch("/api/state");
  const data = await res.json();
  latestState = data;
  const c = data.config || {};

  if (!skipForm) {
    if (c.language) applyLanguageUI(c.language);
    currentPreset = c.cssPreset || "obsidian";
    document.getElementById("customCssInput").value = c.customCss || "";
    previewCustomCss();
    renderPresetPills();
    document.getElementById("leftAccentHex").value = c.leftAccentHex || "#22D3EE";
    document.getElementById("midAccentHex").value = c.midAccentHex || "#60A5FA";
    document.getElementById("rightAccentHex").value = c.rightAccentHex || "#FBBF24";
    document.getElementById("keyBgHex").value = c.keyBgHex || "#14171D";
    document.getElementById("keyRadius").value = c.keyRadius || 14;
    document.getElementById("keyBorderWidth").value = c.keyBorderWidth || 5;
    document.getElementById("showFooterScreen").checked = c.showFooterScreen !== false;
    populateSelect("leftDisplay", data.monitors, c.leftDisplay);
    populateSelect("middleDisplay", data.monitors, c.middleDisplay);
    populateSelect("rightDisplay", data.monitors, c.rightDisplay);
    document.getElementById("showMinimized").checked = c.showMinimized !== false;
    document.getElementById("doubleTapWindowMs").value = c.doubleTapWindowMs || 400;
    document.getElementById("longPressMinimizeMs").value = c.longPressMinimizeMs || 550;
    document.getElementById("hiddenProcesses").value = (c.hiddenProcesses || []).join(", ");
  }

  const strip = document.getElementById("monStrip");
  strip.innerHTML = "";
  const r = data.resolved || {};
  (data.monitors || []).forEach(m => {
    const box = document.createElement("div");
    box.className = "mon-box";
    let badges = "";
    if (m.deviceName === r.left) badges += '<span class="badge b-left">LEFT (2)</span> ';
    if (m.deviceName === r.mid) badges += '<span class="badge b-mid">MID (1)</span> ';
    if (m.deviceName === r.right) badges += '<span class="badge b-right">RIGHT (3)</span> ';
    box.innerHTML = `<div style="font-weight:700;font-size:12px;">${m.deviceName.replace("\\\\.\\", "")} ${m.isPrimary ? "★" : ""}</div><div style="color:var(--muted);font-size:11px;">${m.width}×${m.height}</div><div>${badges}</div>`;
    strip.appendChild(box);
  });

  const wl = document.getElementById("winList");
  wl.innerHTML = "";
  (data.windows || []).forEach(w => {
    const item = document.createElement("div");
    item.className = "win-item" + (w.focused ? " focused" : "");
    const tag = w.display === r.left ? "Screen 2" : (w.display === r.mid ? "Screen 1" : (w.display === r.right ? "Screen 3" : ""));
    item.innerHTML = `
      <div style="min-width:0;">
        <div style="font-weight:600;font-size:12.5px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;">${escapeHtml(w.badge)}: ${escapeHtml(w.primary)}</div>
        <div style="color:var(--muted);font-size:11px;">${tag} · ${escapeHtml(w.process || "app")}${w.minimized ? " · Min" : ""}</div>
      </div>
      <div style="display:flex;gap:5px;flex-shrink:0;">
        <button onclick="focusWin(${w.hwnd})">${I18N[lang].focus}</button>
        <button class="danger" onclick="hideProc('${escapeAttr(w.process)}')">${I18N[lang].hideBtn}</button>
      </div>
    `;
    wl.appendChild(item);
  });
}

function escapeHtml(s) { return (s || "").replace(/[&<>"']/g, c => ({ "&":"&amp;","<":"&lt;",">":"&gt;",'"':"&quot;","'":"&#39;" }[c])); }
function escapeAttr(s) { return (s || "").replace(/['"\\]/g, ""); }

async function focusWin(hwnd) {
  await fetch("/api/focus", { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify({ hwnd }) });
  setTimeout(() => loadState(true), 250);
}

async function hideProc(proc) {
  if (!proc) return;
  await fetch("/api/privacy/toggle", { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify({ process: proc }) });
  showToast(proc);
  loadState(false);
}

async function saveConfig() {
  const hidden = document.getElementById("hiddenProcesses").value.split(",").map(s => s.trim()).filter(Boolean);
  const updated = Object.assign({}, (latestState && latestState.config) || {}, {
    leftDisplay: document.getElementById("leftDisplay").value,
    middleDisplay: document.getElementById("middleDisplay").value,
    rightDisplay: document.getElementById("rightDisplay").value,
    showMinimized: document.getElementById("showMinimized").checked,
    doubleTapWindowMs: parseInt(document.getElementById("doubleTapWindowMs").value, 10) || 400,
    longPressMinimizeMs: parseInt(document.getElementById("longPressMinimizeMs").value, 10) || 550,
    hiddenProcesses: hidden,
    language: lang,
    cssPreset: currentPreset,
    customCss: document.getElementById("customCssInput").value || "",
    leftAccentHex: document.getElementById("leftAccentHex").value,
    midAccentHex: document.getElementById("midAccentHex").value,
    rightAccentHex: document.getElementById("rightAccentHex").value,
    keyBgHex: document.getElementById("keyBgHex").value,
    keyRadius: parseInt(document.getElementById("keyRadius").value, 10) || 14,
    keyBorderWidth: parseInt(document.getElementById("keyBorderWidth").value, 10) || 5,
    showFooterScreen: document.getElementById("showFooterScreen").checked
  });
  await fetch("/api/config", { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(updated) });
  showToast(I18N[lang].saved);
  loadState(false);
}

applyLanguageUI("ar");
loadState(false);
initMcp();
setInterval(() => loadState(true), 2500);
