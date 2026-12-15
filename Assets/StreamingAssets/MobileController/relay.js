'use strict';

class DibRelay {
  constructor(room, secret) {
    this.room = room;
    this.pending = new Map();
    this.keys = secret ? this.derive(secret) : null;
    this.sending = Promise.resolve();
  }

  static async joinCode(code, name) {
    const response = await fetch('/_mobile-relay/code', {
      method: 'POST', mode: 'same-origin', cache: 'no-store',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ code }), signal: AbortSignal.timeout(6000)
    });
    if (!response.ok) throw new Error('Cannot contact the game directory');
    const location = await response.json();
    if (location.status !== 'found') return location;
    const pair = await crypto.subtle.generateKey(
      { name: 'RSA-OAEP', modulusLength: 2048, publicExponent: new Uint8Array([1, 0, 1]), hash: 'SHA-1' },
      false, ['encrypt', 'decrypt']);
    const publicKey = await crypto.subtle.exportKey('jwk', pair.publicKey);
    const base64 = text => btoa(String.fromCharCode(...Uint8Array.from(
      atob(text.replace(/-/g, '+').replace(/_/g, '/') + '='.repeat((4 - text.length % 4) % 4)), c => c.charCodeAt(0))));
    const transport = new DibRelay(location.room, null);
    try {
      const socket = await transport.connect();
      const result = await new Promise((resolve, reject) => {
        const timer = setTimeout(() => { transport.bootstrap = null; reject(new Error('The game did not respond')); }, 7000);
        transport.bootstrap = async bytes => {
          try {
            const value = await crypto.subtle.decrypt('RSA-OAEP', pair.privateKey, bytes);
            clearTimeout(timer);
            transport.bootstrap = null;
            resolve(JSON.parse(new TextDecoder().decode(value)));
          } catch {}
        };
        const json = new TextEncoder().encode(JSON.stringify({
          code, name, modulus: base64(publicKey.n), exponent: base64(publicKey.e)
        }));
        const packet = new Uint8Array(json.length + 1);
        packet.set(json, 1);
        socket.send(packet);
      });
      if (result.status !== 'pending') { transport.close(); return result; }
      transport.keys = transport.derive(result.secret);
      save('dib-room', location.room);
      save('dib-relay', result.secret);
      return { ...result, transport };
    } catch (error) {
      transport.close();
      throw error;
    }
  }

  async derive(secret) {
    const bytes = Uint8Array.from(atob(secret.replace(/-/g, '+').replace(/_/g, '/') + '='), c => c.charCodeAt(0));
    const master = await crypto.subtle.importKey('raw', bytes, { name: 'HMAC', hash: 'SHA-256' }, false, ['sign']);
    const derive = label => crypto.subtle.sign('HMAC', master, new TextEncoder().encode('dib-relay/1/' + label));
    const enc = await crypto.subtle.importKey('raw', await derive('enc'), 'AES-CBC', false, ['encrypt', 'decrypt']);
    const mac = await crypto.subtle.importKey('raw', await derive('mac'), { name: 'HMAC', hash: 'SHA-256' }, false, ['sign', 'verify']);
    return { enc, mac };
  }

  connect() {
    if (this.socket?.readyState === WebSocket.OPEN) return Promise.resolve(this.socket);
    if (this.opening) return this.opening;
    const url = new URL('/_mobile-relay/phone/' + this.room, location.href);
    url.protocol = location.protocol === 'https:' ? 'wss:' : 'ws:';
    const ws = new WebSocket(url);
    this.socket = ws;
    this.lastReceive = performance.now();
    ws.binaryType = 'arraybuffer';
    this.opening = new Promise((resolve, reject) => {
      // Fail fast: iOS can delay the close event of a stuck socket for many seconds.
      const fail = () => {
        clearTimeout(timeout);
        if (this.socket === ws) this.socket = null;
        reject(new Error('Connection to the game closed'));
      };
      const timeout = setTimeout(() => { fail(); try { ws.close(); } catch {} }, 3500);
      ws.addEventListener('open', () => { clearTimeout(timeout); this.lastReceive = performance.now(); resolve(ws); }, { once: true });
      ws.addEventListener('error', fail, { once: true });
      ws.addEventListener('close', () => {
        fail();
        for (const request of [...this.pending.values()])
          if (request.ws === ws) request.reject(new Error('Connection to the game closed'));
      });
      ws.addEventListener('message', e => {
        if (this.socket === ws) this.lastReceive = performance.now();
        this.receive(e.data);
      });
    }).finally(() => { this.opening = null; });
    return this.opening;
  }

  // Close a socket that still looks open but no longer delivers replies (half-open after a Wi-Fi blip).
  drop(ws = this.socket) {
    if (!ws) return;
    if (this.socket === ws) this.socket = null;
    for (const request of [...this.pending.values()])
      if (request.ws === ws) request.reject(new Error('Connection to the game was reset'));
    try { ws.close(); } catch {}
  }

  close() {
    if (this.socket && this.socket.readyState < WebSocket.CLOSING) this.socket.close();
  }

  async receive(data) {
    if (!(data instanceof ArrayBuffer) || data.byteLength < 64 || data.byteLength > 4096) return;
    const bytes = new Uint8Array(data);
    if (this.bootstrap && bytes[0] === 0) {
      this.bootstrap(bytes.subarray(1));
      return;
    }
    const message = bytes.subarray(0, bytes.length - 32);
    const signed = new Uint8Array(message.length + 1);
    signed[0] = 2;
    signed.set(message, 1);
    try {
      const { enc, mac } = await this.keys;
      if (!await crypto.subtle.verify('HMAC', mac, bytes.subarray(message.length), signed)) return;
      const plain = await crypto.subtle.decrypt({ name: 'AES-CBC', iv: message.subarray(0, 16) }, enc, message.subarray(16));
      const reply = JSON.parse(new TextDecoder().decode(plain));
      this.pending.get(reply.id)?.resolve(reply);
    } catch {
      // Decryption failures do not carry valid controller data.
    }
  }

  async post(path, credential, body, timeout) {
    const current = this.socket;
    if (current?.readyState === WebSocket.OPEN && performance.now() - this.lastReceive > 1600 &&
        [...this.pending.values()].some(request => request.ws === current))
      this.drop(current);
    let connectTimer;
    const ws = await Promise.race([this.connect(), new Promise((_, reject) => {
      connectTimer = setTimeout(() => reject(new DOMException('The game did not respond', 'AbortError')), timeout);
    })]).finally(() => clearTimeout(connectTimer));
    const id = crypto.randomUUID();
    const plain = new TextEncoder().encode(JSON.stringify({ id, path, credential, body }));
    const reply = await new Promise((resolve, reject) => {
      const timer = setTimeout(() => {
        this.pending.delete(id);
        reject(new DOMException('The game did not respond', 'AbortError'));
      }, timeout);
      const finish = handler => value => {
        clearTimeout(timer);
        this.pending.delete(id);
        handler(value);
      };
      this.pending.set(id, { ws, resolve: finish(resolve), reject: finish(reject) });
      const send = async () => {
        if (!this.pending.has(id)) return;
        const { enc, mac } = await this.keys;
        const iv = crypto.getRandomValues(new Uint8Array(16));
        const ciphertext = new Uint8Array(await crypto.subtle.encrypt({ name: 'AES-CBC', iv }, enc, plain));
        const signed = new Uint8Array(1 + iv.length + ciphertext.length);
        signed[0] = 1;
        signed.set(iv, 1);
        signed.set(ciphertext, 17);
        const tag = new Uint8Array(await crypto.subtle.sign('HMAC', mac, signed));
        const packet = new Uint8Array(signed.length - 1 + tag.length);
        packet.set(signed.subarray(1));
        packet.set(tag, signed.length - 1);
        if (!this.pending.has(id)) return;
        if (ws.readyState !== WebSocket.OPEN || ws.bufferedAmount > 16384)
          throw new Error('Controller connection is congested');
        const envelope = new Uint8Array(packet.length + 1);
        envelope[0] = 1;
        envelope.set(packet, 1);
        ws.send(envelope);
      };
      this.sending = this.sending.catch(() => {}).then(send);
      this.sending.catch(error => this.pending.get(id)?.reject(error));
    });
    if (reply.status === 401) return { unauthorized: true };
    if (reply.status !== 200) throw new Error('Connection failed (' + reply.status + ')');
    return JSON.parse(reply.body);
  }
}
