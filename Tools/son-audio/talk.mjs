// Tiếng tít lời thoại kiểu máy chơi game 8 bit. Mỗi nhân vật một bộ file talk_<id>_1..n: file thứ i là nốt thứ i của giai điệu, game phát lần lượt theo chữ hiện ra.
import { TAU, rng, hash, peak, rms, hp, clamp } from './dsp.mjs';
import { VOICES } from '../son-story/cast.mjs';
export const SR = 32000; export { VOICES };
const pulse = (d) => (p) => (p % 1 < d ? 1 : -1), step = (v, n) => Math.round(v * n) / n;
const WAVE = {
  v12: pulse(0.125), v25: pulse(0.25), v50: pulse(0.5),
  tam: (p) => step(1 - 4 * Math.abs((p % 1) - 0.5), 7.5) * 1.35, cua: (p) => step(2 * (p % 1) - 1, 6),
  tram: (p) => pulse(0.5)(p) * 0.6 + pulse(0.25)(p * 1.007) * 0.6,
  coi: (p) => Math.sin(TAU * p) + 0.18 * Math.sin(TAU * 2 * p), giot: (p) => Math.sin(TAU * p) * 1.1,
  chuong: (p, u) => Math.sin(TAU * p + 2.4 * (1 - u) * Math.sin(TAU * p * 3.5)),
};
export function render(id, i) {
  const [w, v, tune, , len, x = {}] = VOICES[id], f = 440 * v * 2 ** (tune[i] / 12), n = Math.ceil((len + 0.03) * SR), out = new Float32Array(n), r = rng(hash(id) + i);
  // nhiễu chu kỳ ngắn: thanh ghi dịch 7 bit như máy cũ, nghe ra tiếng kim loại có cao độ
  const reg = Array.from({ length: 63 }, () => (r() > 0.5 ? 1 : -1)); let p = 0;
  for (let s = 0; s < n; s++) {
    const t = s / SR, u = clamp(t / len, 0, 1), bend = w === 'giot' ? 9 * u * u : (x.slide || 0) * u;
    p += f * 2 ** ((bend + (x.vib || 0) * Math.sin(TAU * 26 * t)) / 12) / SR;
    const m = reg[Math.floor(p * 16) % 63], a = w === 'kim' ? m * 0.55 + pulse(0.5)(p) * 0.6 : (w === 'giot' && f < 200 ? Math.tanh(2.6 * Math.sin(TAU * p)) : WAVE[w](p, u)) * (1 - (x.kim || 0)) + m * (x.kim || 0);
    // vỏ âm lượng 16 bậc, vào nhanh, ra nhanh: "tít" gọn, không lụp bụp
    const env = Math.min(1, t / 0.002) * (t < len ? step(1 - 0.55 * u, 15) : Math.max(0, 1 - (t - len) / 0.012) * 0.45);
    out[s] = a * env;
  }
  // bỏ thành phần một chiều và gọt bớt đầu gai
  let lo = 0, y = 0; const k = 1 - Math.exp(-TAU * 7500 / SR); for (let s = 0; s < n; s++) { lo += (out[s] - lo) * 0.006; y += (out[s] - lo - y) * k; out[s] = y; }
  // cân độ to theo tai người (lọc bớt trầm gần giống đường cong A) để không ai nói át ai
  const ear = hp(hp(Float32Array.from(out), 738, SR), 107, SR), g = Math.min(0.13 / rms([ear.subarray(0, Math.floor(len * SR))]), 0.95 / peak([out])); for (let s = 0; s < n; s++) out[s] *= g * Math.min(1, (n - 1 - s) / 60); return out;
}
