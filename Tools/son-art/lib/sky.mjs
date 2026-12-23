import { Buf, clamp, lerp, sm, step, TAU, Rng, noise, fbm, ridge, worley, mix, hex, ramp, mod } from './buf.mjs';
/** Đám mây dựng bằng nhiều cụm tròn có pháp tuyến; pal tối → sáng. */
export function cloud(b, cx, cy, w, h, pal, o = {}) {
  const r = new Rng(o.seed ?? 1), L = o.L ?? [-0.5, -0.8], n = o.n ?? 46, ps = [];
  for (let i = 0; i < n; i++) { const u = r.r(-1, 1), env = Math.sqrt(1 - u * u) * (0.65 + 0.35 * Math.sin(u * 5 + (o.seed ?? 1))), v = r.r(0, 1); ps.push([cx + u * w * 0.5, cy - v * h * env, h * r.r(0.16, 0.34) * (1.15 - v * 0.45) * (0.5 + 0.6 * env), v]); }
  ps.sort((a, c) => a[1] - c[1]); // trên trước, dưới sau: bụng mây che
  const x0 = Math.floor(cx - w * 0.75), x1 = Math.ceil(cx + w * 0.75), y0 = Math.max(0, Math.floor(cy - h * 1.6)), y1 = Math.min(b.h - 1, Math.ceil(cy + h * 0.5)), W = x1 - x0 + 1, HH = y1 - y0 + 1; if (HH <= 0) return;
  const A = new Float32Array(W * HH), T = new Float32Array(W * HH);
  for (const [px, py, pr, v] of ps) for (let y = Math.max(y0, Math.floor(py - pr * 1.3)); y <= Math.min(y1, py + pr * 1.3); y++) for (let x = Math.max(x0, Math.floor(px - pr * 1.3)); x <= Math.min(x1, px + pr * 1.3); x++) {
    const nn = (fbm(x / (pr * 0.5), y / (pr * 0.5), 5, 3) - 0.5) * 0.62, dx = (x - px) / pr, dy = (y - py) / pr, d = Math.hypot(dx, dy) + nn; if (d >= 1) continue; const a = step(1, o.soft ?? 0.78, d), i = (y - y0) * W + x - x0; const lit = clamp(0.42 + 0.36 * (dx * L[0] + dy * L[1]) / Math.max(0.6, d) * Math.min(1, d * 1.3) + (cy - y) / h * 0.3 - nn * 0.25); T[i] = lerp(T[i], lit, a * 0.85); A[i] = A[i] + (1 - A[i]) * a; }
  for (let y = 0; y < HH; y++) for (let x = 0; x < W; x++) { const i = y * W + x; if (A[i] <= 0) continue; const base = step(cy + h * 0.32, cy - h * 0.1, y + y0), c = pal(T[i]); b.px(x + x0, y + y0, c[0], c[1], c[2], A[i] * base * (o.a ?? 1)); }
}
/** Mây dải mỏng trôi ngang. */
export function wisps(b, y0, y1, c, a, o = {}) { const P = o.per ?? 5, s = o.seed ?? 3, st = o.st ?? 5; return b.fill((x, y) => { if (y < y0 || y > y1) return null; const e = step(y0, lerp(y0, y1, 0.35), y) * step(y1, lerp(y0, y1, 0.65), y), n = fbm((x / b.w) * P + fbm((x / b.w) * P * 2, (y / b.w) * P * st, s + 9, 3, P * 2) * 0.35, (y / b.w) * P * st, s, 5, P); const k = step(o.lo ?? 0.5, o.hi ?? 0.72, n) * a * e; return k > 0 ? [...(typeof c === 'function' ? c(x, y) : c), k] : null; }); }
export { Buf, clamp, lerp, sm, step, TAU, Rng, noise, fbm, ridge, worley, mix, hex, ramp, mod };
