// Hiệu ứng âm thanh: mỗi khóa là một công thức ghép từ vài lớp (đập, kim loại, gió, chuông, bùng). Khóa có n > 1 thì ra n biến thể _1.._n.
import { TAU, rng, hash, svf, lp, hp, noise, reverb, peak, clamp } from './dsp.mjs';
export const SR = 32000;

/** Một tiếng đang ghép: các lớp cộng dồn vào x. r = ngẫu nhiên có hạt giống; v = số thứ tự biến thể; d = lệch cao độ nhẹ của biến thể. */
class S {
  constructor(key, v, len) { this.r = rng(hash(key) + v * 977); this.seed = hash(key) + v * 131; this.v = v; this.d = 2 ** ((this.r() - 0.5) * 0.22); this.x = new Float32Array(Math.ceil(len * SR)); }
  put(at, dur, fn) { const o = Math.floor(at * SR), n = Math.floor(dur * SR); for (let i = 0; i < n && o + i < this.x.length; i++) this.x[o + i] += fn(i / SR, i); return this; }
  /** tiếng thụp: sin tụt cao độ */
  thump(at, f0, f1, dur, g, drop = 18) { let p = 0; return this.put(at, dur, (t) => { p += TAU * (f1 + (f0 - f1) * Math.exp(-t * drop)) * this.d / SR; return Math.sin(p) * Math.exp(-t * 5 / dur) * Math.min(1, t * 900) * g; }); }
  /** luồng khí: nhiễu qua lọc băng quét từ f0 tới f1; shape: 'hit' tắt dần, 'swell' phồng giữa */
  air(at, dur, f0, f1, q, g, shape = 'swell') {
    const n = Math.floor(dur * SR), z = svf(noise(this.seed + Math.floor(at * 1e4) + f0, n), (i) => f0 * (f1 / f0) ** (i / n) * this.d, q, SR, 'bp');
    return this.put(at, dur, (t, i) => { const u = t / dur; return z[i] * g * 2.2 * (shape === 'hit' ? Math.exp(-u * 6) * Math.min(1, t * 700) : shape === 'rise' ? u * u * Math.min(1, (1 - u) * 14) : Math.sin(Math.PI * u ** 0.6) ** 1.6); });
  }
  /** tiếng nổ lách cách: nhiễu tắt nhanh qua lọc thông thấp */
  burst(at, dur, fc, g, k = 7) { const n = Math.floor(dur * SR), z = lp(noise(this.seed + 7 + Math.floor(at * 1e4), n), fc, SR); return this.put(at, dur, (t, i) => z[i] * g * 1.6 * Math.exp(-t * k / dur) * Math.min(1, t * 1200)); }
  /** kim loại / đá / thủy tinh: chùm dao động lệch điều hòa */
  modal(at, f, ratios, decay, g, bright = 1) {
    const m = ratios.map((q, i) => ({ w: TAU * f * q * this.d * (1 + (this.r() - 0.5) * 0.012), k: decay * (1 + i * 0.55 * bright), a: 1 / (1 + i * 0.55), p: this.r() * TAU })), dur = Math.min(6 / decay, this.x.length / SR - at);
    return this.put(at, dur, (t) => { let s = 0; for (const o of m) s += Math.sin(o.w * t + o.p) * o.a * Math.exp(-t * o.k); return s * g * 0.5 * Math.min(1, t * 1500); });
  }
  steel(at, f, decay, g) { return this.modal(at, f, [1, 1.59, 2.14, 2.83, 3.76, 5.12, 6.61], decay, g, 0.6); }
  glass(at, f, decay, g) { return this.modal(at, f, [1, 2.76, 5.4, 8.93], decay, g, 0.8); }
  wood(at, f, decay, g) { return this.modal(at, f, [1, 2.57, 4.1, 5.8], decay, g, 1.6); }
  bell(at, f, decay, g) { return this.modal(at, f, [0.5, 1, 1.19, 1.5, 2, 2.74, 3.76], decay, g, 0.35); }
  /** nốt mềm có rung, dùng cho phép thuật và giao diện */
  tone(at, f0, f1, dur, g, { fm = 0, ratio = 2, atk = 0.01, vib = 0, k = 4 } = {}) { let p = 0; return this.put(at, dur, (t) => { const u = t / dur; p += TAU * f0 * (f1 / f0) ** u * (1 + vib * Math.sin(t * 34)) / SR; return Math.sin(p + fm * Math.exp(-t * 6 / dur) * Math.sin(p * ratio)) * Math.min(1, t / atk) * Math.exp(-u * k) * Math.min(1, (1 - u) * 12) * g; }); }
  /** tiếng gầm: răng cưa thấp có nhiễu, qua các khoang cộng hưởng của miệng */
  growl(at, dur, f, g, { form = [320, 780, 1500], rough = 0.35, bend = 0.7, shape = 1 } = {}) {
    const n = Math.floor(dur * SR), z = new Float32Array(n), nz = lp(noise(this.seed + 3, n), 60, SR), br = noise(this.seed + 4, n); let p = 0;
    for (let i = 0; i < n; i++) { const u = i / n; p += f * this.d * (1 + (bend - 1) * u + 6 * rough * nz[i]) / SR; const s = 2 * (p % 1) - 1; z[i] = (s * (0.7 + 0.3 * Math.sin(p * 1.5 * Math.PI)) + br[i] * 0.35) * Math.sin(Math.PI * Math.min(1, u ** (0.4 * shape))) ** 0.8; }
    const out = new Float32Array(n);
    form.forEach((fc, j) => { const b = svf(Float32Array.from(z), (i) => fc * (1 + 0.25 * Math.sin(Math.PI * i / n)), 4, SR, 'bp'); for (let i = 0; i < n; i++) out[i] += b[i] * [1, 0.7, 0.35, 0.2][j]; });
    return this.put(at, dur, (t, i) => Math.tanh(out[i] * 2.4) * g);
  }
  sprinkle(at, dur, count, fn) { for (let i = 0; i < count; i++) fn(at + dur * (i + this.r()) / count, i, this.r()); return this; }
  drive(k) { for (let i = 0; i < this.x.length; i++) this.x[i] = Math.tanh(this.x[i] * k) / Math.tanh(k); return this; }
  room(wet, size = 0.6, damp = 0.4) { const l = this.x, r = Float32Array.from(l); reverb(l, r, SR, { room: size, wet, damp }); for (let i = 0; i < l.length; i++) l[i] = (l[i] + r[i]) * 0.5; return this; }
}

const penta = [0, 2, 4, 7, 9, 12, 14, 16, 19, 21, 24], st = (n) => 2 ** (n / 12);
/** len giây, n biến thể, vol đỉnh (0..1), fn vẽ */
const A = (len, n, vol, fn, dir) => ({ len, n, vol, fn, dir });
const P = 'Player', C = 'Combat', E = 'Enemies', W = 'World', U = 'UI';

export const SFX = {
  // ---------- SON ----------
  son_step: A(0.16, 4, 0.5, (s) => s.burst(0, 0.09, 900, 0.7).burst(0.012, 0.06, 3200, 0.16).thump(0, 120, 70, 0.08, 0.5), P),
  son_jump: A(0.32, 2, 0.6, (s) => s.air(0, 0.26, 420, 1500, 1.2, 0.7).thump(0, 160, 90, 0.08, 0.35), P),
  son_land: A(0.3, 3, 0.75, (s) => s.thump(0, 150, 52, 0.18, 0.9).burst(0, 0.14, 1100, 0.6).sprinkle(0.03, 0.14, 5, (t, i, r) => s.burst(t, 0.02, 4000, 0.16 * r)), P),
  son_dash: A(0.42, 2, 0.75, (s) => s.air(0, 0.36, 900, 3600, 1.1, 0.9).air(0.02, 0.3, 300, 900, 1.4, 0.5).tone(0, 520, 980, 0.2, 0.08), P),
  son_wall: A(0.22, 2, 0.55, (s) => s.burst(0, 0.06, 2400, 0.8).wood(0, 260, 34, 0.6).burst(0.05, 0.12, 1500, 0.25), P),
  son_bash: A(0.6, 2, 0.85, (s) => s.thump(0, 240, 60, 0.26, 0.9).air(0.02, 0.4, 700, 4200, 1, 0.8).glass(0.01, 1240, 9, 0.35), P),
  son_hurt: A(0.38, 3, 0.85, (s) => s.thump(0, 210, 62, 0.2, 0.9).burst(0, 0.12, 2600, 0.8).tone(0.01, 420, 210, 0.24, 0.3, { fm: 2.4, ratio: 1.41 }), P),
  son_death: A(2.4, 1, 0.85, (s) => { s.thump(0, 180, 38, 0.8, 0.9, 6).tone(0, 440, 98, 1.6, 0.35, { fm: 1.5, vib: 0.012, k: 3 }); [12, 7, 3, 0].forEach((n, i) => s.glass(0.15 + i * 0.22, 330 * st(n), 3, 0.3)); s.air(0.1, 1.6, 1600, 180, 0.9, 0.35).room(0.5, 0.85); }, P),
  son_fall: A(1, 1, 0.7, (s) => s.air(0, 0.9, 2200, 240, 1, 0.8).tone(0, 620, 130, 0.8, 0.25), P),
  son_double: A(0.4, 2, 0.6, (s) => s.air(0, 0.3, 700, 2600, 1.2, 0.6).glass(0, 1320, 12, 0.3).glass(0.04, 1980, 14, 0.2), P),
  son_grapple: A(0.4, 2, 0.7, (s) => s.wood(0, 420, 22, 0.6).air(0, 0.32, 1200, 400, 2, 0.7).tone(0.02, 180, 320, 0.25, 0.25, { fm: 1.2, ratio: 3 }), P),
  son_slam: A(0.9, 2, 0.95, (s) => s.thump(0, 170, 34, 0.6, 1, 9).burst(0, 0.4, 700, 0.9).sprinkle(0.05, 0.4, 9, (t, i, r) => s.wood(t, 300 + 500 * r, 26, 0.18)), P),
  son_glide: A(0.9, 1, 0.5, (s) => s.air(0, 0.85, 380, 760, 1.4, 0.9).air(0.1, 0.7, 1400, 2200, 2, 0.2), P),
  son_dive: A(0.9, 2, 0.8, (s) => { s.burst(0, 0.5, 1400, 0.9, 5).thump(0, 130, 48, 0.3, 0.6); s.sprinkle(0.1, 0.7, 14, (t, i, r) => s.tone(t, 380 + 700 * r, 700 + 1300 * r, 0.05, 0.16)); }, P),
  flask_drink: A(0.7, 1, 0.6, (s) => s.glass(0, 1760, 16, 0.4).sprinkle(0.1, 0.42, 4, (t, i) => s.tone(t, 210 + 40 * i, 390 + 60 * i, 0.09, 0.45)), P),
  flask_heal: A(1.2, 1, 0.65, (s) => { [0, 4, 7, 12, 16].forEach((n, i) => s.glass(i * 0.07, 523 * st(n), 4, 0.32).tone(i * 0.07, 523 * st(n), 523 * st(n), 0.5, 0.12)); s.air(0, 0.8, 1800, 5200, 1.2, 0.15).room(0.4, 0.8); }, P),

  // ---------- chiến đấu ----------
  son_attack: A(0.32, 4, 0.75, (s) => s.air(0, 0.2, 1500, 520, 1.1, 1).air(0.01, 0.16, 4200, 1800, 2, 0.35), C),
  son_attack_kim: A(0.6, 3, 0.75, (s) => s.air(0, 0.2, 2200, 700, 1.1, 0.9).steel(0.03, 1450, 11, 0.36), C),
  son_attack_moc: A(0.5, 3, 0.75, (s) => s.air(0, 0.22, 1100, 420, 1.2, 0.9).wood(0.03, 330, 18, 0.5).sprinkle(0.05, 0.2, 5, (t, i, r) => s.burst(t, 0.03, 5200, 0.18)), C),
  son_attack_tho: A(0.5, 3, 0.8, (s) => s.air(0, 0.22, 800, 260, 1.1, 0.9).thump(0.04, 130, 50, 0.2, 0.7).sprinkle(0.05, 0.25, 6, (t, i, r) => s.wood(t, 380 + 420 * r, 30, 0.16)), C),
  son_attack_thuy: A(0.5, 3, 0.75, (s) => s.air(0, 0.28, 1500, 500, 0.8, 0.9).sprinkle(0.04, 0.3, 7, (t, i, r) => s.tone(t, 600 + 600 * r, 1100 + 900 * r, 0.05, 0.14)), C),
  son_attack_hoa: A(0.55, 3, 0.8, (s) => s.air(0, 0.34, 600, 1500, 0.7, 1).burst(0.02, 0.4, 900, 0.5).sprinkle(0.06, 0.4, 9, (t, i, r) => s.burst(t, 0.015, 6000, 0.35 * r)), C),
  son_skill: A(1, 2, 0.85, (s) => s.air(0, 0.5, 420, 3200, 1, 0.8).tone(0, 330, 990, 0.5, 0.3, { fm: 2 }).thump(0.16, 190, 48, 0.4, 0.8).glass(0.18, 990, 5, 0.3).room(0.25, 0.6), C),
  son_ultimate: A(2.6, 1, 0.98, (s) => { s.air(0, 0.7, 240, 4200, 0.8, 0.8, 'rise').tone(0, 110, 440, 0.7, 0.4, { fm: 3, k: 1 }); s.thump(0.68, 200, 30, 1.4, 1, 5).burst(0.68, 1.1, 1500, 0.9); [0, 7, 12, 16, 19].forEach((n, i) => s.glass(0.7 + i * 0.05, 440 * st(n), 2.4, 0.26)); s.room(0.45, 0.85); }, C),
  son_reaction: A(1, 2, 0.85, (s) => { s.thump(0, 230, 46, 0.4, 0.8).burst(0, 0.3, 2600, 0.7); [0, 5, 9].forEach((n, i) => s.glass(0.02 + i * 0.045, 784 * st(n), 5, 0.36)); s.room(0.25, 0.6); }, C),
  son_swap: A(0.24, 1, 0.5, (s) => s.steel(0, 1900, 26, 0.35).burst(0.05, 0.05, 3000, 0.5).wood(0.05, 520, 40, 0.4), C),
  son_guard: A(0.6, 2, 0.8, (s) => s.steel(0, 620, 9, 0.6).burst(0, 0.06, 3600, 0.7).thump(0, 170, 80, 0.12, 0.5), C),
  son_shot_cung: A(0.36, 2, 0.7, (s) => s.wood(0, 240, 16, 0.7).air(0.01, 0.24, 2600, 1100, 1.6, 0.6), C),
  son_shot_no: A(0.4, 2, 0.75, (s) => s.wood(0, 330, 28, 0.7).burst(0, 0.05, 2600, 0.7).air(0.02, 0.24, 3200, 900, 1.6, 0.5).steel(0.02, 1300, 24, 0.2), C),
  son_shot_sung: A(0.5, 3, 0.85, (s) => s.burst(0, 0.24, 3400, 1, 9).thump(0, 260, 56, 0.16, 0.9).air(0.03, 0.3, 900, 300, 0.9, 0.3).drive(1.8), C),
  son_shot_phao: A(1, 2, 0.95, (s) => s.burst(0, 0.6, 1100, 1, 7).thump(0, 160, 32, 0.6, 1, 8).sprinkle(0.1, 0.5, 7, (t, i, r) => s.burst(t, 0.03, 2600, 0.2 * r)).drive(1.6).room(0.2, 0.6), C),

  // ---------- quái ----------
  enemy_spot: A(0.4, 3, 0.6, (s) => s.growl(0, 0.3, 150, 0.6, { form: [520, 1150, 2200], bend: 1.35 }).tone(0, 620, 940, 0.14, 0.2), E),
  enemy_warn: A(0.45, 2, 0.6, (s) => s.tone(0, 740, 740, 0.12, 0.35, { fm: 1.4, ratio: 1.5 }).tone(0.13, 988, 988, 0.24, 0.4, { fm: 1.4, ratio: 1.5 }).air(0, 0.4, 400, 1200, 1.2, 0.25, 'rise'), E),
  enemy_attack: A(0.4, 3, 0.7, (s) => s.air(0, 0.26, 1100, 380, 1, 0.9).growl(0, 0.24, 120, 0.4, { form: [420, 900, 1700], bend: 0.7 }), E),
  enemy_shoot: A(0.4, 3, 0.7, (s) => s.tone(0, 880, 260, 0.2, 0.5, { fm: 2.6, ratio: 1.41 }).burst(0, 0.07, 2600, 0.6).air(0.02, 0.24, 2000, 700, 1.4, 0.35), E),
  enemy_hit_armor: A(0.45, 3, 0.7, (s) => s.steel(0, 430, 15, 0.55).burst(0, 0.05, 2200, 0.8).thump(0, 150, 80, 0.09, 0.5), E),
  enemy_hit: A(0.26, 4, 0.8, (s) => s.thump(0, 230, 70, 0.14, 0.9).burst(0, 0.1, 1700, 0.9).burst(0.01, 0.04, 5200, 0.4), E),
  enemy_block: A(0.55, 2, 0.75, (s) => s.steel(0, 860, 9, 0.6).burst(0, 0.04, 5200, 0.7), E),
  enemy_shatter: A(1, 3, 0.95, (s) => { s.thump(0, 260, 60, 0.22, 0.7).burst(0, 0.1, 5200, 1); s.sprinkle(0, 0.5, 16, (t, i, r) => s.glass(t, 1500 + 3600 * r, 13, 0.32 * (1 - i / 20))); s.glass(0, 1180, 5, 0.5).room(0.2, 0.6); }, E),
  enemy_death: A(0.8, 3, 0.8, (s) => { s.growl(0, 0.44, 170, 0.6, { form: [600, 1200, 2400], bend: 0.42 }).air(0.08, 0.5, 1500, 380, 0.9, 0.5); s.sprinkle(0.1, 0.4, 6, (t, i, r) => s.tone(t, 500 + 500 * r, 900 + 800 * r, 0.08, 0.12)); }, E),
  enemy_absorb: A(0.7, 2, 0.75, (s) => s.air(0, 0.5, 1800, 160, 2.2, 0.9, 'rise').tone(0, 300, 82, 0.5, 0.5, { fm: 0.8, ratio: 0.5, k: 1.5 }).thump(0.48, 90, 44, 0.16, 0.6), E),

  // ---------- boss ----------
  boss_roar: A(3, 2, 1, (s) => s.growl(0, 2.6, 52, 1, { form: [240, 620, 1250, 2300], rough: 0.6, bend: 0.72 }).growl(0.05, 2.3, 78, 0.5, { form: [380, 900, 1700], rough: 0.7, bend: 0.6 }).thump(0, 70, 34, 1.2, 0.5, 3).room(0.5, 0.88), E),
  boss_step: A(0.8, 2, 0.8, (s) => s.thump(0, 110, 30, 0.5, 1, 9).burst(0, 0.3, 460, 0.8).steel(0.02, 210, 12, 0.24), E),
  boss_slam: A(1.8, 3, 1, (s) => { s.thump(0, 150, 26, 1.1, 1, 7).burst(0, 0.7, 900, 1).burst(0, 0.12, 4200, 0.6); s.sprinkle(0.08, 0.9, 16, (t, i, r) => s.wood(t, 220 + 600 * r, 22, 0.2 * (1 - i / 20))); s.drive(1.5).room(0.35, 0.8); }, E),
  boss_sweep_wind: A(1, 1, 0.8, (s) => s.growl(0, 0.9, 60, 0.5, { form: [260, 700, 1300], bend: 1.4 }).air(0, 0.9, 180, 620, 1.1, 0.9, 'rise').steel(0.1, 180, 5, 0.2), E),
  boss_sweep: A(0.9, 2, 0.95, (s) => s.air(0, 0.7, 900, 190, 0.8, 1).air(0, 0.5, 2600, 700, 1.1, 0.45).thump(0.05, 90, 38, 0.5, 0.6), E),
  boss_breath: A(2.6, 1, 0.95, (s) => { s.air(0, 2.4, 380, 900, 0.6, 1).air(0, 2.4, 1500, 2600, 0.7, 0.4).growl(0, 2.2, 58, 0.35, { bend: 0.9 }); s.sprinkle(0.1, 2.1, 34, (t, i, r) => s.burst(t, 0.03, 5200, 0.3 * r)); }, E),
  boss_shoot: A(0.8, 2, 0.9, (s) => s.thump(0, 190, 44, 0.4, 0.8).air(0, 0.6, 480, 1600, 0.8, 0.9).burst(0, 0.2, 1600, 0.6), E),
  boss_clang: A(1, 3, 0.8, (s) => s.steel(0, 240, 5, 0.7).steel(0, 610, 9, 0.35).burst(0, 0.05, 3400, 0.8), E),
  boss_core_open: A(1.8, 1, 0.9, (s) => { s.steel(0, 170, 3.4, 0.5).air(0, 0.8, 3200, 900, 1, 0.6); [0, 7, 12, 19].forEach((n, i) => s.tone(0.2 + i * 0.09, 196 * st(n), 196 * st(n), 1.2, 0.22, { atk: 0.05, k: 2 })); s.room(0.4, 0.8); }, E),
  boss_core_hit: A(0.5, 3, 0.85, (s) => s.thump(0, 240, 60, 0.2, 0.9).glass(0, 880, 9, 0.4).burst(0, 0.12, 2800, 0.7), E),
  boss_weak_grow: A(1.6, 1, 0.75, (s) => { s.air(0, 1, 500, 3800, 1.4, 0.4, 'rise'); penta.slice(0, 8).forEach((n, i) => s.glass(0.1 + i * 0.1, 587 * st(n), 4.5, 0.3)); s.room(0.4, 0.8); }, E),
  boss_weak_hit: A(0.5, 3, 0.8, (s) => s.glass(0, 1320, 9, 0.6).burst(0, 0.05, 5000, 0.7).thump(0, 220, 90, 0.1, 0.5), E),
  boss_weak_break: A(1.5, 2, 1, (s) => { s.thump(0, 280, 44, 0.5, 0.9).burst(0, 0.16, 5600, 1); s.sprinkle(0, 0.7, 22, (t, i, r) => s.glass(t, 1100 + 3800 * r, 9, 0.34 * (1 - i / 26))); s.room(0.35, 0.8); }, E),
  boss_collapse: A(3, 1, 1, (s) => { s.growl(0, 1.5, 64, 0.8, { bend: 0.4, rough: 0.7 }); [0.3, 0.75, 1.1].forEach((t, i) => s.thump(t, 130, 26, 1, 0.7 + i * 0.15, 7).burst(t, 0.6, 700, 0.7)); s.sprinkle(0.3, 1.8, 26, (t, i, r) => s.steel(t, 160 + 700 * r, 9, 0.16)); s.room(0.4, 0.85); }, E),
  boss_rise: A(2.4, 1, 0.95, (s) => s.growl(0.3, 1.9, 46, 0.7, { bend: 1.7, rough: 0.6 }).air(0, 1.6, 300, 1900, 0.9, 0.5).steel(0, 150, 2.6, 0.4).thump(0.1, 60, 40, 1.6, 0.5, 2).room(0.35, 0.85), E),
  boss_death: A(5, 1, 1, (s) => { s.growl(0, 2.8, 62, 0.9, { bend: 0.3, rough: 0.8, form: [240, 620, 1250, 2300] }); s.sprinkle(0.4, 3, 12, (t, i, r) => s.thump(t, 150, 28, 0.8, 0.5 + 0.4 * r, 8).burst(t, 0.5, 900, 0.6)); [0, 7, 12, 16, 19, 24].forEach((n, i) => s.bell(2.6 + i * 0.16, 294 * st(n), 1.7, 0.2)); s.room(0.5, 0.9); }, E),

  // ---------- thế giới ----------
  pickup_ore: A(0.6, 3, 0.55, (s) => s.glass(0, 1568, 9, 0.5).glass(0.07, 2093, 8, 0.45), W),
  item_key: A(1.8, 1, 0.75, (s) => { [0, 4, 7, 12, 19].forEach((n, i) => s.bell(i * 0.1, 523 * st(n), 2.6, 0.32)); s.room(0.4, 0.8); }, W),
  ability_get: A(3.4, 1, 0.85, (s) => { s.air(0, 1.1, 300, 4600, 0.9, 0.4, 'rise'); [0, 7, 12, 16, 19, 24].forEach((n, i) => s.bell(0.25 + i * 0.13, 392 * st(n), 1.5, 0.28)); [0, 7, 12].forEach((n) => s.tone(1, 196 * st(n), 196 * st(n), 2, 0.2, { atk: 0.2, vib: 0.004, k: 2 })); s.room(0.5, 0.88); }, W),
  stele_read: A(1.6, 1, 0.6, (s) => s.wood(0, 150, 12, 0.6).air(0, 0.7, 300, 800, 1, 0.3).bell(0.12, 330, 2.4, 0.3).bell(0.3, 495, 2.4, 0.2).room(0.4, 0.85), W),
  shrine_bloom: A(2.8, 1, 0.75, (s) => { s.air(0, 1.2, 600, 3600, 0.9, 0.3); penta.forEach((n, i) => s.glass(0.06 + i * 0.09, 440 * st(n), 2.8, 0.24)); [0, 7, 16].forEach((n) => s.tone(0.3, 220 * st(n), 220 * st(n), 2.2, 0.16, { atk: 0.3, vib: 0.004, k: 2 })); s.room(0.5, 0.88); }, W),
  shrine_warp: A(2, 1, 0.8, (s) => { s.air(0, 1.3, 260, 5200, 1, 0.8, 'rise').tone(0, 165, 1320, 1.2, 0.3, { fm: 1.5, k: 0.5 }); [0, 7, 12].forEach((n, i) => s.glass(1.15 + i * 0.05, 880 * st(n), 4, 0.3)); s.room(0.4, 0.85); }, W),
  gate_melt: A(2.2, 1, 0.8, (s) => { s.air(0, 1.9, 2600, 500, 0.7, 0.6).burst(0, 1.6, 500, 0.5, 3).steel(0, 150, 2, 0.4); s.sprinkle(0.1, 1.7, 26, (t, i, r) => s.burst(t, 0.025, 5600, 0.35 * r)); }, W),
  gate_chain: A(1.4, 1, 0.9, (s) => { s.steel(0, 520, 7, 0.7).burst(0, 0.08, 4200, 0.9).thump(0, 180, 60, 0.2, 0.7); s.sprinkle(0.12, 0.8, 11, (t, i, r) => s.steel(t, 900 + 900 * r, 18, 0.34)); }, W),
  gate_open: A(2.2, 1, 0.85, (s) => { s.burst(0, 1.8, 420, 0.8, 2).thump(0, 80, 40, 1.4, 0.5, 2); s.sprinkle(0, 1.7, 22, (t, i, r) => s.wood(t, 170 + 420 * r, 22, 0.24)); s.room(0.25, 0.7); }, W),
  arena_gate: A(1.2, 1, 0.9, (s) => s.thump(0, 150, 34, 0.7, 1, 9).steel(0, 230, 5, 0.6).burst(0, 0.3, 1300, 0.8).room(0.25, 0.7), W),
  cage_break: A(1.3, 1, 0.9, (s) => { s.steel(0, 700, 6, 0.6).burst(0, 0.1, 4600, 0.9); s.sprinkle(0.05, 0.8, 12, (t, i, r) => s.steel(t, 700 + 1500 * r, 14, 0.3)); }, W),
  encounter_start: A(1.6, 1, 0.85, (s) => s.thump(0, 120, 40, 0.8, 1, 6).thump(0.22, 120, 40, 0.9, 0.9, 6).tone(0, 98, 104, 1.3, 0.4, { fm: 2.6, ratio: 1.02, k: 2 }).room(0.35, 0.8), W),
  encounter_clear: A(2, 1, 0.75, (s) => { [0, 5, 9, 12].forEach((n, i) => s.bell(i * 0.12, 440 * st(n), 2.2, 0.32)); s.thump(0, 140, 60, 0.3, 0.4).room(0.45, 0.85); }, W),
  hazard_spikes: A(0.45, 2, 0.8, (s) => s.steel(0, 1700, 14, 0.5).burst(0, 0.09, 3200, 0.8).thump(0, 180, 70, 0.12, 0.6), W),
  hazard_toxic: A(0.8, 2, 0.7, (s) => { s.air(0, 0.7, 3200, 1900, 0.8, 0.5); s.sprinkle(0, 0.6, 12, (t, i, r) => s.tone(t, 160 + 320 * r, 330 + 560 * r, 0.07, 0.24)); }, W),
  hazard_saw: A(0.6, 2, 0.75, (s) => s.tone(0, 880, 640, 0.5, 0.4, { fm: 5, ratio: 1.07, k: 2 }).steel(0, 1300, 9, 0.4).burst(0, 0.2, 5000, 0.5), W),
  hazard_press: A(1, 2, 0.9, (s) => s.thump(0, 120, 34, 0.5, 1, 10).steel(0, 190, 7, 0.6).air(0.14, 0.7, 3600, 2200, 0.9, 0.3), W),
  hazard_vent: A(1.1, 2, 0.65, (s) => s.air(0, 1, 2600, 3400, 0.6, 0.9).air(0, 0.9, 700, 900, 0.9, 0.35), W),
  hazard_magnet: A(1.2, 1, 0.65, (s) => s.tone(0, 92, 118, 1.1, 0.8, { fm: 1.6, ratio: 3, atk: 0.12, vib: 0.02, k: 1 }), W),
  hazard_lava: A(0.9, 2, 0.8, (s) => { s.burst(0, 0.5, 700, 0.8).air(0, 0.8, 4200, 2400, 0.7, 0.5); s.sprinkle(0, 0.6, 7, (t, i, r) => s.tone(t, 90 + 90 * r, 180 + 160 * r, 0.1, 0.4)); }, W),
  quake: A(3, 1, 0.95, (s) => { s.burst(0, 2.8, 160, 1.4, 2).thump(0, 48, 32, 2.6, 0.7, 1); s.sprinkle(0.1, 2.3, 30, (t, i, r) => s.wood(t, 130 + 460 * r, 18, 0.2)); }, W),
  prop_chain: A(0.6, 3, 0.5, (s) => s.sprinkle(0, 0.32, 5, (t, i, r) => s.steel(t, 1300 + 1100 * r, 20, 0.3)), W),
  prop_bell: A(3, 2, 0.6, (s) => s.bell(0, 392, 1.5, 0.6).burst(0, 0.02, 3800, 0.3).room(0.35, 0.85), W),
  prop_glow: A(1, 3, 0.4, (s) => s.glass(0, 1047 * st(penta[s.v % 5]), 4.5, 0.4).glass(0.09, 1568 * st(penta[s.v % 5]), 5, 0.25).room(0.35, 0.8), W),
  prop_chime: A(1.8, 4, 0.5, (s) => s.glass(0, 784 * st(penta[s.v % 6]), 2.4, 0.6).room(0.4, 0.85), W),
  prop_pot_break: A(0.6, 3, 0.7, (s) => { s.burst(0, 0.08, 3600, 0.9); s.sprinkle(0, 0.3, 9, (t, i, r) => s.modal(t, 700 + 1500 * r, [1, 2.3, 3.9], 26, 0.36)); }, W),
  prop_rattle: A(0.45, 3, 0.45, (s) => s.sprinkle(0, 0.26, 5, (t, i, r) => s.steel(t, 900 + 700 * r, 26, 0.3)), W),
  prop_gear: A(0.9, 2, 0.5, (s) => s.sprinkle(0, 0.7, 6, (t) => s.wood(t, 260, 34, 0.5).steel(t, 520, 28, 0.2)), W),
  prop_birds: A(1.6, 3, 0.5, (s) => { s.sprinkle(0, 1.1, 20, (t, i, r) => s.burst(t, 0.03, 2200, 0.35 * (1 - i / 24))); s.sprinkle(0.05, 1, 6, (t, i, r) => s.tone(t, 2400 + 1400 * r, 3000 + 1700 * r, 0.07, 0.2, { vib: 0.03 })); }, W),
  prop_leaves: A(0.7, 3, 0.4, (s) => s.sprinkle(0, 0.5, 14, (t, i, r) => s.burst(t, 0.035, 4200, 0.4 * r)), W),
  platform_crumble: A(1, 2, 0.75, (s) => { s.burst(0, 0.7, 600, 0.8, 4); s.sprinkle(0, 0.7, 15, (t, i, r) => s.wood(t, 240 + 560 * r, 24, 0.3)); }, W),
  trial_start: A(2.2, 1, 0.8, (s) => s.thump(0, 90, 40, 1.2, 0.8, 3).bell(0, 220, 1.6, 0.5).bell(0.25, 233, 1.6, 0.4).air(0, 1.8, 240, 700, 0.9, 0.35, 'rise').room(0.45, 0.88), W),
  // năm thứ đuổi theo trong các đền: gầm một nhịp dài, trò chơi lặp lại nhanh dần khi nó áp sát
  chase_storm: A(1.9, 3, 0.85, (s) => { s.air(0, 1.8, 260, 900, 0.7, 1).air(0.1, 1.5, 1800, 3600, 0.9, 0.4).tone(0, 62, 74, 1.7, 0.5, { fm: 2.4, ratio: 3, atk: 0.2, k: 1 }); s.sprinkle(0.1, 1.4, 14, (t, i, r) => s.burst(t, 0.03, 6000, 0.5 * r)); }, W),
  chase_thorn: A(1.7, 3, 0.85, (s) => { s.sprinkle(0, 1.5, 34, (t, i, r) => s.wood(t, 120 + 420 * r, 20, 0.42)); s.burst(0, 1.5, 520, 0.7, 2).thump(0, 74, 40, 1.2, 0.6, 2); s.sprinkle(0, 1.4, 14, (t, i, r) => s.burst(t, 0.04, 4200, 0.5 * r)); }, W),
  chase_cave: A(1.9, 3, 0.95, (s) => { s.burst(0, 1.8, 190, 1.3, 2).thump(0, 56, 32, 1.6, 0.7, 1); s.sprinkle(0, 1.4, 9, (t, i, r) => s.thump(t, 150, 40, 0.3, 0.5 + 0.4 * r, 12).burst(t, 0.18, 900, 0.6)); }, W),
  chase_tide: A(1.9, 3, 0.85, (s) => { s.air(0, 1.8, 200, 620, 0.6, 1).air(0.2, 1.5, 1100, 2100, 0.7, 0.45).burst(0, 1.7, 340, 0.7, 2); s.sprinkle(0.1, 1.5, 16, (t, i, r) => s.tone(t, 260 + 420 * r, 520 + 700 * r, 0.06, 0.16)); }, W),
  chase_lava: A(1.9, 3, 0.9, (s) => { s.burst(0, 1.8, 240, 1.1, 2).air(0, 1.7, 3400, 1800, 0.7, 0.35); s.sprinkle(0, 1.5, 13, (t, i, r) => s.tone(t, 70 + 80 * r, 150 + 140 * r, 0.14, 0.5)); }, W),
  crate_hit: A(0.24, 4, 0.7, (s) => s.wood(0, 230, 24, 0.8).burst(0, 0.05, 2400, 0.7), W),
  crate_break: A(0.7, 3, 0.8, (s) => { s.burst(0, 0.14, 2600, 1).thump(0, 180, 70, 0.14, 0.5); s.sprinkle(0, 0.36, 10, (t, i, r) => s.wood(t, 260 + 600 * r, 24, 0.45)); }, W),
  forge: A(0.9, 3, 0.8, (s) => s.steel(0, 980, 6, 0.7).burst(0, 0.04, 5200, 0.8).thump(0, 190, 90, 0.1, 0.4), W),
  forge_upgrade: A(2.2, 1, 0.85, (s) => { [0, 0.24, 0.48].forEach((t, i) => s.steel(t, 880 * st(i * 2), 6, 0.5).burst(t, 0.04, 5000, 0.6)); [0, 7, 12, 16].forEach((n, i) => s.bell(0.72 + i * 0.07, 523 * st(n), 2.2, 0.26)); s.room(0.35, 0.8); }, W),
  area_exit: A(1.1, 1, 0.5, (s) => s.air(0, 1, 380, 1100, 0.8, 0.8).tone(0, 220, 330, 0.8, 0.12), W),
  area_rise: A(2.6, 1, 0.75, (s) => { s.air(0, 2.3, 260, 3000, 0.8, 0.8, 'rise'); penta.slice(0, 8).forEach((n, i) => s.glass(0.3 + i * 0.2, 392 * st(n), 3, 0.2)); s.room(0.4, 0.85); }, W),
  chapter_end: A(5, 1, 0.85, (s) => { [[0, 0], [7, 0.02], [12, 0.04], [14, 0.6], [16, 1.1], [19, 1.6], [24, 2.1]].forEach(([n, t]) => s.bell(t, 262 * st(n), 0.9, 0.3)); [0, 7, 12, 16].forEach((n) => s.tone(0, 131 * st(n), 131 * st(n), 4.6, 0.15, { atk: 0.4, vib: 0.003, k: 1.6 })); s.room(0.5, 0.9); }, W),
  seed_grow: A(2, 1, 0.75, (s) => { s.sprinkle(0, 1.5, 24, (t, i, r) => s.wood(t, 200 + 26 * i, 26, 0.26)); s.air(0, 1.5, 400, 1900, 1, 0.4); [0, 4, 7, 12].forEach((n, i) => s.glass(0.5 + i * 0.28, 440 * st(n), 4, 0.22)); s.room(0.3, 0.75); }, W),
  water_splash: A(0.8, 3, 0.7, (s) => { s.burst(0, 0.5, 1900, 0.9, 5); s.sprinkle(0.05, 0.55, 12, (t, i, r) => s.tone(t, 460 + 800 * r, 900 + 1400 * r, 0.05, 0.16)); }, W),
  siege_horn: A(3.4, 1, 0.9, (s) => s.growl(0, 2.9, 87, 0.8, { form: [350, 880, 1760], rough: 0.05, bend: 1.02, shape: 0.5 }).growl(0.5, 2.4, 131, 0.45, { form: [420, 1050, 2100], rough: 0.05, bend: 1.01 }).room(0.5, 0.9), W),

  // ---------- giao diện và phân cảnh ----------
  ui_open: A(0.35, 1, 0.45, (s) => s.glass(0, 880, 14, 0.4).glass(0.06, 1320, 14, 0.4).air(0, 0.2, 900, 2400, 1.2, 0.2), U),
  ui_close: A(0.3, 1, 0.45, (s) => s.glass(0, 1175, 15, 0.4).glass(0.06, 784, 15, 0.4), U),
  ui_move: A(0.09, 2, 0.35, (s) => s.wood(0, 880, 60, 0.6).glass(0, 1760, 50, 0.15), U),
  ui_confirm: A(0.5, 1, 0.5, (s) => s.glass(0, 1047, 9, 0.45).glass(0.05, 1568, 8, 0.4), U),
  scene_rumble: A(2.4, 1, 0.8, (s) => s.burst(0, 2.2, 140, 1.3, 2).thump(0, 52, 30, 2, 0.6, 1), U),
  scene_heart: A(1.2, 1, 0.8, (s) => s.thump(0, 90, 42, 0.24, 1).thump(0.26, 78, 38, 0.3, 0.75), U),
};

export function render(key, v) {
  const a = SFX[key], s = new S(key, v, a.len);
  a.fn(s);
  const x = hp(s.x, 28, SR), fade = Math.floor(0.02 * SR);
  for (let i = 0; i < fade; i++) x[x.length - 1 - i] *= i / fade;
  const g = a.vol * 0.95 / peak([x]);
  for (let i = 0; i < x.length; i++) x[i] *= g;
  return x;
}
