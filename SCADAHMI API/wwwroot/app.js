// SCADA HMI Admin Panel
// Uses the existing wire contract: SignalR "devicesChanged" snapshot + REST endpoints.
// Snapshot is additive and includes devices + motionSenseables.
(() => {
  'use strict';

  const state = {
    snapshot: { version: 0, devices: [], motionSenseables: [] },
    selectedDeviceGuid: null,
    selectedMotion: null, // { type: 'seat'|'entranceDoor', guid }
    apiLogs: [],
    commandLogs: [],
    selectedApiLogId: null,
    selectedCommandLogId: null,
    showPlaying: null,
    connected: false,
    lastUpdate: null,
    lastSource: null,
  };

  const els = {};
  const drafts = new Map(); // key -> value (survives rerenders)
  let toastTimer = null;
  let logAutoTimer = null;

  function q(id) { return document.getElementById(id); }
  function esc(s) {
    return String(s ?? '').replace(/[&<>"']/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
  }
  function fmtTime(value) {
    if (!value) return '-';
    const d = new Date(value);
    if (Number.isNaN(d.getTime())) return String(value);
    return d.toLocaleString();
  }
  function fmtNum(v, digits = 1) {
    return typeof v === 'number' && Number.isFinite(v) ? v.toFixed(digits) : '-';
  }
  function shortGuid(guid) {
    if (!guid) return '-';
    return guid.length > 12 ? `${guid.slice(0, 8)}…${guid.slice(-4)}` : guid;
  }
  function toast(message, kind = 'ok') {
    els.toast.textContent = message;
    els.toast.className = `toast show ${kind === 'error' ? 'error' : 'ok'}`;
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => { els.toast.className = 'toast'; }, 3200);
  }
  function setMetaMessage(message, isError = false) {
    els.globalMessage.textContent = message || '';
    els.globalMessage.className = `meta-message${isError ? ' error' : ''}`;
  }

  async function copyText(text) {
    try {
      if (navigator.clipboard && navigator.clipboard.writeText) {
        await navigator.clipboard.writeText(text);
        return;
      }
    } catch {}
    const ta = document.createElement('textarea');
    ta.value = text;
    ta.style.position = 'fixed';
    ta.style.opacity = '0';
    document.body.appendChild(ta);
    ta.select();
    document.execCommand('copy');
    document.body.removeChild(ta);
  }

  function apiBase() { return window.location.origin; }

  async function apiFetch(path, options = {}) {
    const res = await fetch(path, {
      headers: { 'Content-Type': 'application/json', ...(options.headers || {}) },
      ...options,
    });
    const text = await res.text();
    let body = null;
    if (text) {
      try { body = JSON.parse(text); } catch { body = text; }
    }
    if (!res.ok) {
      const msg = body && typeof body === 'object' && body.error ? body.error : `HTTP ${res.status}`;
      const err = new Error(msg);
      err.status = res.status;
      err.body = body;
      throw err;
    }
    return body;
  }

  function newRequestId() {
    if (window.crypto && typeof window.crypto.randomUUID === 'function') {
      return window.crypto.randomUUID();
    }
    if (window.crypto && typeof window.crypto.getRandomValues === 'function') {
      const bytes = new Uint8Array(16);
      window.crypto.getRandomValues(bytes);
      bytes[6] = (bytes[6] & 0x0f) | 0x40;
      bytes[8] = (bytes[8] & 0x3f) | 0x80;
      const hex = [...bytes].map(b => b.toString(16).padStart(2, '0')).join('');
      return `${hex.slice(0,8)}-${hex.slice(8,12)}-${hex.slice(12,16)}-${hex.slice(16,20)}-${hex.slice(20)}`;
    }
    return 'req-' + Date.now().toString(16) + '-' + Math.random().toString(16).slice(2);
  }

  function postCommand(endpoint, payload) {
    const body = { requestId: newRequestId() };
    if (payload !== undefined) body.payload = payload;
    return apiFetch(endpoint, { method: 'POST', body: JSON.stringify(body) });
  }
  function postCreateDevice(payload) {
    return apiFetch('/api/devices/create', { method: 'POST', body: JSON.stringify({ requestId: newRequestId(), payload }) });
  }
  function postRemoveDevice(payload) {
    return apiFetch('/api/devices/remove', { method: 'POST', body: JSON.stringify({ requestId: newRequestId(), payload }) });
  }
  function postCreateMotion(payload) {
    return apiFetch('/api/motionsenseable/create', { method: 'POST', body: JSON.stringify({ requestId: newRequestId(), payload }) });
  }
  function postRemoveMotion(payload) {
    return apiFetch('/api/motionsenseable/remove', { method: 'POST', body: JSON.stringify({ requestId: newRequestId(), payload }) });
  }

  function getDevices() { return state.snapshot.devices || []; }
  function getMotion() { return state.snapshot.motionSenseables || []; }
  function getSeats() { return getMotion().filter(x => x.$type === 'seat'); }
  function getDoors() { return getMotion().filter(x => x.$type === 'entranceDoor'); }
  function findDevice(guid) { return getDevices().find(d => d.guid === guid) || null; }
  function selectedDevice() { return state.selectedDeviceGuid ? findDevice(state.selectedDeviceGuid) : null; }
  function selectedMotion() {
    if (!state.selectedMotion) return null;
    return getMotion().find(x => x.guid === state.selectedMotion.guid && x.$type === state.selectedMotion.type) || null;
  }

  function setConnectionStatus(text, cls) {
    els.connBadge.textContent = text;
    els.connBadge.className = `pill ${cls}`;
  }

  function deviceStatus(d) { return d.status || (d.lastReading && d.lastReading.status) || 'Unknown'; }
  function statusChip(status) {
    const s = String(status || 'Unknown');
    const key = s.toLowerCase();
    const cls = key === 'ok' ? 'status-ok' : key === 'fault' ? 'status-fault' : (key === 'nopower' || key === 'disconnected') ? `status-${key}` : 'status-unknown';
    return `<span class="status-chip ${cls}">${esc(s)}</span>`;
  }
  function escapeHtmlAttr(s) { return esc(s).replace(/`/g, '&#96;'); }
  function readingSummary(d) {
    const r = d.lastReading;
    if (!r) return '<span class="subtle">No reading</span>';
    if (r.status === 'Fault') return `<span style="color:var(--danger)">Fault: ${esc(r.detail || 'unknown')}</span>`;
    const t = r.timestamp ? new Date(r.timestamp).toLocaleTimeString() : '';
    return `${fmtNum(r.value)} ${esc(r.unit || '')}${t ? ` <span class="subtle">@ ${esc(t)}</span>` : ''}`;
  }

  function clampByte(v) {
    const n = Number(v);
    if (!Number.isFinite(n)) return 255;
    return Math.max(0, Math.min(255, Math.round(n)));
  }
  function rgbCss(r,g,b) { return `rgb(${clampByte(r)}, ${clampByte(g)}, ${clampByte(b)})`; }
  function lightSwatch(d, large=false) {
    if (d.$type !== 'lights') return '';
    const color = rgbCss(d.red, d.green, d.blue);
    const cls = large ? 'swatch swatch-lg' : 'swatch';
    return `<span class="${cls}" style="background:${color}" title="RGB(${clampByte(d.red)}, ${clampByte(d.green)}, ${clampByte(d.blue)})"></span>`;
  }

  function deviceSummary(d) {
    switch (d.$type) {
      case 'helloDevice': return `Message: ${d.message ?? ''}`;
      case 'lights': return `RGB(${d.red ?? '-'}, ${d.green ?? '-'}, ${d.blue ?? '-'}) brightness ${fmtNum(d.targetBrightness,0)}% [${fmtNum(d.minimumBrightness,0)}-${fmtNum(d.maximumBrightness,0)}]`;
      case 'stereoSpeaker': return `Pos ${fmtPos(d.position)} vol ${fmtNum(d.volume,0)}/${fmtNum(d.maxVolume,0)}%${d.focusPosition ? ` focus ${fmtPos(d.focusPosition)}` : ''}`;
      case 'projector': return `Power ${d.powerOn ? 'on' : 'off'}, brightness ${fmtNum(d.targetBrightness,0)}%`;
      case 'airConditioner': return `Room ${fmtNum(d.roomTemperature)}°C → target ${fmtNum(d.targetTemperature)}°C`;
      case 'motionSensor': return `Occupied seats: ${(d.occupiedSeats || []).length ? d.occupiedSeats.join(', ') : 'none'}`;
      default: return '';
    }
  }
  function fmtPos(p) {
    if (!p) return '-';
    return `(${fmtNum(p.x)}, ${fmtNum(p.y)}, ${fmtNum(p.z)})`;
  }
  function deviceTypeLabel(t) {
    return ({helloDevice:'HelloDevice', lights:'Lights', stereoSpeaker:'StereoSpeaker', projector:'Projector', airConditioner:'AirConditioner', motionSensor:'MotionSensor'})[t] || t || 'Unknown';
  }

  function renderAll() {
    renderOverview();
    renderDevices();
    renderDeviceDetail();
    renderMotion();
    renderMotionDetail();
    // Don't rebuild command form on every snapshot/poll; it would wipe user input.
    // Refresh it only when command selection/options need to change.
    refreshCommandFormOptions();
  }

  function renderOverview() {
    const devices = getDevices();
    const motion = getMotion();
    const seats = getSeats();
    const doors = getDoors();
    const byType = {};
    let attention = 0;
    for (const d of devices) {
      byType[d.$type] = (byType[d.$type] || 0) + 1;
      const s = deviceStatus(d);
      if (s !== 'Ok') attention++;
    }
    els.statDevices.textContent = String(devices.length);
    els.statDevicesSub.textContent = Object.keys(byType).length ? Object.entries(byType).map(([k,v]) => `${deviceTypeLabel(k)} ${v}`).join(' · ') : 'No devices registered';
    els.statAttention.textContent = String(attention);
    els.statAttentionSub.textContent = attention ? 'Devices need review' : 'All devices reporting OK';
    els.statMotion.textContent = String(motion.length);
    els.statMotionSub.textContent = `${seats.length} seats · ${doors.length} doors`;
    els.statLogs.textContent = String(state.apiLogs.length + state.commandLogs.length);
    els.statLogsSub.textContent = `${state.apiLogs.length} API · ${state.commandLogs.length} command`;

    const breakdown = Object.entries(byType).sort((a,b)=>a[0].localeCompare(b[0]));
    els.overviewTypeBreakdown.innerHTML = breakdown.length ? breakdown.map(([k,v]) => `
      <div class="breakdown-row"><span class="breakdown-name">${esc(deviceTypeLabel(k))}</span><span class="breakdown-value">${v}</span></div>
    `).join('') : '<div class="empty">No devices.</div>';

    const attentionRows = devices.filter(d => deviceStatus(d) !== 'Ok');
    els.attentionTableBody.innerHTML = attentionRows.length ? attentionRows.map(d => `
      <tr>
        <td>${esc(deviceTypeLabel(d.$type))}</td>
        <td><div>${esc(d.name || '-')}</div><div class="mono subtle">${esc(shortGuid(d.guid))}</div></td>
        <td>${statusChip(deviceStatus(d))}</td>
        <td>${readingSummary(d)}</td>
      </tr>`).join('') : '<tr><td colspan="4" class="empty">No issues.</td></tr>';

    els.overviewApiLogBody.innerHTML = state.apiLogs.slice(0,8).map(e => `
      <tr>
        <td class="nowrap">${esc(fmtTime(e.occurredAt))}</td>
        <td><div>${esc(e.requestType || '-')}</div><div class="mono subtle">${esc(shortGuid(e.requestId))}</div></td>
        <td>${statusChip(e.success ? 'Ok' : 'Fault')} <span class="subtle">${esc(e.statusCode)}</span></td>
        <td>${esc(e.version)}</td>
      </tr>`).join('') || '<tr><td colspan="4" class="empty">No log entries loaded.</td></tr>';

    els.overviewCmdLogBody.innerHTML = state.commandLogs.slice(0,8).map(e => `
      <tr>
        <td class="nowrap">${esc(fmtTime(e.occurredAt))}</td>
        <td>${esc(e.commandType || '-')}</td>
        <td>${statusChip(e.versionChanged ? 'Ok' : 'NoPower')} <span class="subtle">${e.versionChanged ? 'changed' : 'no change'}</span></td>
        <td>${esc(e.version)}</td>
      </tr>`).join('') || '<tr><td colspan="4" class="empty">No log entries loaded.</td></tr>';

    els.statSeats.textContent = String(seats.length);
    const taken = seats.filter(s => s.seatedOn).length;
    els.statSeatsSub.textContent = `${taken} occupied`;
    els.statDoors.textContent = String(doors.length);
    els.statDoorsSub.textContent = `${doors.filter(d => d.opened).length} open`;
    els.statTakenSeats.textContent = String(taken);
  }

  function renderDevices() {
    const q = (els.deviceSearch.value || '').trim().toLowerCase();
    const type = els.deviceTypeFilter.value;
    const status = els.deviceStatusFilter.value;
    const rows = getDevices().filter(d => {
      if (type && d.$type !== type) return false;
      if (status && deviceStatus(d) !== status) return false;
      if (!q) return true;
      const hay = `${d.name||''} ${d.guid||''} ${d.$type||''}`.toLowerCase();
      return hay.includes(q);
    }).sort((a,b)=> (a.$type||'').localeCompare(b.$type||'') || (a.name||'').localeCompare(b.name||''));

    els.devicesTableBody.innerHTML = rows.length ? rows.map(d => `
      <tr data-device-guid="${esc(d.guid)}" class="${state.selectedDeviceGuid===d.guid?'selected':''}">
        <td>${esc(deviceTypeLabel(d.$type))}</td>
        <td>${esc(d.name || '-')}</td>
        <td class="mono">${esc(d.guid)}</td>
        <td>${statusChip(deviceStatus(d))}</td>
        <td>${d.$type === 'lights' ? `<span class="color-line">${lightSwatch(d)}<span>${esc(deviceSummary(d))}</span></span>` : esc(deviceSummary(d))}</td>
        <td>${readingSummary(d)}</td>
      </tr>`).join('') : '<tr><td colspan="6" class="empty">No devices match the current filter.</td></tr>';

    els.devicesTableBody.querySelectorAll('[data-device-guid]').forEach(tr => {
      tr.addEventListener('click', () => {
        state.selectedDeviceGuid = tr.getAttribute('data-device-guid');
        renderDevices();
        renderDeviceDetail();
      });
    });
  }

  function detailRow(label, valueHtml) {
    return `<div class="detail-key">${esc(label)}</div><div class="detail-val">${valueHtml}</div>`;
  }

  function renderDeviceDetail() {
    const d = selectedDevice();
    if (!d) {
      els.deviceDetail.innerHTML = '<div class="empty">No device selected.</div>';
      return;
    }

    const active = document.activeElement;
    const editingInsideDetail = !!(active && els.deviceDetail.contains(active) && (active.tagName === 'INPUT' || active.tagName === 'TEXTAREA' || active.tagName === 'SELECT'));

    // If the user is typing in the detail panel, don't rebuild it on poll/snapshot.
    // Just refresh the summary values so the view stays live without stealing focus.
    if (editingInsideDetail && els.deviceDetail.dataset.deviceGuid === d.guid) {
      updateDeviceDetailLive(d);
      return;
    }

    const common = `
      <div class="detail-grid">
        ${detailRow('Type', esc(deviceTypeLabel(d.$type)))}
        ${detailRow('Name', esc(d.name || '-'))}
        ${detailRow('GUID', `<span class="mono">${esc(d.guid)}</span> <button class="btn btn-small btn-secondary" id="copyDeviceGuidBtn">Copy</button>`)}
        ${detailRow('Status', `<span id="detailStatusValue">${statusChip(deviceStatus(d))}</span>`)}
        ${detailRow('Last reading', `<span id="detailReadingValue">${readingSummary(d)}</span>`)}
        ${detailRow('Summary', d.$type === 'lights' ? `<span class="color-line" id="detailColorLine">${lightSwatch(d, true)}<span id="detailSummaryText">${esc(deviceSummary(d) || '-')}</span></span>` : `<span id="detailSummaryText">${esc(deviceSummary(d) || '-')}</span>`)}
      </div>`;

    const controls = deviceControlsHtml(d);
    els.deviceDetail.dataset.deviceGuid = d.guid;
    els.deviceDetail.innerHTML = `
      ${common}
      <div class="detail-section">
        <h3>Actions</h3>
        <div class="form-grid">
          <label>Rename
            <input id="renameDeviceInput" class="input" value="${esc(d.name || '')}" placeholder="New name">
          </label>
          <div style="display:flex;align-items:end;gap:8px;">
            <button id="renameDeviceBtn" class="btn btn-secondary">Rename</button>
            <button id="removeDeviceBtn" class="btn btn-danger">Remove device</button>
          </div>
        </div>
        ${controls}
      </div>
      <div class="detail-section">
        <h3>Raw JSON</h3>
        <pre class="json" id="detailRawJson">${esc(JSON.stringify(d, null, 2))}</pre>
      </div>`;

    q('copyDeviceGuidBtn').addEventListener('click', async () => { await copyText(d.guid); toast('GUID copied.'); });
    q('renameDeviceBtn').addEventListener('click', async () => {
      const newName = q('renameDeviceInput').value.trim();
      if (!newName) return toast('Name is required.', 'error');
      await runAction('Rename device', () => postCommand('/api/commands/rename-device', { deviceNames: { [d.guid]: newName } }));
    });
    q('removeDeviceBtn').addEventListener('click', async () => {
      if (!confirm(`Remove ${deviceTypeLabel(d.$type)} "${d.name || d.guid}"?`)) return;
      await runAction('Remove device', () => postRemoveDevice({ $type: d.$type, guid: d.guid }));
      state.selectedDeviceGuid = null;
      renderDevices(); renderDeviceDetail();
    });
    wireDeviceControls(d);
  }

  function updateDeviceDetailLive(d) {
    const raw = q('detailRawJson');
    if (raw) raw.textContent = JSON.stringify(d, null, 2);
    const summary = q('detailSummaryText');
    if (summary) summary.textContent = deviceSummary(d) || '-';
    const line = q('detailColorLine');
    if (line && d.$type === 'lights') {
      line.innerHTML = `${lightSwatch(d, true)}<span id="detailSummaryText">${esc(deviceSummary(d) || '-')}</span>`;
    }
    // Keep labels live where safe (no form controls).
    const statusEl = q('detailStatusValue');
    if (statusEl) statusEl.innerHTML = statusChip(deviceStatus(d));
    const readingEl = q('detailReadingValue');
    if (readingEl) readingEl.innerHTML = readingSummary(d);
  }

  function deviceControlsHtml(d) {
    const id = d.guid;
    if (d.$type === 'helloDevice') {
      return `
        <div class="form-grid" style="margin-top:10px;">
          <label>Message <input id="dcMessage" class="input" value="${esc(draftGet(id,'message', d.message || ''))}"></label>
          <div style="display:flex;align-items:end;gap:8px;">
            <button id="dcSetMessage" class="btn btn-secondary">Set message</button>
            <button id="dcPrintMessages" class="btn btn-secondary">Print all messages</button>
          </div>
        </div>`;
    }
    if (d.$type === 'lights') {
      return `
        <div class="form-grid" style="margin-top:10px;">
          <label>Brightness (0-100)<input id="dcBrightness" class="input" type="number" min="0" max="100" value="${esc(draftGet(id,'brightness', d.targetBrightness ?? 100))}"></label>
          <div style="display:flex;align-items:end;"><button id="dcSetBrightness" class="btn btn-secondary">Set brightness</button></div>
          <label>Red<input id="dcRed" class="input" type="number" min="0" max="255" value="${esc(draftGet(id,'red', d.red ?? 255))}"></label>
          <label>Green<input id="dcGreen" class="input" type="number" min="0" max="255" value="${esc(draftGet(id,'green', d.green ?? 255))}"></label>
          <label>Blue<input id="dcBlue" class="input" type="number" min="0" max="255" value="${esc(draftGet(id,'blue', d.blue ?? 255))}"></label>
          <div style="display:flex;align-items:end;"><button id="dcSetRgb" class="btn btn-secondary">Set RGB</button></div>
        </div>`;
    }
    if (d.$type === 'stereoSpeaker') {
      return `
        <div class="form-grid" style="margin-top:10px;">
          <label>Volume (0-100)<input id="dcVolume" class="input" type="number" min="0" max="100" step="0.1" value="${esc(draftGet(id,'volume', d.volume ?? 0))}"></label>
          <div style="display:flex;align-items:end;"><button id="dcSetVolume" class="btn btn-secondary">Set volume</button></div>
          <label>Max volume (0-100)<input id="dcMaxVolume" class="input" type="number" min="0" max="100" step="0.1" value="${esc(draftGet(id,'maxVolume', d.maxVolume ?? 100))}"></label>
          <div style="display:flex;align-items:end;"><button id="dcSetMaxVolume" class="btn btn-secondary">Set max volume</button></div>
          <div class="span-2 button-row"><button id="dcRebalance" class="btn btn-secondary">Rebalance speakers to taken seats</button></div>
        </div>`;
    }
    if (d.$type === 'projector') {
      return `
        <div class="form-grid" style="margin-top:10px;">
          <label>Power
            <select id="dcPower" class="input">
              <option value="true" ${d.powerOn ? 'selected' : ''}>On</option>
              <option value="false" ${!d.powerOn ? 'selected' : ''}>Off</option>
            </select>
          </label>
          <div style="display:flex;align-items:end;"><button id="dcSetPower" class="btn btn-secondary">Set power</button></div>
          <label>Brightness (0-100)<input id="dcProjBrightness" class="input" type="number" min="0" max="100" value="${esc(draftGet(id,'projBrightness', d.targetBrightness ?? 100))}"></label>
          <div style="display:flex;align-items:end;"><button id="dcSetProjBrightness" class="btn btn-secondary">Set brightness</button></div>
        </div>`;
    }
    if (d.$type === 'airConditioner') {
      return `
        <div class="form-grid" style="margin-top:10px;">
          <label>Target temperature (16-30°C)<input id="dcTargetTemp" class="input" type="number" min="16" max="30" step="0.1" value="${esc(draftGet(id,'targetTemp', d.targetTemperature ?? 21))}"></label>
          <div style="display:flex;align-items:end;"><button id="dcSetTargetTemp" class="btn btn-secondary">Set target temperature</button></div>
        </div>`;
    }
    if (d.$type === 'motionSensor') {
      const observed = (d.observedSenseables || []).map(id => {
        const m = (state.snapshot.motionSenseables || []).find(x => x.guid === id);
        const label = m ? (m.$type === 'seat' ? `Seat ${shortGuid(id)}` : `Door ${shortGuid(id)}`) : shortGuid(id);
        return `<span class="pill" style="margin:2px 4px 2px 0;display:inline-flex;gap:6px;align-items:center;">${esc(label)} <button class="btn btn-small btn-danger" data-unobserve-id="${esc(id)}">Unobserve</button></span>`;
      }).join('');
      const options = (state.snapshot.motionSenseables || [])
        .filter(m => !(d.observedSenseables || []).includes(m.guid))
        .map(m => `<option value="${esc(m.guid)}">${esc(m.$type === 'seat' ? 'Seat' : 'Door')} ${esc(shortGuid(m.guid))}${m.$type==='seat' ? ' ' + esc(fmtPos(m.position)) : (m.opened?' (open)':' (closed)')}</option>`)
        .join('');
      return `
        <div class="stack">
          <p class="help">Motion sensors only react to objects they observe. Assign seats/doors here.</p>
          <div><strong>Observed objects</strong><div style="margin-top:8px;">${observed || '<span class="muted">None</span>'}</div></div>
          <div class="form-grid">
            <label class="span-2">Add observed object
              <select id="dcObserveSenseable" class="input"><option value="">Select seat/door...</option>${options}</select>
            </label>
          </div>
          <button id="dcObserveBtn" class="btn btn-small">Observe selected object</button>
        </div>`;
    }
    return '';
  }

  function draftGet(guid, field, fallback) {
    const k = `${guid}:${field}`;
    return drafts.has(k) ? drafts.get(k) : fallback;
  }
  function bindDraft(guid, field, el) {
    const k = `${guid}:${field}`;
    el.addEventListener('input', () => drafts.set(k, el.value));
  }

  function wireDeviceControls(d) {
    const id = d.guid;
    if (d.$type === 'helloDevice') {
      const msg = q('dcMessage'); bindDraft(id,'message',msg);
      q('dcSetMessage').addEventListener('click', () => runAction('Set message', () => postCommand('/api/commands/set-message', { messages: { [id]: msg.value } })));
      q('dcPrintMessages').addEventListener('click', () => runAction('Print messages', () => postCommand('/api/commands/print-messages')));
    }
    if (d.$type === 'motionSensor') {
      const sel = q('dcObserveSenseable');
      q('dcObserveBtn')?.addEventListener('click', () => {
        const senseableGuid = sel?.value;
        if (!senseableGuid) return toast('Select a seat/door to observe.', 'error');
        runAction('Observe object', () => apiFetch('/api/motionsenseable/observe', { method:'POST', body: JSON.stringify({ requestId: newRequestId(), sensorGuid: id, senseableGuid }) }));
      });
      els.deviceDetail.querySelectorAll('[data-unobserve-id]').forEach(btn => {
        btn.addEventListener('click', () => {
          const senseableGuid = btn.getAttribute('data-unobserve-id');
          runAction('Stop observing object', () => apiFetch('/api/motionsenseable/stop-observing', { method:'POST', body: JSON.stringify({ requestId: newRequestId(), sensorGuid: id, senseableGuid }) }));
        });
      });
    }
    if (d.$type === 'lights') {
      const b=q('dcBrightness'), r=q('dcRed'), g=q('dcGreen'), bl=q('dcBlue');
      [ [b,'brightness'],[r,'red'],[g,'green'],[bl,'blue'] ].forEach(([el,f])=>bindDraft(id,f,el));
      q('dcSetBrightness').addEventListener('click', () => runAction('Set brightness', () => postCommand('/api/commands/set-lights-brightness', { lights: [id], brightness: Number(b.value) })));
      q('dcSetRgb').addEventListener('click', () => runAction('Set RGB', () => postCommand('/api/commands/set-lights-rgb', { lights: [id], red: numOrNull(r.value), green: numOrNull(g.value), blue: numOrNull(bl.value) })));
    }
    if (d.$type === 'stereoSpeaker') {
      const v=q('dcVolume'), m=q('dcMaxVolume'); bindDraft(id,'volume',v); bindDraft(id,'maxVolume',m);
      q('dcSetVolume').addEventListener('click', () => runAction('Set volume', () => postCommand('/api/commands/set-volume', { speakers: [id], volume: Number(v.value) })));
      q('dcSetMaxVolume').addEventListener('click', () => runAction('Set max volume', () => postCommand('/api/commands/set-max-volume', { speakers: [id], maxVolume: Number(m.value) })));
      q('dcRebalance').addEventListener('click', () => runAction('Rebalance speakers', () => postCommand('/api/commands/rebalance-speakers')));
    }
    if (d.$type === 'projector') {
      const p=q('dcPower'), b=q('dcProjBrightness'); bindDraft(id,'projBrightness',b);
      q('dcSetPower').addEventListener('click', () => runAction('Set projector power', () => postCommand('/api/commands/set-projector-power', { projectors: [id], powerOn: p.value === 'true' })));
      q('dcSetProjBrightness').addEventListener('click', () => runAction('Set projector brightness', () => postCommand('/api/commands/set-projector-brightness', { projectors: [id], brightness: Number(b.value) })));
    }
    if (d.$type === 'airConditioner') {
      const t=q('dcTargetTemp'); bindDraft(id,'targetTemp',t);
      q('dcSetTargetTemp').addEventListener('click', () => runAction('Set AC target', () => postCommand('/api/commands/set-ac-target', { airConditioners: [id], targetTemperature: Number(t.value) })));
    }
  }

  function numOrNull(v) { if (v === '' || v === null || v === undefined) return null; const n = Number(v); return Number.isFinite(n) ? n : null; }

  function renderMotion() {
    const seats = getSeats().sort((a,b)=>a.guid.localeCompare(b.guid));
    const doors = getDoors().sort((a,b)=>a.guid.localeCompare(b.guid));
    els.seatsTableBody.innerHTML = seats.length ? seats.map(s => `
      <tr data-motion-type="seat" data-motion-guid="${esc(s.guid)}" class="${state.selectedMotion?.guid===s.guid && state.selectedMotion?.type==='seat'?'selected':''}">
        <td class="mono">${esc(s.guid)}</td>
        <td>${esc(fmtPos(s.position))}</td>
        <td><span class="subtle">${s.seatedOn ? 'occupied' : 'empty'}</span></td>
        <td>${esc(s.changeCount ?? 0)}</td>
      </tr>`).join('') : '<tr><td colspan="4" class="empty">No seats.</td></tr>';
    els.doorsTableBody.innerHTML = doors.length ? doors.map(d => `
      <tr data-motion-type="entranceDoor" data-motion-guid="${esc(d.guid)}" class="${state.selectedMotion?.guid===d.guid && state.selectedMotion?.type==='entranceDoor'?'selected':''}">
        <td class="mono">${esc(d.guid)}</td>
        <td><span class="subtle">${d.opened ? 'open' : 'closed'}</span></td>
        <td>${esc(d.changeCount ?? 0)}</td>
      </tr>`).join('') : '<tr><td colspan="3" class="empty">No doors.</td></tr>';

    document.querySelectorAll('[data-motion-guid]').forEach(tr => {
      tr.addEventListener('click', () => {
        state.selectedMotion = { type: tr.getAttribute('data-motion-type'), guid: tr.getAttribute('data-motion-guid') };
        renderMotion();
        renderMotionDetail();
      });
    });
  }

  function renderMotionDetail() {
    const m = selectedMotion();
    if (!m) {
      els.motionDetail.innerHTML = '<div class="empty">No motion object selected.</div>';
      els.motionDetail.dataset.motionGuid = '';
      els.motionDetail.dataset.motionType = '';
      return;
    }

    // Keep the existing controls when the same object is selected so selects/inputs
    // are not destroyed during poll/snapshot refreshes (which closes dropdowns and
    // can make the UI feel laggy).
    if (els.motionDetail.dataset.motionGuid === m.guid && els.motionDetail.dataset.motionType === m.$type) {
      const raw = q('motionDetailRawJson');
      if (raw) raw.textContent = JSON.stringify(m, null, 2);
      syncMotionDetailControls(m);
      return;
    }

    const isSeat = m.$type === 'seat';
    els.motionDetail.dataset.motionGuid = m.guid;
    els.motionDetail.dataset.motionType = m.$type;
    els.motionDetail.innerHTML = `
      <div class="detail-grid">
        ${detailRow('Type', esc(isSeat ? 'Seat' : 'EntranceDoor'))}
        ${detailRow('GUID', `<span class="mono">${esc(m.guid)}</span> <button class="btn btn-small btn-secondary" id="copyMotionGuidBtn">Copy</button>`)}
        ${isSeat ? detailRow('Position', esc(fmtPos(m.position))) : ''}
        ${isSeat ? detailRow('Occupied', esc(m.seatedOn ? 'occupied' : 'empty')) : detailRow('Opened', esc(m.opened ? 'open' : 'closed'))}
        ${detailRow('Change count', esc(m.changeCount ?? 0))}
      </div>
      <div class="detail-section">
        <h3>Actions</h3>
        <div class="form-grid">
          ${isSeat ? `
            <label>Occupied
              <select id="motionSeatOccupied" class="input">
                <option value="true" ${m.seatedOn ? 'selected' : ''}>Occupied</option>
                <option value="false" ${!m.seatedOn ? 'selected' : ''}>Empty</option>
              </select>
            </label>
            <div style="display:flex;align-items:end;gap:8px;"><button id="motionApplySeatBtn" class="btn btn-secondary">Apply</button><button id="motionRemoveBtn" class="btn btn-danger">Remove seat</button></div>
          ` : `
            <label>Door state
              <select id="motionDoorOpen" class="input">
                <option value="true" ${m.opened ? 'selected' : ''}>Open</option>
                <option value="false" ${!m.opened ? 'selected' : ''}>Closed</option>
              </select>
            </label>
            <div style="display:flex;align-items:end;gap:8px;"><button id="motionApplyDoorBtn" class="btn btn-secondary">Apply</button><button id="motionRemoveBtn" class="btn btn-danger">Remove door</button></div>
          `}
        </div>
      </div>
      <div class="detail-section">
        <h3>Raw JSON</h3>
        <pre class="json" id="motionDetailRawJson">${esc(JSON.stringify(m, null, 2))}</pre>
      </div>`;

    q('copyMotionGuidBtn').addEventListener('click', async () => { await copyText(m.guid); toast('GUID copied.'); });
    if (isSeat) {
      const seatSelect = q('motionSeatOccupied');
      seatSelect.addEventListener('pointerdown', (e) => e.stopPropagation());
      seatSelect.addEventListener('click', (e) => e.stopPropagation());
      q('motionApplySeatBtn').addEventListener('click', () => runAction('Set seat occupied', () => postCommand('/api/commands/set-seat-occupied', { seats: { [m.guid]: seatSelect.value === 'true' } })));
    } else {
      const doorSelect = q('motionDoorOpen');
      doorSelect.addEventListener('pointerdown', (e) => e.stopPropagation());
      doorSelect.addEventListener('click', (e) => e.stopPropagation());
      q('motionApplyDoorBtn').addEventListener('click', () => runAction('Set door state', () => postCommand('/api/commands/set-door-open', { doors: { [m.guid]: doorSelect.value === 'true' } })));
    }
    q('motionRemoveBtn').addEventListener('click', async () => {
      if (!confirm(`Remove ${isSeat ? 'seat' : 'entrance door'} ${m.guid}?`)) return;
      await runAction('Remove motion object', () => postRemoveMotion({ $type: m.$type, guid: m.guid }));
      state.selectedMotion = null;
      renderMotion(); renderMotionDetail();
    });
  }

  function syncMotionDetailControls(m) {
    if (m.$type === 'seat') {
      const seatSelect = q('motionSeatOccupied');
      if (seatSelect && document.activeElement !== seatSelect) seatSelect.value = String(!!m.seatedOn);
    } else if (m.$type === 'entranceDoor') {
      const doorSelect = q('motionDoorOpen');
      if (doorSelect && document.activeElement !== doorSelect) doorSelect.value = String(!!m.opened);
    }
  }

  function renderCreateDeviceFields() {
    const type = els.createDeviceType.value;
    const wrap = els.createDeviceFields;
    const field = (label, inner) => `<label>${esc(label)}${inner}</label>`;
    const input = (id, type='text', attrs='') => `<input id="${id}" class="input" type="${type}" ${attrs}>`;
    if (type === 'helloDevice') {
      wrap.innerHTML = field('Message', input('cdMessage','text','value="Hello from admin panel"'));
    } else if (type === 'lights') {
      wrap.innerHTML = `
        ${field('Min brightness', input('cdMinB','number','min="0" max="100" value="10"'))}
        ${field('Max brightness', input('cdMaxB','number','min="0" max="100" value="100"'))}
        ${field('Red', input('cdRed','number','min="0" max="255" value="255"'))}
        ${field('Green', input('cdGreen','number','min="0" max="255" value="255"'))}
        ${field('Blue', input('cdBlue','number','min="0" max="255" value="255"'))}`;
    } else if (type === 'stereoSpeaker') {
      wrap.innerHTML = `
        ${field('Layout', `<select id="cdLayout" class="input"><option>FrontLeft</option><option>Center</option><option>Surround</option><option>Rear</option></select>`)}
        ${field('Max volume', input('cdMaxVol','number','min="0" max="100" value="100"'))}
        <p class="help span-2">Position/focus default from layout. Leave defaults unless you need explicit coordinates.</p>`;
    } else if (type === 'projector') {
      wrap.innerHTML = `<p class="help span-2">Projector has no creation payload.</p>`;
    } else if (type === 'airConditioner') {
      wrap.innerHTML = field('Target temperature (°C)', input('cdTargetTemp','number','min="16" max="30" step="0.1" value="21"'));
    } else if (type === 'motionSensor') {
      wrap.innerHTML = `
        <p class="help span-2">Motion sensor is monitor-only. Create it independently, then assign seats/doors for it to observe in Device Detail.</p>
        ${field('Data file path (optional)', input('cdDataFile','text','placeholder="leave blank for default"'))}`;
    } else {
      wrap.innerHTML = '';
    }
  }

  async function createDevice() {
    const type = els.createDeviceType.value;
    let payload;
    if (type === 'helloDevice') payload = { $type:'helloDevice', message: q('cdMessage').value };
    else if (type === 'lights') payload = { $type:'lights', minimumBrightness: numOrNull(q('cdMinB').value), maximumBrightness: numOrNull(q('cdMaxB').value), red: numOrNull(q('cdRed').value), green: numOrNull(q('cdGreen').value), blue: numOrNull(q('cdBlue').value) };
    else if (type === 'stereoSpeaker') payload = { $type:'stereoSpeaker', layout: q('cdLayout').value, maxVolume: numOrNull(q('cdMaxVol').value) };
    else if (type === 'projector') payload = { $type:'projector' };
    else if (type === 'airConditioner') payload = { $type:'airConditioner', targetTemperature: numOrNull(q('cdTargetTemp').value) };
    else if (type === 'motionSensor') {
      payload = { $type:'motionSensor', dataFilePath: q('cdDataFile').value || null };
    }
    else return;
    await runAction('Create device', () => postCreateDevice(payload));
  }

  function renderCreateMotionFields() {
    const type = els.createMotionType.value;
    const wrap = els.createMotionFields;
    if (type === 'seat') {
      wrap.innerHTML = `
        <label>X<input id="cmX" class="input" type="number" step="0.1" value="0"></label>
        <label>Y<input id="cmY" class="input" type="number" step="0.1" value="0"></label>
        <label>Z<input id="cmZ" class="input" type="number" step="0.1" value="0"></label>`;
    } else {
      wrap.innerHTML = `
        <label>Initial state
          <select id="cmOpened" class="input"><option value="false">Closed</option><option value="true">Open</option></select>
        </label>`;
    }
  }

  async function createMotion() {
    const type = els.createMotionType.value;
    let payload;
    if (type === 'seat') payload = { $type:'seat', position: { x: Number(q('cmX').value||0), y: Number(q('cmY').value||0), z: Number(q('cmZ').value||0) } };
    else payload = { $type:'entranceDoor', opened: q('cmOpened').value === 'true' };
    await runAction('Create motion object', () => postCreateMotion(payload));
  }

  // --- Commands tab ---
  const COMMANDS = [
    { id:'rename-device', label:'Rename device', endpoint:'/api/commands/rename-device', build: () => ({ deviceNames: { [val('cmdDevice')]: val('cmdName') } }) , fields:['device','name'] },
    { id:'set-message', label:'HelloDevice: set message', endpoint:'/api/commands/set-message', build: () => ({ messages: { [val('cmdHelloDevice')]: val('cmdMessage') } }), fields:['helloDevice','message'] },
    { id:'print-messages', label:'HelloDevice: print all messages', endpoint:'/api/commands/print-messages', build: () => undefined, fields:[] },
    { id:'set-lights-rgb', label:'Lights: set RGB', endpoint:'/api/commands/set-lights-rgb', build: () => ({ lights: selectedMulti('cmdLights'), red:numOrNull(val('cmdRed')), green:numOrNull(val('cmdGreen')), blue:numOrNull(val('cmdBlue')) }), fields:['lights','rgb'] },
    { id:'set-lights-brightness', label:'Lights: set brightness', endpoint:'/api/commands/set-lights-brightness', build: () => ({ lights: selectedMulti('cmdLights'), brightness: Number(val('cmdBrightness')) }), fields:['lights','brightness'] },
    { id:'set-max-volume', label:'StereoSpeaker: set max volume', endpoint:'/api/commands/set-max-volume', build: () => ({ speakers: selectedMulti('cmdSpeakers'), maxVolume: Number(val('cmdMaxVolume')) }), fields:['speakers','maxVolume'] },
    { id:'set-volume', label:'StereoSpeaker: set volume', endpoint:'/api/commands/set-volume', build: () => ({ speakers: selectedMulti('cmdSpeakers'), volume: Number(val('cmdVolume')) }), fields:['speakers','volume'] },
    { id:'rebalance-speakers', label:'StereoSpeaker: rebalance to taken seats', endpoint:'/api/commands/rebalance-speakers', build: () => undefined, fields:[] },
    { id:'set-projector-power', label:'Projector: set power', endpoint:'/api/commands/set-projector-power', build: () => ({ projectors: selectedMulti('cmdProjectors'), powerOn: val('cmdPower') === 'true' }), fields:['projectors','power'] },
    { id:'set-projector-brightness', label:'Projector: set brightness', endpoint:'/api/commands/set-projector-brightness', build: () => ({ projectors: selectedMulti('cmdProjectors'), brightness: Number(val('cmdProjBrightness')) }), fields:['projectors','projBrightness'] },
    { id:'set-ac-target', label:'AirConditioner: set target temperature', endpoint:'/api/commands/set-ac-target', build: () => ({ airConditioners: selectedMulti('cmdAcs'), targetTemperature: Number(val('cmdTargetTemp')) }), fields:['acs','targetTemp'] },
    { id:'set-seat-occupied', label:'Motion: set seat occupied', endpoint:'/api/commands/set-seat-occupied', build: () => ({ seats: { [val('cmdSeat')]: val('cmdSeatOccupied') === 'true' } }), fields:['seat','seatOccupied'] },
    { id:'set-door-open', label:'Motion: set door open/closed', endpoint:'/api/commands/set-door-open', build: () => ({ doors: { [val('cmdDoor')]: val('cmdDoorOpen') === 'true' } }), fields:['door','doorOpen'] },
  ];

  function val(id) { const el = q(id); return el ? el.value : ''; }
  function selectedMulti(id) { const el = q(id); return el ? [...el.selectedOptions].map(o=>o.value).filter(Boolean) : []; }

  function renderCommandSelect() {
    els.commandSelect.innerHTML = COMMANDS.map(c => `<option value="${esc(c.id)}">${esc(c.label)}</option>`).join('');
  }

  function refreshCommandFormOptions() {
    // Preserve existing selections/values when possible by rebuilding only if the selected command depends on live lists.
    // Avoid wiping typed values when the user is actively editing.
    const active = document.activeElement;
    if (active && els.commandFields.contains(active)) return;
    const cmd = COMMANDS.find(c => c.id === els.commandSelect.value) || COMMANDS[0];
    if (!cmd) return;
    const hasDynamic = cmd.fields.some(f => ['device','helloDevice','lights','speakers','projectors','acs','seat','door'].includes(f));
    if (!hasDynamic) return;

    const snapshot = captureFormState(els.commandFields);
    renderCommandForm();
    restoreFormState(els.commandFields, snapshot);
  }

  function captureFormState(container) {
    const values = {};
    container.querySelectorAll('input, select, textarea').forEach(el => {
      if (!el.id) return;
      if (el.tagName === 'SELECT' && el.multiple) {
        values[el.id] = [...el.selectedOptions].map(o => o.value);
      } else {
        values[el.id] = el.value;
      }
    });
    return values;
  }

  function restoreFormState(container, values) {
    if (!values) return;
    container.querySelectorAll('input, select, textarea').forEach(el => {
      if (!el.id || !(el.id in values)) return;
      const v = values[el.id];
      if (el.tagName === 'SELECT' && el.multiple && Array.isArray(v)) {
        [...el.options].forEach(o => { o.selected = v.includes(o.value); });
      } else if (el.tagName !== 'SELECT' || [...el.options].some(o => o.value === v)) {
        el.value = v;
      }
    });
  }

  function renderCommandForm() {
    const cmd = COMMANDS.find(c => c.id === els.commandSelect.value) || COMMANDS[0];
    if (!cmd) return;
    const devices = getDevices();
    const byType = t => devices.filter(d => d.$type === t);
    const options = (items, labelFn) => items.map(d => `<option value="${esc(d.guid)}">${esc(labelFn(d))}</option>`).join('') || '<option value="">(none)</option>';
    const multi = (id, label, items, labelFn) => `<label class="span-2">${esc(label)}<select id="${id}" class="input" multiple size="5">${options(items,labelFn)}</select><div class="help">Hold Ctrl/Cmd to select multiple.</div></label>`;
    const single = (id, label, items, labelFn) => `<label>${esc(label)}<select id="${id}" class="input">${options(items,labelFn)}</select></label>`;
    const text = (id,label,ph='') => `<label>${esc(label)}<input id="${id}" class="input" placeholder="${esc(ph)}"></label>`;
    const num = (id,label,attrs='') => `<label>${esc(label)}<input id="${id}" class="input" type="number" ${attrs}></label>`;

    let html = '';
    for (const f of cmd.fields) {
      if (f==='device') html += single('cmdDevice','Device',devices,d=>`${deviceTypeLabel(d.$type)} - ${d.name||shortGuid(d.guid)}`);
      if (f==='name') html += text('cmdName','New name');
      if (f==='helloDevice') html += single('cmdHelloDevice','HelloDevice',byType('helloDevice'),d=>d.name||d.guid);
      if (f==='message') html += text('cmdMessage','Message');
      if (f==='lights') html += multi('cmdLights','Lights',byType('lights'),d=>d.name||d.guid);
      if (f==='rgb') html += `${num('cmdRed','Red (0-255)','min="0" max="255"')}${num('cmdGreen','Green (0-255)','min="0" max="255"')}${num('cmdBlue','Blue (0-255)','min="0" max="255"')}<div class="help span-2">Leave a channel blank to keep it unchanged.</div>`;
      if (f==='brightness') html += num('cmdBrightness','Brightness (0-100)','min="0" max="100" value="50"');
      if (f==='speakers') html += multi('cmdSpeakers','Stereo speakers',byType('stereoSpeaker'),d=>d.name||d.guid);
      if (f==='maxVolume') html += num('cmdMaxVolume','Max volume (0-100)','min="0" max="100" value="100"');
      if (f==='volume') html += num('cmdVolume','Volume (0-100)','min="0" max="100" value="50"');
      if (f==='projectors') html += multi('cmdProjectors','Projectors',byType('projector'),d=>d.name||d.guid);
      if (f==='power') html += `<label>Power<select id="cmdPower" class="input"><option value="true">On</option><option value="false">Off</option></select></label>`;
      if (f==='projBrightness') html += num('cmdProjBrightness','Brightness (0-100)','min="0" max="100" value="100"');
      if (f==='acs') html += multi('cmdAcs','Air conditioners',byType('airConditioner'),d=>d.name||d.guid);
      if (f==='targetTemp') html += num('cmdTargetTemp','Target temperature (16-30)', 'min="16" max="30" step="0.1" value="21"');
      if (f==='seat') html += single('cmdSeat','Seat',getSeats(),s=>`${shortGuid(s.guid)} ${fmtPos(s.position)}`);
      if (f==='seatOccupied') html += `<label>Occupied<select id="cmdSeatOccupied" class="input"><option value="true">Occupied</option><option value="false">Empty</option></select></label>`;
      if (f==='door') html += single('cmdDoor','Entrance door',getDoors(),d=>`${shortGuid(d.guid)} ${d.opened?'(open)':'(closed)'}`);
      if (f==='doorOpen') html += `<label>Door state<select id="cmdDoorOpen" class="input"><option value="true">Open</option><option value="false">Closed</option></select></label>`;
    }
    if (!html) html = '<p class="help span-2">This command has no payload.</p>';
    els.commandFields.innerHTML = html;
  }

  async function runSelectedCommand() {
    const cmd = COMMANDS.find(c => c.id === els.commandSelect.value);
    if (!cmd) return;
    try {
      const payload = cmd.build();
      if (payload && typeof payload === 'object') {
        for (const [k,v] of Object.entries(payload)) {
          if (Array.isArray(v) && v.length === 0) throw new Error(`Select at least one ${k}.`);
          if (v && typeof v === 'object' && !Array.isArray(v)) {
            const keys = Object.keys(v);
            if (keys.length === 0 || keys.some(x => !x)) throw new Error(`Select a ${k.replace(/s$/,'')}.`);
          }
          if (typeof v === 'string' && !v.trim() && (k.toLowerCase().includes('name') || k.toLowerCase().includes('message'))) throw new Error(`${k} is required.`);
        }
      }
      setMetaMessage(`${cmd.label}...`);
      const res = await postCommand(cmd.endpoint, payload);
      toast(`${cmd.label} succeeded.`);
      setMetaMessage(`${cmd.label} succeeded.`);
      renderCommandResult(res, null, cmd);
      await Promise.allSettled([loadShow(), loadLogsSafe(), refreshSnapshotSafe()]);
    } catch (err) {
      console.error(err);
      toast(`${cmd.label} failed: ${err.message}`, 'error');
      setMetaMessage(`${cmd.label} failed: ${err.message}`, true);
      renderCommandResult(err.body || null, err, cmd);
      await Promise.allSettled([loadLogsSafe(), refreshSnapshotSafe()]);
    }
  }

  function renderCommandResult(response, err, cmd) {
    if (err) {
      els.commandResult.innerHTML = `<div class="detail-grid">${detailRow('Command', esc(cmd?.label || '-'))}${detailRow('Result', statusChip('Fault'))}${detailRow('Error', esc(err.message || String(err)))}</div><div class="detail-section"><h3>Response</h3><pre class="json">${esc(JSON.stringify(response || { error: err.message }, null, 2))}</pre></div>`;
      return;
    }
    els.commandResult.innerHTML = `<div class="detail-grid">${detailRow('Command', esc(cmd?.label || '-'))}${detailRow('Result', statusChip(response?.success ? 'Ok' : 'Fault'))}${detailRow('Request ID', `<span class="mono">${esc(response?.requestId || '-')}</span>`)}${detailRow('Error', esc(response?.error || '-'))}</div><div class="detail-section"><h3>Response JSON</h3><pre class="json">${esc(JSON.stringify(response, null, 2))}</pre></div>`;
  }

  // --- Logs ---
  async function loadLogs() {
    try {
      const type = els.logTypeSelect.value;
      const take = Number(els.logTake.value || 100);
      const search = (els.logSearch.value || '').trim();
      const outcome = els.logSuccessFilter.value;

      const apiParams = new URLSearchParams({ take: String(take), skip: '0' });
      const cmdParams = new URLSearchParams({ take: String(take), skip: '0' });
      if (search) {
        if (search.includes('-') || search.length > 20) apiParams.set('requestId', search);
        else apiParams.set('requestType', search);
        cmdParams.set('commandType', search);
      }
      if (outcome) {
        apiParams.set('success', outcome);
        cmdParams.set('versionChanged', outcome);
      }

      const [apiData, cmdData] = await Promise.all([
        apiFetch(`/api/logs/api?${apiParams.toString()}`),
        apiFetch(`/api/logs/commands?${cmdParams.toString()}`),
      ]);
      state.apiLogs = apiData.items || [];
      state.commandLogs = cmdData.items || [];
      if (type === 'api') renderApiLogs(apiData); else renderCommandLogs(cmdData);
      renderOverview();
      setMetaMessage('Logs loaded.');
    } catch (err) {
      setMetaMessage(`Log load failed: ${err.message}`, true);
    }
  }

  function renderLogHead(type) {
    if (type === 'api') {
      els.logsTableHead.innerHTML = '<tr><th>Time</th><th>Request type</th><th>Request ID</th><th>Status</th><th>Version</th><th>Error</th></tr>';
    } else {
      els.logsTableHead.innerHTML = '<tr><th>Time</th><th>Command type</th><th>Changed</th><th>Version</th><th>Args summary</th></tr>';
    }
  }

  function renderApiLogs(data) {
    renderLogHead('api');
    const rows = state.apiLogs;
    els.logsTableBody.innerHTML = rows.length ? rows.map(e => `
      <tr data-log-kind="api" data-log-id="${esc(e.id)}" class="${state.selectedApiLogId===e.id?'selected':''}">
        <td class="nowrap">${esc(fmtTime(e.occurredAt))}</td>
        <td>${esc(e.requestType || '-')}</td>
        <td class="mono">${esc(e.requestId || '-')}</td>
        <td>${statusChip(e.success ? 'Ok' : 'Fault')} <span class="subtle">${esc(e.statusCode)}</span></td>
        <td>${esc(e.version)}</td>
        <td>${esc(e.error || '')}</td>
      </tr>`).join('') : '<tr><td colspan="6" class="empty">No API events found.</td></tr>';
    els.logsMeta.textContent = `Showing ${rows.length} of ${data.total ?? rows.length} API events (newest first).`;
    wireLogRows(); renderLogDetail();
  }

  function renderCommandLogs(data) {
    renderLogHead('commands');
    const rows = state.commandLogs;
    els.logsTableBody.innerHTML = rows.length ? rows.map(e => `
      <tr data-log-kind="cmd" data-log-id="${esc(e.id)}" class="${state.selectedCommandLogId===e.id?'selected':''}">
        <td class="nowrap">${esc(fmtTime(e.occurredAt))}</td>
        <td>${esc(e.commandType || '-')}</td>
        <td>${statusChip(e.versionChanged ? 'Ok' : 'NoPower')} <span class="subtle">${e.versionChanged ? 'changed' : 'no change'}</span></td>
        <td>${esc(e.version)}</td>
        <td class="mono">${esc(summarizeArgs(e.argsJson))}</td>
      </tr>`).join('') : '<tr><td colspan="5" class="empty">No command events found.</td></tr>';
    els.logsMeta.textContent = `Showing ${rows.length} of ${data.total ?? rows.length} command events (newest first).`;
    wireLogRows(); renderLogDetail();
  }

  function summarizeArgs(argsJson) {
    if (!argsJson) return '';
    try {
      const obj = JSON.parse(argsJson);
      const keys = Object.keys(obj);
      if (!keys.length) return '{}';
      return keys.slice(0,4).map(k => `${k}:${compactValue(obj[k])}`).join(', ');
    } catch { return String(argsJson).slice(0, 120); }
  }
  function compactValue(v) {
    if (Array.isArray(v)) return `[${v.length}]`;
    if (v && typeof v === 'object') return `{${Object.keys(v).length}}`;
    return String(v);
  }

  function wireLogRows() {
    els.logsTableBody.querySelectorAll('[data-log-id]').forEach(tr => {
      tr.addEventListener('click', () => {
        const kind = tr.getAttribute('data-log-kind');
        const id = Number(tr.getAttribute('data-log-id'));
        if (kind === 'api') state.selectedApiLogId = id; else state.selectedCommandLogId = id;
        // re-render selection classes cheaply
        els.logsTableBody.querySelectorAll('tr').forEach(r => r.classList.toggle('selected', Number(r.getAttribute('data-log-id')) === id && r.getAttribute('data-log-kind') === kind));
        renderLogDetail();
      });
    });
  }

  function renderLogDetail() {
    const type = els.logTypeSelect.value;
    if (type === 'api') {
      const e = state.apiLogs.find(x => x.id === state.selectedApiLogId);
      if (!e) { els.logDetail.innerHTML = '<div class="empty">No log entry selected.</div>'; return; }
      els.logDetail.innerHTML = `
        <div class="detail-grid">
          ${detailRow('Time', esc(fmtTime(e.occurredAt)))}
          ${detailRow('Request type', esc(e.requestType))}
          ${detailRow('Request ID', `<span class="mono">${esc(e.requestId || '')}</span>`)}
          ${detailRow('Status', `${statusChip(e.success ? 'Ok' : 'Fault')} <span class="subtle">${esc(e.statusCode)}</span>`)}
          ${detailRow('Version', esc(e.version))}
          ${detailRow('Error', esc(e.error || '-'))}
        </div>
        <div class="detail-section"><h3>Request JSON</h3><pre class="json">${esc(prettyMaybeJson(e.requestJson))}</pre></div>
        <div class="detail-section"><h3>Response JSON</h3><pre class="json">${esc(prettyMaybeJson(e.responseJson))}</pre></div>`;
    } else {
      const e = state.commandLogs.find(x => x.id === state.selectedCommandLogId);
      if (!e) { els.logDetail.innerHTML = '<div class="empty">No log entry selected.</div>'; return; }
      els.logDetail.innerHTML = `
        <div class="detail-grid">
          ${detailRow('Time', esc(fmtTime(e.occurredAt)))}
          ${detailRow('Command type', esc(e.commandType))}
          ${detailRow('Version changed', `${statusChip(e.versionChanged ? 'Ok' : 'NoPower')} <span class="subtle">${e.versionChanged ? 'true' : 'false'}</span>`)}
          ${detailRow('Version', esc(e.version))}
        </div>
        <div class="detail-section"><h3>Args JSON</h3><pre class="json">${esc(prettyMaybeJson(e.argsJson))}</pre></div>`;
    }
  }
  function prettyMaybeJson(v) {
    if (v == null || v === '') return '';
    if (typeof v !== 'string') return JSON.stringify(v, null, 2);
    try { return JSON.stringify(JSON.parse(v), null, 2); } catch { return v; }
  }

  // --- Snapshot / show / actions ---
  function applySnapshot(snapshot, source) {
    if (!snapshot) return;
    state.snapshot = {
      version: snapshot.version ?? 0,
      devices: snapshot.devices || [],
      motionSenseables: snapshot.motionSenseables || [],
    };
    state.lastUpdate = new Date();
    state.lastSource = source;
    els.snapshotVersion.textContent = String(state.snapshot.version);
    els.lastUpdateLabel.textContent = `${state.lastUpdate.toLocaleTimeString()} (${source})`;
    if (state.selectedDeviceGuid && !findDevice(state.selectedDeviceGuid)) state.selectedDeviceGuid = null;
    if (state.selectedMotion && !selectedMotion()) state.selectedMotion = null;
    renderAll();
    // Show can be auto-stopped by device health rule; refresh show status on snapshot changes.
    loadShow().catch(() => {});
  }

  async function loadSnapshot() {
    const snap = await apiFetch('/api/devices');
    applySnapshot(snap, 'REST /api/devices');
  }

  async function pollSnapshot() {
    try {
      const since = state.snapshot.version || 0;
      const res = await fetch(`/api/devices?since=${since}`);
      if (res.status === 304) return;
      if (!res.ok) return;
      const snap = await res.json();
      applySnapshot(snap, 'poll');
    } catch { /* ignore */ }
  }

  async function loadShow() {
    try {
      const show = await apiFetch('/api/show');
      state.showPlaying = !!show.playing;
      els.showStateLabel.textContent = state.showPlaying ? 'Playing' : 'Stopped';
      els.showToggleBtn.textContent = state.showPlaying ? 'End show' : 'Start show';
    } catch (e) {
      els.showStateLabel.textContent = 'unknown';
    }
  }

  async function toggleShow() {
    const next = state.showPlaying ? 'end' : 'start';
    await runAction(next === 'start' ? 'Start show' : 'End show', async () => {
      return await apiFetch(`/api/show/${next}`, { method: 'POST' });
    });
  }

  async function runAction(label, fn, opts = {}) {
    try {
      setMetaMessage(`${label}...`);
      const res = await fn();
      if (opts.showToast !== false) toast(`${label} succeeded.`);
      setMetaMessage(`${label} succeeded.`);
      if (opts.refresh !== false) {
        await Promise.allSettled([loadShow(), loadLogsSafe(), refreshSnapshotSafe()]);
      }
      return res;
    } catch (err) {
      console.error(err);
      toast(`${label} failed: ${err.message}`, 'error');
      setMetaMessage(`${label} failed: ${err.message}`, true);
      if (opts.recordResult) throw err;
      return null;
    }
  }
  async function refreshSnapshotSafe() { try { await loadSnapshot(); } catch {} }
  async function loadLogsSafe() { try { await loadLogs(); } catch {} }

  // --- SignalR ---
  let connection = null;
  function setupSignalR() {
    if (!window.signalR) {
      setConnectionStatus('SignalR missing', 'pill-warn');
      return;
    }
    connection = new signalR.HubConnectionBuilder()
      .withUrl('/hub')
      .withAutomaticReconnect()
      .configureLogging(signalR.LogLevel.Warning)
      .build();

    connection.on('devicesChanged', snapshot => {
      applySnapshot(snapshot, 'SignalR push');
    });
    connection.onreconnecting(() => setConnectionStatus('Reconnecting', 'pill-warn'));
    connection.onreconnected(() => { setConnectionStatus('Connected', 'pill-ok'); refreshSnapshotSafe(); });
    connection.onclose(() => setConnectionStatus('Disconnected', 'pill-bad'));

    (async () => {
      try {
        await connection.start();
        setConnectionStatus('Connected', 'pill-ok');
      } catch (err) {
        console.error(err);
        setConnectionStatus('Disconnected', 'pill-bad');
      }
    })();
  }

  // --- Tabs / wiring / init ---
  function switchTab(tab) {
    document.querySelectorAll('.tab').forEach(b => b.classList.toggle('active', b.dataset.tab === tab));
    document.querySelectorAll('.tab-panel').forEach(p => p.classList.toggle('active', p.id === `tab-${tab}`));
    if (tab === 'logs') loadLogs();
  }

  function bind() {
    els.connBadge = q('connBadge');
    els.snapshotVersion = q('snapshotVersion');
    els.showStateLabel = q('showStateLabel');
    els.refreshBtn = q('refreshBtn');
    els.showToggleBtn = q('showToggleBtn');
    els.apiBaseLabel = q('apiBaseLabel');
    els.lastUpdateLabel = q('lastUpdateLabel');
    els.globalMessage = q('globalMessage');
    els.toast = q('toast');

    els.statDevices = q('statDevices');
    els.statDevicesSub = q('statDevicesSub');
    els.statAttention = q('statAttention');
    els.statAttentionSub = q('statAttentionSub');
    els.statMotion = q('statMotion');
    els.statMotionSub = q('statMotionSub');
    els.statLogs = q('statLogs');
    els.statLogsSub = q('statLogsSub');
    els.overviewTypeBreakdown = q('overviewTypeBreakdown');
    els.attentionTableBody = q('attentionTableBody');
    els.overviewApiLogBody = q('overviewApiLogBody');
    els.overviewCmdLogBody = q('overviewCmdLogBody');

    els.deviceSearch = q('deviceSearch');
    els.deviceTypeFilter = q('deviceTypeFilter');
    els.deviceStatusFilter = q('deviceStatusFilter');
    els.devicesTableBody = q('devicesTableBody');
    els.deviceDetail = q('deviceDetail');
    els.createDeviceType = q('createDeviceType');
    els.createDeviceFields = q('createDeviceFields');
    els.createDeviceBtn = q('createDeviceBtn');

    els.statSeats = q('statSeats');
    els.statSeatsSub = q('statSeatsSub');
    els.statDoors = q('statDoors');
    els.statDoorsSub = q('statDoorsSub');
    els.statTakenSeats = q('statTakenSeats');
    els.seatsTableBody = q('seatsTableBody');
    els.doorsTableBody = q('doorsTableBody');
    els.motionDetail = q('motionDetail');
    els.createMotionType = q('createMotionType');
    els.createMotionFields = q('createMotionFields');
    els.createMotionBtn = q('createMotionBtn');

    els.commandSelect = q('commandSelect');
    els.commandFields = q('commandFields');
    els.runCommandBtn = q('runCommandBtn');
    els.resetCommandBtn = q('resetCommandBtn');
    els.commandResult = q('commandResult');

    els.logTypeSelect = q('logTypeSelect');
    els.logSearch = q('logSearch');
    els.logSuccessFilter = q('logSuccessFilter');
    els.logTake = q('logTake');
    els.logAutoRefresh = q('logAutoRefresh');
    els.refreshLogsBtn = q('refreshLogsBtn');
    els.logsTableHead = q('logsTableHead');
    els.logsTableBody = q('logsTableBody');
    els.logsMeta = q('logsMeta');
    els.logDetail = q('logDetail');

    els.apiBaseLabel.textContent = apiBase();

    document.querySelectorAll('.tab').forEach(btn => btn.addEventListener('click', () => switchTab(btn.dataset.tab)));
    document.querySelectorAll('[data-goto-tab]').forEach(btn => btn.addEventListener('click', () => switchTab(btn.getAttribute('data-goto-tab'))));

    els.refreshBtn.addEventListener('click', () => runAction('Refresh', async () => { await Promise.all([loadSnapshot(), loadShow(), loadLogs()]); }));
    els.showToggleBtn.addEventListener('click', toggleShow);

    els.deviceSearch.addEventListener('input', renderDevices);
    els.deviceTypeFilter.addEventListener('change', renderDevices);
    els.deviceStatusFilter.addEventListener('change', renderDevices);

    els.createDeviceType.addEventListener('change', renderCreateDeviceFields);
    els.createDeviceBtn.addEventListener('click', createDevice);

    els.createMotionType.addEventListener('change', renderCreateMotionFields);
    els.createMotionBtn.addEventListener('click', createMotion);

    renderCommandSelect();
    renderCommandForm();
    els.commandSelect.addEventListener('change', renderCommandForm);
    els.runCommandBtn.addEventListener('click', runSelectedCommand);
    els.resetCommandBtn.addEventListener('click', renderCommandForm);

    document.querySelectorAll('.quick-action').forEach(btn => btn.addEventListener('click', async () => {
      const a = btn.dataset.action;
      if (a === 'refresh') return runAction('Refresh', async () => { await Promise.all([loadSnapshot(), loadShow(), loadLogs()]); });
      if (a === 'rebalance') return runAction('Rebalance speakers', () => postCommand('/api/commands/rebalance-speakers'));
      if (a === 'print-messages') return runAction('Print messages', () => postCommand('/api/commands/print-messages'));
      if (a === 'show-start') return runAction('Start show', () => apiFetch('/api/show/start', {method:'POST'}));
      if (a === 'show-end') return runAction('End show', () => apiFetch('/api/show/end', {method:'POST'}));
    }));

    els.logTypeSelect.addEventListener('change', loadLogs);
    els.logSearch.addEventListener('input', debounce(loadLogs, 300));
    els.logSuccessFilter.addEventListener('change', loadLogs);
    els.logTake.addEventListener('change', loadLogs);
    els.refreshLogsBtn.addEventListener('click', loadLogs);
    els.logAutoRefresh.addEventListener('change', () => {
      clearInterval(logAutoTimer);
      if (els.logAutoRefresh.checked) logAutoTimer = setInterval(loadLogs, 5000);
    });
  }

  function debounce(fn, ms) { let t; return (...args) => { clearTimeout(t); t = setTimeout(() => fn(...args), ms); }; }

  async function init() {
    bind();
    renderCreateDeviceFields();
    renderCreateMotionFields();
    renderLogHead('api');
    setupSignalR();
    await Promise.allSettled([loadSnapshot(), loadShow(), loadLogs()]);
    setInterval(pollSnapshot, 5000);
  }

  document.addEventListener('DOMContentLoaded', init);
})();
