// Owner authorizes Windows hosts; phones continue to use the existing pairing protocol.
const json = (body, status = 200) => Response.json(body, { status, headers: { 'Cache-Control': 'no-store' } });
const random = n => btoa(String.fromCharCode(...crypto.getRandomValues(new Uint8Array(n))))
  .replaceAll('+', '-').replaceAll('/', '_').replaceAll('=', '');
const hash = async value => Array.from(new Uint8Array(await crypto.subtle.digest('SHA-256',
  new TextEncoder().encode(value))), x => x.toString(16).padStart(2, '0')).join('');
export function sameSecret(a, b) {
  if (!a || !b || a.length !== b.length) return false;
  let d = 0;
  for (let i = 0; i < b.length; i++) d |= a.charCodeAt(i) ^ b.charCodeAt(i);
  return d === 0;
}
export function isOwner(request, env) {
  return typeof env.DIB_RELAY_HOST_SECRET === 'string' && env.DIB_RELAY_HOST_SECRET.length >= 32 &&
    sameSecret(request.headers.get('Authorization'), 'Bearer ' + env.DIB_RELAY_HOST_SECRET);
}
const registry = env => env.HOSTS.get(env.HOSTS.idFromName('authorized-hosts'));
export async function authorizeHost(request, env, room = null, existing = false) {
  if (isOwner(request, env)) return true;
  const response = await registry(env).fetch(new Request('https://hosts/authorize', {
    method: 'POST', headers: { Authorization: request.headers.get('Authorization') || '',
      'Content-Type': 'application/json' }, body: JSON.stringify({ room, existing })
  }));
  return response.ok;
}
export async function enrollmentRoute(request, env, operation) {
  if (request.method !== 'POST') return json({ status: 'invalid' }, 405);
  if (operation !== 'claim' && !isOwner(request, env)) return json({ status: 'owner_required' }, 403);
  const reader = request.body?.getReader();
  let bytes = 0, parts = [];
  if (reader) {
    for (;;) {
      const chunk = await reader.read();
      if (chunk.done) break;
      bytes += chunk.value.length;
      if (bytes > 1024) { await reader.cancel(); return json({ status: 'invalid' }, 413); }
      parts.push(chunk.value);
    }
  }
  const body = new Uint8Array(bytes);
  let offset = 0;
  for (const part of parts) { body.set(part, offset); offset += part.length; }
  return registry(env).fetch(new Request('https://hosts/' + operation, { method: 'POST',
    headers: { 'Content-Type': 'application/json', 'X-Request-Address': request.headers.get('CF-Connecting-IP') || 'local' }, body }));
}

export class HostRegistry {
  constructor(state, env) { this.state = state; this.env = env; }
  fetch(request) {
    // Low-frequency setup/authentication only. Serialize issuance, claims and revocations.
    return this.state.blockConcurrencyWhile(() => this.handle(request));
  }
  async handle(request) {
    const op = new URL(request.url).pathname;
    let body;
    try { body = await request.json(); } catch { return json({ status: 'invalid' }, 400); }
    if (!body || typeof body !== 'object' || Array.isArray(body)) return json({ status: 'invalid' }, 400);
    const now = Date.now();
    const devices = await this.state.storage.get('devices') || [];
    if (op === '/issue') {
      const grants = (await this.state.storage.get('grants') || []).filter(x => x.expires > now);
      if (devices.length >= 32 || grants.length >= 5) return json({ status: 'capacity' }, 409);
      const code = random(12), id = random(16);
      grants.push({ hash: await hash(code), id, expires: now + 300000 });
      await this.state.storage.put('grants', grants);
      await this.state.storage.setAlarm(now + 310000);
      return json({ status: 'issued', code, id, seconds: 300 });
    }
    if (op === '/list') return json({ status: 'ok', devices: devices.map(x => ({ id: x.id })) });
    if (op === '/revoke') {
      const index = devices.findIndex(x => x.id === body.id);
      if (index < 0) return json({ status: 'not_found' }, 404);
      const [device] = devices.splice(index, 1);
      await this.state.storage.put('devices', devices);
      for (const room of device.rooms || []) {
        await this.env.ROOMS.get(this.env.ROOMS.idFromName(room)).fetch(new Request('https://room/', {
          headers: { 'X-Relay-Role': 'revoke' }
        }));
      }
      return json({ status: 'revoked' });
    }
    if (op === '/claim') {
      if (!/^[A-Za-z0-9_-]{16}$/.test(body.code) || !/^dib1\.[A-Za-z0-9_-]{22}\.[A-Za-z0-9_-]{43}$/.test(body.credential))
        return json({ status: 'invalid' }, 400);
      const rateKey = 'rate:' + await hash(request.headers.get('X-Request-Address') || 'local');
      let rate = await this.state.storage.get(rateKey);
      if (!rate || rate.expires <= now) rate = { count: 0, expires: now + 60000 };
      rate.count++;
      await this.state.storage.put(rateKey, rate);
      await this.state.storage.setAlarm(now + 310000);
      if (rate.count > 8) return json({ status: 'slow' }, 429);
      const grants = (await this.state.storage.get('grants') || []).filter(x => x.expires > now);
      const codeHash = await hash(body.code);
      const index = grants.findIndex(x => sameSecret(x.hash, codeHash));
      if (index < 0 || devices.length >= 32) return json({ status: 'invalid_or_expired' }, 403);
      const id = body.credential.split('.')[1];
      if (devices.some(x => x.id === id)) return json({ status: 'invalid' }, 409);
      grants.splice(index, 1);
      devices.push({ id, hash: await hash(body.credential), rooms: [] });
      await this.state.storage.put({ grants, devices });
      return json({ status: 'enrolled', id });
    }
    if (op === '/authorize') {
      const token = (request.headers.get('Authorization') || '').replace(/^Bearer /, '');
      if (!/^dib1\.[A-Za-z0-9_-]{22}\.[A-Za-z0-9_-]{43}$/.test(token)) return json({ status: 'denied' }, 403);
      const device = devices.find(x => x.id === token.split('.')[1]);
      if (!device || !sameSecret(device.hash, await hash(token))) return json({ status: 'denied' }, 403);
      if (body.existing) return device.rooms?.includes(body.room) ? json({ status: 'authorized' }) : json({ status: 'denied' }, 403);
      if (body.room !== null) {
        if (!/^[A-Za-z0-9_-]{32}$/.test(body.room)) return json({ status: 'invalid' }, 400);
        const live = [];
        for (const room of device.rooms || []) {
          const result = await this.env.ROOMS.get(this.env.ROOMS.idFromName(room)).fetch(new Request('https://room/', {
            headers: { 'X-Relay-Role': 'status' }
          }));
          if (result.ok) live.push(room);
        }
        if (live.length >= 4) return json({ status: 'capacity' }, 429);
        device.rooms = [...new Set([...live, body.room])];
        await this.state.storage.put('devices', devices);
      }
      return json({ status: 'authorized' });
    }
    return json({ status: 'invalid' }, 404);
  }
  async alarm() {
    const now = Date.now();
    const grants = (await this.state.storage.get('grants') || []).filter(x => x.expires > now);
    await this.state.storage.put('grants', grants);
    const rates = await this.state.storage.list({ prefix: 'rate:' });
    const expired = [...rates].filter(([, value]) => value.expires <= now).map(([key]) => key);
    if (expired.length) await this.state.storage.delete(expired);
    if (grants.length || rates.size > expired.length) await this.state.storage.setAlarm(now + 310000);
  }
}
