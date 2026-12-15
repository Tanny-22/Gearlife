'use strict';

const el = (id) => document.getElementById(id);
const controls = el('controls');
const panel = el('panel');
const slider = el('gear-slider');
const wheel = el('wheel');
const detents = ['P', 'R', 'N', 'D'];
const levels = [360, 257, 153, 50];
const holds = new Map();
const actions = [];
const portrait = matchMedia('(orientation: portrait)');
const reducedMotion = matchMedia('(prefers-reduced-motion: reduce)');
const pairingFragment = new URLSearchParams(location.hash.slice(1));
const pairingToken = pairingFragment.get('pair');
const relayRoom = pairingFragment.get('room');
const relaySecret = pairingFragment.get('relay');
if (location.hash) history.replaceState(null, '', location.pathname);
const readSaved = (key, fallback = '') => {
  try { return sessionStorage.getItem(key) ?? fallback; } catch { return fallback; }
};
const save = (key, value) => {
  try { if (value === '') sessionStorage.removeItem(key); else sessionStorage.setItem(key, value); } catch {}
};

let session = pairingToken ? '' : readSaved('dib-key');
let relay = null;
const room = relayRoom || (!pairingToken && session ? readSaved('dib-room') : '');
const linkSecret = relaySecret || (!pairingToken && session ? readSaved('dib-relay') : '');
if (crypto.subtle && /^[a-zA-Z0-9_-]{32}$/.test(room) && /^[a-zA-Z0-9_-]{43}$/.test(linkSecret)) {
  relay = new DibRelay(room, linkSecret);
  save('dib-room', room);
  save('dib-relay', linkSecret);
}
let sequence = session ? Number(readSaved('dib-seq', 0)) + 64 : 0;
let vehicle = {};
let drag = null;
let steerPointer = null;
let targetAngle = 0;
let wheelAngle = 0;
let touchedAt = 0;
let connected = false;
let stopped = false;
let inputsInFlight = 0;
let lastInputSent = 0;
let latestStateAck = -1;
let lastReply = 0;
let rtt = 0;
 let sendTimer;
let polling;
let shortMessage;
let processingAction = false;

const numeric = (id) => Number(el(id).value);
const pressed = (name) => [...holds.values()].some((entry) => entry.name === name);
const CLASSIC = 0, MOTION = 1, HYBRID = 2;
let controlMode = CLASSIC;
let motionPermission = 'idle';
let sample = null;
let neutral = null;
let autoCenterPending = false;
let stableCenter = null;
let motionRequest = 0;
let motionSteer = 0;
let neutralUntil = 0;
let showingCode = false;
const readLocal = (key, fallback) => { try { return localStorage.getItem(key) ?? fallback; } catch { return fallback; } };
const writeLocal = (key, value) => { try { localStorage.setItem(key, value); } catch {} };
const signedAngle = (value) => ((Math.round(value) % 360) + 540) % 360 - 180;
// window.orientation: 90 = phone turned counter-clockwise, -90 = clockwise. Safari still provides it.
const deviceAngle = () => signedAngle(typeof window.orientation === 'number' ? window.orientation : (screen.orientation?.angle ?? 0));
const LOCK_TEXT = 'Landscape is locked. For Motion Steering, also turn on iPhone Portrait Orientation Lock in Control Center so Safari stops rotating. Tap Flip if the controls appear upside down.';
let landscapeLocked = readLocal('dib-landscape', '0') === '1';
let lockedAngle = Number(readLocal('dib-landscape-angle', '90')) === -90 ? -90 : 90;
let pageRotation = 0;
const landscapeReady = () => landscapeLocked || !portrait.matches;

function updateLandscapeLayout() {
  // Counter-rotate the page so it stays fixed to the phone in the landscape direction that was locked.
  pageRotation = landscapeLocked ? signedAngle(lockedAngle - deviceAngle()) : 0;
  if (pageRotation === -180) pageRotation = 180;
  const sideways = Math.abs(pageRotation) === 90;
  const width = sideways ? innerHeight : innerWidth;
  const height = sideways ? innerWidth : innerHeight;
  document.body.classList.toggle('landscape-locked', pageRotation !== 0);
  document.body.style.setProperty('--controller-rotate', pageRotation + 'deg');
  document.body.style.setProperty('--controller-width', width + 'px');
  document.body.style.setProperty('--controller-height', height + 'px');
  document.body.style.setProperty('--controller-vw', width / 100 + 'px');
  document.body.style.setProperty('--controller-vh', height / 100 + 'px');
  el('landscape-lock').setAttribute('aria-pressed', String(landscapeLocked));
  el('landscape-lock').textContent = landscapeLocked ? 'Unlock landscape' : 'Lock landscape';
  el('landscape-flip').hidden = !landscapeLocked;
}

function setLandscapeLock(value) {
  landscapeLocked = value;
  if (value && !portrait.matches && Math.abs(deviceAngle()) === 90) lockedAngle = deviceAngle();
  writeLocal('dib-landscape', value ? '1' : '0');
  writeLocal('dib-landscape-angle', String(lockedAngle));
  resetMotionCenter();
  autoCenterPending = motionMode();
  updateLandscapeLayout();
  el('landscape-status').textContent = value ? LOCK_TEXT : '';
  try {
    if (value) screen.orientation?.lock?.('landscape')?.catch?.(() => {});
    else screen.orientation?.unlock?.();
  } catch {}
  refreshButtons();
  pump();
}

el('landscape-lock').addEventListener('click', () => setLandscapeLock(!landscapeLocked));
el('landscape-flip').addEventListener('click', () => {
  lockedAngle = -lockedAngle;
  writeLocal('dib-landscape-angle', String(lockedAngle));
  stopTouches();
  updateLandscapeLayout();
  pump();
});
if (landscapeLocked) el('landscape-status').textContent = LOCK_TEXT;
window.addEventListener('resize', updateLandscapeLayout);
window.addEventListener('orientationchange', updateLandscapeLayout);
screen.orientation?.addEventListener?.('change', updateLandscapeLayout);
updateLandscapeLayout();
const motionMode = () => controlMode !== CLASSIC;
const freshMotion = () => sample && performance.now() - sample.at < 400;
const motionReady = () => motionPermission === 'granted' && freshMotion() && neutral !== null && sample.orientation === neutral.orientation;
const canUseController = () => connected && !panel.open && landscapeReady() && !document.hidden;
const canDrive = () => canUseController() && vehicle.driving && (!motionMode() || motionReady());
const clamp = (number, min, max) => Math.min(max, Math.max(min, number));

function vibrate() {
  if (el('vibration').checked && typeof navigator.vibrate === 'function') navigator.vibrate(15);
}

function applyGear(position) {
  const y = levels[position];
  el('knob').setAttribute('cy', y);
  el('gear-fill').setAttribute('y', y);
  el('gear-fill').setAttribute('height', levels[0] - y);
  slider.setAttribute('aria-valuenow', position);
  slider.setAttribute('aria-valuetext', ['Park', 'Reverse', 'Neutral', 'Drive'][position]);
}

function sizeKnob() {
  const rect = slider.getBoundingClientRect();
  if (!rect.width || !rect.height) return;
  const rotate = Math.abs(pageRotation) === 90;
  const scaleX = (rotate ? rect.height : rect.width) / 88;
  const scaleY = (rotate ? rect.width : rect.height) / 400;
  const radius = 20 * Math.min(scaleX, scaleY);
  el('knob').setAttribute('rx', radius / scaleX);
  el('knob').setAttribute('ry', radius / scaleY);
}
new ResizeObserver(sizeKnob).observe(slider);

function acceptedGear() {
  return Math.max(0, detents.indexOf(vehicle.selector));
}

function refreshButtons() {
  controls.toggleAttribute('inert', !canUseController());
  const hybrid = controlMode === HYBRID;
  controls.dataset.mode = String(controlMode);
  controls.querySelector('.shift').hidden = hybrid;
  controls.querySelector('.keys').hidden = hybrid;
  controls.querySelector('.shift').toggleAttribute('inert', !canDrive());
  controls.querySelector('.keys').toggleAttribute('inert', !canDrive());
  wheel.hidden = motionMode();
  el('motion-status').hidden = !motionMode();
  slider.setAttribute('aria-disabled', String(!vehicle.automatic || !canDrive()));
  el('speed').textContent = connected && Number.isFinite(vehicle.speed) ? Math.round(vehicle.speed) : '—';
  el('gear').textContent = connected ? (vehicle.gear || '—') : '—';
  const signal = vehicle.signal;
  const status = { parking: vehicle.parkingBrake, engine: vehicle.engine, lights: vehicle.headlights,
    left: signal === 'left' || signal === 'hazard', right: signal === 'right' || signal === 'hazard',
    hazard: signal === 'hazard', wipers: vehicle.wipers };
  for (const node of controls.querySelectorAll('[data-action]')) {
    const action = node.dataset.action;
    if (action in status) {
      node.classList.toggle('engaged', connected && Boolean(status[action]));
      node.setAttribute('aria-pressed', String(connected && Boolean(status[action])));
    }
    node.disabled = action === 'wipers' && !vehicle.wiperAvailable;
  }
  controls.querySelector('[data-hold=horn]').disabled = !vehicle.hornAvailable;
  if (!drag) applyGear(acceptedGear());
}

function connection(label, state) {
  el('connection').textContent = label;
  el('settings-open').dataset.state = state;
}

function notice(text) {
  clearTimeout(shortMessage);
  el('feedback').textContent = text;
  if (text) shortMessage = setTimeout(() => { el('feedback').textContent = ''; }, 2600);
}

function stopTouches(immediate = true) {
  for (const [id, entry] of holds) {
    if (entry.node.hasPointerCapture(id)) entry.node.releasePointerCapture(id);
    entry.node.classList.remove('held');
  }
  holds.clear();
  if (drag && slider.hasPointerCapture(drag.id)) slider.releasePointerCapture(drag.id);
  drag = null;
  if (steerPointer && wheel.hasPointerCapture(steerPointer.id)) wheel.releasePointerCapture(steerPointer.id);
  steerPointer = null;
  targetAngle = 0;
  if (immediate) wheelAngle = 0;
  actions.length = 0;
  applyGear(acceptedGear());
}

for (const node of controls.querySelectorAll('[data-hold]')) {
  node.addEventListener('pointerdown', (event) => {
    if (!canDrive() || node.disabled || pressed(node.dataset.hold)) return;
    event.preventDefault();
    node.setPointerCapture(event.pointerId);
    holds.set(event.pointerId, { node, name: node.dataset.hold });
    node.classList.add('held');
    vibrate();
    pump();
  });
  const release = (event) => {
    if (holds.get(event.pointerId)?.node !== node) return;
    holds.delete(event.pointerId);
    node.classList.remove('held');
    pump();
  };
  for (const eventName of ['pointerup', 'pointercancel', 'lostpointercapture']) node.addEventListener(eventName, release);
}
for (const node of controls.querySelectorAll('[data-action]')) {
  const activate = () => {
    if (!canDrive() || node.disabled || actions.length >= 8) return;
    actions.push(node.dataset.action);
    vibrate();
    pump();
  };
  node.addEventListener('pointerdown', (event) => {
    if (event.pointerType === 'mouse' && event.button !== 0) return;
    event.preventDefault();
    activate();
  });
  node.addEventListener('click', (event) => {
    event.preventDefault();
    if (event.detail === 0) activate();
  });
}

function gearAt(event) {
  const rect = slider.getBoundingClientRect();
  const progress = pageRotation === 90 ? (rect.right - event.clientX) / rect.width
    : pageRotation === -90 ? (event.clientX - rect.left) / rect.width
    : pageRotation === 180 ? (rect.bottom - event.clientY) / rect.height
    : (event.clientY - rect.top) / rect.height;
  const y = progress * 400;
  return levels.reduce((best, current, index) => Math.abs(current - y) < Math.abs(levels[best] - y) ? index : best, 0);
}
slider.addEventListener('pointerdown', (event) => {
  if (!canDrive() || drag) return;
  if (!vehicle.automatic) { notice('Automatic gear selection is unavailable for this vehicle.'); return; }
  drag = { id: event.pointerId, position: gearAt(event) };
  slider.setPointerCapture(event.pointerId);
  applyGear(drag.position);
});
slider.addEventListener('pointermove', (event) => {
  if (drag?.id !== event.pointerId) return;
  drag.position = gearAt(event);
  applyGear(drag.position);
});
function releaseGear(event, commit) {
  if (drag?.id !== event.pointerId) return;
  const position = drag.position;
  drag = null;
  applyGear(acceptedGear());
  if (commit && position !== acceptedGear() && actions.length < 8 && !processingAction) {
    actions.push(detents[position]);
    vibrate();
    pump();
  }
}
slider.addEventListener('pointerup', (event) => releaseGear(event, true));
slider.addEventListener('pointercancel', (event) => releaseGear(event, false));
slider.addEventListener('lostpointercapture', (event) => releaseGear(event, false));
slider.addEventListener('keydown', (event) => {
  if (!canDrive() || !vehicle.automatic || !['ArrowUp','ArrowDown'].includes(event.key)) return;
  event.preventDefault();
  const target = clamp(acceptedGear() + (event.key === 'ArrowUp' ? 1 : -1), 0, 3);
  if (target !== acceptedGear() && !processingAction && actions.length < 8) { actions.push(detents[target]); pump(); }
});

function pointerAngle(event) {
  const inverse = wheel.getScreenCTM()?.inverse();
  const point = wheel.createSVGPoint();
  point.x = event.clientX;
  point.y = event.clientY;
  const location = inverse ? point.matrixTransform(inverse) : point;
  const x = location.x - 180;
  const y = location.y - 190;
  return Math.hypot(x, y) < 24 ? null : Math.atan2(x, -y) * 180 / Math.PI;
}
wheel.addEventListener('pointerdown', (event) => {
  if (!canDrive() || steerPointer) return;
  steerPointer = { id: event.pointerId, last: pointerAngle(event) };
  targetAngle = wheelAngle;
  wheel.setPointerCapture(event.pointerId);
});
wheel.addEventListener('pointermove', (event) => {
  if (steerPointer?.id !== event.pointerId) return;
  const angle = pointerAngle(event);
  if (angle != null && steerPointer.last != null) {
    const delta = (angle - steerPointer.last + 540) % 360 - 180;
    targetAngle = clamp(targetAngle + delta * numeric('sensitivity'), -numeric('angle'), numeric('angle'));
  }
  steerPointer.last = angle;
});
function releaseWheel(event) {
  if (steerPointer?.id !== event.pointerId) return;
  steerPointer = null;
  targetAngle = 0;
}
for (const eventName of ['pointerup', 'pointercancel', 'lostpointercapture']) wheel.addEventListener(eventName, releaseWheel);

function wrapAngle(angle) {
  return ((angle + 540) % 360) - 180;
}

function motionSample(event) {
  if (!motionMode() || motionPermission !== 'granted' || !landscapeReady() || document.hidden ||
      !Number.isFinite(event.beta) || !Number.isFinite(event.gamma)) return;
  const beta = event.beta * Math.PI / 180;
  const gamma = event.gamma * Math.PI / 180;
  const x = Math.sin(gamma) * Math.cos(beta);
  const y = Math.sin(beta);
  if (Math.hypot(x, y) < .25) {
    stableCenter = null;
    return;
  }
  const orientation = landscapeLocked ? 'locked' : (screen.orientation?.angle ?? window.orientation ?? 0);
  if (neutral && orientation !== neutral.orientation) resetMotionCenter();
  sample = { angle: Math.atan2(x, y) * 180 / Math.PI, at: performance.now(), orientation };
  if (!autoCenterPending || panel.open || !connected || neutral) return;
  if (!stableCenter || stableCenter.orientation !== orientation || sample.at - stableCenter.last > 250 ||
      Math.abs(wrapAngle(sample.angle - stableCenter.angle)) > 4) {
    stableCenter = { angle: sample.angle, orientation, since: sample.at, last: sample.at, readings: 1 };
    return;
  }
  stableCenter.last = sample.at;
  stableCenter.readings++;
  if (sample.at - stableCenter.since >= 320 && stableCenter.readings >= 3) calibrateMotion();
}

function calibrateMotion() {
  if (!freshMotion() || motionPermission !== 'granted' || !landscapeReady()) return;
  neutral = sample;
  autoCenterPending = false;
  stableCenter = null;
  motionSteer = 0;
  neutralUntil = performance.now() + 170;
  refreshButtons();
  pump();
}

function resetMotionCenter() {
  stableCenter = null;
  neutral = null;
  sample = null;
  motionSteer = 0;
  stopTouches();
}

async function enableMotion() {
  if (!window.isSecureContext || typeof window.DeviceOrientationEvent !== 'function' ||
      motionPermission === 'granted' || motionPermission === 'requesting') return;
  const request = window.DeviceOrientationEvent.requestPermission;
  const id = ++motionRequest;
  motionPermission = 'requesting';
  try {
    const result = typeof request === 'function' ? await request.call(window.DeviceOrientationEvent) : 'granted';
    if (motionRequest === id) motionPermission = result === 'granted' ? 'granted' : 'denied';
  } catch {
    if (motionRequest === id) motionPermission = 'denied';
  }
}

function renderMotion(delta) {
  if (!motionMode()) return;
  const secure = window.isSecureContext && typeof window.DeviceOrientationEvent === 'function';
  const fresh = freshMotion();
  const ready = motionReady();
  const degrees = ready ? wrapAngle(sample.angle - neutral.angle) : 0;
  const target = ready ? clamp(degrees * numeric('sensitivity') / 48, -1, 1) : 0;
  motionSteer = ready ? motionSteer + (target - motionSteer) * (1 - Math.exp(-numeric('smooth') * delta)) : 0;
  el('motion-angle').textContent = Math.round(degrees) + '°';
  el('steering-meter').value = el('invert').checked ? -motionSteer : motionSteer;
  el('enable-motion').hidden = !secure || motionPermission === 'granted' || motionPermission === 'requesting';
  el('calibrate-motion').hidden = !secure || autoCenterPending;
  el('calibrate-motion').disabled = !fresh || motionPermission !== 'granted';
  el('choose-classic').hidden = ready;
  const message = !window.isSecureContext ? 'Motion steering needs the game’s trusted HTTPS URL.'
    : !secure ? 'This browser does not expose orientation sensors.'
    : motionPermission === 'denied' ? 'Permission was denied. Enable it or use Classic Touch.'
    : motionPermission === 'requesting' ? 'Allow motion access in the Safari prompt.'
    : motionPermission !== 'granted' ? 'Enable motion sensors to start.'
    : !fresh ? 'Waiting for sensor data. Hold the phone upright in landscape.'
    : !ready ? (autoCenterPending ? 'Hold the phone still in your straight-ahead position.' : 'Hold the phone at center and tap Calibrate.')
    : (controlMode === HYBRID ? 'Calibrated · Use the PC keyboard for pedals and controls.' : 'Calibrated');
  if (el('sensor-status').textContent !== message) {
    el('sensor-status').textContent = message;
    if (!ready) stopTouches();
    refreshButtons();
  }
}

function setControlMode(mode) {
  if (![CLASSIC, MOTION, HYBRID].includes(mode)) return;
  if (controlMode !== mode) {
    resetMotionCenter();
    autoCenterPending = false;
    if (motionPermission === 'requesting') {
      motionRequest++;
      motionPermission = 'idle';
    }
  }
  controlMode = mode;
  neutralUntil = performance.now() + 170;
  try { localStorage.setItem('dib-mode', String(mode)); } catch {}
  for (const button of el('mode-choices').querySelectorAll('[data-control-mode]'))
    button.setAttribute('aria-pressed', String(Number(button.dataset.controlMode) === mode));
  for (const item of panel.querySelectorAll('[data-classic-setting]'))
    item.hidden = motionMode() || (item.id === 'vibration-option' && typeof navigator.vibrate !== 'function');
  refreshButtons();
}

function preferredMode() {
  try { return Number(localStorage.getItem('dib-mode')) || CLASSIC; } catch { return CLASSIC; }
}

function animate(now) {
  const dt = Math.min(.07, (now - (touchedAt || now)) / 1000);
  touchedAt = now;
  const coefficient = steerPointer ? numeric('smooth') : numeric('center');
  wheelAngle += (targetAngle - wheelAngle) * (1 - Math.exp(-coefficient * dt));
  if (!steerPointer && Math.abs(wheelAngle) < .15) wheelAngle = 0;
  const shown = reducedMotion.matches && !steerPointer ? 0 : wheelAngle;
  el('wheel-rotor').setAttribute('transform', 'rotate(' + shown + ' 180 190)');
  renderMotion(dt);
  requestAnimationFrame(animate);
}
requestAnimationFrame(animate);

function buildFrame(suspend = false) {
  const ready = canDrive() && !suspend;
  const active = ready && performance.now() >= neutralUntil;
  const full = active && controlMode !== HYBRID;
  let steer = motionMode() ? motionSteer : clamp(wheelAngle / numeric('angle'), -1, 1);
  const deadzone = numeric('deadzone');
  steer = Math.sign(steer) * Math.max(0, Math.abs(steer) - deadzone) / (1 - deadzone);
  if (el('invert').checked) steer *= -1;
  const action = full && !processingAction ? (actions.shift() ?? '') : '';
  if (action) processingAction = true;
  const seq = ++sequence;
  if (seq % 16 === 0) save('dib-seq', seq);
  const blocked = panel.open || !landscapeReady() || (motionMode() && !motionReady());
  return { v: 1, seq, rtt: Math.round(rtt), action, suspended: suspend, blocked, controlMode,
    steer: active ? steer : 0, gas: full && pressed('gas') ? 1 : 0, brake: full && pressed('brake') ? 1 : 0,
    mirror: full ? Number(pressed('mr')) - Number(pressed('ml')) : 0, dashboard: full && pressed('dashboard'),
    horn: full && pressed('horn') };
}

async function post(path, key, body = '', timeout = 4200, keepalive = false) {
  if (relay) return relay.post(path, key, body, timeout);
  const cancel = new AbortController();
  const clock = setTimeout(() => cancel.abort(), timeout);
  try {
    const response = await fetch(path, { method: 'POST', mode: 'same-origin', cache: 'no-store', referrerPolicy: 'same-origin',
      headers: { Authorization: 'Bearer ' + key, 'Content-Type': 'text/plain', 'X-DIB-Controller': '1' },
      body, signal: cancel.signal, keepalive });
    if (response.status === 401) return { unauthorized: true };
    if (!response.ok) throw new Error('Connection failed (' + response.status + ')');
    return await response.json();
  } finally { clearTimeout(clock); }
}

function consume(state, started) {
  if (state.unauthorized) { clearSession('Pairing expired. Scan a new QR code from PC Settings.'); return; }
  if (state.v !== 1 || !Number.isInteger(state.ack) || state.ack < latestStateAck) return;
  latestStateAck = state.ack;
  lastReply = performance.now();
  const measurement = Math.max(0, Math.min(1500, lastReply - started));
  rtt = rtt ? rtt * .75 + measurement * .25 : measurement;
  connected = state.connection === 'connected';
  if (vehicle.driving && !state.driving) stopTouches();
  const feedback = state.feedback;
  if (feedback && feedback !== vehicle.feedback) notice(feedback);
  processingAction = false;
  vehicle = state;
  connection(connected ? 'CONNECTED' : 'CONNECTING', connected ? 'connected' : 'pending');
  refreshButtons();
}

function pump() {
  const start = performance.now();
  const limit = relay ? 6 : 1;
  if (!session || stopped || inputsInFlight >= limit || document.hidden || start - lastInputSent < 24) return;
  const activeSession = session;
  lastInputSent = start;
  inputsInFlight++;
  post('/input', activeSession, JSON.stringify(buildFrame()), 1000)
    .then((state) => { if (!stopped && !document.hidden && session === activeSession) consume(state, start); })
    .catch(() => {
      if (!stopped && !document.hidden && session === activeSession && performance.now() - lastReply >= 1000)
        lostConnection();
    })
    .finally(() => { inputsInFlight--; });
}

function suspendInput() {
  stopTouches();
  if (!session || stopped) return;
  post('/input', session, JSON.stringify(buildFrame(true)), 750, true).catch(() => {});
}

function lostConnection() {
  if (connected) {
    stopTouches();
    motionSteer = 0;
    neutralUntil = performance.now() + 170;
  }
  connected = false;
  processingAction = false;
  connection('RECONNECTING', 'pending');
  refreshButtons();
}

function startCommunicating(key) {
  session = key;
  stopped = false;
  save('dib-key', key);
  save('dib-seq', sequence);
  latestStateAck = -1;
  lastInputSent = 0;
  lastReply = performance.now();
  setControlMode(preferredMode());
  viewPanel('Choose a control mode', 'Tap a mode to start.', false, true);
  el('settings-controls').hidden = true;
  el('close-panel').hidden = true;
  connection('CONNECTING', 'pending');
   clearInterval(sendTimer);
  sendTimer = setInterval(() => {
    if (connected && performance.now() - lastReply > 1000) lostConnection();
    pump();
  }, 34);
}

function clearSession(message, closeRelay = true) {
  if (closeRelay) relay?.close();
  relay = null;
  stopped = true;
  stopTouches();
  clearInterval(sendTimer);
  clearTimeout(polling);
   session = '';
  save('dib-key', '');
  save('dib-seq', '');
  save('dib-room', '');
  save('dib-relay', '');
  connected = false;
  vehicle = {};
  connection('DISCONNECTED', 'off');
  refreshButtons();
  showPairing(message, false);
}

function viewPanel(title, message, showPair, settings, showCode = false) {
  el('code-entry').hidden = !showCode;
  el('connect-code').hidden = !showCode;
  el('show-code').hidden = true;
  el('panel-title').textContent = title;
  el('panel-message').textContent = message;
  el('pair').hidden = !showPair;
  el('mode-choices').hidden = !settings;
  el('settings-controls').hidden = !settings;
  el('disconnect').hidden = !settings;
  el('close-panel').hidden = !settings;
  if (!panel.open) panel.showModal();
  refreshButtons();
}

function pairingError(stage, error) {
  const detail = error.name === 'AbortError' ? 'timed out'
    : error instanceof TypeError ? 'network request failed' : error.message;
  return stage + ': ' + detail + '.';
}

async function waitApproval(key, failures = 0) {
  try {
    const status = await post('/approval', key);
    if (status.status === 'approved') { startCommunicating(status.key); return; }
    if (status.status === 'pending') { polling = setTimeout(() => waitApproval(key), 480); return; }
    clearSession(status.status === 'rejected' ? 'PC declined the request. You can try again.'
      : 'Approval expired or pairing was cancelled. Get the current code or QR from the PC.');
  } catch (error) {
    if ((error.name === 'AbortError' || error instanceof TypeError) && failures < 2) {
      polling = setTimeout(() => waitApproval(key, failures + 1), 700);
      return;
    }
    clearSession(pairingError('Could not check PC approval', error) + ' Generate a fresh QR code and try again.');
  }
}

function showPairing(message, showQr = Boolean(pairingToken)) {
  viewPanel('Pair your phone', message, showQr, false, showingCode);
  el('show-code').hidden = showingCode || Boolean(relay);
}

el('show-code').addEventListener('click', () => {
  showingCode = true;
  showPairing('Enter the six-digit code shown in the game.', false);
  el('pairing-code').focus();
});

async function requestPairing(path, credential) {
  viewPanel('Pairing', 'Sending a request to the game…', false, false);
  connection('PAIRING', 'pending');
  try {
    const name = /iPhone|iPad|Android/i.exec(navigator.userAgent)?.[0] ?? 'Mobile browser';
    const useDirectory = path === '/join-code' && el('relay-cloud-marker') !== null;
    const reply = useDirectory ? await DibRelay.joinCode(credential, name) : await post(path, credential, name);
    if (reply.transport) relay = reply.transport;
    if (reply.status === 'pending') {
      el('pairing-code').value = '';
      viewPanel('Waiting for PC approval', 'Select Approve Device in the game’s Mobile Controller settings.', false, false);
      await waitApproval(reply.key);
      return;
    }
    const messages = {
      invalid: 'That code is incorrect. Check the six digits on the PC and try again.',
      expired: 'This pairing has expired. Generate a new code or QR on the PC.',
      slow: 'Wait a moment before you try again.',
      locked: 'Too many attempts. Generate a new code on the PC.',
      busy: 'A controller is already connected or waiting for approval.'
    };
    connection('DISCONNECTED', 'off');
    showPairing(messages[reply.status] ?? 'Pairing was refused. Check the current code or QR on the PC.',
      Boolean(pairingToken) && !(path === '/join' && reply.status === 'expired'));
  } catch (error) {
    connection('DISCONNECTED', 'off');
    showPairing(pairingError('Pairing request failed', error) + ' Check that pairing is running on the PC and try again.');
  }
}

el('pair').addEventListener('click', () => requestPairing('/join', pairingToken));
el('pairing-code').addEventListener('input', (event) => {
  event.target.value = event.target.value.replace(/[^0-9]/g, '').slice(0, 6);
});
el('panel-form').addEventListener('submit', (event) => {
  event.preventDefault();
  if (el('connect-code').hidden) return;
  const code = el('pairing-code').value;
  if (!/^[0-9]{6}$/.test(code)) {
    showPairing('Enter the six digits shown in the game’s Mobile Controller settings.');
    return;
  }
  requestPairing('/join-code', code);
});
el('settings-open').addEventListener('click', () => {
  if (!session) {
    showPairing('Scan the QR code or enter the code shown in the game.');
    return;
  }
  stopTouches();
  pump();
  viewPanel('Controller settings', 'Driving controls are released while settings are open.', false, true);
});
el('close-panel').addEventListener('click', () => panel.close());
for (const button of el('mode-choices').querySelectorAll('[data-control-mode]')) {
  button.addEventListener('click', () => {
    setControlMode(Number(button.dataset.controlMode));
    if (motionMode()) {
      autoCenterPending = neutral === null;
      stableCenter = null;
      enableMotion();
    }
    panel.close();
  });
}
el('enable-motion').addEventListener('click', () => {
  autoCenterPending = neutral === null;
  stableCenter = null;
  enableMotion();
});
el('calibrate-motion').addEventListener('click', calibrateMotion);
el('choose-classic').addEventListener('click', () => setControlMode(CLASSIC));
el('restore-steering').addEventListener('click', () => {
  for (const id of ['sensitivity', 'angle', 'deadzone', 'center', 'smooth']) el(id).value = el(id).defaultValue;
  el('invert').checked = el('invert').defaultChecked;
  if (motionMode()) {
    resetMotionCenter();
    autoCenterPending = true;
  }
});
window.addEventListener('deviceorientation', motionSample);
el('disconnect').addEventListener('click', () => {
  const key = session;
  const transport = relay;
  suspendInput();
  const leave = key ? post('/leave', key, '', 900, true) : Promise.resolve();
  clearSession('Controller disconnected. Scan a new QR code to connect.', false);
  leave.catch(() => {}).finally(() => transport?.close());
});
panel.addEventListener('cancel', (event) => {
  if (!session || el('close-panel').hidden) event.preventDefault();
});
panel.addEventListener('close', () => {
  neutralUntil = performance.now() + 170;
  motionSteer = 0;
  refreshButtons();
  pump();
});
document.addEventListener('contextmenu', (event) => { if (controls.contains(event.target)) event.preventDefault(); });
document.addEventListener('visibilitychange', () => {
  if (document.hidden) { suspendInput(); lostConnection(); }
  else { pump(); }
  refreshButtons();
});
window.addEventListener('pagehide', suspendInput);
const preventControlGesture = (event) => {
  if (!panel.open && connected && event.cancelable) event.preventDefault();
};
document.addEventListener('touchmove', preventControlGesture, { passive: false });
document.addEventListener('gesturestart', preventControlGesture, { passive: false });
document.addEventListener('gesturechange', preventControlGesture, { passive: false });
controls.addEventListener('touchstart', preventControlGesture, { passive: false });
controls.addEventListener('touchend', preventControlGesture, { passive: false });
portrait.addEventListener('change', () => {
  stopTouches();
  updateLandscapeLayout();
  if (!landscapeLocked) {
    resetMotionCenter();
    autoCenterPending = motionMode();
  }
  refreshButtons();
  pump();
});
el('vibration-option').hidden = typeof navigator.vibrate !== 'function';
if (relayRoom && !relay) {
  showPairing('This link needs a trusted HTTPS connection. Scan a fresh Internet QR.', false);
} else if (pairingToken) {
  requestPairing('/join', pairingToken);
} else if (session) {
  startCommunicating(session);
} else {
  showingCode = true;
  showPairing('Enter the six-digit pairing code displayed in Unity, then approve this phone on the PC.', false);
}
refreshButtons();

