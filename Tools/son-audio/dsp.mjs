// Bộ công cụ tổng hợp âm thanh dùng chung (không phụ thuộc thư viện ngoài). Mọi thứ có hạt giống cố định: chạy lại ra đúng file cũ.
import fs from 'node:fs';
import path from 'node:path';

export const TAU = Math.PI * 2;
export function rng(seed) { let s = (seed * 2654435761) >>> 0 || 1; return () => { s ^= s << 13; s >>>= 0; s ^= s >> 17; s ^= s << 5; s >>>= 0; return s / 4294967296; }; }
export const hash = (t) => { let h = 2166136261; for (const c of t) { h ^= c.codePointAt(0); h = Math.imul(h, 16777619); } return h >>> 0; };
export const clamp = (v, a, b) => (v < a ? a : v > b ? b : v);
export const midi = (m) => 440 * 2 ** ((m - 69) / 12);

export function lp(x, fc, sr) { const a = Math.exp(-TAU * fc / sr); let y = 0; for (let i = 0; i < x.length; i++) { y = (1 - a) * x[i] + a * y; x[i] = y; } return x; }
export function hp(x, fc, sr) { const a = Math.exp(-TAU * fc / sr); let y = 0, px = 0; for (let i = 0; i < x.length; i++) { y = a * (y + x[i] - px); px = x[i]; x[i] = y; } return x; }
/** Lọc trạng thái biến thiên (TPT): fc là số hoặc hàm (i); kind 'lp' | 'bp' | 'hp'. */
export function svf(x, fc, q, sr, kind = 'lp') {
  let s1 = 0, s2 = 0, g = 0, k = 1 / q, a1 = 0; const fn = typeof fc === 'function';
  for (let i = 0; i < x.length; i++) {
    if (i === 0 || (fn && (i & 15) === 0)) { g = Math.tan(Math.PI * clamp(fn ? fc(i) : fc, 20, sr * 0.45) / sr); a1 = 1 / (1 + g * (g + k)); }
    const v0 = x[i], v1 = a1 * (s1 + g * (v0 - s2)), v2 = s2 + g * v1;
    s1 = 2 * v1 - s1; s2 = 2 * v2 - s2;
    x[i] = kind === 'lp' ? v2 : kind === 'bp' ? v1 * k : v0 - k * v1 - v2;
  }
  return x;
}
export function noise(seed, n) { const r = rng(seed), x = new Float32Array(n); for (let i = 0; i < n; i++) x[i] = r() * 2 - 1; return x; }

/** Phòng vang kiểu Freeverb, hai kênh. wrap = chạy hai lượt để đuôi vang nối vào đầu (nhạc lặp). */
export function reverb(L, R, sr, { room = 0.8, damp = 0.35, wet = 0.3, dry = 1, wrap = false, pre = 0.012 } = {}) {
  const n = L.length, k = sr / 44100, comb = [1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617], ap = [556, 441, 341, 225], off = Math.round(pre * sr);
  const out = [new Float32Array(n), new Float32Array(n)];
  for (let c = 0; c < 2; c++) {
    const cb = comb.map((d) => new Float32Array(Math.round((d + c * 23) * k))), cp = comb.map(() => 0), cl = comb.map(() => 0);
    const ab = ap.map((d) => new Float32Array(Math.round((d + c * 23) * k))), apos = ap.map(() => 0), fb = 0.7 + 0.28 * room;
    for (let pass = wrap ? 0 : 1; pass < 2; pass++) for (let i = 0; i < n; i++) {
      const j = i - off, s = j >= 0 ? (L[j] + R[j]) * 0.015 : wrap ? (L[j + n] + R[j + n]) * 0.015 : 0;
      let o = 0;
      for (let q = 0; q < 8; q++) { const b = cb[q], p = cp[q], y = b[p]; cl[q] = y * (1 - damp) + cl[q] * damp; b[p] = s + cl[q] * fb; cp[q] = p + 1 < b.length ? p + 1 : 0; o += y; }
      for (let q = 0; q < 4; q++) { const b = ab[q], p = apos[q], y = b[p]; b[p] = o + y * 0.5; o = y - o; apos[q] = p + 1 < b.length ? p + 1 : 0; }
      if (pass) out[c][i] = o;
    }
  }
  for (let i = 0; i < n; i++) { const l = L[i], r = R[i]; L[i] = l * dry + (out[0][i] * 0.85 + out[1][i] * 0.15) * wet * 3; R[i] = r * dry + (out[1][i] * 0.85 + out[0][i] * 0.15) * wet * 3; }
}

export const rms = (chs) => { let s = 0, n = 0; for (const c of chs) for (const v of c) { s += v * v; n++; } return Math.sqrt(s / Math.max(1, n)); };
export const peak = (chs) => { let p = 1e-9; for (const c of chs) for (const v of c) { const a = Math.abs(v); if (a > p) p = a; } return p; };
/** Đưa về độ to trung bình rmsDb rồi bẻ mềm các đỉnh vượt trần, không bao giờ vỡ tiếng. */
export function master(chs, rmsDb, ceil = 0.89) {
  const g = 10 ** (rmsDb / 20) / Math.max(1e-9, rms(chs)), knee = ceil * 0.7, span = ceil - knee;
  for (const c of chs) for (let i = 0; i < c.length; i++) { const v = c[i] * g, a = Math.abs(v); c[i] = a <= knee ? v : Math.sign(v) * (knee + span * Math.tanh((a - knee) / span)); }
  return chs;
}
export function writeWav(file, chs, sr) {
  const n = chs[0].length, c = chs.length, b = Buffer.alloc(44 + n * c * 2);
  b.write('RIFF', 0); b.writeUInt32LE(36 + n * c * 2, 4); b.write('WAVEfmt ', 8); b.writeUInt32LE(16, 16); b.writeUInt16LE(1, 20); b.writeUInt16LE(c, 22);
  b.writeUInt32LE(sr, 24); b.writeUInt32LE(sr * c * 2, 28); b.writeUInt16LE(c * 2, 32); b.writeUInt16LE(16, 34); b.write('data', 36); b.writeUInt32LE(n * c * 2, 40);
  let o = 44; for (let i = 0; i < n; i++) for (let k = 0; k < c; k++) { b.writeInt16LE(clamp(Math.round(chs[k][i] * 32767), -32768, 32767), o); o += 2; }
  fs.mkdirSync(path.dirname(file), { recursive: true });
  if (fs.existsSync(file) && fs.readFileSync(file).equals(b)) return false; // không đổi thì khỏi ghi, Unity khỏi nhập lại
  fs.writeFileSync(file, b);
  return true;
}
