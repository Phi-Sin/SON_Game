// node tools/ambience.mjs <outDir>   — synthesises the seamless ambience loops of every region (WAV, 44.1 kHz stereo).
// Deterministic (seeded): the same command writes the same bytes. Each loop is LEN s; the tail is cross-faded into
// the head so it loops without a click. Layers per region (spec §8.5):
//   Hoa   deep volcanic rumble · fire crackle · far eruptions        Thuy  rain · waterfall roar · far thunder · drips
//   Moc   wind in canopy · insect drone · bird calls · low hum        Tho   howling wind · sand hiss · cave drips
//   Kim   machine hum · metal creaks and clanks · steam hiss          Hub_Ash  thin wind, ash · Hub_Alive  breeze, birds, forge
import fs from 'node:fs';
import path from 'node:path';

const SR = 44100, LEN = 24, XF = 2, N = SR * (LEN + XF);
const out = process.argv[2] || 'out/audio';
fs.mkdirSync(out, { recursive: true });

function rng(seed) { let s = seed >>> 0 || 1; return () => { s ^= s << 13; s >>>= 0; s ^= s >> 17; s ^= s << 5; s >>>= 0; return s / 4294967296; }; }
const buf = () => [new Float32Array(N), new Float32Array(N)];
const white = (r) => r() * 2 - 1;

/** one-pole low-pass in place @param {Float32Array} x */
function lp(x, fc) { const a = Math.exp(-2 * Math.PI * fc / SR); let y = 0; for (let i = 0; i < x.length; i++) { y = (1 - a) * x[i] + a * y; x[i] = y; } return x; }
function hp(x, fc) { const a = Math.exp(-2 * Math.PI * fc / SR); let y = 0, px = 0; for (let i = 0; i < x.length; i++) { y = a * (y + x[i] - px); px = x[i]; x[i] = y; } return x; }
/** biquad band-pass with a centre that may move: fcAt(i) */
function bp(x, fcAt, q) {
  let x1 = 0, x2 = 0, y1 = 0, y2 = 0;
  for (let i = 0; i < x.length; i++) {
    if (i % 32 === 0 || i === 0) {
      var w = 2 * Math.PI * fcAt(i) / SR, al = Math.sin(w) / (2 * q), c = Math.cos(w), a0 = 1 + al;
      var b0 = al / a0, b2 = -al / a0, a1 = -2 * c / a0, a2 = (1 - al) / a0;
    }
    const y = b0 * x[i] + b2 * x2 - a1 * y1 - a2 * y2;
    x2 = x1; x1 = x[i]; y2 = y1; y1 = y; x[i] = y;
  }
  return x;
}
const noise = (seed, n = N) => { const r = rng(seed), x = new Float32Array(n); for (let i = 0; i < n; i++) x[i] = white(r); return x; };
const brown = (seed) => { const r = rng(seed), x = new Float32Array(N); let v = 0; for (let i = 0; i < N; i++) { v = (v + 0.02 * white(r)) * 0.998; x[i] = v * 3; } return x; };
const mix = (dst, src, g, pan = 0) => { const gl = g * Math.cos((pan + 1) * Math.PI / 4), gr = g * Math.sin((pan + 1) * Math.PI / 4); for (let i = 0; i < N; i++) { dst[0][i] += src[i] * gl; dst[1][i] += src[i] * gr; } };
const slow = (seed, rate) => { const r = rng(seed), k = Math.ceil(N / (SR / rate)) + 2, p = Array.from({ length: k }, () => r()); return (i) => { const t = i / (SR / rate), j = Math.floor(t), f = t - j, s = f * f * (3 - 2 * f); return p[j] * (1 - s) + p[j + 1] * s; }; };
/** a sound event placed at sample `at`, rendered by fn(t, k) for `dur` s */
function event(dst, at, dur, fn, g, pan) {
  const n = Math.floor(dur * SR), gl = g * Math.cos((pan + 1) * Math.PI / 4), gr = g * Math.sin((pan + 1) * Math.PI / 4);
  for (let k = 0; k < n; k++) { const i = (at + k) % N, v = fn(k / SR, k); dst[0][i] += v * gl; dst[1][i] += v * gr; }
}
/** a small room / cave: feedback comb echoes per channel */
function reverb(d, time, fb, wet) {
  for (const ch of d) {
    const taps = [0.0297, 0.0371, 0.0411, 0.0437].map((t) => Math.floor(t * time * SR));
    const y = new Float32Array(N);
    for (const L of taps) { const z = new Float32Array(L); let p = 0; for (let i = 0; i < N; i++) { const o = z[p]; z[p] = ch[i] + o * fb; p = (p + 1) % L; y[i] += o * 0.25; } }
    lp(y, 3500);
    for (let i = 0; i < N; i++) ch[i] += y[i] * wet;
  }
}

function crackle(d, seed, rate, g) {
  const r = rng(seed);
  for (let at = 0; at < N; at += Math.floor(SR / rate * (0.2 + r() * 1.6))) {
    const f = 1500 + r() * 4000, amp = 0.3 + r() * 0.7, dec = 120 + r() * 300, burst = 1 + Math.floor(r() * 3);
    for (let b = 0; b < burst; b++) event(d, at + b * Math.floor(r() * 600), 0.03, (t) => Math.sin(2 * Math.PI * f * t + r() * 0.5) * Math.exp(-t * dec) * amp * (r() * 2 - 1 > -0.3 ? 1 : -1), g, r() * 1.6 - 0.8);
  }
}
function boom(d, at, g, pan, seed) {
  const n = noise(seed, Math.floor(SR * 4)); lp(lp(n, 90), 140);
  event(d, at, 4, (t, k) => n[k] * (1 - Math.exp(-t * 30)) * Math.exp(-t * 1.1) * 6, g, pan);
}
function chirp(d, at, f0, f1, dur, g, pan, wob = 0) {
  event(d, at, dur, (t) => { const u = t / dur, f = f0 + (f1 - f0) * u + wob * Math.sin(t * 90); return Math.sin(2 * Math.PI * f * t) * Math.sin(Math.PI * u) ** 2; }, g, pan);
}
function drip(d, at, g, pan, f) {
  event(d, at, 0.25, (t) => { const ff = f * (1 + 1.6 * Math.exp(-t * 60)); return Math.sin(2 * Math.PI * ff * t) * Math.exp(-t * 28); }, g, pan);
}
function clank(d, at, g, pan, seed) {
  const r = rng(seed), modes = Array.from({ length: 5 }, () => [300 + r() * 2600, 4 + r() * 12, r()]);
  event(d, at, 2.2, (t) => modes.reduce((s, [f, dec, a]) => s + Math.sin(2 * Math.PI * f * t) * Math.exp(-t * dec) * a, 0) * 0.4, g, pan);
}

/** soft bell pings on a pentatonic scale, long decay (crystals, chimes, the healed land's shimmer) */
function chimes(d, seed, count, g, base = 880) {
  const r = rng(seed), scale = [1, 9 / 8, 5 / 4, 3 / 2, 5 / 3, 2, 9 / 4];
  for (let k = 0; k < count; k++) {
    const at = Math.floor(r() * (N - SR * 3)), f = base * scale[Math.floor(r() * scale.length)], pan = r() * 1.6 - 0.8;
    event(d, at, 3, (t) => (Math.sin(2 * Math.PI * f * t) + 0.3 * Math.sin(2 * Math.PI * f * 2.76 * t) * Math.exp(-t * 4)) * Math.exp(-t * 1.6) * Math.min(1, t * 400), g, pan);
  }
}
/** a songbird: phrases of quick rising/falling notes */
function birds(d, seed, count, g, lo = 2200, hi = 4600) {
  const r = rng(seed);
  for (let k = 0; k < count; k++) { const at = Math.floor(r() * N), f = lo + r() * (hi - lo), pan = r() * 2 - 1; for (let n = 0; n < 2 + Math.floor(r() * 5); n++) chirp(d, at + n * Math.floor(SR * (0.08 + r() * 0.1)), f, f * (0.8 + r() * 0.5), 0.06 + r() * 0.06, g, pan, 60); }
}
/** a breeze: band noise swelling slowly */
function breeze(d, seed, g, fc = 600) {
  const w = noise(seed), m = slow(seed + 1, 0.15); bp(w, (i) => fc + fc * m(i), 1.2); for (let i = 0; i < N; i++) w[i] *= 0.3 + 0.7 * m(i); mix(d, w, g);
}
/** running water: a brook (bright bubbling) */
function brook(d, seed, g, pan = 0) {
  const b = noise(seed); bp(b, (i) => 1800 + 600 * slow(seed + 1, 2)(i), 1.5); mix(d, b, g, pan);
  const r = rng(seed + 2); for (let k = 0; k < 120; k++) drip(d, Math.floor(r() * N), 0.025, pan + (r() - 0.5) * 0.6, 1400 + r() * 1800);
}

const R = {
  Hoa(d) {
    const rum = brown(11); lp(rum, 70); const m = slow(12, 0.15); for (let i = 0; i < N; i++) rum[i] *= 0.6 + 0.6 * m(i); mix(d, rum, 0.9);
    const roar = noise(13); bp(roar, (i) => 300 + 200 * slow(14, 0.2)(i), 0.7); mix(d, roar, 0.08, -0.3);
    crackle(d, 15, 22, 0.16);
    const r = rng(16); for (let k = 0; k < 3; k++) boom(d, Math.floor((2 + k * 8 + r() * 4) * SR), 0.7, r() - 0.5, 17 + k);
    reverb(d, 1.6, 0.7, 0.35);
  },
  Thuy(d) {
    const rain = noise(21), rain2 = noise(22); hp(rain, 2500); hp(rain2, 2500); lp(rain, 9000); lp(rain2, 9000);
    for (let i = 0; i < N; i++) { d[0][i] += rain[i] * 0.16; d[1][i] += rain2[i] * 0.16; }
    const fall = brown(23); lp(fall, 900); hp(fall, 60); mix(d, fall, 0.5, 0.35);
    const fallHi = noise(24); bp(fallHi, () => 1200, 0.5); mix(d, fallHi, 0.06, 0.4);
    const r = rng(25);
    for (let k = 0; k < 260; k++) drip(d, Math.floor(r() * N), 0.05 + r() * 0.06, r() * 2 - 1, 1800 + r() * 2200);
    boom(d, Math.floor(9 * SR), 0.55, -0.4, 26);
    reverb(d, 1.2, 0.6, 0.25);
  },
  Moc(d) {
    const wind = noise(31); const m = slow(32, 0.25); bp(wind, (i) => 500 + 700 * m(i), 0.8); for (let i = 0; i < N; i++) wind[i] *= 0.4 + 0.8 * m(i); mix(d, wind, 0.16);
    // cicadas: a buzzing carrier in pulses
    for (const [f, pan, s] of [[4600, -0.6, 33], [5200, 0.7, 34]]) {
      const env = slow(s, 0.12), r = rng(s);
      const x = new Float32Array(N); for (let i = 0; i < N; i++) { const t = i / SR; x[i] = Math.sin(2 * Math.PI * f * t + 2 * Math.sin(2 * Math.PI * 190 * t)) * (0.5 + 0.5 * Math.sin(2 * Math.PI * 38 * t)) * Math.max(0, env(i) * 1.6 - 0.5); }
      mix(d, x, 0.045, pan); void r;
    }
    const hum = new Float32Array(N); for (let i = 0; i < N; i++) { const t = i / SR; hum[i] = Math.sin(2 * Math.PI * 55 * t) * 0.6 + Math.sin(2 * Math.PI * 82.5 * t + Math.sin(t * 0.5)) * 0.3; } mix(d, hum, 0.06);
    const r = rng(35);
    for (let k = 0; k < 14; k++) { const at = Math.floor(r() * N), f = 1400 + r() * 2200, pan = r() * 2 - 1; for (let n = 0; n < 2 + Math.floor(r() * 4); n++) chirp(d, at + n * Math.floor(SR * 0.16), f, f * (0.7 + r() * 0.6), 0.1 + r() * 0.08, 0.09, pan, 40); }
    for (let k = 0; k < 3; k++) chirp(d, Math.floor(r() * N), 420, 260, 0.9, 0.08, r() * 2 - 1, 6);   // something large, far
    reverb(d, 1.4, 0.65, 0.3);
  },
  Tho(d) {
    const wind = noise(41), m = slow(42, 0.18); bp(wind, (i) => 260 + 900 * m(i), 3.5); for (let i = 0; i < N; i++) wind[i] *= 0.3 + m(i); mix(d, wind, 0.5, -0.2);
    const wind2 = noise(43), m2 = slow(44, 0.13); bp(wind2, (i) => 400 + 700 * m2(i), 4); for (let i = 0; i < N; i++) wind2[i] *= 0.2 + m2(i); mix(d, wind2, 0.4, 0.3);
    const sand = noise(45); hp(sand, 3500); const ms = slow(46, 0.3); for (let i = 0; i < N; i++) sand[i] *= 0.2 + 0.8 * ms(i); mix(d, sand, 0.07);
    const r = rng(47); for (let k = 0; k < 24; k++) drip(d, Math.floor(r() * N), 0.12, r() * 1.4 - 0.7, 900 + r() * 900);
    reverb(d, 2.4, 0.78, 0.45);
  },
  Kim(d) {
    const hum = new Float32Array(N), m = slow(51, 0.2); for (let i = 0; i < N; i++) { const t = i / SR; hum[i] = (Math.sin(2 * Math.PI * 50 * t) + 0.5 * Math.sin(2 * Math.PI * 100 * t) + 0.25 * Math.sin(2 * Math.PI * 150 * t)) * (0.6 + 0.4 * m(i)); } mix(d, hum, 0.12);
    const wind = noise(52); bp(wind, (i) => 300 + 500 * slow(53, 0.15)(i), 2); mix(d, wind, 0.12);
    const r = rng(54);
    for (let k = 0; k < 7; k++) clank(d, Math.floor(r() * N), 0.12 + r() * 0.12, r() * 2 - 1, 55 + k);
    for (let k = 0; k < 4; k++) { const at = Math.floor(r() * N); const s = noise(60 + k, Math.floor(SR * 1.6)); hp(s, 2000); event(d, at, 1.6, (t, j) => s[j] * Math.min(1, t * 20) * Math.exp(-t * 2.2), 0.12, r() - 0.5); }
    for (let k = 0; k < 5; k++) { const at = Math.floor(r() * N), f = 90 + r() * 120; event(d, at, 1.4, (t) => Math.sin(2 * Math.PI * (f + 30 * Math.sin(t * 7)) * t) * Math.sin(Math.PI * t / 1.4) * 0.5 * (1 + 0.4 * Math.sin(t * 160)), 0.08, r() - 0.5); }   // creaks
    reverb(d, 2.0, 0.75, 0.4);
  },
  Hub_Ash(d) {
    const wind = noise(71), m = slow(72, 0.12); bp(wind, (i) => 350 + 500 * m(i), 2.5); for (let i = 0; i < N; i++) wind[i] *= 0.2 + 0.8 * m(i); mix(d, wind, 0.35);
    const lo = brown(73); lp(lo, 120); mix(d, lo, 0.25);
    reverb(d, 1.8, 0.7, 0.3);
  },
  Hub_Alive(d) {
    const wind = noise(81), m = slow(82, 0.15); bp(wind, (i) => 600 + 600 * m(i), 1.2); for (let i = 0; i < N; i++) wind[i] *= 0.3 + 0.7 * m(i); mix(d, wind, 0.12);
    const brook = noise(83); bp(brook, (i) => 1800 + 600 * slow(84, 2)(i), 1.5); mix(d, brook, 0.05, 0.5);
    const r = rng(85);
    for (let k = 0; k < 20; k++) { const at = Math.floor(r() * N), f = 2200 + r() * 2400, pan = r() * 2 - 1; for (let n = 0; n < 2 + Math.floor(r() * 5); n++) chirp(d, at + n * Math.floor(SR * (0.08 + r() * 0.1)), f, f * (0.8 + r() * 0.5), 0.06 + r() * 0.06, 0.07, pan, 60); }
    chimes(d, 87, 10, 0.05, 1046);   // the healed valley's shimmer (the Đài Hoa Lõi)
    reverb(d, 1.2, 0.6, 0.2);
  },
  // the regions after they are freed: calm, open, alive
  Hoa_Restored(d) {
    breeze(d, 91, 0.12, 500);
    for (const [f, pan, s] of [[3800, -0.5, 92], [4300, 0.6, 93]]) {   // crickets of a warm evening
      const env = slow(s, 0.1), x = new Float32Array(N);
      for (let i = 0; i < N; i++) { const t = i / SR; x[i] = Math.sin(2 * Math.PI * f * t) * (Math.sin(2 * Math.PI * 24 * t) > 0.3 ? 1 : 0) * Math.max(0, env(i) * 1.4 - 0.4); }
      mix(d, x, 0.03, pan);
    }
    const rum = brown(94); lp(rum, 50); mix(d, rum, 0.12);   // the sleeping mountain, barely
    birds(d, 95, 8, 0.06, 1800, 3600);
    reverb(d, 1.4, 0.6, 0.25);
  },
  Thuy_Restored(d) {
    const fall = brown(101); lp(fall, 900); hp(fall, 60); mix(d, fall, 0.45, 0.35);
    const fallHi = noise(102); bp(fallHi, () => 1200, 0.5); mix(d, fallHi, 0.05, 0.4);
    brook(d, 103, 0.05, -0.3);
    birds(d, 104, 18, 0.07);
    breeze(d, 105, 0.06, 700);
    reverb(d, 1.2, 0.6, 0.22);
  },
  Moc_Restored(d) {
    breeze(d, 111, 0.1, 900);
    birds(d, 112, 30, 0.07, 1800, 5200);
    for (let k = 0; k < 6; k++) { const r = rng(113 + k), at = Math.floor(r() * N); for (let n = 0; n < 3; n++) chirp(d, at + n * Math.floor(SR * 0.5), 700, 520, 0.35, 0.05, r() * 2 - 1, 4); }   // a dove, far
    chimes(d, 114, 6, 0.03, 1318);
    reverb(d, 1.3, 0.6, 0.25);
  },
  Tho_Restored(d) {
    breeze(d, 121, 0.14, 420);
    brook(d, 122, 0.04, 0.4);   // the oasis spring
    birds(d, 123, 10, 0.06, 2000, 4000);
    chimes(d, 124, 12, 0.04, 784);   // crystals singing in the sun
    reverb(d, 2.0, 0.7, 0.35);
  },
  Kim_Restored(d) {
    breeze(d, 131, 0.12, 550);
    const hum = new Float32Array(N); for (let i = 0; i < N; i++) { const t = i / SR; hum[i] = Math.sin(2 * Math.PI * 110 * t) * 0.5 + Math.sin(2 * Math.PI * 165 * t) * 0.25; } mix(d, hum, 0.03);   // the core, content
    chimes(d, 132, 16, 0.05, 1046);   // wind chimes of brass
    birds(d, 133, 14, 0.06);
    reverb(d, 1.6, 0.65, 0.3);
  },
};

function writeWav(file, d) {
  // seamless loop: the XF s after LEN fade into the first XF s
  const L = SR * LEN, X = SR * XF;
  const o = [new Float32Array(L), new Float32Array(L)];
  for (let c = 0; c < 2; c++) { for (let i = 0; i < L; i++) o[c][i] = d[c][i]; for (let i = 0; i < X; i++) { const t = i / X; o[c][i] = d[c][i] * Math.sqrt(t) + d[c][L + i] * Math.sqrt(1 - t); } }
  let peak = 1e-9; for (const ch of o) for (const v of ch) peak = Math.max(peak, Math.abs(v));
  const g = 0.7 / peak;
  const b = Buffer.alloc(44 + L * 4);
  b.write('RIFF', 0); b.writeUInt32LE(36 + L * 4, 4); b.write('WAVE', 8); b.write('fmt ', 12); b.writeUInt32LE(16, 16); b.writeUInt16LE(1, 20); b.writeUInt16LE(2, 22);
  b.writeUInt32LE(SR, 24); b.writeUInt32LE(SR * 4, 28); b.writeUInt16LE(4, 32); b.writeUInt16LE(16, 34); b.write('data', 36); b.writeUInt32LE(L * 4, 40);
  for (let i = 0; i < L; i++) for (let c = 0; c < 2; c++) b.writeInt16LE(Math.max(-32767, Math.min(32767, Math.round(o[c][i] * g * 32767))), 44 + i * 4 + c * 2);
  fs.writeFileSync(file, b);
}

const only = process.argv.slice(3);
for (const [name, fn] of Object.entries(R)) {
  if (only.length && !only.includes(name)) continue;
  const d = buf(); fn(d); writeWav(path.join(out, `Amb_${name}.wav`), d); console.log('wrote', name);
}
