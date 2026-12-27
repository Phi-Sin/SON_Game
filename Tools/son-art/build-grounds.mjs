// node Tools/son-art/build-grounds.mjs [chủ đề…] [--preview dir] [--dry]
// Chất liệu mặt đất lặp liền mạch 1024 px = 32 u: RGB = màu chưa chiếu sáng, A = độ cao (shader SON/Ground tính sáng từ đó). Kèm Noise.png dùng chung.
import path from 'node:path'; import { fileURLToPath } from 'node:url';
import { Buf, clamp, lerp, step, Rng, fbm, noise, ridge, worley, mix, hex, ramp, mod } from './lib/sky.mjs';
const here = path.dirname(fileURLToPath(import.meta.url)), OUT = path.resolve(here, '../../Assets/_Project/Art/Tiles'), N = 1024;
const F = (x, y, k, s, o = 4) => fbm((x / N) * k, (y / N) * k, s, o, k, k), R = (x, y, k, s, o = 4) => ridge((x / N) * k, (y / N) * k, s, o, k, k), W = (x, y, k, s, j) => worley((x / N) * k, (y / N) * k, s, k, k, j);
/** Đá tự nhiên: khối lớn chồng khối nhỏ, thớ nghiêng. */
const rock = (k, s, { strata = 0.25, crack = 0.5, big = 5 } = {}) => (x, y) => { const wx = x + (F(x, y, 6, s + 3, 3) - 0.5) * 120, wy = y + (F(x, y, 6, s + 4, 3) - 0.5) * 120, a = W(wx, wy * 1, big, s, 0.9), b = W(wx + 40, wy, k, s + 1, 0.9), c = W(wx, wy + 30, k * 3, s + 2, 0.9), st = R(x, y, 7, s + 6, 3); const h = 0.2 + a.id * 0.2 + (a.ax * (a.id - 0.5) + a.ay * 0.35) * 0.35 + clamp(a.e * 3) * 0.16 + b.id * 0.12 + (b.ay * 0.3 + b.ax * (b.id - 0.5)) * 0.2 + clamp(b.e * 3.4) * 0.12 * crack * 2 + clamp(c.e * 3) * 0.05 + (st - 0.6) * strata * 0.6 + (F(x, y, 48, s + 8, 3) - 0.5) * 0.1; return { h: clamp(h), v: (a.id - 0.5) * 0.3 + (b.id - 0.5) * 0.35 + (F(x, y, 24, s + 11, 4) - 0.5) * 0.5, gap: clamp(1 - b.e * 9) }; };
/** Thớ gỗ: rễ lớn chạy ngang bện nhau, khe sâu giữa các rễ. */
const grain = (s) => (x, y) => { const wy = y + (F(x, y, 4, s + 1, 3) - 0.5) * 150 + Math.sin((x / N) * TAU2 * 2) * 26, row = mod(wy, N) / N * 9, i = Math.floor(row), v = row - i, bulge = Math.sqrt(Math.max(0, 1 - Math.pow(v * 2 - 1, 2))), f = F(x * 1, wy * 4, 6, s + 5, 3), g = R(x, wy * 3, 5, s + 8, 3), id = noise(i * 3.7, s, 2); return { h: clamp(0.12 + bulge * 0.62 + (f - 0.5) * 0.18 + (g - 0.5) * 0.12), v: (id - 0.5) * 0.35 + (f - 0.5) * 0.5 + (v < 0.5 ? 0.14 : -0.08), gap: clamp((0.32 - bulge) * 2.6) }; };
const TAU2 = Math.PI * 2;
/** Tường khối xây: hàng cao thấp khác nhau, khối dài ngắn khác nhau, sứt mẻ. */
function ashlar(seed, { rows = 13, wide = [1.1, 2.6], gap = 3, rough = 1, chip = 1, plate = 0 } = {}) {
  const r = new Rng(seed), hs = Array.from({ length: rows }, () => r.r(0.7, 1.35)), T = hs.reduce((a, b) => a + b), ys = [0]; for (const h of hs) ys.push(ys[ys.length - 1] + Math.round((h / T) * N)); ys[rows] = N;
  const cut = hs.map((_, i) => { const H = ys[i + 1] - ys[i], c = [Math.round(r.r(0, 60))]; for (;;) { const x = c[c.length - 1] + Math.round(H * r.r(...wide)); if (x > N + c[0] - H * 0.8) break; c.push(x); } return c.map((x, k) => ({ x, w: (k + 1 < c.length ? c[k + 1] : N + c[0]) - x, id: r.r(), tx: r.g(), ty: r.g(), pl: r.ok(plate) })); });
  return (x, y) => { const sx = x + (F(x, y, 16, seed + 1, 2) - 0.5) * 7 * rough, sy = clamp(y + (F(x, y, 16, seed + 2, 2) - 0.5) * 7 * rough, 0, N - 0.01); let i = 0; while (ys[i + 1] <= sy) i++; const row = cut[i], X = mod(sx - row[0].x, N) + row[0].x; let b = row[0]; for (const q of row) if (X >= q.x) b = q; const H = ys[i + 1] - ys[i], u = X - b.x, v = sy - ys[i], e = Math.min(u, b.w - u, v, H - v), ch = (F(x, y, 32, seed + 5, 3) - 0.42) * 26 * chip, d = e - gap - Math.max(0, ch); const bev = clamp(d / 9); let h = 0.1 + bev * 0.5 + (b.id - 0.5) * 0.16 + (b.tx * (u / b.w - 0.5) + b.ty * (v / H - 0.5)) * 0.14 + (F(x, y, 40, seed + 7, 4) - 0.5) * 0.24 * rough; let v2 = (b.id - 0.5) * 0.75 + (F(x, y, 20, seed + 11, 4) - 0.5) * 0.55;
    if (b.pl) { const ru = Math.min(u, b.w - u), rv = Math.min(v, H - v), rv2 = Math.hypot(mod(u - 13, Math.max(26, (b.w - 26) / Math.max(1, Math.round((b.w - 26) / 34)))) , rv - 13); h = 0.14 + clamp((e - 2) / 4) * 0.42 + (e > 7 && e < 9 ? -0.08 : 0) + (F(x, y, 60, seed + 9, 2) - 0.5) * 0.04; if (rv2 < 4.5) h += 0.2; return { h: clamp(h), v: v2 * 0.6, gap: clamp(1 - e / 3), pl: 1 }; } return { h: clamp(h), v: v2, gap: clamp(1 - d / 4) }; };
}
const paint = (fn, pal, o = {}) => { const b = new Buf(N, N, true, true); for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) { const q = fn(x, y), up = fn(x, mod(y - 5, N)); let c = (q.pl ? o.plate ?? pal : pal)(clamp(0.44 + q.v * 0.55 + (q.h - 0.5) * 0.4)); c = mix(c, [c[0] * 0.34, c[1] * 0.33, c[2] * 0.42], clamp(q.gap * 0.9)); if (o.moss) { const m = clamp((F(x, y, 7, 91, 5) - (1 - o.mossAt) + (0.5 - q.h) * 0.35) * 5) * (0.75 + 0.25 * F(x, y, 64, 97, 2)); c = mix(c, o.moss(clamp(0.2 + F(x, y, 60, 93, 3) * 0.7)), m * 0.85); } if (o.rust) { const m = clamp((F(x, y, 9, 71, 5) - (1 - o.rustAt)) * 5); c = mix(c, o.rust(clamp(0.2 + F(x, y, 40, 73, 3) * 0.7)), m * 0.8); } const st = (F(x, y, 32, 55, 2) - 0.5) * 0.12; const i = (y * N + x) * 4; for (let k = 0; k < 3; k++) b.d[i + k] = clamp(c[k] * (1 + st)); b.d[i + 3] = q.h; } return b; };
const mossG = ramp(0x27401f, 0x47682a, 0x7d9a3a), rustC = ramp(0x4a2418, 0x7e4226, 0xb06a38);
export const THEMES = {
  Than: () => paint(rock(9, 3, { strata: 0.3 }), ramp(0x2a2024, 0x4a3636, 0x705048, 0x9c745e)),
  HoangMac: () => paint(rock(8, 13, { strata: 0.55 }), ramp(0x40343e, 0x665058, 0x8c6e6a, 0xb89684)),
  HoangMac_R: () => paint(rock(8, 13, { strata: 0.55 }), ramp(0x4c4438, 0x7c6c50, 0xa8946c, 0xd2bf92), { moss: mossG, mossAt: 0.5 }),
  NgoaiO: () => paint(ashlar(5, { rows: 14 }), ramp(0x363a38, 0x5a5e54, 0x827f6a, 0xaca488), { moss: ramp(0x2a3a26, 0x48582e, 0x74803e), mossAt: 0.42 }),
  Xuong: () => paint(ashlar(9, { rows: 11, plate: 0.34, wide: [1.3, 3] }), ramp(0x3a2c28, 0x60493c, 0x8a6a50, 0xb4906c), { plate: ramp(0x2c2e34, 0x4c4e54, 0x767470, 0xa8a090), rust: rustC, rustAt: 0.46 }),
  ThuVien: () => paint(ashlar(15, { rows: 9, wide: [1.4, 2.8], rough: 0.5, chip: 0.7 }), ramp(0x342e4c, 0x564c70, 0x7c7094, 0xaaa0b8)),
  KhoVuKhi: () => paint(ashlar(19, { rows: 12, plate: 0.45, wide: [1.2, 2.6], rough: 0.7 }), ramp(0x36222a, 0x5a383c, 0x84544e, 0xb0806c), { plate: ramp(0x26222c, 0x44404c, 0x6c6468, 0x9c9088), rust: rustC, rustAt: 0.4 }),
  // vùng Mộc: đất cỏ khô, đất rừng rêu phủ, thớ gỗ rễ cây
  DongCo: () => paint(rock(8, 33, { strata: 0.35 }), ramp(0x3a3226, 0x64563a, 0x927e50, 0xc4aa70), { moss: ramp(0x4a4020, 0x7c6c30, 0xb49c4c), mossAt: 0.4 }),
  DongCo_R: () => paint(rock(8, 33, { strata: 0.35 }), ramp(0x3e3828, 0x6c5e3e, 0x9c8656, 0xceb47c), { moss: mossG, mossAt: 0.56 }),
  Rung: () => paint(rock(7, 43, { strata: 0.2 }), ramp(0x242a2c, 0x40494a, 0x666c62, 0x949680), { moss: ramp(0x26361f, 0x46562a, 0x7a7e3e), mossAt: 0.5 }),
  Rung_R: () => paint(rock(7, 43, { strata: 0.2 }), ramp(0x2a342c, 0x4a5a44, 0x748060, 0xaab284), { moss: ramp(0x1f4a26, 0x3f7e2c, 0x86b83e), mossAt: 0.62 }),
  ReCay: () => paint(grain(7), ramp(0x2a1c12, 0x523820, 0x845e34, 0xbc9254), { moss: ramp(0x243418, 0x445c24, 0x7c8c38), mossAt: 0.38 }),
  // vùng Thổ: đá trầm tích phân tầng, đá mỏ có vân hổ phách
  HemNui: () => paint(rock(7, 53, { strata: 0.95, big: 4 }), ramp(0x4a2c26, 0x7c4a34, 0xae7448, 0xdcac70)),
  HemNui_R: () => paint(rock(7, 53, { strata: 0.95, big: 4 }), ramp(0x52322a, 0x8a5438, 0xbe8250, 0xecc080), { moss: ramp(0x3a5226, 0x6a8432, 0xa8b848), mossAt: 0.44 }),
  MoQuang: () => paint(rock(9, 63, { strata: 0.4, big: 6 }), ramp(0x2c2224, 0x4c3a34, 0x745848, 0xa4805c), { rust: ramp(0x5a3410, 0xa06a1c, 0xe0a83c), rustAt: 0.34 }),
  // vùng Thủy: đá suối ẩm rêu, gạch san hô của thành phố chìm
  ThacNuoc: () => paint(rock(8, 73, { strata: 0.3 }), ramp(0x26303c, 0x42525c, 0x687c80, 0x98aca4), { moss: ramp(0x24403c, 0x3c6054, 0x6c8c6c), mossAt: 0.4 }),
  ThacNuoc_R: () => paint(rock(8, 73, { strata: 0.3 }), ramp(0x2a3a44, 0x486270, 0x749498, 0xa8c8bc), { moss: ramp(0x1c4c38, 0x3a8450, 0x84c468), mossAt: 0.58 }),
  ThanhPhoChim: () => paint(ashlar(35, { rows: 9, wide: [1.2, 2.6], rough: 1.2, chip: 1.2, gap: 4 }), ramp(0x1c3444, 0x34586a, 0x5c8890, 0x98c0b4), { moss: ramp(0x4a2a4c, 0x8a4668, 0xd88088), mossAt: 0.3 }),
  // vùng Hỏa: tro nguội, đá núi lửa có khe đỏ
  TroNui: () => paint(rock(8, 83, { strata: 0.3 }), ramp(0x2a2628, 0x484144, 0x6e6462, 0x9c9088), { rust: ramp(0x5a2418, 0xa04420, 0xe08038), rustAt: 0.24 }),
  TroNui_R: () => paint(rock(8, 83, { strata: 0.3 }), ramp(0x342c2c, 0x584a44, 0x82705e, 0xb4a284), { moss: ramp(0x34481e, 0x64802c, 0xa8b844), mossAt: 0.52 }),
  MiengLua: () => paint(rock(9, 93, { strata: 0.2, big: 6 }), ramp(0x1e181e, 0x382a30, 0x5a4242, 0x886258), { rust: ramp(0x7a2410, 0xd85818, 0xffb848), rustAt: 0.3 }),
  // Tầng Đáy: kim loại của Lõi, tấm ghép đinh tán
  TamDia: () => paint(ashlar(45, { rows: 10, plate: 0.6, wide: [1.2, 2.8], rough: 0.4, chip: 0.5 }), ramp(0x28243c, 0x443e60, 0x6c648a, 0xa49cbc), { plate: ramp(0x2c2838, 0x504a60, 0x80788c, 0xbcb0b8), rust: ramp(0x5c3a18, 0xa87430, 0xf0c468), rustAt: 0.26 }),
  DaiTanTich: () => paint(ashlar(25, { rows: 8, wide: [1.2, 2.4], rough: 1.3, chip: 1.4, gap: 4 }), ramp(0x24403f, 0x406460, 0x688a7c, 0x9cb498), { moss: ramp(0x1f4a30, 0x3c7a3c, 0x7eac4c), mossAt: 0.5 }),
};
const a = process.argv.slice(2), pi = a.indexOf('--preview'), prev = pi >= 0 ? a.splice(pi, 2)[1] : null, dry = a.includes('--dry'), want = a.filter((x) => !x.startsWith('--'));
if (!want.length) { const M = 256, b = new Buf(M, M, true, true); for (let y = 0; y < M; y++) for (let x = 0; x < M; x++) { const i = (y * M + x) * 4, f = (k, s, o) => fbm((x / M) * k, (y / M) * k, s, o, k, k), w = worley((x / M) * 12, (y / M) * 12, 4, 12, 12); b.d[i] = clamp((f(8, 1, 5) - 0.5) * 1.7 + 0.5); b.d[i + 1] = clamp((f(8, 21, 5) - 0.5) * 1.7 + 0.5); b.d[i + 2] = clamp((f(32, 41, 3) - 0.5) * 1.6 + 0.5); b.d[i + 3] = clamp(w.e); }
  if (!dry) saveRaw(b, path.join(OUT, 'Noise.png')); }
import fs from 'node:fs'; import { png } from './lib/buf.mjs';
function saveRaw(b, f) { const o = new Uint8Array(b.d.length); for (let i = 0; i < o.length; i++) o[i] = Math.round(clamp(b.d[i]) * 255); fs.writeFileSync(f, png(b.w, b.h, o)); }
for (const n of want.length ? want : Object.keys(THEMES)) { const t = Date.now(), b = THEMES[n](); if (!dry) saveRaw(b, path.join(OUT, `Ground_${n}.png`));
  if (prev) { const o = new Buf(512, 512); const hh = (x, y) => b.d[(mod(y, N) * N + mod(x, N)) * 4 + 3]; o.fill((x, y) => { const X = x * 1, Y = y * 1, i = (Y * N + X) * 4, nx = (hh(X, Y) - hh(X + 1, Y)) * 7, ny = (hh(X, Y) - hh(X, Y + 1)) * 7, l = clamp((nx * 0.5 + ny * 0.8 + 0.7) / Math.hypot(nx, ny, 1)); return [b.d[i] * l * 1.4, b.d[i + 1] * l * 1.4, b.d[i + 2] * l * 1.4]; }); o.save(path.join(prev, `gr_${n}.png`)); }
  console.log(n, Date.now() - t, 'ms'); }
