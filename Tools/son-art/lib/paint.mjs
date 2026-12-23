// Nét cọ dựng hình: lá, chùm lá, cành, thân cây, đá, cỏ, dây leo. Ánh sáng tính từ hướng L (x, y xuống), màu lấy theo dải (tối → sáng).
import { clamp, lerp, sm, step, TAU, Rng, noise, fbm, ridge, worley, mix } from './buf.mjs';
/** Một chiếc lá nhọn hai đầu; nửa trên sáng hơn nửa dưới để có gân. */
export function leaf(b, x, y, an, len, wid, c, a = 1, curl = 0) {
  const ca = Math.cos(an), sa = Math.sin(an), R = len + 2, x0 = Math.floor(Math.min(x, x + ca * len) - wid - 1), x1 = Math.ceil(Math.max(x, x + ca * len) + wid + 1), y0 = Math.floor(Math.min(y, y + sa * len) - wid - 1), y1 = Math.ceil(Math.max(y, y + sa * len) + wid + 1);
  for (let j = y0; j <= y1; j++) for (let i = x0; i <= x1; i++) { const dx = i - x, dy = j - y, u = (dx * ca + dy * sa) / len; if (u < 0 || u > 1) continue; const v = -dx * sa + dy * ca - curl * u * u * len, w = wid * Math.pow(Math.sin(Math.PI * Math.pow(u, 0.75)), 0.85), k = w + 0.5 - Math.abs(v); if (k <= 0) continue; const s = v < 0 ? 1.1 : 0.88; b.px(i, j, c[0] * s, c[1] * s, c[2] * s, a * Math.min(1, k)); }
}
/**
 * Tán lá: nhiều cụm cầu, mỗi cụm rải lá theo pháp tuyến. pal: hàm dải màu 0 (tối) → 1 (nắng rọi).
 * o: { L:[x,y], leaf:[dài,rộng], den, seed, droop, clump, gap }
 */
export function canopy(b, cx, cy, rx, ry, pal, o = {}) {
  const r = new Rng(o.seed ?? 1), L = o.L ?? [-0.5, -0.85], [ll, lw] = o.leaf ?? [11, 3.4], n = o.n ?? Math.round(14 + (rx * ry) / ((o.clump ?? 34) ** 2) * 2.4), cs = [];
  for (let i = 0; i < n; i++) { const a = r.r(TAU), q = Math.sqrt(r.r(0.02, 1)), k = o.clump ?? 34; cs.push({ x: cx + Math.cos(a) * q * rx * 0.86, y: cy + Math.sin(a) * q * ry * 0.82, r: k * r.r(0.65, 1.25), z: r.r() - q * 0.25 }); }
  cs.sort((a, c) => a.z - c.z);
  cs.forEach((c, i) => {
    const dep = i / n, m = Math.round(((c.r * c.r) / (ll * lw)) * (o.den ?? 1.5));
    const gx = (c.x - cx) / rx, gy = (c.y - cy) / ry, gl = 0.5 + 0.5 * (gx * L[0] + gy * L[1]);
    if (i < n * 0.6) for (let t = 0; t < c.r * 1.1; t++) { const a = r.r(TAU), q = Math.sqrt(r.r()) * c.r * 0.8, cc = pal(0.06 + dep * 0.12); leaf(b, c.x + Math.cos(a) * q, c.y + Math.sin(a) * q, r.r(TAU), ll * 1.5, lw * 1.8, cc); }
    const ls = []; for (let k = 0; k < m; k++) { const a = r.r(TAU), q = Math.sqrt(r.r()); ls.push([Math.cos(a) * q, Math.sin(a) * q]); }
    ls.sort((p, q) => q[1] - p[1] + (p[0] * L[0] - q[0] * L[0]) * 0.6 * 0);
    for (const [nx, ny] of ls) { const nl = nx * L[0] + ny * L[1], t = clamp(0.02 + dep * 0.18 + gl * 0.44 + nl * 0.36 + r.g() * 0.09 + (o.bias ?? 0)); const an = Math.atan2(ny * 0.7 + (o.droop ?? 0.35), nx) + r.g() * 0.9; leaf(b, c.x + nx * c.r, c.y + ny * c.r * 0.85, an, ll * r.r(0.65, 1.2), lw * r.r(0.75, 1.2), pal(t), 1, r.g() * 0.18); }
  });
}
/** Khúc cành thon theo chuỗi điểm [x,y,r]; bark(u dọc, v ngang -1..1, x, y) → [r,g,b]. */
export function limb(b, pts, bark, soft = 0.7) {
  let U = 0; for (let k = 0; k + 1 < pts.length; k++) { const [ax, ay, ar] = pts[k], [bx, by, br] = pts[k + 1], dx = bx - ax, dy = by - ay, ll = dx * dx + dy * dy || 1, L = Math.sqrt(ll), R = Math.max(ar, br) * 1.2;
    const x0 = Math.floor(Math.min(ax, bx) - R - 1), x1 = Math.ceil(Math.max(ax, bx) + R + 1), y0 = b.lo(Math.min(ay, by) - R - 1), y1 = b.hi(Math.max(ay, by) + R + 1);
    for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) { const t = clamp(((x - ax) * dx + (y - ay) * dy) / ll), px = x - ax - dx * t, py = y - ay - dy * t, d = Math.hypot(px, py), r0 = lerp(ar, br, t); if (d > r0 * 1.2 + soft) continue; const r = r0 > 12 ? r0 * (1 + (fbm(x / r0 * 0.9 + 3, y / r0 * 0.7, 91, 3) - 0.5) * 0.42) : r0; if (d > r + soft) continue; const s = (px * -dy + py * dx) / L; const c = bark(U + t * L, clamp(s / (r || 1), -1, 1), x, y, r); b.px(x, y, c[0], c[1], c[2], clamp((r + soft - d) / (2 * soft))); } U += L; }
}
/** Vỏ cây: thớ dọc, sáng phía L, ranh rêu tùy chọn. */
export const barkOf = (pal, { L = [-0.5, -0.85], seed = 3, moss = null, mossAt = 0.5, fib = 0.16, rough = 1 } = {}) => (u, v, x, y, r) => {
  const f = fbm(u * fib * 0.35 + 9, v * 2.6 * rough + 40, seed, 3), g = ridge(u * 0.03 + 5, v * 1.7 + 20, seed + 4, 2), lit = 0.5 + 0.5 * (v * (L[0] < 0 ? -1 : 1)) * 0.95; let c = pal(clamp(0.08 + lit * 0.5 + (f - 0.5) * 0.55 + (g - 0.6) * 0.35));
  if (moss) { const m = clamp((fbm(x * 0.03, y * 0.012, seed + 20, 4) - 1 + mossAt + lit * 0.3) * 3.2); if (m > 0) c = mix(c, moss(clamp(0.2 + lit * 0.6 + (f - 0.5) * 0.7)), m); } return c; };
/** Cây khung cành đệ quy; trả về danh sách ngọn để gắn tán. */
export function branch(b, x, y, an, len, rad, dep, bark, o, tips = []) {
  const r = o.rng, n = Math.max(3, Math.round(len / (rad * 1.6 + 5))), pts = [[x, y, rad]]; let a = an, X = x, Y = y;
  for (let i = 1; i <= n; i++) { a += r.g() * (o.wob ?? 0.22) + (o.up ?? 0) * Math.sin(-Math.PI / 2 - a) * 0.12; X += Math.cos(a) * len / n; Y += Math.sin(a) * len / n; pts.push([X, Y, lerp(rad, rad * (o.taper ?? 0.62), i / n)]); }
  const kids = dep <= 0 ? 0 : r.i(2, o.kids ?? 3), later = [];
  for (let k = 0; k < kids; k++) { const s = (k - (kids - 1) / 2) * (o.spread ?? 0.85) + r.g() * 0.3, at = k === 0 ? n : r.i(Math.ceil(n * 0.45), n), p = pts[at]; later.push([p[0], p[1], a + s, len * r.r(0.6, 0.85), p[2] * r.r(0.62, 0.85)]); }
  if (o.back) for (const q of later) branch(b, q[0], q[1], q[2], q[3], q[4], dep - 1, bark, o, tips);
  limb(b, pts, bark); if (!o.back) for (const q of later) branch(b, q[0], q[1], q[2], q[3], q[4], dep - 1, bark, o, tips);
  if (dep <= (o.tipDep ?? 0)) tips.push([X, Y, a, dep]); return tips;
}
/** Bụi cỏ / lá dài mọc từ gốc. */
export function grass(b, x, y, n, h, pal, o = {}) { const r = o.rng ?? new Rng(o.seed ?? 5); for (let i = 0; i < n; i++) { const k = (i + r.r()) / n, gx = x + (k - 0.5) * (o.w ?? h), an = -Math.PI / 2 + (k - 0.5) * (o.fan ?? 0.9) + r.g() * 0.25 + (o.lean ?? 0), l = h * r.r(0.5, 1), t = clamp(r.r(0.15, 0.9) + (o.bias ?? 0)); blade(b, gx, y, an, l, (o.wid ?? 2.2) * r.r(0.7, 1.2), pal, t, r.g() * (o.curl ?? 0.6)); } }
export function blade(b, x, y, an, len, wid, pal, t, curl) { const n = Math.max(4, Math.round(len)); let a = an, X = x, Y = y; for (let i = 0; i < n; i++) { const u = i / n, w = wid * (1 - u) * 0.5 + 0.35, c = pal(clamp(t * (0.35 + 0.75 * u))); for (let q = -Math.ceil(w); q <= Math.ceil(w); q++) { const k = clamp(w + 0.5 - Math.abs(q)); if (k > 0) b.px(Math.round(X + q * Math.sin(-a)), Math.round(Y), c[0], c[1], c[2], k); } a += (curl * 1.6) / n; X += Math.cos(a); Y += Math.sin(a); } }
/** Rêu / dây rủ xuống từ một điểm: sợi mảnh có lá con. */
export function vine(b, x, y, len, pal, o = {}) { const r = o.rng ?? new Rng(o.seed ?? 9); let X = x, ph = r.r(TAU); const st = o.leaf ?? 5; for (let i = 0; i < len; i++) { X = x + Math.sin(ph + i * 0.035) * (i / len) * (o.sway ?? 6); const c = pal(clamp(0.25 + r.g() * 0.06)), fd = clamp(i / Math.min(60, len * 0.3)); b.px(Math.round(X), Math.round(y + i), c[0], c[1], c[2], fd); if (o.thick && i < len * 0.6) b.px(Math.round(X) + 1, Math.round(y + i), c[0] * 0.8, c[1] * 0.8, c[2] * 0.8, fd); if (st && i % 3 === 0 && r.ok(0.85 * fd)) { const s = r.ok(0.5) ? 1 : -1, k = 1 - (i / len) * 0.6; leaf(b, X, y + i, Math.PI / 2 - s * r.r(0.3, 1.1), st * k * r.r(0.7, 1.3), st * 0.3 * k + 0.4, pal(clamp(r.r(0.25, 0.85) - (s > 0 ? 0.12 : 0) + (o.bias ?? 0)))); } } }
/** Mảng đá: đa giác lồi lõm theo hàm bao, mặt vát kiểu voronoi. sil(x) → y đỉnh. */
export function rockFill(b, x0, x1, sil, pal, o = {}) {
  const L = o.L ?? [-0.5, -0.85], s = o.seed ?? 1, k = o.size ?? 60, per = b.wrap ? b.w : 0, P = per ? Math.round(per / k) : 0, q = per ? P / per : 1 / k, bot = o.bot ?? (() => b.h);
  const ht = (x, y) => { const w = worley(x * q + (fbm(x * q * 2, y * q * 2, s + 3, 2, P * 2) - 0.5) * 0.6, y * q * (o.sq ?? 1.3), s, P), w2 = worley(x * q * 3, y * q * 3, s + 1, P * 3); return (w.id * 0.5 + w.ax * (w.id - 0.5) * 1.6 + w.ay * 0.5 + Math.min(w.e, 0.25) * 1.4) * 22 + (w2.id * 0.5 + Math.min(w2.e, 0.2)) * 5 + fbm(x * q * 8, y * q * 8, s + 2, 2, P * 8) * 4; };
  for (let x = Math.floor(x0); x < x1; x++) { const y0 = sil(x), y1 = bot(x); let hp = 0; for (let y = Math.max(0, Math.floor(y0)); y < Math.min(b.h, y1); y++) { const h = ht(x, y), nx = h - ht(x + 1.5, y), ny = h - ht(x, y + 1.5), n = 1 / Math.hypot(nx, ny, 3.2), li = (-nx * L[0] - ny * L[1] + 1.6) * n, top = Math.exp(-(y - y0) / (o.edge ?? 26)); const t = clamp(0.1 + li * 0.52 + top * (o.rim ?? 0.35) - clamp((y - y0) / (o.fall ?? 500)) * 0.4 + (o.bias ?? 0)); const c = pal(t); b.px(x, y, c[0], c[1], c[2], clamp(y - y0 + 0.5) * clamp(y1 - y)); } }
}
export function gradV(stops) { return (y) => { for (let i = 0; i + 1 < stops.length; i++) if (y <= stops[i + 1][0]) return mix(stops[i][1], stops[i + 1][1], sm(clamp((y - stops[i][0]) / (stops[i + 1][0] - stops[i][0])))); return stops[stops.length - 1][1]; }; }
export function glow(b, cx, cy, r, c, a, pow = 2) { const x0 = Math.floor(cx - r), x1 = Math.ceil(cx + r); for (let y = b.lo(cy - r); y <= b.hi(cy + r); y++) for (let x = x0; x <= x1; x++) { const d = Math.hypot(x - cx, y - cy) / r; if (d >= 1) continue; const k = Math.pow(1 - d, pow) * a; b.px(x, y, c[0], c[1], c[2], k); } }
/** Tia sáng xiên: dải mờ đi từ trên xuống, a = độ đậm. */
export function shafts(b, list, col, slope, a = 0.2) { for (const [x, w, k = 1, y0 = 0, len = b.h] of list) for (let y = Math.max(0, y0 | 0); y < Math.min(b.h, y0 + len); y++) { const v = (y - y0) / len, ww = w * (1 + v * 0.6), X = x + (y - y0) * slope, f = a * k * Math.pow(1 - v, 1.3) * step(0, 0.06, v); for (let i = Math.floor(-ww); i <= ww; i++) { const e = 1 - Math.abs(i) / ww; b.px(Math.round(X + i), y, col[0], col[1], col[2], f * e * e * (3 - 2 * e)); } } }
export { clamp, lerp, sm, step, TAU, Rng, noise, fbm, ridge, worley, mix };
