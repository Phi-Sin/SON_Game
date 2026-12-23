// Vùng đất hoang: bản u ám (DatHoang) và bản hồi sinh (DatHoang1). Đơn vị vẽ theo u: mỗi lớp cao 42 u, chân trời ở 0,6 chiều cao.
import { Buf, cloud, wisps, clamp, lerp, step, Rng, fbm, noise, ridge, mix, hex, ramp } from '../lib/sky.mjs';
import { canopy, limb, barkOf, branch, grass, vine, rockFill, gradV, glow, shafts, leaf } from '../lib/paint.mjs';
const H_ = 42;
/** Dãy núi mờ sương: đường đỉnh lặp theo bề ngang. */
export function mountains(b, base, amp, pal, hazeC, { seed = 1, per = 5, fall = 0.5, L = [-0.6, -0.8], sharp = 1.6, snow = 0 } = {}) {
  const W = b.w, sil = (x) => { const u = (x / W) * per; return base - amp * (Math.pow(ridge(u, 3, seed, 5, per), sharp) * 1.5 - 0.35 + (fbm(u * 0.5 * 2, 8, seed + 9, 2, per) - 0.5) * 0.9); };
  for (let x = 0; x < W; x++) { const t = sil(x); for (let y = Math.max(0, Math.floor(t)); y < b.h; y++) { const d = y - t, q = per / W, rr = ridge(x * q * 4 + d * q * 1.4, y * q * 2.4, seed + 2, 4, per * 4), rx = ridge((x + 3) * q * 4 + d * q * 1.4, y * q * 2.4, seed + 2, 4, per * 4), li = clamp(0.5 + (rr - rx) * (L[0] < 0 ? 9 : -9) + (rr - 0.6) * 0.7); let c = pal(clamp(li * 0.8 + 0.1)); if (snow) c = mix(c, [1, 1, 1], clamp((amp * 0.5 - d) / (amp * 0.5)) * snow * li); c = mix(c, hazeC, clamp(Math.pow(Math.max(0, d) / (amp * fall * 2), 0.8))); b.px(x, y, c[0], c[1], c[2], clamp(d + 0.6)); } }
  return sil;
}
/** Rừng xa: hàng tán tròn nhỏ chồng nhau. */
export function treeline(b, y, h, pal, { seed = 1, n = 40, L = [-0.6, -0.8], leafK = 0.07, trunk = null } = {}) { const r = new Rng(seed); for (let i = 0; i < n; i++) { const x = ((i + r.r(-0.4, 0.4)) / n) * b.w, k = r.r(0.55, 1.25), hh = h * k, yy = y(x); if (trunk) limb(b, [[x, yy, hh * 0.06], [x + r.g() * hh * 0.1, yy - hh * 0.6, hh * 0.035]], () => trunk); canopy(b, x, yy - hh * 0.62, hh * r.r(0.4, 0.62), hh * 0.4, pal, { seed: seed * 91 + i, L, clump: hh * 0.17, leaf: [Math.max(3, hh * leafK), Math.max(1.4, hh * leafK * 0.45)], den: 1.4 }); } }
/** Cây lớn đủ thân, cành, tán. */
export function bigTree(b, x, y, h, o) {
  const r = new Rng(o.seed), bark = o.bark, tips = [], lean = o.lean ?? r.g() * 0.12, rad = h * (o.rad ?? 0.055);
  for (const s of [-1, -0.45, 0.4, 1]) limb(b, [[x + s * rad * 0.4, y - rad * 2.2, rad * 0.62], [x + s * rad * 1.3, y - rad * 0.5, rad * 0.42], [x + s * rad * r.r(2.2, 3.1), y + rad * 0.5, rad * 0.16]], bark); // rễ
  const wv = r.g() * h * 0.03, th = o.trunk ?? 0.34; limb(b, [[x, y + rad * 0.3, rad * 1.45], [x + wv * 0.5, y - h * 0.07, rad * 1.08], [x + wv + lean * h * 0.08, y - h * 0.15, rad * 0.95], [x + wv * 0.4 + lean * h * 0.16, y - h * 0.25, rad * 0.88], [x + lean * h * 0.3, y - h * th, rad * 0.92]], bark);
  for (const q of o.arms ?? [-0.75, 0.05, 0.8]) branch(b, x + lean * h * 0.3 + q * rad * 0.5, y - h * th + rad * 0.3, -Math.PI / 2 + lean + q + r.g() * 0.15, h * r.r(0.2, 0.27), rad * r.r(0.5, 0.64), o.dep ?? 1, bark, { rng: r, wob: o.wob ?? 0.28, spread: o.spread ?? 1.05, kids: 3, up: o.up ?? 0.4, tipDep: 1, back: true, taper: 0.7 }, tips);
  if (o.pal) { const k = h * (o.can ?? 0.11); tips.sort((a, c) => a[1] - c[1]); for (let i = 0; i < tips.length; i++) canopy(b, tips[i][0], tips[i][1], k * r.r(0.9, 1.35), k * r.r(0.7, 0.95), o.pal, { seed: o.seed * 17 + i, L: o.L, clump: h * 0.055, leaf: o.leaf ?? [h * 0.022, h * 0.008], den: o.den ?? 1.5, bias: o.bias ?? 0 }); }
  return tips;
}
export function DatHoang1() {
  const L = [-0.55, -0.83], out = {};
  { const b = new Buf(1024, 672, true), g = gradV([[0, hex(0x3f86c4)], [190, hex(0x7cbbdc)], [330, hex(0xc8e6da)], [420, hex(0xfff0c4)], [672, hex(0xffe9b0)]]); b.fill((x, y) => g(y)); wisps(b, 20, 260, [1, 1, 1], 0.4, { seed: 4, st: 7 });
    const p = ramp(0x8fb4d0, 0xb9d3de, 0xe8efe6, 0xfffbe6, 0xffffff); cloud(b, 210, 330, 380, 150, p, { seed: 3, n: 60 }); cloud(b, 690, 250, 440, 190, p, { seed: 8, n: 70 }); cloud(b, 940, 372, 260, 90, p, { seed: 12 }); cloud(b, 470, 392, 300, 70, p, { seed: 21 });
    glow(b, 420, 330, 420, hex(0xfff3c0), 0.55, 1.8); b.blur(1); out.sky = b; }
  { const b = new Buf(2048, 672, true), hz = hex(0xdceec8); mountains(b, 420, 150, ramp(0x5f93a6, 0x86b4b8, 0xb8d8cc, 0xe6f2dc), hz, { seed: 6, per: 5, snow: 0.35 }); b.haze(hz, 0.34); mountains(b, 450, 74, ramp(0x4f8a80, 0x7db294, 0xb4d6a4, 0xe6eec0), hz, { seed: 14, per: 9 });
    const far = ramp(0x4e8a78, 0x74aa80, 0xa8cc8c, 0xe2eaa4), c = new Buf(2048, 672, true); treeline(c, (x) => 448 + Math.sin((x / 2048) * 6.283 * 3) * 9, 56, far, { seed: 5, n: 64 });
    // cây khổng lồ xa làm mốc
    bigTree(c, 1430, 452, 300, { seed: 31, L, bark: barkOf(ramp(0x55806e, 0x88a884, 0xc4d2a0), { L }), pal: far, can: 0.13, den: 1.3, rad: 0.05 }); bigTree(c, 420, 452, 210, { seed: 35, L, bark: barkOf(ramp(0x55806e, 0x88a884, 0xc4d2a0), { L }), pal: far, can: 0.13, den: 1.3 });
    // thác xa
    for (const [x, y, w, h] of [[905, 330, 15, 120], [928, 342, 7, 108]]) c.shape(x - w, y, x + w, y + h, (X, Y) => Math.abs(X - x) - w * (0.7 + 0.3 * (Y - y) / h), (X, Y) => { const n = noise(X * 0.4, Y * 0.03, 3); return [0.86 + n * 0.14, 0.95 + n * 0.05, 1, 0.85]; });
    c.haze(hz, (x, y) => 0.34 + 0.5 * step(330, 470, y)); b.over(c); b.fill((x, y) => [...hz, step(400, 520, y) * 0.75]); b.blur(1); out.far = b; }
  { const b = new Buf(3072, 1008, true), hz = hex(0xe2efb0), y0 = (x) => 700 + Math.sin((x / 3072) * 6.283 * 2) * 34 + Math.sin((x / 3072) * 6.283 * 5 + 1) * 14, p = ramp(0x24543c, 0x3f7f3e, 0x77ab3e, 0xb8d650, 0xf2f59a), bk = barkOf(ramp(0x3a4a34, 0x6e7448, 0xa89e64, 0xe2d090), { L });
    const back = new Buf(3072, 1008, true); treeline(back, (x) => y0(x) - 12, 190, p, { seed: 11, n: 30, L, trunk: hex(0x5d7a4c) }); back.haze(hz, 0.52); b.over(back);
    for (const [x, h, s] of [[330, 620, 41], [1180, 540, 47], [1900, 680, 53], [2620, 560, 59]]) bigTree(b, x, y0(x) + 10, h, { seed: s, L, bark: bk, pal: p, can: 0.105, rad: 0.045, den: 1.4 });
    ground(b, y0, p, { seed: 4, L }); b.haze(hz, (x, y) => 0.26 + 0.34 * step(560, 760, y)); shafts(b, [[300, 60], [520, 34, 0.7], [1500, 80], [1760, 40, 0.8], [2500, 70], [2840, 40, 0.6]], hex(0xfff6b8), 0.42, 0.4); b.blur(1); out.mid = b; }
  { const b = new Buf(4096, 1344, true), hz = hex(0xcfe08a), p = ramp(0x0f2f22, 0x1f5230, 0x3f8233, 0x86b53a, 0xd6e35c, 0xfbf7a6), bk = barkOf(ramp(0x1d1c18, 0x43392a, 0x786043, 0xb59662, 0xecd392), { L, moss: ramp(0x1f4a24, 0x4f8a2e, 0xa8c84a), mossAt: 0.5 }), y0 = (x) => 1010 + Math.sin((x / 4096) * 6.283 * 2 + 2) * 46 + Math.sin((x / 4096) * 6.283 * 7) * 16;
    for (const [x, h, s, l] of [[620, 1080, 71, 0.1], [1560, 760, 76, -0.1], [2750, 1120, 83, -0.08], [3560, 820, 88, 0.12]]) bigTree(b, x, y0(x) + 16, h, { seed: s, L, bark: bk, pal: p, can: 0.105, rad: 0.05, lean: l, den: 1.5, leaf: [17, 5.6] });
    const r = new Rng(9); for (let i = 0; i < 26; i++) { const x = r.r(4096), k = r.r(60, 150); canopy(b, x, y0(x) - k * 0.4, k * 1.3, k * 0.8, p, { seed: 300 + i, L, clump: 30, leaf: [13, 4.4], den: 1.5, bias: -0.04 }); }
    ground(b, y0, p, { seed: 8, L, blades: 5200, h: 34 }); for (let i = 0; i < 90; i++) { const x = r.r(4096), y = y0(x) + r.r(-12, 60); flower(b, x, y, r.r(4, 7), r.pick([hex(0xffffff), hex(0xffb7d5), hex(0xffe58a)]), r); }
    b.haze(hz, (x, y) => 0.12 + 0.2 * step(700, 1040, y)); out.near = b; }
  return out;
}
export function DatHoang() {
  const L = [0.62, -0.5], out = {}, sunX = 640;
  { const b = new Buf(1024, 672, true), g = gradV([[0, hex(0x12101f)], [170, hex(0x2a2340)], [300, hex(0x5a3f5e)], [390, hex(0xa9646a)], [430, hex(0xd98a6c)], [672, hex(0x8a5a62)]]); b.fill((x, y) => g(y));
    const p = ramp(0x1b172b, 0x30283f, 0x5b4458, 0xa06a6c, 0xf0a47c); for (const [x, y, w, h, s] of [[180, 190, 460, 120, 3], [620, 130, 520, 110, 5], [930, 250, 340, 80, 8], [420, 300, 420, 60, 11], [800, 335, 360, 44, 17]]) cloud(b, x, y, w, h, p, { seed: s, n: 60, L: [(sunX - x) / 500, 0.8], a: 0.8, soft: 0.35, n: 90 });
    wisps(b, 180, 420, hex(0xe89a78), 0.3, { seed: 14, st: 11 }); glow(b, sunX, 398, 330, hex(0xffa070), 0.5, 1.7); b.shape(sunX - 40, 350, sunX + 40, 440, (x, y) => Math.hypot(x - sunX, y - 396) - 27, (x, y) => [1, 0.8, 0.62, 0.9]); glow(b, sunX, 396, 90, hex(0xffd0a0), 0.6); b.blur(1); out.sky = b; }
  { const b = new Buf(2048, 672, true), hz = hex(0xb27474); mountains(b, 430, 170, ramp(0x352c44, 0x5a4458, 0x8c6068, 0xd08a76), hz, { seed: 23, per: 5, L: [1, -0.6], sharp: 2 }); b.haze(hz, 0.4); mountains(b, 455, 80, ramp(0x2c2438, 0x4c3a4c, 0x7c545c, 0xb87468), hz, { seed: 31, per: 9, L: [1, -0.6] });
    const c = new Buf(2048, 672, true), bk = barkOf(ramp(0x3a2e42, 0x5a4350, 0x9a6a68), { L }); for (const [x, h, s] of [[300, 260, 5], [1050, 330, 9], [1640, 230, 14]]) deadTree(c, x, 462, h, s, bk); husk(c, 700, 470, 190, ramp(0x3a2e42, 0x6a4a56, 0xb07468), 3); husk(c, 1840, 470, 150, ramp(0x3a2e42, 0x6a4a56, 0xb07468), 8); c.haze(hz, (x, y) => 0.42 + 0.5 * step(330, 470, y)); b.over(c); b.fill((x, y) => [...hz, step(400, 540, y) * 0.8]); b.blur(1); out.far = b; }
  { const b = new Buf(3072, 1008, true), hz = hex(0x7a5464), y0 = (x) => 712 + Math.sin((x / 3072) * 6.283 * 2) * 30 + Math.sin((x / 3072) * 6.283 * 5 + 1) * 18 - 26 * ridge((x / 3072) * 12, 3, 5, 3, 12), p = ramp(0x1c1828, 0x352a3a, 0x5c4450, 0x9a6a64, 0xe0a07c), bk = barkOf(ramp(0x1c1828, 0x3c2e3c, 0x75505a, 0xc88a74), { L });
    for (const [x, h, s] of [[260, 520, 21], [1500, 640, 25], [2380, 560, 33]]) deadTree(b, x, y0(x) + 8, h, s, bk); husk(b, 900, y0(900) + 16, 420, p, 4); husk(b, 1980, y0(1980) + 14, 300, p, 9); husk(b, 2800, y0(2800) + 14, 380, p, 12);
    ruinArch(b, 610, y0(610) + 20, 300, p, 3); ruinArch(b, 2130, y0(2130) + 20, 260, p, 6);
    rockFill(b, 0, 3072, y0, p, { seed: 5, size: 96, L, edge: 18, rim: 0.3, bias: -0.1, fall: 300 }); b.haze(hz, (x, y) => 0.3 + 0.4 * step(560, 760, y)); b.blur(1); out.mid = b; }
  { const b = new Buf(4096, 1344, true), hz = hex(0x4e3a52), p = ramp(0x0a0912, 0x1a1624, 0x332838, 0x5e4650, 0xa67468, 0xf0b088), bk = barkOf(ramp(0x0a0912, 0x1e1826, 0x42323e, 0x86605e, 0xe0a07c), { L }), y0 = (x) => 1040 + Math.sin((x / 4096) * 6.283 * 2 + 2) * 40 - 70 * ridge((x / 4096) * 16, 3, 15, 3, 16);
    for (const [x, h, s] of [[520, 900, 41], [1900, 760, 48], [3250, 980, 52]]) deadTree(b, x, y0(x) + 12, h, s, bk); husk(b, 1250, y0(1250) + 20, 520, p, 14); husk(b, 2600, y0(2600) + 20, 420, p, 19);
    rockFill(b, 0, 4096, y0, p, { seed: 9, size: 128, L, edge: 14, rim: 0.4, bias: -0.12, fall: 340 }); const r = new Rng(3); for (let i = 0; i < 420; i++) { const x = r.r(4096); grass(b, x, y0(x) + r.r(0, 30), r.i(3, 8), r.r(16, 44), p, { rng: r, bias: -0.05, w: 14, lean: 0.25 }); }
    b.haze(hz, (x, y) => 0.12 + 0.24 * step(700, 1080, y)); out.near = b; }
  return out;
}
/** Cây chết: thân vặn, cành trơ, rễ rủ. */
export function deadTree(b, x, y, h, seed, bark) { const r = new Rng(seed), rad = h * 0.05, lean = r.g() * 0.25, tips = [];
  for (const s of [-1, -0.5, 0.45, 1]) limb(b, [[x + s * rad * 0.4, y - rad * 2.6, rad * 0.6], [x + s * rad * 1.5, y - rad * 0.5, rad * 0.4], [x + s * rad * r.r(2.4, 3.6), y + rad * 0.5, rad * 0.12]], bark);
  limb(b, [[x, y, rad * 1.4], [x + lean * h * 0.1, y - h * 0.12, rad], [x + lean * h * 0.3, y - h * 0.24, rad * 0.86], [x + lean * h * 0.38, y - h * 0.34, rad * 0.8]], bark);
  for (const q of [-0.95, -0.25, 0.55, 1.15]) branch(b, x + lean * h * 0.38, y - h * 0.33, -Math.PI / 2 + lean + q + r.g() * 0.2, h * r.r(0.17, 0.25), rad * r.r(0.4, 0.62), 3, bark, { rng: r, wob: 0.42, spread: 0.95, kids: 3, up: 0.5, tipDep: 0, taper: 0.55 }, tips);
  for (const t of tips) if (r.ok(0.25)) { const l = h * r.r(0.04, 0.12); limb(b, [[t[0], t[1], 0.8], [t[0] + r.g() * 4, t[1] + l * 0.5, 0.6], [t[0] + r.g() * 6, t[1] + l, 0.3]], bark); } return tips; }
/** Đài hoa khô khổng lồ: thân cong, các cánh héo quắp, gân nổi. */
export function husk(b, x, y, h, pal, seed) { const r = new Rng(seed), dir = r.ok(0.5) ? 1 : -1, pts = []; let X = x, Y = y, a = -Math.PI / 2 - dir * 0.12; const n = 14; for (let i = 0; i <= n; i++) { pts.push([X, Y, h * 0.035 * (1 - i / n * 0.45)]); a += dir * 0.045 * (1 + (i / n) * 3.4); X += Math.cos(a) * h / n * 0.85; Y += Math.sin(a) * h / n * 0.85; }
  const bark = barkOf(pal, { L: [0.6, -0.5], seed }), [hx, hy] = pts[n]; const petal = (an, len, wd, k) => { const ca = Math.cos(an), sa = Math.sin(an); b.shape(hx - len * 1.2, hy - len * 1.2, hx + len * 1.2, hy + len * 1.2, (px, py) => { const dx = px - hx, dy = py - hy, u = (dx * ca + dy * sa) / len; if (u < 0 || u > 1) return 9; const v = -dx * sa + dy * ca - Math.sin(u * 2.4) * len * k; return Math.abs(v) - wd * Math.pow(Math.sin(Math.PI * Math.pow(u, 0.7)), 0.7) * (1 + 0.1 * Math.sin(u * 40)); }, (px, py) => { const dx = px - hx, dy = py - hy, u = (dx * ca + dy * sa) / len, v = (-dx * sa + dy * ca - Math.sin(u * 2.4) * len * k) / wd; return pal(clamp(0.24 + u * 0.2 - v * 0.28 * dir + (Math.abs((v * 4) % 1) < 0.18 ? -0.12 : 0) + (fbm(px * 0.05, py * 0.05, seed, 3) - 0.5) * 0.5)); }); };
  for (const q of [-0.9, 0.95, -0.45, 0.5, 0]) petal(a + q, h * r.r(0.32, 0.42), h * 0.062, -q * 0.24); limb(b, pts, bark); b.shape(hx - h * 0.07, hy - h * 0.07, hx + h * 0.07, hy + h * 0.07, (px, py) => Math.hypot(px - hx, py - hy) - h * 0.055, (px, py) => pal(clamp(0.35 + (px - hx) / h * 3))); }
/** Cổng vòm đá vỡ. */
export function ruinArch(b, x, y, h, pal, seed) { const w = h * 0.42, t = h * 0.1; b.shape(x - w - t, y - h, x + w + t, y, (px, py) => { const dy = py - (y - h * 0.55), R = Math.hypot(px - x, dy * 0.95), o = dy < 0 ? Math.abs(R - w) - t : Math.abs(Math.abs(px - x) - w) - t; const br = (fbm(px / h * 4 + seed, py / h * 4, seed, 3) - 0.5) * h * 0.12; const cut = px > x + w * 0.1 && py < y - h * 0.62 ? 20 : -99; return Math.max(o + Math.max(0, br), cut); }, (px, py) => { const row = Math.floor(py / (h * 0.06)), m = ((py % (h * 0.06)) + 0) < 1.6 || ((px + (row & 1) * h * 0.05) % (h * 0.1)) < 1.4; return pal(clamp(0.4 + (px - x) / w * 0.12 + (fbm(px * 0.04, py * 0.04, seed, 4) - 0.5) * 0.7 - (m ? 0.14 : 0))); }); }
export function flower(b, x, y, r0, c, r) { for (let k = 0; k < 5; k++) leaf(b, x, y, (k / 5) * 6.283 + r.r(0.4), r0, r0 * 0.42, c); b.shape(x - 2, y - 2, x + 2, y + 2, (X, Y) => Math.hypot(X - x, Y - y) - r0 * 0.24, () => [1, 0.8, 0.3]); }
/** Sườn đồi cỏ: nền tô theo độ dốc và nhiễu, mép cỏ mọc lởm chởm. */
export function ground(b, y0, pal, { seed = 1, L = [-0.5, -0.8], blades = 2200, h = 22, bias = 0 } = {}) {
  const P = Math.round(b.w / 90); for (let x = 0; x < b.w; x++) { const t = y0(x); for (let y = Math.max(0, Math.floor(t)); y < b.h; y++) { const n = fbm((x / b.w) * P, y / 60, seed, 4, P), d = y - t, c = pal(clamp(0.34 + 0.4 * Math.exp(-d / 70) + (n - 0.5) * 0.7 - clamp(d / 400) * 0.25 + bias)); b.px(x, y, c[0], c[1], c[2], clamp(d + 0.5)); } }
  const r = new Rng(seed * 7); for (let i = 0; i < blades; i++) { const x = r.r(b.w), k = Math.pow(r.r(), 2), y = y0(x) + k * 240 + 4; const n = fbm((x / b.w) * P, y / 60, seed, 4, P); leaf(b, x, y, -Math.PI / 2 + r.g() * 0.7, h * r.r(0.5, 1.1), 2.2, pal(clamp(0.42 + (n - 0.5) * 0.9 - k * 0.2 + r.g() * 0.15 + bias))); }
}
