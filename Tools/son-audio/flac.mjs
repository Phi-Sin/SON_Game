// Ghi FLAC (nén không mất) bằng bộ dự đoán cố định + mã Rice: nhỏ hơn WAV một nửa mà Unity vẫn đọc thẳng.
import fs from 'node:fs'; import path from 'node:path'; import { createHash } from 'node:crypto';
const crc8t = new Uint8Array(256), crc16t = new Uint16Array(256);
for (let i = 0; i < 256; i++) { let a = i, b = i << 8; for (let k = 0; k < 8; k++) { a = a & 128 ? (a << 1) ^ 7 : a << 1; b = b & 32768 ? (b << 1) ^ 0x8005 : b << 1; } crc8t[i] = a; crc16t[i] = b; }
class Bits {
  constructor(n) { this.b = new Uint8Array(n); this.p = 0; this.a = 0; this.k = 0; }
  put(v, n) { while (n > 0) { const t = Math.min(8 - this.k, n); this.a = (this.a << t) | (Math.floor(v / 2 ** (n - t)) & ((1 << t) - 1)); this.k += t; n -= t; if (this.k === 8) { this.b[this.p++] = this.a & 255; this.a = 0; this.k = 0; } } }
  zeros(n) { while (n >= 24) { this.put(0, 24); n -= 24; } if (n) this.put(0, n); }
  align() { if (this.k) this.put(0, 8 - this.k); }
}
const BS = 4096, mask = (v, n) => (v < 0 ? v + 2 ** n : v);
function diff(x, n, ord) { const e = new Int32Array(n); for (let i = ord; i < n; i++) e[i] = ord === 0 ? x[i] : ord === 1 ? x[i] - x[i - 1] : ord === 2 ? x[i] - 2 * x[i - 1] + x[i - 2] : ord === 3 ? x[i] - 3 * x[i - 1] + 3 * x[i - 2] - x[i - 3] : x[i] - 4 * x[i - 1] + 6 * x[i - 2] - 4 * x[i - 3] + x[i - 4]; return e; }
/** chọn bậc dự đoán, chia đoạn và tham số Rice rẻ nhất; trả về {bits, ghi} */
function sub(x, n, bps) {
  let first = true; for (let i = 1; i < n; i++) if (x[i] !== x[0]) { first = false; break; }
  if (first) return { bits: 8 + bps, write: (o) => { o.put(0, 8); o.put(mask(x[0], bps), bps); } };
  let best = null;
  for (let ord = 0; ord <= Math.min(4, n - 1); ord++) {
    const e = diff(x, n, ord), u = new Uint32Array(n); for (let i = ord; i < n; i++) u[i] = e[i] >= 0 ? e[i] * 2 : -e[i] * 2 - 1;
    for (const po of n === BS ? [0, 3, 5] : [0]) {
      const m = n >> po, ks = []; let bits = 8 + ord * bps + 6;
      for (let p = 0; p < 1 << po; p++) { const s = p ? p * m : ord, t = (p + 1) * m; let sum = 0; for (let i = s; i < t; i++) sum += u[i]; let k = Math.max(0, Math.min(14, Math.floor(Math.log2(Math.max(1, sum / (t - s)) * 0.7 + 0.3)))); let bk = k, bc = Infinity; for (let q = Math.max(0, k - 1); q <= Math.min(14, k + 1); q++) { let c = 4 + (t - s) * (q + 1); const d = 2 ** q; for (let i = s; i < t; i++) c += Math.floor(u[i] / d); if (c < bc) { bc = c; bk = q; } } ks.push(bk); bits += bc; }
      if (!best || bits < best.bits) best = { bits, ord, u, po, ks, m };
    }
  }
  if (best.bits > 8 + n * bps) return { bits: 8 + n * bps, write: (o) => { o.put(2, 8); for (let i = 0; i < n; i++) o.put(mask(x[i], bps), bps); } };
  const b = best; return { bits: b.bits, write: (o) => { o.put((8 + b.ord) << 1, 8); for (let i = 0; i < b.ord; i++) o.put(mask(x[i], bps), bps); o.put(0, 2); o.put(b.po, 4); b.ks.forEach((k, p) => { o.put(k, 4); for (let i = p ? p * b.m : b.ord; i < (p + 1) * b.m; i++) { const q = Math.floor(b.u[i] / 2 ** k); o.zeros(q); o.put(1, 1); if (k) o.put(b.u[i] % 2 ** k, k); } }); } };
}
export function encodeFlac(chs, sr) {
  const N = chs[0].length, C = chs.length, pcm = chs.map((c) => { const o = new Int32Array(N); for (let i = 0; i < N; i++) o[i] = Math.max(-32768, Math.min(32767, Math.round(c[i] * 32767))); return o; });
  const raw = Buffer.alloc(N * C * 2); for (let i = 0, p = 0; i < N; i++) for (let c = 0; c < C; c++, p += 2) raw.writeInt16LE(pcm[c][i], p);
  const o = new Bits(N * C * 3 + 65536); for (const ch of 'fLaC') o.put(ch.charCodeAt(0), 8);
  o.put(0x80, 8); o.put(34, 24); o.put(BS, 16); o.put(BS, 16); o.put(0, 24); o.put(0, 24); o.put(sr, 20); o.put(C - 1, 3); o.put(15, 5); o.put(0, 4); o.put(N, 32); for (const b of createHash('md5').update(raw).digest()) o.put(b, 8);
  for (let f = 0, at = 0; at < N; f++, at += BS) {
    const n = Math.min(BS, N - at), s = pcm.map((c) => c.subarray(at, at + n)), h = o.p; let subs, mode = C - 1;
    if (C === 2) {
      const M = new Int32Array(n), D = new Int32Array(n); for (let i = 0; i < n; i++) { D[i] = s[0][i] - s[1][i]; M[i] = (s[0][i] + s[1][i]) >> 1; }
      const l = sub(s[0], n, 16), r = sub(s[1], n, 16), m = sub(M, n, 16), d = sub(D, n, 17), opt = [[l.bits + r.bits, 1, [l, r]], [l.bits + d.bits, 8, [l, d]], [d.bits + r.bits, 9, [d, r]], [m.bits + d.bits, 10, [m, d]]].sort((a, b) => a[0] - b[0])[0];
      mode = opt[1]; subs = opt[2];
    } else subs = [sub(s[0], n, 16)];
    o.put(0xfff8, 16); o.put(n === BS ? 12 : 7, 4); o.put(0, 4); o.put(mode, 4); o.put(4, 3); o.put(0, 1);
    if (f < 128) o.put(f, 8); else if (f < 2048) { o.put(0xc0 | f >> 6, 8); o.put(0x80 | f & 63, 8); } else { o.put(0xe0 | f >> 12, 8); o.put(0x80 | f >> 6 & 63, 8); o.put(0x80 | f & 63, 8); }
    if (n !== BS) o.put(n - 1, 16);
    let c8 = 0; for (let i = h; i < o.p; i++) c8 = crc8t[c8 ^ o.b[i]]; o.put(c8, 8);
    for (const w of subs) w.write(o); o.align();
    let c16 = 0; for (let i = h; i < o.p; i++) c16 = ((c16 << 8) & 0xffff) ^ crc16t[(c16 >> 8) ^ o.b[i]]; o.put(c16, 16);
  }
  return Buffer.from(o.b.buffer, 0, o.p);
}
export function writeFlac(file, chs, sr) {
  const b = encodeFlac(chs, sr); fs.mkdirSync(path.dirname(file), { recursive: true });
  if (fs.existsSync(file) && fs.readFileSync(file).equals(b)) return false;
  fs.writeFileSync(file, b); return true;
}
