// @ts-check
// Shared helpers for the SON world vistas: noise, masses from profiles, glowing veins, painted motion phases.
import { valueNoise, hash2, shapeFn, formRelief, paintSurface, patternOf, layerStack, rampAt } from '../engine/pixelcore.js';

/** the layer stack every vista uses: Unity groups by name, back → front */
export function vistaStack(haze) {
  return layerStack({
    planes: [{ name: 'midwall', z: 0.68 }, { name: 'valley', z: 0.74 }, { name: 'mid', z: 0.8 }, { name: 'far', z: 0.86 }, { name: 'clouds', z: 0.92 }],
    near: [{ name: 'nearwall', z: 0.2, parallax: 1.1 }],
    sky: true,
    haze,
  });
}

/** fractal noise 0..1 @param {number} x @param {number} y @param {number} seed @param {number} [oct] */
export function fbm(x, y, seed, oct = 4) {
  let a = 0, w = 0.5, f = 1, s = 0;
  for (let i = 0; i < oct; i++) { a += valueNoise(x * f, y * f, seed + i * 17) * w; s += w; w *= 0.5; f *= 2.03; }
  return a / s;
}
/** ridged noise 0..1 (sharp crests) */
export function ridged(x, y, seed, oct = 3) {
  let a = 0, w = 0.5, f = 1, s = 0;
  for (let i = 0; i < oct; i++) { const r = 1 - Math.abs(valueNoise(x * f, y * f, seed + i * 31) * 2 - 1); a += r * r * w; s += w; w *= 0.5; f *= 2.1; }
  return a / s;
}
export const clamp = (v, a, b) => (v < a ? a : v > b ? b : v);
export const lerp = (a, b, t) => a + (b - a) * t;
export const smooth = (e0, e1, x) => { const t = clamp((x - e0) / (e1 - e0), 0, 1); return t * t * (3 - 2 * t); };

/** a top profile (Int16Array of y per column) from a function of x */
export function profile(w, fn) { const t = new Int16Array(w); for (let x = 0; x < w; x++) t[x] = Math.round(fn(x)); return t; }

/**
 * A lit ORGANIC MASS filling from a top profile down to a bottom profile (or the layer's foot).
 * @param {any} L layer @param {Int16Array} top @param {{ ramp: number[], body: number, seed: number, bottom?: Int16Array | number,
 *  pattern?: any, detail?: number, round?: number, bumps?: any, ledges?: any, z?: number, occ?: number, x0?: number, x1?: number,
 *  wear?: number, light?: any, tilt?: number[] }} o
 */
export function massFromTop(L, top, o) {
  const x0 = o.x0 ?? 0, x1 = o.x1 ?? L.w;
  const bot = o.bottom;
  const shape = shapeFn(x0, 0, x1 - x0, L.h, (x, y) => {
    const b = bot === undefined ? L.h : typeof bot === 'number' ? bot : bot[x];
    return y >= top[x] && y < b ? 1 : 0;
  });
  return massShape(L, shape, o);
}

/** a lit organic mass for any shape */
export function massShape(L, shape, o) {
  const form = formRelief({ shape, round: o.round ?? 14, bumps: o.bumps ?? [[0.03, 6], [0.09, 2]], ledges: o.ledges, seed: o.seed, tilt: o.tilt });
  paintSurface(L, shape, form, {
    ramp: o.ramp, body: o.body, pattern: o.pattern ?? patternOf('grain', { cell: [40, 6], small: 0.02, seed: o.seed + 3 }),
    detail: o.detail ?? 1, wear: o.wear ?? 0.2, seed: o.seed, occ: o.occ ?? 0, light: o.light,
  }, o.z !== undefined ? { z: o.z } : undefined);
  return shape;
}

/**
 * A meandering glowing line (lava river, ember vein, light crack). `phase` moves bright pulses along it (painted
 * motion: frame k of n). Returns the points walked.
 * @param {any} L @param {{ pts: number[][], width: number[] | number, colors: number[], emis: number[], seed: number,
 *   phase?: number, period?: number, wiggle?: number, z?: number, flow?: number }} o colors dark → hot
 */
export function glowPath(L, o) {
  const pts = o.pts, out = [];
  let s = 0;
  const per = o.period ?? 26, ph = o.phase ?? 0, wig = o.wiggle ?? 3, flow = o.flow ?? 1;
  for (let i = 0; i < pts.length - 1; i++) {
    const [ax, ay] = pts[i], [bx, by] = pts[i + 1];
    const len = Math.max(1, Math.hypot(bx - ax, by - ay));
    for (let t = 0; t < len; t += 0.5) {
      const u = t / len, gx = ax + (bx - ax) * u, gy = ay + (by - ay) * u;
      const n = (valueNoise(s * 0.05, 0.5, o.seed) - 0.5) * 2 * wig;
      const nx = -(by - ay) / len, ny = (bx - ax) / len;
      const x = gx + nx * n, y = gy + ny * n;
      const wv = Array.isArray(o.width) ? lerp(o.width[0], o.width[1], (i + u) / (pts.length - 1)) : o.width;
      const w = Math.max(1, Math.round(wv * (0.8 + 0.4 * valueNoise(s * 0.11, 2.5, o.seed + 5))));
      // a pulse travels along the path: hot where (s − phase·per) mod per is small
      const m = (((s * flow - ph * per) % per) + per) % per / per;
      const hot = m < 0.18 ? 2 : m < 0.45 ? 1 : 0;
      for (let k = 0; k < w; k++) {
        const ox = Math.round(x + nx * (k - (w - 1) / 2)), oy = Math.round(y + ny * (k - (w - 1) / 2));
        const edge = w > 2 && (k === 0 || k === w - 1);
        const ci = clamp(hot - (edge ? 1 : 0), 0, o.colors.length - 1);
        L.brush({ emis: o.emis[ci], z: o.z ?? L.zb / 255 - 0.004 });
        L.put(ox, oy, o.colors[ci]);
      }
      out.push(x, y);
      s += 0.5;
    }
  }
  L.brush({ emis: 0 });
  return out;
}

/** points of a wandering path from a to b with lateral noise */
export function wander(ax, ay, bx, by, n, amp, seed) {
  const pts = [];
  for (let i = 0; i <= n; i++) {
    const t = i / n, j = i === 0 || i === n ? 0 : (hash2(i, 3, seed) - 0.5) * 2 * amp;
    const len = Math.hypot(bx - ax, by - ay) || 1, nx = -(by - ay) / len, ny = (bx - ax) / len;
    pts.push([ax + (bx - ax) * t + nx * j, ay + (by - ay) * t + ny * j]);
  }
  return pts;
}

/** paint px only where empty (useful for fills behind) */
export function rampStep(R, i) { return rampAt(R, i); }

/** quantise a 0..1 noise to a ramp index around body */
export function noiseTone(R, body, v, spread = 2) { return rampAt(R, Math.round(body + (v - 0.5) * 2 * spread)); }
