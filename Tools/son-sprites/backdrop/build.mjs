// node Tools/son-sprites/backdrop/build.mjs [--preview dir] [chủ đề…]
// Nền cuộn vô tận theo chiều ngang (mỗi lớp liền mạch 1024 px): sky, far, mid, near. Ghi Assets/_Project/Art/Backdrops/<Chủ đề>_<lớp>.png
import path from 'node:path'; import { fileURLToPath } from 'node:url'; import fs from 'node:fs';
import { encodePNG } from '../lib/sheet.mjs'; import { hex, clamp, lerp } from '../lib/raster.mjs';
const here = path.dirname(fileURLToPath(import.meta.url)), OUT = path.resolve(here, '../../../Assets/_Project/Art/Backdrops');
const W = 1024, H = 540;
const hash = (x, y = 0, s = 0) => { let n = (Math.imul(x | 0, 374761393) + Math.imul(y | 0, 668265263) + Math.imul(s | 0, 1274126177)) | 0; n = Math.imul(n ^ (n >>> 13), 1274126177); return ((n ^ (n >>> 16)) >>> 0) / 4294967296; };
const mod = (a, n) => ((a % n) + n) % n, sm = (t) => t * t * (3 - 2 * t);
const noise = (x, y, sx, sy = sx, s = 0) => { x /= sx; y /= sy; const P = Math.round(W / sx), X = Math.floor(x), Y = Math.floor(y), u = sm(x - X), v = sm(y - Y), h = (a, b) => hash(mod(a, P), b, s); return lerp(lerp(h(X, Y), h(X + 1, Y), u), lerp(h(X, Y + 1), h(X + 1, Y + 1), u), v); };
const fbm = (x, y, sx, sy, s) => noise(x, y, sx, sy, s) * 0.55 + noise(x, y, sx / 2, sy / 2, s + 1) * 0.28 + noise(x, y, sx / 4, sy / 4, s + 2) * 0.17;
const BAYER = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5].map((v) => (v + 0.5) / 16);
const bay = (x, y) => BAYER[(y & 3) * 4 + (x & 3)];
const mix = (a, b, t) => [0, 1, 2].map((i) => Math.round(lerp(a[i], b[i], t)));
class Img {
  constructor(w = W, h = H) { this.w = w; this.h = h; this.d = new Uint8Array(w * h * 4); }
  set(x, y, c, a = 255) { x = mod(Math.round(x), this.w); y = Math.round(y); if (y < 0 || y >= this.h) return; const i = (y * this.w + x) * 4; this.d[i] = c[0]; this.d[i + 1] = c[1]; this.d[i + 2] = c[2]; this.d[i + 3] = a; }
  get(x, y) { x = mod(Math.round(x), this.w); const i = (y * this.w + x) * 4; return this.d.subarray(i, i + 4); }
  rect(x, y, w, h, f) { for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) { const c = typeof f === 'function' ? f(i, j, x + i, y + j) : f; if (c) this.set(x + i, y + j, c); } }
  line(x0, y0, x1, y1, c, r = 0) { const n = Math.ceil(Math.max(Math.abs(x1 - x0), Math.abs(y1 - y0))) || 1; for (let i = 0; i <= n; i++) for (let k = -r; k <= r; k++) for (let q = -r; q <= r; q++) this.set(lerp(x0, x1, i / n) + k, lerp(y0, y1, i / n) + q, c); }
  disc(cx, cy, r, f) { for (let y = -r; y <= r; y++) for (let x = -r; x <= r; x++) { const d = Math.hypot(x, y); if (d <= r) { const c = typeof f === 'function' ? f(d / r, x, y) : f; if (c) this.set(cx + x, cy + y, c); } } }
  save(n) { fs.mkdirSync(OUT, { recursive: true }); fs.writeFileSync(path.join(OUT, n + '.png'), encodePNG({ width: this.w, height: this.h, data: this.d })); return this; }
}
// ---------------- trời ----------------
function sky(t) {
  const im = new Img(), S = t.sky, n = S.length - 1, sun = t.sun;
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    let v = y / H * n + (fbm(x, y, 256, 40, 3) - 0.5) * 0.7;
    if (sun) { let dx = Math.abs(x - sun[0]); dx = Math.min(dx, W - dx); const d = Math.hypot(dx, (y - sun[1]) * 1.25); v += Math.max(0, 1 - d / sun[2]) * 1.5; }
    v = clamp(v * 2, 0, n * 2); const i = Math.floor(v), f = v - i; const q = i + (f > bay(x, y) ? 1 : 0); const a = Math.min(n, q >> 1), b = Math.min(n, a + (q & 1));
    im.set(x, y, mix(S[a], S[b], 0.5));
  }
  if (t.stars) for (let i = 0; i < t.stars; i++) { const x = hash(i, 1) * W, y = hash(i, 2) * H * 0.5; im.set(x, y, t.starCol); if (hash(i, 3) > 0.85) { im.set(x + 1, y, t.starCol); im.set(x - 1, y, t.starCol); im.set(x, y - 1, t.starCol); im.set(x, y + 1, t.starCol); } }
  if (sun && sun[3]) im.disc(sun[0], sun[1], sun[3], (d, x, y) => mix(t.sunCol, S[n], clamp(fbm(x + 300, y + 300, 16, 16, 8) * 0.55 + (x + y) / sun[3] * 0.12, 0, 0.7)));
  if (t.cloud) for (let y = 0; y < H * 0.7; y++) for (let x = 0; x < W; x++) { const d = fbm(x, y * 2.4, 128, 64, 21) + (y / H - 0.3) * -0.1; const e = d - t.cloudCut; if (e > 0) { const up = fbm(x - 3, (y - 5) * 2.4, 128, 64, 21) - t.cloudCut; const k = up < 0 ? 2 : e > 0.09 ? 0 : 1; if (e > 0.02 || bay(x, y) < e * 50) im.set(x, y, t.cloud[k]); } }
  return im;
}
// ---------------- thành phố ----------------
function city(t, o) {
  const im = new Img(), R = o.ramp, hz = t.haze, base = o.base;
  const col = (k, y, wob = 0) => { const f = clamp((y - (base - o.fogTop)) / o.fogTop, 0, 1); return mix(R[clamp(Math.round(k), 0, R.length - 1)], hz, clamp(f * o.fog + wob, 0, 0.92)); };
  const win = (x, y, s) => { const lit = hash(x, y, s) > o.lit; return lit ? (hash(x, y, s + 1) > 0.4 ? t.lamp[1] : t.lamp[0]) : null; };
  const wall = (x, y, w, h, s) => im.rect(x, y, w, h, (i, j, X, Y) => {
    let k = 2; if (i < 2) k = 4; else if (i > w - 1 - w * 0.28) k = 1; if (i === w - 1) k = 0;
    const row = Math.floor(j / 8), c = Math.floor((i + (row % 2) * 6) / 12); if (j % 8 === 0) k -= 1; else if (hash(c + s * 7, row, 5) > 0.86) k += 1; if (hash(c, row, s + 9) > 0.93) k -= 1;
    return col(k, Y); });
  const windows = (x, y, w, h, s) => { const sx = o.ws, cols = Math.floor((w - 6) / sx), rows = Math.floor((h - 12) / (sx + 4)); for (let r = 0; r < rows; r++) for (let c = 0; c < cols; c++) { if (hash(c, r, s + 40) > 0.72) continue; const X = x + 5 + c * sx, Y = y + 9 + r * (sx + 4), L = win(X, Y, s); for (let j = 0; j < o.wh; j++) for (let i = 0; i < o.ww; i++) im.set(X + i, Y + j, L ? L : col(0, Y)); if (L) { im.set(X, Y + o.wh, col(4, Y)); im.set(X + 1, Y + o.wh, col(4, Y)); } } };
  const broken = (x, y, w, s, d) => { for (let i = 0; i < w; i++) { const n = Math.floor(noise(x + i, 0, 16, 16, s) * d + (hash((x + i) >> 2, 0, s) > 0.7 ? d * 0.4 : 0)); for (let j = 0; j < n; j++) { const q = (mod(y + j, H) * W + mod(x + i, W)) * 4; im.d[q + 3] = 0; } } };
  const gearRing = (cx, cy, r, s) => { for (let y = -r; y <= r; y++) for (let x = -r; x <= r; x++) { const d = Math.hypot(x, y), a = Math.atan2(y, x), tooth = Math.cos(a * Math.round(r / 5)) > 0 ? r : r * 0.88; if (d > tooth || (d < r * 0.66 && d > r * 0.24 && Math.abs(Math.sin(a * 2.5 + s)) > 9 / Math.max(9, d))) continue; const k = 2 + (-(x * 0.5) - y) / r * 1.6 + (d > r * 0.62 && d < r * 0.68 ? -1.4 : 0) + (hash((cx + x) >> 1, (cy + y) >> 1, s) > 0.88 ? -1 : 0); im.set(cx + x, cy + y, col(k, cy + y)); } };
  const chimney = (x, y, w, h, s) => { im.rect(x, y, w, h, (i, j, X, Y) => { let k = i < 1 ? 4 : i < w * 0.4 ? 3 : i < w * 0.7 ? 2 : 1; if (j % 14 < 2) k = j % 14 ? 1 : 4; if (hash(i >> 1, j >> 2, s) > 0.9) k -= 1; return col(k, Y); }); im.rect(x - 2, y - 4, w + 4, 6, (i, j, X, Y) => col(j === 0 ? 4 : i > w * 0.6 ? 1 : 3, Y)); if (o.smoke) for (let q = 0; q < 46; q++) { const r = 4 + q * 0.42, X = x + w / 2 + q * 2.1 + Math.sin(q * 0.5 + s) * 5, Y = y - 6 - q * 2.8; im.disc(X, Y, Math.round(r * (0.6 + hash(q, s) * 0.5)), (d, xx, yy) => bay(Math.round(X + xx), Math.round(Y + yy)) < 0.9 - q / 46 - d * 0.35 ? mix(t.smoke, hz, q / 60) : null); } };
  let x = 0, i = 0; const s0 = o.seed;
  while (x < W - o.minW * 0.6) {
    const w = Math.round(lerp(o.minW, o.maxW, hash(i, 1, s0))), h = Math.round(lerp(o.minH, o.maxH, Math.pow(hash(i, 2, s0), 1.5))), y = base - h, k = hash(i, 3, s0), W2 = Math.min(w, W - x);
    wall(x, y, W2, H - y, i);
    windows(x, y, W2, Math.min(h, 260), i + s0);
    if (k < 0.2) { const r = Math.round(W2 / 2); for (let j = 0; j <= r; j++) { const q = Math.round(Math.sqrt(r * r - j * j)); im.rect(x + r - q, y - j * 0.8, q * 2, 1, (a, b, X, Y) => col(a < q * 0.7 ? (a < 2 ? 4 : 3) : a > q * 1.5 ? 0 : (a % 9 === 0 ? 1 : 2), Y)); } im.line(x + r, y - r, x + r, y - r - 18, col(3, y)); }
    else if (k < 0.45) { im.rect(x - 3, y - 3, W2 + 6, 5, (a, b, X, Y) => col(b === 0 ? 4 : 2, Y)); chimney(x + Math.round(W2 * 0.2), y - Math.round(50 + hash(i, 5, s0) * o.chim), Math.max(6, Math.round(o.minW * 0.2)), Math.round(50 + hash(i, 5, s0) * o.chim), i); if (W2 > 60) chimney(x + Math.round(W2 * 0.55), y - Math.round(26 + hash(i, 6, s0) * o.chim * 0.6), Math.max(5, Math.round(o.minW * 0.16)), Math.round(26 + hash(i, 6, s0) * o.chim * 0.6), i + 3); }
    else if (k < 0.62) { const p = Math.round(30 + hash(i, 7, s0) * 50); for (let j = 0; j < p; j++) { const q = Math.round((1 - j / p) * W2 / 2); im.rect(x + W2 / 2 - q, y - j, q * 2, 1, (a, b, X, Y) => col(a < q ? (a < 1 ? 4 : 3 - (j % 6 === 0)) : 1 - (j % 6 === 0), Y)); } im.line(x + W2 / 2, y - p, x + W2 / 2, y - p - 14, col(3, y)); }
    else if (k < 0.86) broken(x, y, W2, i + s0, 46);
    else { im.rect(x - 2, y - 2, W2 + 4, 4, (a, b, X, Y) => col(b ? 2 : 4, Y)); for (let q = 0; q < W2; q += 10) im.rect(x + q, y - 8, 6, 7, (a, b, X, Y) => col(b === 0 ? 4 : 2, Y)); }
    if (hash(i, 9, s0) > o.gearP) gearRing(x + Math.round(W2 * 0.5), y + Math.round(28 + hash(i, 10, s0) * 50), Math.round(o.gearR * (0.6 + hash(i, 11, s0) * 0.6)), i);
    if (hash(i, 12, s0) > 0.5) { const yb = y + 40 + Math.round(hash(i, 13, s0) * 60), L = 40 + Math.round(hash(i, 14, s0) * 80); for (let q = 0; q < L; q++) { im.set(x + W2 + q, yb, col(4, yb)); im.set(x + W2 + q, yb + 1, col(2, yb)); im.set(x + W2 + q, yb + 2, col(0, yb)); if (q % 16 === 0) for (let z = 0; z < 26; z++) im.set(x + W2 + q, yb + 3 + z, col(1, yb)); const sag = Math.round(Math.sin((q % 32) / 32 * Math.PI) * 9); im.set(x + W2 + q, yb + 4 + sag, col(1, yb)); } }
    x += Math.round(w + (hash(i, 4, s0) - 0.35) * o.gap); i++;
  }
  if (o.crane) for (const cx of o.crane) { const top = base - 330; for (let y = top; y < H; y++) { im.set(cx, y, col(3, y)); im.set(cx + 22, y, col(1, y)); im.set(cx + 1, y, col(2, y)); im.set(cx + 21, y, col(1, y)); const q = (y - top) % 44, a = q < 22 ? q : 44 - q; im.set(cx + a, y, col(2, y)); im.set(cx + 22 - a, y, col(1, y)); if ((y - top) % 22 === 0) im.rect(cx, y, 23, 1, col(3, y)); } for (let q = -70; q < 190; q++) { const y = top - 6; im.set(cx + q, y, col(4, y)); im.set(cx + q, y + 1, col(2, y)); im.set(cx + q, y + 16, col(2, y)); const z = mod(q, 32), a = z < 16 ? z : 32 - z; im.set(cx + q, y + a, col(2, y)); } im.line(cx + 150, top + 10, cx + 150, top + 120, col(1, top)); im.rect(cx + 144, top + 120, 13, 9, col(2, top)); im.line(cx + 11, top - 6, cx - 70, top - 6, col(1, top)); im.line(cx + 11, top - 50, cx + 185, top - 5, col(1, top)); im.line(cx + 11, top - 50, cx - 70, top - 5, col(1, top)); im.line(cx + 11, top - 50, cx + 11, top, col(3, top)); }
  fogBank(im, t, o); return im;
}
function fogBank(im, t, o) { if (!o.mist) return; for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const top = o.base - 40 + (fbm(x, 0, 256, 1, o.seed + 60) - 0.5) * 120; const d = (y - top) / 130 + (fbm(x, y * 2, 128, 64, o.seed + 61) - 0.5) * 0.9; if (d > bay(x, y) * 0.9 + 0.1) { const i = (y * W + x) * 4; const a = im.d[i + 3] ? 1 : 0; if (a || d > 0.7) im.set(x, y, mix(a ? [im.d[i], im.d[i + 1], im.d[i + 2]] : t.haze, t.haze, a ? o.mist : 1)); } } }
// ---------------- núi đá, đất hoang ----------------
function ridge(t, o) {
  const im = new Img(), R = o.ramp;
  const hgt = (x) => o.base - (fbm(x, 0, o.sc, 1, o.seed) * o.amp + Math.abs(noise(x, 0, o.sc / 2, 1, o.seed + 7) - 0.5) * o.amp * 0.8 + noise(x, 0, 8, 1, o.seed + 9) * o.amp * 0.06);
  const hs = Array.from({ length: W }, (_, x) => Math.round(hgt(x)));
  for (let x = 0; x < W; x++) for (let y = hs[x]; y < H; y++) {
    const d = y - hs[x], n = fbm(x + d * 0.5, y, 64, 32, o.seed + 3), qx = Math.round(x + d * 0.55 + (n - 0.5) * 40), sl = clamp((hs[mod(qx + 7, W)] - hs[mod(qx - 7, W)]) / 6, -1, 1);
    let k = 2 + (n - 0.5) * 3.2 + -sl * 1.1 * Math.max(0.25, 1 - d / 190) + (d < 2 ? 1.4 : 0); if (fbm(x, y, 128, 12, o.seed + 5) > 0.62) k -= 1; if (noise(x + y * 0.4 + n * 30, y, 32, 32, o.seed + 6) < 0.2) k -= 0.9;
    const f = clamp((y - (o.base - o.fogTop)) / o.fogTop, 0, 1); let c = R[clamp(Math.floor(k + bay(x, y) * 0.7), 0, R.length - 1)];
    im.set(x, y, mix(c, t.haze, clamp(f * o.fog, 0, 0.92)));
  }
  const at = (x) => hs[mod(Math.round(x), W)], C = (k, y) => mix(R[clamp(k, 0, R.length - 1)], t.haze, clamp((y - (o.base - o.fogTop)) / o.fogTop, 0, 1) * o.fog);
  const tree = (x, y, h, s, live) => { const br = (x, y, a, l, w, d) => { const X = x + Math.cos(a) * l, Y = y - Math.sin(a) * l; for (let i = 0; i <= l; i++) { const p = i / l, r = lerp(w, w * 0.6, p) / 2; for (let k = -r; k <= r; k++) im.set(lerp(x, X, p) + k, lerp(y, Y, p), C(k < 0 ? 3 : 0, y)); } if (d > 0) { const n = d > 2 ? 2 : 2 + (hash(s, d) > 0.5); for (let i = 0; i < n; i++) br(X, Y, a + (hash(s + i * 13, d) - 0.5) * 1.7 + (i ? 0.35 : -0.35), l * (0.62 + hash(s, i, d) * 0.2), w * 0.6, d - 1); } else if (live) im.disc(X, Y, 4 + hash(s, 9) * 5 | 0, (q, a, b) => bay(X + a | 0, Y + b | 0) > q * 0.9 ? t.leaf[a + b < 0 ? 1 : 0] : null); }; br(x, y + 3, Math.PI / 2 + (hash(s, 4) - 0.5) * 0.4, h * 0.36, h * 0.09 + 1, 4); };
  const pillar = (x, y, h, w) => { im.rect(x, y - h, w, h + 6, (i, j, X, Y) => C(i < 1 ? 4 : i > w * 0.65 ? 0 : j % 12 === 0 ? 1 : i % 3 === 0 ? 2 : 3, Y)); for (let i = 0; i < w; i++) { const n = Math.floor(hash(i >> 1, x) * w * 0.6); for (let j = 0; j < n; j++) im.d[(mod(y - h + j, H) * W + mod(x + i, W)) * 4 + 3] = 0; } if (hash(x, 5) > 0.5) im.rect(x - 2, y - h - 5, w + 4, 6, (i, j, X, Y) => C(j ? 2 : 4, Y)); };
  const ribs = (x, y, n, r) => { for (let i = 0; i < n; i++) { const q = r * (1 - Math.abs(i - n / 2) / n * 0.8); for (let a = -0.5; a < 3.6; a += 0.008) { const X = x + i * r * 0.36 + Math.cos(a) * q * 0.42, Y = y - Math.sin(a) * q; if (Y < at(X) + 5) for (let k = 0; k < 5; k++) im.set(X + k, Y, C(k === 0 ? 4 : k > 3 ? 0 : 2, Y)); } } };
  if (o.trees) for (let i = 0; i < o.trees; i++) { const x = (i + 0.2 + hash(i, 1, o.seed) * 0.6) / o.trees * W; tree(x, at(x), o.treeH * (0.7 + hash(i, 2, o.seed) * 0.6), i + o.seed, t.leaf); }
  if (o.pillars) for (let i = 0; i < o.pillars; i++) { const x = Math.round((i + hash(i, 5, o.seed) * 0.7) / o.pillars * W), w = o.pw; pillar(x, at(x), Math.round(o.ph * (0.4 + hash(i, 6, o.seed) * 0.8)), w); if (hash(i, 7, o.seed) > 0.45) pillar(x + w * 3, at(x + w * 3), Math.round(o.ph * (0.3 + hash(i, 8, o.seed) * 0.8)), w); }
  if (o.ribs) for (const x of o.ribs) ribs(x, at(x) + 14, 8, o.ribR);
  if (o.arches) for (const x of o.arches) { const y = at(x) + 10, r = o.archR; for (let a = 0; a <= Math.PI; a += 0.004) for (let k = 0; k < 9; k++) im.set(x + Math.cos(a) * (r + k), y - r * 0.5 - Math.sin(a) * (r + k), k === 8 ? t.silver[3] : k === 0 ? t.silver[0] : t.silver[a > 1.8 ? 2 : 1]); for (const q of [-1, 1]) im.rect(x + q * (r + 4) - 5, y - r * 0.5, 10, r * 0.5 + 50, (i, j) => t.silver[i < 2 ? 3 : i > 6 ? 0 : j % 14 === 0 ? 0 : 2]); }
  if (o.stal) for (let i = 0; i < o.stal; i++) { const x = hash(i, 11, o.seed) * W, h = 40 + hash(i, 12, o.seed) * o.stalH, w = h * 0.16 + 3; for (let j = 0; j < h; j++) { const q = w * Math.pow(1 - j / h, 0.7); for (let k = -q; k <= q; k++) im.set(x + k + Math.sin(j * 0.1 + i) * 1.5, j, R[clamp(Math.floor(k < -q * 0.4 ? 3 : k < q * 0.3 ? 2 : 0), 0, 4)]); } }
  if (o.veins) for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = (y * W + x) * 4; if (!im.d[i + 3]) continue; const v = Math.abs(fbm(x, y, 128, 128, o.seed + 77) - 0.5); if (v < o.veins) im.set(x, y, t.lamp[v < o.veins * 0.4 ? 1 : 0]); }
  fogBank(im, t, o); return im;
}
const r5 = (...c) => c.map(hex);
const city3 = (far, mid, near, x = {}) => ({
  far: ['city', { seed: 5, ramp: far, base: 430, minW: 34, maxW: 84, minH: 90, maxH: 330, gap: 14, chim: 90, ws: 7, ww: 2, wh: 3, lit: 0.93, fog: 0.75, fogTop: 300, gearP: 0.8, gearR: 26, smoke: true, crane: [700], mist: 0.35, ...x.far }],
  mid: ['city', { seed: 18, ramp: mid, base: 500, minW: 60, maxW: 130, minH: 90, maxH: 300, gap: 90, chim: 110, ws: 10, ww: 3, wh: 5, lit: 0.93, fog: 0.62, fogTop: 260, gearP: 0.66, gearR: 44, smoke: true, crane: [260], mist: 0.4, ...x.mid }],
  near: ['city', { seed: 33, ramp: near, base: 560, minW: 90, maxW: 190, minH: 60, maxH: 220, gap: 300, chim: 80, ws: 14, ww: 5, wh: 7, lit: 0.95, fog: 0.4, fogTop: 200, gearP: 0.55, gearR: 60, mist: 0.3, ...x.near }],
});
const THEMES = {
  Than: { sky: r5(0x07060b, 0x0d0a12, 0x1a1016, 0x32161a, 0x5a241c), sun: [512, 560, 420], haze: hex(0x3a1a1c), lamp: r5(0xb8401c, 0xffa23c),
    far: ['ridge', { seed: 3, ramp: r5(0x120c13, 0x1c121a, 0x291a21, 0x3a242a, 0x54302e), base: 420, amp: 210, sc: 128, fog: 0.6, fogTop: 260, stal: 26, stalH: 130, pillars: 0 }],
    mid: ['ridge', { seed: 9, ramp: r5(0x0c0910, 0x150f17, 0x20161e, 0x2f2028, 0x4a2c2c), base: 520, amp: 240, sc: 256, fog: 0.4, fogTop: 200, stal: 14, stalH: 210, veins: 0.006 }],
    near: ['ridge', { seed: 15, ramp: r5(0x060509, 0x0b0910, 0x120d15, 0x1b131c, 0x2c1c22), base: 600, amp: 210, sc: 256, fog: 0.2, fogTop: 120, stal: 7, stalH: 150 }] },
  DatHoang: { sky: r5(0x141423, 0x20223a, 0x343450, 0x57506a, 0x8a7480, 0xb89a8c), sun: [700, 380, 330, 0], stars: 110, starCol: hex(0x8a8cb0), cloud: r5(0x2a2a42, 0x3d3a56, 0x6a5e78), cloudCut: 0.56, haze: hex(0x857480), lamp: r5(0xb8703c, 0xffd36a),
    far: ['ridge', { seed: 41, ramp: r5(0x3a3850, 0x474460, 0x575070, 0x6c607e, 0x8c7a8e), base: 430, amp: 260, sc: 256, fog: 0.85, fogTop: 260, mist: 0.4, pillars: 0 }],
    mid: ['ridge', { seed: 52, ramp: r5(0x262438, 0x322e46, 0x423a54, 0x574a62, 0x7a6674), base: 480, amp: 150, sc: 256, fog: 0.6, fogTop: 170, trees: 7, treeH: 90, pillars: 7, ph: 90, pw: 11, ribs: [380], ribR: 92, mist: 0.45 }],
    near: ['ridge', { seed: 63, ramp: r5(0x17151f, 0x201c2a, 0x2d2636, 0x3e3344, 0x5c4a54), base: 560, amp: 120, sc: 256, fog: 0.3, fogTop: 120, trees: 4, treeH: 170, pillars: 4, ph: 150, pw: 20, ribs: [820], ribR: 130 }] },
  DatHoang1: { sky: r5(0x3a62a8, 0x5c8cc8, 0x8cb8dc, 0xbcdce4, 0xf0e6cc, 0xffe6ac), sun: [700, 350, 360, 26], sunCol: hex(0xfffbe0), cloud: r5(0xb4d0e6, 0xdceaf2, 0xffffff), cloudCut: 0.55, haze: hex(0xd8e4e0), lamp: r5(0xffd36a, 0xfff6d0), leaf: r5(0x5ca06a, 0xa8d880), silver: r5(0x5c7090, 0x90a8c4, 0xc4d6e6, 0xffffff),
    far: ['ridge', { seed: 41, ramp: r5(0x6c8cb0, 0x7c9cbc, 0x90aec8, 0xa8c2d2, 0xd0dede), base: 430, amp: 260, sc: 256, fog: 0.85, fogTop: 260, mist: 0.4 }],
    mid: ['ridge', { seed: 52, ramp: r5(0x46706c, 0x548478, 0x689a80, 0x84b48a, 0xb4d49c), base: 480, amp: 150, sc: 256, fog: 0.6, fogTop: 170, trees: 9, treeH: 90, arches: [390, 900], archR: 74, mist: 0.35 }],
    near: ['ridge', { seed: 63, ramp: r5(0x28484a, 0x355e54, 0x48785c, 0x669660, 0x98c070), base: 560, amp: 120, sc: 256, fog: 0.25, fogTop: 120, trees: 5, treeH: 170, arches: [640], archR: 120 }] },
  ThanhPho: { sky: r5(0x0f1a26, 0x183038, 0x2a4a4a, 0x4c6a58, 0x8a8a5c, 0xc8a868), sun: [330, 400, 360, 0], cloud: r5(0x1c343c, 0x2c4c4c, 0x567060), cloudCut: 0.52, haze: hex(0x7c8a68), lamp: r5(0xd88a3c, 0xffe08a), smoke: hex(0x4a6058),
    ...city3(r5(0x2a4448, 0x34504e, 0x405e56, 0x52705e, 0x7a8c68), r5(0x16282e, 0x1e3438, 0x294240, 0x38544a, 0x5e7456), r5(0x0c161c, 0x121f25, 0x1a2a2e, 0x263a38, 0x465a48)) },
  ThanhPho_R: { sky: r5(0x3c6cae, 0x5c94c8, 0x90c0da, 0xc6e2e0, 0xf6eacc, 0xffe4a0), sun: [330, 330, 380, 28], sunCol: hex(0xfffbe0), cloud: r5(0xb8d4e6, 0xe0eef4, 0xffffff), cloudCut: 0.56, haze: hex(0xe0e8dc), lamp: r5(0xffd36a, 0xfffbe0), smoke: hex(0xf0f4f0),
    ...city3(r5(0x84a4bc, 0x98b6c8, 0xacc6d2, 0xc4d8dc, 0xeef2ea), r5(0x587890, 0x6c8ea2, 0x86a6b4, 0xa6c0c6, 0xe0e8e0), r5(0x34505e, 0x466674, 0x608088, 0x84a09e, 0xc8d4c0), { far: { lit: 0.85 }, mid: { lit: 0.86 }, near: { lit: 0.86 } }) },
};
const args = process.argv.slice(2), pi = args.indexOf('--preview'), dir = pi >= 0 ? args.splice(pi, 2)[1] : null;
for (const [n, t] of Object.entries(THEMES)) {
  if (args.length && !args.includes(n)) continue;
  const L = { sky: sky(t) }; for (const k of ['far', 'mid', 'near']) L[k] = (t[k][0] === 'city' ? city : ridge)(t, t[k][1]);
  for (const [k, im] of Object.entries(L)) im.save(`${n}_${k}`);
  if (dir) { const o = new Img(960, 540); for (const [k, im] of Object.entries(L)) for (let y = 0; y < H; y++) for (let x = 0; x < 960; x++) { const i = (y * W + x) * 4; if (im.d[i + 3]) o.set(x, y, [im.d[i], im.d[i + 1], im.d[i + 2]]); } fs.writeFileSync(path.join(dir, `bd_${n}.png`), encodePNG({ width: 960, height: 540, data: o.d })); }
  console.log(n);
}
