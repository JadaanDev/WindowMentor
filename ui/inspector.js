const I18N = {
  ar: {
    dir: "rtl", brand: "حكيم النوافذ", toggle: "EN", action: "الوظيفة",
    role_slot: "خانة نافذة", role_kb: "لغة الكيبورد (My Keyboard)", role_pair: "نقل مخصّص (شاشة ↔ شاشة)", role_tmr: "نقل: الوسط ↔ اليمين",
    role_tlr: "نقل: اليسار ↔ اليمين", role_max: "تكبير 100% / استعادة",
    screen: "الشاشة", screen_left: "الشاشة اليسرى (2)", screen_mid: "الشاشة الوسطى (1)",
    mode: "نوع الخانة", mode_stable: "ثابتة (مكانها)", mode_recent: "الأحدث (تلقائي)",
    slot: "رقم الخانة", monitorsHead: "الشاشات", left: "اليسار (2)", mid: "الوسط (1)",
    right: "اليمين (3)", autoOpt: "تلقائي (من اليسار لليمين)", optionsHead: "خيارات",
    min: "المصغّرة", showDimmed: "إظهار باهت", dblTap: "ضغط مزدوج",
    longPress: "ضغط مطوّل", hideApps: "إخفاء تطبيقات", dash: "لوحة الصفحات",
    openDash: "فتح لوحة التحكم ↗", keyUpdated: "تم تحديث الزر", saved: "تم الحفظ"
  },
  en: {
    dir: "ltr", brand: "Window Mentor", toggle: "عربي", action: "Action",
    role_slot: "Window Slot", role_kb: "My Keyboard (Language)", role_pair: "Custom Throw (A ↔ B)", role_tmr: "Throw: Middle ↔ Right",
    role_tlr: "Throw: Left ↔ Right", role_max: "100% Maximize Toggle",
    screen: "Screen", screen_left: "Left Screen (2)", screen_mid: "Middle Screen (1)",
    mode: "Slot Type", mode_stable: "Stable (Stay Put)", mode_recent: "Recent (Auto)",
    slot: "Slot #", monitorsHead: "Monitors", left: "Left (2)", mid: "Middle (1)",
    right: "Right (3)", autoOpt: "Auto (Left-to-Right)", optionsHead: "Options",
    min: "Minimized", showDimmed: "Show dimmed", dblTap: "Double-Tap",
    longPress: "Long-Press", hideApps: "Hide Apps", dash: "Page Grid",
    openDash: "Open Dashboard ↗", keyUpdated: "Key updated", saved: "Saved"
  }
};

let lang = localStorage.getItem("wm_lang") || "ar";
let websocket = null, uuid = null, actionInfo = {};
let currentConfig = {}, currentMonitors = [], currentKeySettings = {};
let isUnifiedAction = true;

function applyLanguage(code) {
  lang = (code === "en") ? "en" : "ar";
  localStorage.setItem("wm_lang", lang);
  const t = I18N[lang];
  document.documentElement.lang = lang;
  document.documentElement.dir = t.dir;

  const map = {
    lblBrand: t.brand, langToggle: t.toggle, lblAction: t.action, lblScreen: t.screen,
    lblMode: t.mode, lblSlot: t.slot, lblMonitorsHead: t.monitorsHead, lblLeft: t.left,
    lblMid: t.mid, lblRight: t.right, lblOptionsHead: t.optionsHead, lblMin: t.min,
    lblShowDimmed: t.showDimmed, lblDblTap: t.dblTap, lblLongPress: t.longPress,
    lblHideApps: t.hideApps, lblDash: t.dash, openDashBtn: t.openDash
  };
  Object.entries(map).forEach(([id, txt]) => {
    const el = document.getElementById(id);
    if (el) el.textContent = txt;
  });

  const roleSel = document.getElementById("keyRole");
  roleSel.options[0].textContent = t.role_slot;
  roleSel.options[1].textContent = t.role_kb;
  roleSel.options[2].textContent = t.role_pair;
  roleSel.options[3].textContent = t.role_tmr;
  roleSel.options[4].textContent = t.role_tlr;
  roleSel.options[5].textContent = t.role_max;

  populateKeyScreenSelects(currentMonitors);

  const screenSel = document.getElementById("keyScreen");
  screenSel.options[0].textContent = t.screen_left;
  screenSel.options[1].textContent = t.screen_mid;

  const modeSel = document.getElementById("keyMode");
  modeSel.options[0].textContent = t.mode_stable;
  modeSel.options[1].textContent = t.mode_recent;

  populateKeyScreenSelects(currentMonitors);
  loadKeySettingsUI(currentKeySettings);
  populateMonitorSelect(document.getElementById("leftDisplay"), currentMonitors, currentConfig.leftDisplay);
  populateMonitorSelect(document.getElementById("middleDisplay"), currentMonitors, currentConfig.middleDisplay);
  populateMonitorSelect(document.getElementById("rightDisplay"), currentMonitors, currentConfig.rightDisplay);
}

function connectElgatoStreamDeckSocket(inPort, inPropertyInspectorUUID, inRegisterEvent, inInfo, inActionInfo) {
  uuid = inPropertyInspectorUUID;
  try { actionInfo = JSON.parse(inActionInfo); } catch { actionInfo = {}; }

  isUnifiedAction = ((actionInfo.action || "") === "com.mdj.screendock.key");
  currentKeySettings = (actionInfo.payload && actionInfo.payload.settings) ? actionInfo.payload.settings : {};

  if (!isUnifiedAction) document.getElementById("keySection").classList.add("hidden");
  else loadKeySettingsUI(currentKeySettings);

  websocket = new WebSocket("ws://127.0.0.1:" + inPort);
  websocket.onopen = function () {
    websocket.send(JSON.stringify({ event: inRegisterEvent, uuid: inPropertyInspectorUUID }));
    sendToPlugin({ command: "getState" });
  };
  websocket.onmessage = function (evt) {
    let msg;
    try { msg = JSON.parse(evt.data); } catch { return; }
    if (msg.event === "sendToPropertyInspector" && msg.payload && msg.payload.type === "state") {
      renderGlobalState(msg.payload);
    } else if (msg.event === "didReceiveSettings" && msg.payload && msg.payload.settings) {
      currentKeySettings = msg.payload.settings;
      if (isUnifiedAction) loadKeySettingsUI(currentKeySettings);
    }
  };
}

function sendToPlugin(payload) {
  if (!websocket || websocket.readyState !== WebSocket.OPEN) return;
  websocket.send(JSON.stringify({ action: actionInfo.action || "", event: "sendToPlugin", context: uuid, payload }));
}

function saveKeySettings() {
  if (!isUnifiedAction || !websocket || websocket.readyState !== WebSocket.OPEN) return;
  const role = document.getElementById("keyRole").value;
  const isBrave = role.startsWith("brave_");
  document.getElementById("slotFields").classList.toggle("hidden", role !== "slot");
  document.getElementById("pairFields").classList.toggle("hidden", role !== "throw_pair");
  const bf = document.getElementById("braveFields");
  if (bf) bf.classList.toggle("hidden", !isBrave);
  const slotVal = isBrave
    ? Math.max(1, Math.min(50, parseInt((document.getElementById("braveSlot") || {}).value, 10) || 1))
    : Math.max(1, Math.min(50, parseInt(document.getElementById("keySlot").value, 10) || 1));
  currentKeySettings = {
    role,
    screen: document.getElementById("keyScreen").value,
    mode: document.getElementById("keyMode").value,
    slot: slotVal,
    throwFrom: document.getElementById("throwFrom").value || "mid",
    throwTo: document.getElementById("throwTo").value || "right",
    braveFilter: (document.getElementById("braveFilter") || {}).value || "all",
    braveTarget: ((document.getElementById("braveTarget") || {}).value || "").trim()
  };
  websocket.send(JSON.stringify({ event: "setSettings", context: uuid, payload: currentKeySettings }));
  flashStatus(I18N[lang].keyUpdated);
}

function loadKeySettingsUI(s) {
  const role = s.role || "slot";
  const isBrave = role.startsWith("brave_");
  document.getElementById("keyRole").value = role;
  document.getElementById("keyScreen").value = s.screen || "left";
  document.getElementById("keyMode").value = s.mode || "stable";
  document.getElementById("keySlot").value = String(s.slot || 1);
  document.getElementById("throwFrom").value = s.throwFrom || "mid";
  document.getElementById("throwTo").value = s.throwTo || "right";
  if (document.getElementById("braveFilter")) document.getElementById("braveFilter").value = s.braveFilter || "all";
  if (document.getElementById("braveTarget")) document.getElementById("braveTarget").value = s.braveTarget || "";
  if (document.getElementById("braveSlot")) document.getElementById("braveSlot").value = String(s.slot || 1);
  document.getElementById("slotFields").classList.toggle("hidden", role !== "slot");
  document.getElementById("pairFields").classList.toggle("hidden", role !== "throw_pair");
  if (document.getElementById("braveFields")) document.getElementById("braveFields").classList.toggle("hidden", !isBrave);
}

function populateKeyScreenSelects(monitors) {
  ["keyScreen", "throwFrom", "throwTo"].forEach(id => {
    const sel = document.getElementById(id);
    if (!sel) return;
    const prev = sel.value || (id === "throwFrom" ? "mid" : (id === "throwTo" ? "right" : "left"));
    sel.innerHTML = "";
    const presets = [
      { v: "left", ar: "اليسار (2)", en: "Left (2)" },
      { v: "mid", ar: "الوسط (1)", en: "Middle (1)" },
      { v: "right", ar: "اليمين (3)", en: "Right (3)" }
    ];
    presets.forEach(p => {
      const opt = document.createElement("option");
      opt.value = p.v;
      opt.textContent = p[lang];
      sel.appendChild(opt);
    });
    (monitors || []).forEach((m, i) => {
      const opt = document.createElement("option");
      opt.value = m.deviceName;
      opt.textContent = `${m.deviceName.replace("\\\\.\\", "")} (#${i + 1}${m.isPrimary ? " ★" : ""})`;
      sel.appendChild(opt);
    });
    sel.value = prev;
  });
}

function populateMonitorSelect(selectEl, monitors, selectedVal) {
  selectEl.innerHTML = "";
  const autoOpt = document.createElement("option");
  autoOpt.value = "auto";
  autoOpt.textContent = I18N[lang].autoOpt;
  selectEl.appendChild(autoOpt);
  (monitors || []).forEach(m => {
    const opt = document.createElement("option");
    opt.value = m.deviceName;
    opt.textContent = `${m.deviceName.replace("\\\\.\\", "")} (${m.width}×${m.height}${m.isPrimary ? " ★" : ""})`;
    selectEl.appendChild(opt);
  });
  selectEl.value = selectedVal || "auto";
}

function renderGlobalState(state) {
  currentConfig = state.config || {};
  currentMonitors = state.monitors || [];
  if (currentConfig.language === "ar" || currentConfig.language === "en") applyLanguage(currentConfig.language);
  populateKeyScreenSelects(currentMonitors);
  loadKeySettingsUI(currentKeySettings);
  populateMonitorSelect(document.getElementById("leftDisplay"), currentMonitors, currentConfig.leftDisplay);
  populateMonitorSelect(document.getElementById("middleDisplay"), currentMonitors, currentConfig.middleDisplay);
  populateMonitorSelect(document.getElementById("rightDisplay"), currentMonitors, currentConfig.rightDisplay);
  document.getElementById("showMinimized").checked = currentConfig.showMinimized !== false;
  document.getElementById("doubleTapWindowMs").value = currentConfig.doubleTapWindowMs || 400;
  document.getElementById("longPressMinimizeMs").value = currentConfig.longPressMinimizeMs || 550;
  document.getElementById("hiddenProcesses").value = (currentConfig.hiddenProcesses || []).join(", ");
}

function saveGlobalConfig() {
  const hidden = document.getElementById("hiddenProcesses").value.split(",").map(s => s.trim()).filter(Boolean);
  const updated = Object.assign({}, currentConfig || {}, {
    leftDisplay: document.getElementById("leftDisplay").value,
    middleDisplay: document.getElementById("middleDisplay").value,
    rightDisplay: document.getElementById("rightDisplay").value,
    showMinimized: document.getElementById("showMinimized").checked,
    doubleTapWindowMs: parseInt(document.getElementById("doubleTapWindowMs").value, 10) || 400,
    longPressMinimizeMs: parseInt(document.getElementById("longPressMinimizeMs").value, 10) || 550,
    hiddenProcesses: hidden,
    language: lang
  });
  sendToPlugin({ command: "saveConfig", config: updated });
  flashStatus(I18N[lang].saved);
}

function flashStatus(txt) {
  const el = document.getElementById("statusMsg");
  el.textContent = txt;
  setTimeout(() => { if (el.textContent === txt) el.textContent = ""; }, 1800);
}

document.getElementById("langToggle").addEventListener("click", () => {
  applyLanguage(lang === "ar" ? "en" : "ar");
  saveGlobalConfig();
});
["keyRole", "keyScreen", "keyMode", "keySlot", "throwFrom", "throwTo", "braveFilter", "braveTarget", "braveSlot"].forEach(id => {
  const el = document.getElementById(id);
  if (el) el.addEventListener("change", saveKeySettings);
});
["leftDisplay", "middleDisplay", "rightDisplay", "showMinimized", "doubleTapWindowMs", "longPressMinimizeMs", "hiddenProcesses"].forEach(id => document.getElementById(id).addEventListener("change", saveGlobalConfig));
document.getElementById("openDashBtn").addEventListener("click", () => sendToPlugin({ command: "openDashboard" }));

applyLanguage(lang);
