// Nhạc cụ tổng hợp: mỗi hàm nhận (cao độ MIDI, độ dài giây, hạt giống) và trả về một nốt mono.
import { TAU, midi, noise, svf, lp, hp, rng, clamp } from './dsp.mjs';
export const SR = 32000;
const buf = (sec) => new Float32Array(Math.ceil(sec * SR));

/** dây gảy Karplus-Strong: bright 0..1, sus = giây tắt còn 1/1000 */
function pluck(m, dur, seed, bright, sus, body, pos = 0.18) {
  const f = midi(m), T = Math.min(dur + sus * 0.6, sus * 1.2), x = buf(T), per = SR / f, dl = 0.5 - 0.5 * bright, L = Math.max(2, Math.floor(per - dl)), frac = per - dl - L, d = new Float32Array(L + 1), z = lp(noise(seed, L + 1), 900 + 9000 * bright, SR);
  const c = Math.max(1, Math.floor(L * pos)); for (let i = 0; i <= L; i++) d[i] = z[i] - z[(i + c) % (L + 1)];
  let mx = 1e-6; for (const v of d) mx = Math.max(mx, Math.abs(v)); for (let i = 0; i <= L; i++) d[i] /= mx;
  const g = 10 ** (-3 / (f * sus)); let p = 0, y1 = 0;
  for (let i = 0; i < x.length; i++) { const a = d[p], b = d[(p + 1) % (L + 1)], s = a + (b - a) * (1 - frac); const y = (s * (0.5 + 0.5 * bright) + y1 * (0.5 - 0.5 * bright)) * g; y1 = s; x[i] = a; d[p] = y; p = p + 1 > L ? 0 : p + 1; }
  if (body) { const b = svf(Float32Array.from(x), body, 1.4, SR, 'bp'); for (let i = 0; i < x.length; i++) x[i] = x[i] * 0.7 + b[i] * 0.9; }
  const rel = Math.floor(0.12 * SR), end = Math.min(x.length, Math.floor((dur + sus * 0.6) * SR)); for (let i = 0; i < rel; i++) { const j = end - 1 - i; if (j >= 0) x[j] *= i / rel; }
  return x;
}
/** nốt cộng từng thành phần: parts = [[tỉ lệ, biên độ, tốc độ tắt]] */
function additive(m, T, parts, atk = 0.002) { const f = midi(m), x = buf(T); for (const [q, a, k] of parts) { const w = TAU * f * q / SR; if (f * q > SR * 0.45) continue; for (let i = 0; i < x.length; i++) x[i] += Math.sin(w * i) * a * Math.exp(-i / SR * k); } const n = atk * SR; for (let i = 0; i < n; i++) x[i] *= i / n; const r = 0.05 * SR; for (let i = 0; i < r; i++) x[x.length - 1 - i] *= i / r; return x; }
/** nốt ngân: các sóng lệch nhau, env mềm; wave(p, i) nhận pha 0..1 */
function sustain(m, dur, atk, rel, voices, det, wave, vib = 0, vr = 5.2) {
  const f = midi(m), x = buf(dur + rel), r = rng(Math.floor(m * 77 + voices)); const ph = Array.from({ length: voices }, () => r()), df = Array.from({ length: voices }, (_, i) => 1 + det * (voices > 1 ? (i / (voices - 1)) * 2 - 1 : 0));
  for (let i = 0; i < x.length; i++) { const t = i / SR, v = 1 + vib * clamp((t - 0.25) * 2, 0, 1) * Math.sin(TAU * vr * t); let s = 0; for (let k = 0; k < voices; k++) { ph[k] += f * df[k] * v / SR; if (ph[k] >= 1) ph[k] -= 1; s += wave(ph[k], i); } x[i] = s / Math.sqrt(voices) * Math.min(1, t / atk) * (t > dur ? Math.max(0, 1 - (t - dur) / rel) ** 1.5 : 1); }
  return x;
}
const saw = (p) => 2 * p - 1;
const form = (x, fs) => { const o = new Float32Array(x.length); for (const [f, q, g] of fs) { const b = svf(Float32Array.from(x), f, q, SR, 'bp'); for (let i = 0; i < o.length; i++) o[i] += b[i] * g; } return o; };

export const INST = {
  guitar: (m, d, s) => pluck(m, d, s, 0.42, 2.2, 190),
  tranh: (m, d, s) => pluck(m, d, s, 0.86, 1.9, 520, 0.09),
  harp: (m, d, s) => pluck(m, d, s, 0.6, 2.6, 300, 0.32),
  ty: (m, d, s) => pluck(m, d, s, 0.95, 0.8, 760, 0.06),
  piano: (m, d, s) => { const B = 0.0004, k0 = 0.55 + Math.max(0, m - 48) * 0.035, x = additive(m, Math.min(d + 0.9, 5), Array.from({ length: 9 }, (_, i) => { const n = i + 1; return [n * Math.sqrt(1 + B * n * n), 0.62 / n ** (1.25 + (72 - Math.min(72, m)) * -0.006), k0 * (1 + i * 0.42)]; }), 0.003); const h = lp(noise(s, 900), 1800, SR); for (let i = 0; i < 900; i++) x[i] += h[i] * 0.16 * Math.exp(-i / 160); const e = Math.floor(d * SR); for (let i = e; i < x.length; i++) x[i] *= Math.exp(-(i - e) / SR * 5); return x; },
  celesta: (m, d) => additive(m, 1.9, [[1, 0.8, 2.4], [2.001, 0.1, 3.4], [4.02, 0.26, 6], [8.1, 0.06, 13]]),
  chime: (m, d) => additive(m, 3, [[0.5, 0.18, 0.9], [1, 0.6, 1.3], [1.5, 0.2, 1.7], [2.01, 0.34, 2], [2.76, 0.22, 2.8], [5.4, 0.08, 5]]),
  litho: (m, d) => additive(m, 1.3, [[1, 0.9, 3.6], [2.76, 0.4, 8], [4.9, 0.18, 15], [8.2, 0.08, 26]], 0.001),
  marimba: (m, d) => additive(m, 0.9, [[1, 0.95, 5.5], [3.93, 0.28, 13], [9.5, 0.1, 30]], 0.001),
  flute: (m, d, s) => { const x = sustain(m, d * 0.96, 0.07, 0.14, 1, 0, (p) => Math.sin(TAU * p) + 0.24 * Math.sin(2 * TAU * p) + 0.09 * Math.sin(3 * TAU * p), 0.007), n = svf(noise(s, x.length), midi(m) * 2, 3, SR, 'bp'); let e = 0; for (let i = 0; i < x.length; i++) { e += (Math.abs(x[i]) - e) * 0.004; x[i] = x[i] * 0.55 + n[i] * (0.22 * e + 0.34 * Math.exp(-i / 900) * Math.min(1, i / 200)); } return x; },
  strings: (m, d) => svf(sustain(m, d, Math.min(0.55, d * 0.4), 0.6, 5, 0.0042, saw, 0.002, 4.6), Math.min(3400, midi(m) * 5 + 500), 0.7, SR).map((v) => v * 0.34),
  spic: (m, d) => { const x = sustain(m, Math.min(d, 0.13), 0.008, 0.12, 4, 0.004, saw); return svf(x, (i) => 700 + 3200 * Math.exp(-i / 1800), 0.8, SR).map((v) => v * 0.5); },
  choir: (m, d) => { const x = sustain(m, d, Math.min(0.7, d * 0.4), 0.8, 6, 0.006, saw, 0.004, 4.9); return form(x, [[620, 5, 1], [1080, 7, 0.5], [2700, 8, 0.16]]).map((v) => v * 1.1); },
  brass: (m, d) => { const x = sustain(m, d, 0.06, 0.2, 3, 0.003, saw, 0.002), f = midi(m); return svf(x, (i) => f * (1.4 + 5 * Math.min(1, i / SR / 0.16) * Math.exp(-i / SR * 0.7)), 0.8, SR).map((v) => v * 0.5); },
  glass: (m, d) => sustain(m, d, Math.min(0.4, d * 0.4), 0.9, 3, 0.0024, (p, i) => (Math.sin(TAU * p) + 0.2 * Math.sin(3 * TAU * p) * (0.6 + 0.4 * Math.sin(i / SR * 9))) * 0.5),
  bass: (m, d) => sustain(m, d * 0.92, 0.012, 0.09, 1, 0, (p) => Math.tanh((Math.sin(TAU * p) + 0.34 * Math.sin(2 * TAU * p) + 0.12 * Math.sin(3 * TAU * p)) * 1.3)).map((v, i) => v * (0.55 + 0.45 * Math.exp(-i / SR * 5)) * 0.8),
  grind: (m, d) => { const x = sustain(m, d * 0.85, 0.01, 0.08, 3, 0.006, saw); return svf(x, (i) => 220 + 1500 * Math.exp(-i / SR * 9), 1.6, SR).map((v) => Math.tanh(v * 1.6) * 0.5); },
  drone: (m, d) => svf(sustain(m, d, 1.2, 1.4, 4, 0.003, (p, i) => saw(p) * (0.8 + 0.2 * Math.sin(i / SR * 1.7))), (i) => 260 + 140 * Math.sin(i / SR * 0.9), 1.1, SR).map((v) => v * 0.5),
};

const drum = (T, fn) => { const x = buf(T); for (let i = 0; i < x.length; i++) x[i] = fn(i / SR, i); return x; };
const kick = (f0, f1, T, drop, k) => { let p = 0; return drum(T, (t) => { p += TAU * (f1 + (f0 - f1) * Math.exp(-t * drop)) / SR; return Math.sin(p) * Math.exp(-t * k) * Math.min(1, t * 800); }); };
const add = (x, y, g = 1) => { for (let i = 0; i < Math.min(x.length, y.length); i++) x[i] += y[i] * g; return x; };
const nz = (s, T, fc, k, kind = 'lp', q = 0.8) => { const x = svf(noise(s, Math.ceil(T * SR)), fc, q, SR, kind); for (let i = 0; i < x.length; i++) x[i] *= Math.exp(-i / SR * k); return x; };
const metal = (f, T, k, q = [1, 1.59, 2.14, 2.83, 3.76, 5.12]) => drum(T, (t) => q.reduce((s, r, i) => s + Math.sin(TAU * f * r * t + i) * Math.exp(-t * k * (1 + i * 0.4)) / (1 + i * 0.5), 0) * 0.4);
export const DRUM = {
  taiko: (s) => add(kick(120, 54, 0.9, 26, 5), nz(s, 0.12, 900, 34), 0.6),
  boom: (s) => add(kick(95, 36, 1.8, 14, 2.6), nz(s, 0.4, 220, 9), 0.9),
  tom: (s) => add(kick(190, 98, 0.5, 24, 8), nz(s, 0.06, 1600, 50), 0.5),
  frame: (s) => add(kick(230, 150, 0.32, 30, 13), nz(s, 0.09, 2400, 40), 0.4),
  snare: (s) => add(kick(240, 170, 0.2, 40, 20), nz(s, 0.2, 2600, 20, 'hp'), 0.5),
  shaker: (s) => nz(s, 0.09, 6200, 42, 'hp').map((v) => v * 0.5),
  hat: (s) => nz(s, 0.05, 8000, 80, 'hp').map((v) => v * 0.6),
  anvil: (s) => add(metal(860, 1, 6), nz(s, 0.03, 5000, 90, 'hp'), 0.5),
  clank: (s) => add(metal(330, 0.7, 9), nz(s, 0.05, 2600, 60), 0.6),
  tick: () => metal(1900, 0.12, 40).map((v) => v * 0.7),
  stone: (s) => add(drum(0.3, (t) => (Math.sin(TAU * 410 * t) + 0.5 * Math.sin(TAU * 1130 * t)) * Math.exp(-t * 26)), nz(s, 0.05, 3200, 60), 0.4),
  wood: () => drum(0.2, (t) => (Math.sin(TAU * 620 * t) + 0.5 * Math.sin(TAU * 1600 * t)) * Math.exp(-t * 34)),
  gong: (s) => add(metal(92, 4.5, 0.9, [1, 1.35, 1.72, 2.31, 2.9, 3.67, 4.4, 5.3]), nz(s, 0.4, 500, 9), 0.4),
  crash: (s) => nz(s, 1.8, 4200, 2.4, 'hp').map((v) => v * 0.5),
  heart: () => add(kick(82, 44, 0.8, 20, 9), (() => { const x = buf(0.8), k = kick(74, 40, 0.5, 20, 10), o = Math.floor(0.24 * SR); for (let i = 0; i < k.length && i + o < x.length; i++) x[i + o] = k[i] * 0.7; return x; })()),
};
