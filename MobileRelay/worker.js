import { authorizeHost, enrollmentRoute } from './enrollment.js';
export { HostRegistry } from './enrollment.js';
const routes = {
  '/': 'text/html; charset=utf-8',
  '/controller.js': 'text/javascript; charset=utf-8',
  '/relay.js': 'text/javascript; charset=utf-8',
  '/styles.css': 'text/css; charset=utf-8',
  '/logo.png': 'image/png',
  '/Dangrek-Regular.ttf': 'font/ttf',
  '/Mitr-Medium.ttf': 'font/ttf'
};

export default {
  async fetch(request, env) {
    const url = new URL(request.url);
    const localHttp = url.protocol === 'http:' && ['localhost', '127.0.0.1', '[::1]'].includes(url.hostname);
    if (url.protocol !== 'https:' && !localHttp) {
      if (request.method !== 'GET') return new Response(null, { status: 403 });
      url.protocol = 'https:';
      return Response.redirect(url, 308);
    }
    const enrollment = /^\/_mobile-relay\/enroll\/(issue|claim|list|revoke)$/.exec(url.pathname);
    if (enrollment) return enrollmentRoute(request, env, enrollment[1]);
    if (url.pathname === '/_mobile-relay/register' || url.pathname === '/_mobile-relay/code') {
      const host = url.pathname.endsWith('/register');
      if (request.method !== 'POST' || Number(request.headers.get('Content-Length')) > 1024)
        return new Response(null, { status: 400 });
      if (!host && request.headers.get('Origin') !== url.origin)
        return new Response(null, { status: 403 });
      const text = await request.text();
      if (text.length > 1024) return new Response(null, { status: 400 });
      if (host) {
        let registration;
        try { registration = JSON.parse(text); } catch { return new Response(null, { status: 400 }); }
        if (!(await authorizeHost(request, env, registration.room, true))) return new Response(null, { status: 403 });
      }
      const headers = { 'Content-Type': 'application/json',
        'X-Directory-Operation': host ? 'register' : 'lookup' };
      if (!host) headers['X-Request-Address'] = request.headers.get('CF-Connecting-IP') || 'local';
      return env.DIRECTORY.get(env.DIRECTORY.idFromName('pairing-directory')).fetch(
        new Request('https://directory/', { method: 'POST', headers, body: text }));
    }
    const route = /^\/_mobile-relay\/(host|phone)\/([A-Za-z0-9_-]{32})$/.exec(url.pathname);
    if (route && request.method === 'GET' && request.headers.get('Upgrade')?.toLowerCase() === 'websocket') {
      const [, role, room] = route;
      const originAllowed = role === 'host'
        ? await authorizeHost(request, env, room)
        : request.headers.get('Origin') === url.origin;
      if (!originAllowed) return new Response(null, { status: 403 });
      return env.ROOMS.get(env.ROOMS.idFromName(room)).fetch(new Request(url, {
        headers: { Upgrade: 'websocket', 'X-Relay-Role': role }
      }));
    }

    if (request.method !== 'GET' || !Object.hasOwn(routes, url.pathname))
      return new Response(null, { status: 404 });

    const response = await env.ASSETS.fetch(request);
    if (!response.ok) return response;
    const headers = new Headers(response.headers);
    headers.set('Content-Type', routes[url.pathname]);
    headers.set('Cache-Control', 'no-store');
    headers.set('Referrer-Policy', 'no-referrer');
    headers.set('X-Content-Type-Options', 'nosniff');
    headers.set('Permissions-Policy', 'accelerometer=(self), gyroscope=(self), magnetometer=()');
    headers.set('Content-Security-Policy',
      "default-src 'none'; script-src 'self'; style-src 'self'; connect-src 'self' " + (localHttp ? "ws://" : "wss://") +
      url.host + "; img-src 'self'; font-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'");
    const page = new Response(response.body, { status: response.status, headers });
    if (url.pathname !== '/') return page;
    return new HTMLRewriter().on('head', { element(node) {
      node.append('<meta id="relay-cloud-marker" name="relay-cloud" content="1">', { html: true });
    } }).transform(page);
  }
};

export class ControllerRoom {
  constructor(state) {
    this.state = state;
    this.limits = new WeakMap();
    state.blockConcurrencyWhile(async () => { this.revoked = await state.storage.get('revoked') || false; });
  }

  allowsPacket(socket) {
    const now = Date.now();
    let rate = this.limits.get(socket);
    if (!rate || now - rate.started >= 1000) {
      rate = { started: now, count: 0 };
      this.limits.set(socket, rate);
    }
    return ++rate.count <= 90;
  }

  async fetch(request) {
    if (request.headers.get('X-Relay-Role') === 'revoke') {
      this.revoked = true;
      await this.state.storage.put('revoked', true);
      for (const socket of this.state.getWebSockets()) socket.close(1008, 'PC authorization revoked');
      return new Response(null, { status: 200 });
    }
    if (request.headers.get('X-Relay-Role') === 'status')
      return new Response(null, { status: this.state.getWebSockets('host').length ? 200 : 404 });
    const hosts = this.state.getWebSockets('host');
    const role = request.headers.get('X-Relay-Role');
    let tag;
    if (role === 'host') {
      if (this.revoked) return new Response(null, { status: 403 });
      if (hosts.length) return new Response(null, { status: 409 });
      tag = 'host';
    } else if (role === 'phone') {
      if (!hosts.length) return new Response(null, { status: 404 });
      tag = ['phone:1', 'phone:2', 'phone:3'].find(slot => !this.state.getWebSockets(slot).length);
      if (!tag) return new Response(null, { status: 429 });
    } else {
      return new Response(null, { status: 403 });
    }
    const pair = new WebSocketPair();
    const [client, server] = Object.values(pair);
    this.state.acceptWebSocket(server, [tag]);
    return new Response(null, { status: 101, webSocket: client });
  }

  webSocketMessage(socket, message) {
    if (this.revoked) return;
    const [tag] = this.state.getTags(socket);
    if (!(message instanceof ArrayBuffer) || message.byteLength < 64 || message.byteLength > 4097) {
      socket.close(1008, 'Invalid packet');
      return;
    }
    const bytes = new Uint8Array(message);
    if (tag === 'host') {
      if (bytes[0] < 1 || bytes[0] > 3 || bytes.length < 65) return;
      this.state.getWebSockets('phone:' + bytes[0])[0]?.send(bytes.slice(1));
    } else {
      if (message.byteLength > 4096 || !this.allowsPacket(socket)) return;
      const host = this.state.getWebSockets('host')[0];
      if (!host) { socket.close(1001, 'Game disconnected'); return; }
      const envelope = new Uint8Array(bytes.length + 1);
      envelope[0] = Number(tag.at(-1));
      envelope.set(bytes, 1);
      host.send(envelope);
    }
  }

  webSocketClose(socket) {
    socket.close(1000, 'Connection closed');
    if (this.state.getTags(socket).includes('host'))
      for (const peer of this.state.getWebSockets())
        if (peer !== socket) peer.close(1001, 'Game disconnected');
  }

  webSocketError(socket) { this.webSocketClose(socket); }
}

export class PairingDirectory {
  constructor(state, env) {
    this.state = state;
    this.env = env;
  }

  async fetch(request) {
    let body;
    try { body = await request.json(); } catch { return this.reply('invalid', 400); }
    const now = Date.now();
    if (request.headers.get('X-Directory-Operation') === 'register') {
      if (!/^[A-Za-z0-9_-]{32}$/.test(body.room) ||
          !Number.isInteger(body.seconds) || body.seconds < 1 || body.seconds > 600)
        return this.reply('invalid', 400);
      const code = await this.state.storage.transaction(async transaction => {
        let value;
        for (let tries = 0; tries < 20; tries++) {
          const random = crypto.getRandomValues(new Uint32Array(1))[0];
          if (random >= 4294000000) continue;
          value = String(random % 1000000).padStart(6, '0');
          const previous = await transaction.get('code:' + value);
          if (!previous || previous.expires <= now) {
            await transaction.put('code:' + value, { room: body.room, expires: now + body.seconds * 1000 });
            return value;
          }
        }
        return null;
      });
      if (!code) return this.reply('busy', 503);
      await this.state.storage.setAlarm(now + 610000);
      return Response.json({ code }, { headers: { 'Cache-Control': 'no-store' } });
    }

    if (!/^[0-9]{6}$/.test(body.code)) return this.reply('invalid');
    const address = new TextEncoder().encode(request.headers.get('X-Request-Address') || 'local');
    const hash = new Uint8Array(await crypto.subtle.digest('SHA-256', address));
    const rateKey = 'rate:' + Array.from(hash, x => x.toString(16).padStart(2, '0')).join('');
    const allowed = await this.state.storage.transaction(async transaction => {
      let record = await transaction.get(rateKey);
      if (!record || record.expires <= now) record = { count: 0, expires: now + 60000 };
      record.count++;
      await transaction.put(rateKey, record);
      return record.count <= 8;
    });
    if (!allowed) return this.reply('slow');
    const record = await this.state.storage.get('code:' + body.code);
    if (!record || record.expires <= now) return this.reply('invalid');
    const room = this.env.ROOMS.get(this.env.ROOMS.idFromName(record.room));
    const status = await room.fetch(new Request('https://room/', { headers: { 'X-Relay-Role': 'status' } }));
    if (!status.ok) return this.reply('invalid');
    return Response.json({ status: 'found', room: record.room }, { headers: { 'Cache-Control': 'no-store' } });
  }

  reply(status, code = 200) {
    return Response.json({ status }, { status: code, headers: { 'Cache-Control': 'no-store' } });
  }

  async alarm() {
    const now = Date.now();
    const records = await this.state.storage.list();
    const expired = [];
    for (const [key, value] of records) if (value.expires <= now) expired.push(key);
    if (expired.length) await this.state.storage.delete(expired);
    if (records.size > expired.length) await this.state.storage.setAlarm(now + 610000);
  }
}
