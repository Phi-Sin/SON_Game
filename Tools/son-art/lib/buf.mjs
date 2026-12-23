// Khung vẽ dấu phẩy động (RGBA nhân sẵn alpha, 0..1, y hướng XUỐNG) và các nét cọ cơ bản cho tranh nền độ phân giải cao.
// wrap = true: tranh cuộn vô tận theo chiều ngang, mọi nét vẽ tràn mép phải sẽ hiện lại ở mép trái.
import fs from 'node:fs'; import path from 'node:path'; import zlib from 'node:zlib';
export const clamp = (v, a = 0, b = 1) => (v < a ? a : v > b ? b : v), lerp = (a, b, t) => a + (b - a) * t, sm = (t) => t * t * (3 - 2 * t);
export const step = (a, b, v) => sm(clamp((v - a) / (b - a))), mod = (a, n) => ((a % n) + n) % n, TAU = Math.PI * 2;
export const hex = (h) => [((h >> 16) & 255) / 255, ((h >> 8) & 255) / 255, (h & 255) / 255];
export const mix = (a, b, t) => [lerp(a[0], b[0], t), lerp(a[1], b[1], t), lerp(a[2], b[2], t)];
/** Dải màu nhiều nấc, trộn liên tục. */
export const ramp = (...hs) => { const c = hs.map((h) => (typeof h === 'number' ? hex(h) : h)); return (t) => { t = clamp(t) * (c.length - 1); const i = Math.min(c.length - 2, Math.floor(t)); return mix(c[i], c[i + 1], t - i); }; };
export class Rng { constructor(s = 1) { this.s = (s * 2654435761) >>> 0 || 1; } next() { let t = (this.s += 0x6d2b79f5); t = Math.imul(t ^ (t >>> 15), t | 1); t ^= t + Math.imul(t ^ (t >>> 7), t | 61); return ((t ^ (t >>> 14)) >>> 0) / 4294967296; }
  r(a = 1, b) { return b === undefined ? this.next() * a : a + this.next() * (b - a); } i(a, b) { return Math.floor(this.r(a, b + 1)); } g() { return (this.next() + this.next() + this.next() - 1.5) / 1.5; } pick(a) { return a[Math.floor(this.next() * a.length)]; } ok(p) { return this.next() < p; } }
const PT = new Float32Array(65536); { const r = new Rng(77); for (let i = 0; i < 65536; i++) PT[i] = r.next(); }
const H = (x, y, s) => PT[(Math.imul(x, 73) + Math.imul(y, 9277) + Math.imul(s, 26699)) & 65535];
/** Nhiễu trơn; per = chu kỳ (đơn vị ô) theo x, perY theo y; 0 = không lặp. */
export function noise(x, y, s = 0, per = 0, perY = 0) { const X = Math.floor(x), Y = Math.floor(y), u = sm(x - X), v = sm(y - Y); let a = X, b = X + 1, c = Y, d = Y + 1; if (per) { a = mod(a, per); b = mod(b, per); } if (perY) { c = mod(c, perY); d = mod(d, perY); } return lerp(lerp(H(a, c, s), H(b, c, s), u), lerp(H(a, d, s), H(b, d, s), u), v); }
export function fbm(x, y, s = 0, oct = 4, per = 0, perY = 0) { let v = 0, a = 0.5, n = 0; for (let i = 0; i < oct; i++) { v += noise(x, y, s + i * 7, per, perY) * a; n += a; a *= 0.5; x *= 2; y *= 2; per *= 2; perY *= 2; } return v / n; }
export function ridge(x, y, s = 0, oct = 4, per = 0, perY = 0) { let v = 0, a = 0.5, n = 0; for (let i = 0; i < oct; i++) { v += (1 - Math.abs(noise(x, y, s + i * 7, per, perY) * 2 - 1)) * a; n += a; a *= 0.5; x *= 2; y *= 2; per *= 2; perY *= 2; } return v / n; }
export function worley(x, y, s = 0, per = 0, perY = 0, jit = 0.8) { const gx = Math.floor(x), gy = Math.floor(y); let a = 9, b = 9, id = 0, ax = 0, ay = 0; for (let j = -1; j < 2; j++) for (let i = -1; i < 2; i++) { let X = gx + i, Y = gy + j; if (per) X = mod(X, per); if (perY) Y = mod(Y, perY); const px = gx + i + 0.5 + (H(X, Y, s) - 0.5) * jit, py = gy + j + 0.5 + (H(X, Y, s + 5) - 0.5) * jit, d = Math.hypot(x - px, y - py); if (d < a) { b = a; a = d; id = H(X, Y, s + 9); ax = x - px; ay = y - py; } else if (d < b) b = d; } return { a, b, e: b - a, id, ax, ay }; }

export class Buf {
  constructor(w, h, wrap = false, wrapY = false) { this.wy = wrapY; this.w = w; this.h = h; this.wrap = wrap; this.d = new Float32Array(w * h * 4); this.off = [0, 0]; this.sc = 1; }
  lo(y) { return this.wy ? Math.floor(y) : Math.max(0, Math.floor(y)); } hi(y) { return this.wy ? Math.ceil(y) : Math.min(this.h - 1, Math.ceil(y)); }
  /** Chồng một điểm màu (chưa nhân alpha) lên ô x,y nguyên. */
  px(x, y, r, g, b, a) { if (y < 0 || y >= this.h) { if (!this.wy) return; y = mod(y, this.h); } if (x < 0 || x >= this.w) { if (!this.wrap) return; x = mod(x, this.w); } const i = (y * this.w + x) * 4, d = this.d, k = 1 - a; d[i] = d[i] * k + r * a; d[i + 1] = d[i + 1] * k + g * a; d[i + 2] = d[i + 2] * k + b * a; d[i + 3] = d[i + 3] * k + a; }
  add(x, y, r, g, b) { if (y < 0 || y >= this.h) { if (!this.wy) return; y = mod(y, this.h); } if (x < 0 || x >= this.w) { if (!this.wrap) return; x = mod(x, this.w); } const i = (y * this.w + x) * 4, d = this.d; d[i] += r; d[i + 1] += g; d[i + 2] += b; }
  each(fn) { const d = this.d; for (let y = 0, i = 0; y < this.h; y++) for (let x = 0; x < this.w; x++, i += 4) fn(d, i, x, y); return this; }
  /** Tô kín: fn(x,y) → [r,g,b,a?]. */
  fill(fn) { return this.each((d, i, x, y) => { const c = fn(x, y); if (!c) return; const a = c[3] ?? 1, k = 1 - a; d[i] = d[i] * k + c[0] * a; d[i + 1] = d[i + 1] * k + c[1] * a; d[i + 2] = d[i + 2] * k + c[2] * a; d[i + 3] = d[i + 3] * k + a; }); }
  /** Hình SDF (âm = trong), col(x,y,d) → [r,g,b,a?], mép khử răng cưa. */
  shape(x0, y0, x1, y1, sdf, col, soft = 0.7) { x0 = Math.floor(x0 - 1); x1 = Math.ceil(x1 + 1); y0 = this.lo(y0 - 1); y1 = this.hi(y1 + 1); for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) { const d = sdf(x, y); if (d >= soft) continue; const c = col(x, y, d); if (!c) continue; const k = d <= -soft ? 1 : (soft - d) / (2 * soft); this.px(x, y, c[0], c[1], c[2], (c[3] ?? 1) * k); } return this; }
  over(o, a = 1, dx = 0, dy = 0) { for (let y = 0; y < o.h; y++) for (let x = 0; x < o.w; x++) { const i = (y * o.w + x) * 4, k = o.d[i + 3] * a; if (k <= 0) continue; const q = 1 / o.d[i + 3]; this.px(x + dx, y + dy, o.d[i] * q, o.d[i + 1] * q, o.d[i + 2] * q, k); } return this; }
  /** Đổi màu chỗ đã vẽ: fn(rgb, x, y, a) → rgb mới. */
  grade(fn) { return this.each((d, i, x, y) => { const a = d[i + 3]; if (a <= 0.001) return; const c = fn([d[i] / a, d[i + 1] / a, d[i + 2] / a], x, y, a); d[i] = c[0] * a; d[i + 1] = c[1] * a; d[i + 2] = c[2] * a; }); }
  /** Màn sương phủ lên tranh lớp: k(x,y) 0..1 độ phủ, col(x,y) màu. */
  haze(col, k) { return this.grade((c, x, y) => mix(c, typeof col === 'function' ? col(x, y) : col, clamp(typeof k === 'function' ? k(x, y) : k))); }
  blur(r) { if (r < 0.4) return this; const { w, h } = this, n = 3, R = Math.max(1, Math.round(r)); let a = this.d, b = new Float32Array(a.length); const win = 2 * R + 1;
    for (let p = 0; p < n; p++) {
      for (let y = 0; y < h; y++) for (let c = 0; c < 4; c++) { const o = y * w; let s = 0; const g = (x) => a[(o + (this.wrap ? mod(x, w) : clamp(x, 0, w - 1))) * 4 + c]; for (let x = -R; x <= R; x++) s += g(x); for (let x = 0; x < w; x++) { b[(o + x) * 4 + c] = s / win; s += g(x + R + 1) - g(x - R); } }
      [a, b] = [b, a];
      for (let x = 0; x < w; x++) for (let c = 0; c < 4; c++) { let s = 0; const g = (y) => a[((this.wy ? mod(y, h) : clamp(y, 0, h - 1)) * w + x) * 4 + c]; for (let y = -R; y <= R; y++) s += g(y); for (let y = 0; y < h; y++) { b[(y * w + x) * 4 + c] = s / win; s += g(y + R + 1) - g(y - R); } }
      [a, b] = [b, a];
    } this.d = a; return this; }
  clone() { const o = new Buf(this.w, this.h, this.wrap, this.wy); o.d.set(this.d); return o; }
  half() { const o = new Buf(this.w >> 1, this.h >> 1, this.wrap); for (let y = 0; y < o.h; y++) for (let x = 0; x < o.w; x++) for (let c = 0; c < 4; c++) o.d[(y * o.w + x) * 4 + c] = (this.d[(y * 2 * this.w + x * 2) * 4 + c] + this.d[(y * 2 * this.w + x * 2 + 1) * 4 + c] + this.d[((y * 2 + 1) * this.w + x * 2) * 4 + c] + this.d[((y * 2 + 1) * this.w + x * 2 + 1) * 4 + c]) / 4; return o; }
  /** Xuất PNG 8 bit có rải nhiễu nhẹ để dải màu mượt không bị sọc; màu lan ra ngoài mép để lọc không viền đen. */
  bytes(dither = true) { const { w, h, d } = this, o = new Uint8Array(w * h * 4); let bl = null; for (let i = 0, p = 0; i < d.length; i += 4, p++) { const a = d[i + 3]; if (a > 0.002) { const n = dither ? PT[(Math.imul(p, 40503) ^ (p >>> 7)) & 65535] : 0.5; for (let c = 0; c < 3; c++) o[i + c] = clamp(Math.floor((d[i + c] / a) * 255 + n), 0, 255); o[i + 3] = clamp(Math.round(a * 255), 0, 255); } else bl = true; }
    if (bl) for (let pass = 0; pass < 6; pass++) { const src = o.slice(); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = (y * w + x) * 4; if (src[i] | src[i + 1] | src[i + 2] | src[i + 3]) continue; for (const [a, b] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const X = x + a, Y = y + b; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; const j = (Y * w + X) * 4; if (src[j] | src[j + 1] | src[j + 2]) { o[i] = src[j]; o[i + 1] = src[j + 1]; o[i + 2] = src[j + 2]; break; } } } }
    return o; }
  save(f, dither = true) { fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f, png(this.w, this.h, this.bytes(dither))); return this; }
}
const CRC = (() => { const t = new Int32Array(256); for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c; } return t; })();
export function png(w, h, data) {
  const raw = Buffer.alloc((w * 4 + 1) * h); // lọc Sub cho file nhỏ
  for (let y = 0; y < h; y++) { const o = y * (w * 4 + 1); raw[o] = y ? 4 : 1; for (let x = 0; x < w * 4; x++) { const i = y * w * 4 + x, a = x >= 4 ? data[i - 4] : 0; if (!y) { raw[o + 1 + x] = data[i] - a; continue; } const b = data[i - w * 4], c = x >= 4 ? data[i - w * 4 - 4] : 0, p = a + b - c, pa = Math.abs(p - a), pb = Math.abs(p - b), pc = Math.abs(p - c); raw[o + 1 + x] = data[i] - (pa <= pb && pa <= pc ? a : pb <= pc ? b : c); } }
  const chunk = (t, d) => { const l = Buffer.alloc(4), T = Buffer.concat([Buffer.from(t), d]), c = Buffer.alloc(4); l.writeUInt32BE(d.length); let k = -1; for (const v of T) k = CRC[(k ^ v) & 255] ^ (k >>> 8); c.writeInt32BE(~k); return Buffer.concat([l, T, c]); };
  const hd = Buffer.alloc(13); hd.writeUInt32BE(w, 0); hd.writeUInt32BE(h, 4); hd[8] = 8; hd[9] = 6;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', hd), chunk('IDAT', zlib.deflateSync(raw, { level: 7 })), chunk('IEND', Buffer.alloc(0))]);
}
/** Gộp nhiều lớp thành ảnh xem thử. */
export function flat(layers, w, h) { const o = new Buf(w, h); for (const [l, dx = 0, dy = 0] of layers) for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const X = mod(x + dx, l.w), Y = clamp(y + dy, 0, l.h - 1), i = (Y * l.w + X) * 4, a = l.d[i + 3]; if (a > 0) o.px(x, y, l.d[i] / a, l.d[i + 1] / a, l.d[i + 2] / a, a); } return o; }
