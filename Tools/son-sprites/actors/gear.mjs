// Trang bị (24x24, mỗi sheet 7 khung = 7 bậc), thuốc và bẫy, biểu tượng kỹ năng, bẫy đặt ngoài bản đồ, và ngôi đền phép.
import { Cel, ramp, add, pol, rot, lerp, clamp } from '../lib/raster.mjs';
import { STEEL, DARK, BRASS, RUST, VERD, HOT, INK, grime } from '../lib/metal.mjs';
const TAU = Math.PI * 2, S = Math.sin, C = Math.cos;
const cell = (w, h, ox = w / 2, oy = h - 4) => ({ w, h, ox: Math.round(ox), oy: Math.round(oy) });
const P = {}; const def = (n, q, frames, fps, draw, loop = true) => { P[n] = { cell: q, fps, loop, make: () => Array.from({ length: frames }, (_, i) => { const c = new Cel(q.w, q.h, q.ox, q.oy); draw(c, i / frames, i); c.outline(INK); return c; }) }; };
const WOOD = ramp(0x241812, 0x4a3222, 0x7a5636, 0xa8804e, 0xd8b47c), CLOTH = ramp(0x3a1420, 0x6a2030, 0x9c3440, 0xd86a5c), JADE = ramp(0x123428, 0x22604a, 0x3c9670, 0x7cd0a0, 0xd8ffe4),
  STONE7 = ramp(0x2c2440, 0x54457a, 0x8468b0, 0xb89ae0, 0xf0e0ff), AMBER = ramp(0x5a2c0c, 0x9c5614, 0xe09428, 0xffcc5c, 0xfff4c0), SEA = ramp(0x1c3a5c, 0x347098, 0x6cb4cc, 0xb8e8ec, 0xffffff),
  GOLD = ramp(0x5c3a10, 0xa06a1c, 0xe0a838, 0xffdc78, 0xfffad0), OBS = ramp(0x14080e, 0x34121c, 0x64202a, 0xa83830, 0xf08050), LAVA = ramp(0x7a1c10, 0xc83c18, 0xf88028, 0xffc850, 0xfff6c0),
  PEARL = ramp(0x5c5880, 0x9a94c0, 0xd0cce8, 0xf4f0fc, 0xffffff), IVORY = ramp(0x6a5478, 0xa890b4, 0xdcc8dc, 0xf8ecf0, 0xffffff), WHITE = ramp(0x707070, 0xa8a8a8, 0xdcdcdc, 0xffffff),
  ROCK = ramp(0x1c1a28, 0x343244, 0x545064, 0x7a7486, 0xa8a0a8, 0xd4ccc4), PETAL = ramp(0x5c2240, 0x9a3c60, 0xd8628c, 0xf48cbf, 0xffd4e4), MOSS = ramp(0x1c2a20, 0x34503a, 0x5a7c50, 0x8cae6c),
  GLASS = ramp(0x2a4058, 0x50788c, 0x8cb8c4, 0xd0eef0, 0xffffff), RED = ramp(0x4a0f1c, 0x8c2030, 0xd84050, 0xff8c80, 0xffe0d0), VIO = ramp(0x2a1c40, 0x54387c, 0x8c60bc, 0xc4a0ec, 0xf4e8ff), GREEN = ramp(0x1c3414, 0x3c6c24, 0x74b03c, 0xb8e070, 0xf4ffc8);
const METAL = [RUST, STEEL, JADE, STONE7, SEA, OBS, IVORY], TRIM = [DARK, BRASS, WOOD, AMBER, GOLD, LAVA, GOLD], LINING = [WOOD, CLOTH, MOSS, DARK, PEARL, DARK, PETAL];

// ---- sáu món giáp: cùng một dáng, bậc cao thêm sừng, vân, ngọc và ánh sáng ----
const gem = (c, p, r, t) => { if (t >= 1) c.ball(p, r, r, t >= 6 ? PETAL : TRIM[t], { glow: t >= 3 ? 1 : 0, bias: 0.15 }); };
const G = {
  head: (c, t) => { const m = METAL[t], r = TRIM[t];
    c.poly([[-7, 1], [-8, 9], [-5, 15], [0, 17], [5, 15], [8, 9], [7, 1], [3, 0], [3, 6], [-3, 6], [-3, 0]], m, { round: 5, tone: grime(t ? 0.1 : 0.26, 4) });
    c.poly([[-3, 6], [3, 6], [3, 8.5], [-3, 8.5]], DARK, { round: 2 }); c.limb([-7, 9.5], [7, 9.5], 0.9, 0.9, r);
    if (t >= 2) for (const s of [-1, 1]) c.poly([[s * 6, 11], [s * (9 + (t > 4 ? 1 : 0)), 13 + t * 0.8], [s * 7.4, 17 + (t > 4 ? 2 : 0)], [s * 5, 13]], r, { round: 2 });
    if (t >= 1) c.limb([0, 14], [0, 17 + Math.min(3, t * 0.6)], 1.1, 0.5, r); gem(c, [0, 12], 1.5, t); },
  body: (c, t) => { const m = METAL[t], r = TRIM[t];
    c.poly([[-6, 0], [-7, 7], [-9, 13], [-5, 17], [-2, 15], [2, 15], [5, 17], [9, 13], [7, 7], [6, 0]], m, { round: 5, tone: grime(t ? 0.1 : 0.26, 4) });
    c.line([0, 1], [0, 13], m[1]); c.limb([-6, 4], [6, 4], 1, 1, LINING[t]); if (t >= 1) { c.limb([-5, 15.5], [0, 11], 0.7, 0.7, r); c.limb([5, 15.5], [0, 11], 0.7, 0.7, r); }
    if (t >= 3) for (const s of [-1, 1]) c.poly([[s * 6, 12], [s * 11, 14 + t * 0.4], [s * 8, 17], [s * 5, 16]], r, { round: 2 }); gem(c, [0, 10], 1.9, t); },
  arms: (c, t) => { const m = METAL[t], r = TRIM[t];
    c.poly([[-6, 0], [-8, 5], [-5, 15], [2, 17], [7, 13], [5, 3], [1, 0]], m, { round: 5, tone: grime(t ? 0.1 : 0.26, 4) }); for (const y of [4, 8, 12]) c.limb([-6 + y * 0.15, y], [5 + y * 0.1, y + 1.2], 0.55, 0.55, y === 8 ? r : m);
    if (t >= 2) c.poly([[-6, 9], [-10, 12 + t * 0.5], [-6, 13]], r, { round: 2 }); if (t >= 4) c.poly([[-5, 13], [-9, 17], [-3, 16]], r, { round: 2 }); gem(c, [0, 9], 1.7, t); },
  gloves: (c, t) => { const m = METAL[t], r = TRIM[t];
    c.poly([[-5, 0], [-6, 6], [-5, 10], [5, 10], [6, 6], [4, 0]], LINING[t], { round: 4 }); c.ball([0, 11], 6.4, 5, m, { tone: grime(t ? 0.1 : 0.26, 4) }); for (const x of [-4.4, -1.5, 1.5, 4.4]) c.ball([x, 14.6], 1.8, 2.6, m); c.limb([5, 8], [8, 12], 1.9, 1.5, m); c.limb([-5.6, 5], [5.6, 5], 1, 1, r);
    if (t >= 2) for (const x of [-4.4, 0, 4.4]) c.poly([[x - 1.2, 15], [x, 17.4 + t * 0.35], [x + 1.2, 15]], r, { round: 1 }); gem(c, [0, 10.5], 1.6, t); },
  legs: (c, t) => { const m = METAL[t], r = TRIM[t];
    c.poly([[-6, 17], [6, 17], [7, 10], [6, 0], [1.6, 0], [0, 9], [-1.6, 0], [-6, 0], [-7, 10]], LINING[t], { round: 4, tone: grime(0.16, 4) }); for (const s of [-1, 1]) { c.poly([[s * 2, 13], [s * 7, 13], [s * 6.4, 7], [s * 3, 7]], m, { round: 3 }); c.ball([s * 4.2, 5], 2, 2, r); if (t >= 3) c.poly([[s * 6, 8], [s * 10, 10 + t * 0.4], [s * 6.6, 12]], r, { round: 2 }); }
    c.limb([-6, 16], [6, 16], 1.2, 1.2, r); gem(c, [0, 16], 1.5, t); },
  boots: (c, t) => { const m = METAL[t], r = TRIM[t];
    c.poly([[-6, 0], [-6, 5], [-5, 16], [2, 16], [2, 7], [8, 4], [9, 0]], m, { round: 4, tone: grime(t ? 0.1 : 0.26, 4) }); c.limb([-6, 0.4], [9, 0.4], 0.8, 0.8, DARK); c.limb([-5.4, 14.6], [2.4, 14.6], 1.2, 1.2, r); c.limb([-5.6, 7], [2.4, 7], 0.7, 0.7, LINING[t]);
    if (t >= 2) c.poly([[-5, 12], [-11, 15 + t * 0.4], [-9, 11], [-10, 9], [-5, 8]], r, { round: 2, glow: t >= 5 ? 1 : 0 }); gem(c, [-1.4, 11], 1.5, t); },
};
for (const [n, f] of Object.entries(G)) def(n, cell(28, 28, 14, 24), 7, 1, (c, _, t) => { f(c, t); if (t === 6) for (let i = 0; i < 5; i++) { const p = add([0, 9], pol(i * 72 + 18, 11.4)); c.dot(p[0], p[1], [PETAL, AMBER, GREEN, SEA, VIO][i][3], 1); } });

// ---- thuốc, bẫy (biểu tượng) ----
const flask = (c, k, w = 6.4) => { c.ball([0, 6.4], w + 1.2, 7, GLASS); c.ball([0, 5.6], w, 5.6, k, { glow: 1 }); c.limb([0, 12], [0, 15], 2, 2, GLASS); c.limb([0, 16], [0, 17.4], 1.9, 1.6, WOOD); c.ball([-2.6, 8.4], 1, 1.8, WHITE, { noEdge: true, bias: 0.3 }); };
const I = {
  cao: (c) => { c.poly([[-8, 1], [-9, 9], [9, 9], [8, 1]], WOOD, { round: 5 }); c.ball([0, 9.4], 8.4, 3, RED, { glow: 1 }); c.ball([0, 12], 3.6, 3, PETAL); c.limb([-8.4, 4], [8.4, 4], 0.8, 0.8, BRASS); },
  cuong: (c) => { flask(c, LAVA); c.poly([[-2, 3], [-2.4, 7], [0, 10], [2.4, 7], [2, 3]], AMBER, { round: 2, glow: 1 }); },
  da: (c) => { flask(c, ROCK, 6.8); c.poly([[-3, 3], [-3.4, 7], [0, 9.4], [3.4, 7], [2.4, 3]], AMBER, { round: 3 }); },
  suong: (c) => { flask(c, SEA); for (const [x, y] of [[-2, 5], [2, 7], [0, 3]]) c.ball([x, y], 1, 1, WHITE, { noEdge: true, glow: 1 }); },
  gai: (c) => { c.limb([-9, 1.6], [9, 1.6], 1.8, 1.8, RUST); for (const [x, h] of [[-7, 9], [-3.4, 13], [0.4, 16], [4, 12], [7.4, 9]]) c.poly([[x - 1.7, 2], [x, h], [x + 1.7, 2]], STEEL, { round: 2 }); },
  nhua: (c) => { c.poly([[-8, 1], [-7, 8], [-3, 11], [4, 10], [8, 6], [9, 1]], AMBER, { round: 5, glow: 1 }); for (const [x, y, r] of [[-3, 5, 1.6], [3, 4, 1.2], [1, 8, 1]]) c.ball([x, y], r, r, HOT, { noEdge: true }); c.limb([-6, 8], [-8, 15], 1.1, 0.7, MOSS); c.limb([4, 9], [7, 16], 1.1, 0.7, MOSS); },
  baotu: (c) => { c.ball([0, 7], 7.6, 7, GLASS); for (const [x, y, r] of [[-3, 5, 2.6], [3, 6, 2.8], [0, 9, 2.6], [0, 3, 2]]) c.ball([x, y], r, r, VIO, { glow: 1 }); c.limb([-3, 14.5], [3, 14.5], 1.6, 1.6, WOOD); c.limb([2, 15], [6, 17], 0.7, 0.5, CLOTH); },
};
for (const [n, f] of Object.entries(I)) def('tool_' + n, cell(28, 28, 14, 24), 1, 1, f);

// ---- năm Ấn Ngũ Hành: nụ → hoa hé → hoa nở rực, mỗi hệ một dấu ở giữa ----
const SEALS = {
  kim: [STEEL, (c) => c.poly([[-1.2, 5], [-1.2, 11], [0, 14], [1.2, 11], [1.2, 5]], WHITE, { round: 1 })],
  moc: [GREEN, (c) => { c.poly([[0, 5], [-3.4, 9], [0, 14], [3.4, 9]], WHITE, { round: 3 }); c.line([0, 5], [0, 12], GREEN[1]); }],
  tho: [AMBER, (c) => c.poly([[-3.4, 6], [0, 13], [3.4, 6]], WHITE, { round: 1 })],
  thuy: [SEA, (c) => c.poly([[0, 14], [-3, 8.4], [-1.8, 5.6], [1.8, 5.6], [3, 8.4]], WHITE, { round: 3 })],
  hoa: [LAVA, (c) => c.poly([[-2.6, 5.4], [-3, 9], [-0.8, 10], [0.4, 14], [3, 9.4], [2.4, 5.4]], WHITE, { round: 2 })],
};
for (const [n, [k, mark]] of Object.entries(SEALS)) def('seal_' + n, cell(28, 28, 14, 24), 3, 1, (c, _, t) => {
  const o = [0, 9.4], L = [7, 9, 11.4][t];
  if (t > 1) for (let i = 0; i < 5; i++) c.poly([o, add(o, pol(126 + i * 72 - 14, 9)), add(o, pol(126 + i * 72, 11.6)), add(o, pol(126 + i * 72 + 14, 9))], GOLD, { round: 2 });
  for (let i = 0; i < 5; i++) { const a = 90 + i * 72, w = [17, 24, 29][t]; c.poly([o, add(o, pol(a - w, L * 0.68)), add(o, pol(a, L)), add(o, pol(a + w, L * 0.68))], k, { round: 3, glow: t > 1 ? 1 : 0, bias: t * 0.08 - 0.08 }); }
  c.ball(o, 5.4, 5.4, t ? GOLD : DARK, { bias: -0.1 }); c.ball(o, 4.4, 4.4, k, { bias: -0.35, noEdge: true }); mark(c);
});

// ---- chín loại kỹ năng: trắng, giao diện tự nhuộm màu nguyên tố ----
const arrow = (c, a, b, w = 1.3) => { c.limb(a, b, w * 0.4, w, WHITE); const q = Math.atan2(b[1] - a[1], b[0] - a[0]) * 180 / Math.PI; c.poly([add(b, pol(q, 4)), add(b, pol(q + 125, 3.4)), add(b, pol(q - 125, 3.4))], WHITE, { round: 2 }); };
const arc = (c, o, r, a0, a1, w0, w1) => { let p = add(o, pol(a0, r)); for (let i = 1; i <= 12; i++) { const u = i / 12, n = add(o, pol(lerp(a0, a1, u), r)); c.limb(p, n, lerp(w0, w1, (i - 1) / 12), lerp(w0, w1, u), WHITE, { noEdge: true }); p = n; } };
const K = {
  dash: (c) => { arrow(c, [-6, 9], [5, 9], 1.8); c.limb([-10, 13], [-1, 13], 0.3, 0.8, WHITE); c.limb([-10, 5], [-1, 5], 0.3, 0.8, WHITE); },
  spin: (c) => { arc(c, [0, 9], 7.6, 20, 190, 0.5, 1.9); arc(c, [0, 9], 7.6, 200, 370, 0.5, 1.9); c.ball([0, 9], 2, 2, WHITE); },
  guard: (c) => { c.poly([[-7, 16], [0, 18], [7, 16], [6, 7], [0, 0], [-6, 7]], WHITE, { round: 5 }); c.line([0, 3], [0, 15], WHITE[0]); },
  line: (c) => { arrow(c, [-10, 9], [6, 9], 2.2); for (const x of [-5, 0]) c.limb([x, 4], [x, 14], 0.6, 0.6, WHITE); },
  leap: (c) => { arc(c, [-2, 5], 8, 170, 60, 0.4, 1.2); arrow(c, [5, 13], [5, 5], 1.6); c.limb([-9, 0.6], [10, 0.6], 0.8, 0.8, WHITE); },
  flurry: (c) => { for (const [x, y] of [[-3, 14], [0, 10], [-2, 6], [1, 2]]) c.limb([x - 7, y - 1], [x + 8, y + 1.6], 0.3, 1.5, WHITE); },
  blink: (c) => { c.poly([[0, 18], [1.8, 11], [8, 9], [1.8, 7], [0, 0], [-1.8, 7], [-8, 9], [-1.8, 11]], WHITE, { round: 3 }); for (const p of [[-7, 15], [7, 3], [7, 15]]) c.ball(p, 1, 1, WHITE); },
  shot: (c) => { arrow(c, [-9, 2], [4, 13], 1.2); c.limb([-9, 2], [-10, 6], 0.7, 0.4, WHITE); c.limb([-9, 2], [-5, 0.6], 0.7, 0.4, WHITE); },
  rain: (c) => { for (const [x, y] of [[-6, 6], [0, 3], [6, 7]]) arrow(c, [x - 1.6, y + 10], [x, y], 0.9); c.limb([-9, 0], [9, 0], 0.6, 0.6, WHITE); },
};
for (const [n, f] of Object.entries(K)) def('skill_' + n, cell(28, 28, 14, 24), 1, 1, f);

// ---- bẫy ngoài bản đồ ----
const T = cell(56, 32, 28, 28);
const jaw = (c, o) => { c.limb([-15, 1.5], [15, 1.5], 1.8, 1.8, RUST, { tone: grime(0.2, 4) }); for (let i = 0; i < 6; i++) { const x = -13 + i * 5.2, h = lerp(2.5, 15 + (i % 2) * 4, o); c.poly([[x - 2.2, 2], [x + (i - 2.5) * o, 2 + h], [x + 2.2, 2]], STEEL, { round: 2 }); } c.ball([0, 2.4], 2.4, 1.6, HOT, { glow: 1 }); };
def('trap_gai', T, 1, 1, (c) => jaw(c, 0));
def('trap_gai_snap', T, 6, 18, (c, t, i) => jaw(c, [0.6, 1.15, 1, 0.95, 0.7, 0.35][i]), false);
const goo = (c, t, o) => { const w = 14 + o * 8, h = 4 + o * 3; c.poly([[-w, 0], [-w * 0.8, h * 0.7], [-w * 0.3, h + S(t * TAU) * 0.6], [w * 0.4, h * 0.9 + S(t * TAU + 2) * 0.6], [w * 0.85, h * 0.6], [w, 0]], AMBER, { round: 4, glow: 1 }); for (let i = 0; i < 4; i++) c.ball([-w * 0.6 + i * w * 0.4, 2 + S(t * TAU + i * 2) * 0.7], 1.1, 1.1, HOT, { noEdge: true, glow: 1 }); if (o > 0.1) for (const [x, k] of [[-10, 1], [-3, 1.3], [5, 1.2], [12, 0.9]]) c.limb([x, 1], [x * 0.6 + S(t * 9 + x) * 1.4, o * 15 * k], 1.6, 0.8, AMBER, { glow: 1 }); };
def('trap_nhua', T, 6, 6, (c, t) => goo(c, t, 0));
def('trap_nhua_snap', T, 8, 12, (c, t, i) => goo(c, t, [0.5, 1, 1.1, 1, 1, 0.8, 0.5, 0.2][i]), false);
const M = cell(120, 72, 60, 64);
def('trap_baotu_cloud', M, 12, 9, (c, t) => { const B = Array.from({ length: 13 }, (_, i) => { const a = i * 2.4, r = 6 + (i * 11) % 26; return [C(a) * r * 1.3 + S(t * TAU + i) * 2.4, 17 + S(a) * r * 0.42 + C(t * TAU + i * 1.7) * 2.6, 8 + (i * 5) % 6 + S(t * TAU + i * 0.9)]; }); const sm = (x, y) => { let v = 0; for (const [bx, by, r] of B) v += Math.exp(-(Math.hypot(x - bx, (y - by) * 1.2) - r) / 3.2); return -Math.log(v + 1e-9) * 3.2; }; c.shape(sm, [-52, 0, 52, 44], VIO, { round: 9, bias: -0.16, tone: grime(0.2, 6) }); for (let i = 0; i < 16; i++) { const u = (t + i * 0.37) % 1, x = -36 + (i * 23) % 72; c.ball([x + S(u * 9 + i) * 2, 4 + u * 38], 1.2, 1.2, GREEN, { noEdge: true, glow: 1 }); } });

// ---- ngôi đền phép: đổ nát → dựng lại từng khối → nguyên vẹn ----
const ease = (x) => { x = clamp(x, 0, 1); return x * x * (3 - 2 * x); };
const box = (w, h) => [[-w / 2, 0], [-w / 2, h], [w / 2, h], [w / 2, 0]];
// [hình quanh gốc riêng, màu, chỗ khi nguyên vẹn, góc, chỗ khi đổ, góc, lúc bắt đầu bay]
const BLOCKS = [];
for (const s of [-1, 1]) {
  for (let i = 0; i < 4; i++) { const down = i > (s < 0 ? 0 : 1); BLOCKS.push({ p: box(11 - i * 0.5, 13), k: ROCK, at: [s * 38, 6 + i * 13], a: 0, rub: down ? [s * (50 - i * 13) + (s < 0 ? 4 : -6), 5 - i * 0.6] : [s * 38, 6 + i * 13], ra: down ? s * (70 + i * 34) : s * 2, d: 0.05 + i * 0.12 }); }
  BLOCKS.push({ p: [[-9, 0], [-11, 5], [11, 5], [9, 0]], k: BRASS, at: [s * 38, 58], a: 0, rub: [s * 58, 2], ra: s * 24, d: 0.5 });
}
BLOCKS.push({ p: [[-52, 0], [-52, 6], [0, 6], [0, 0]], k: ROCK, at: [0, 63], a: 0, rub: [22, 4], ra: -14, d: 0.56 }, { p: [[0, 0], [0, 6], [52, 6], [52, 0]], k: ROCK, at: [0, 63], a: 0, rub: [8, 3], ra: 9, d: 0.6 });
const roof = (s) => [[0, 0], [0, 21], [s * 16, 15], [s * 38, 8], [s * 58, 10], [s * 64, 17], [s * 62, 5], [s * 52, 0]];
BLOCKS.push({ tile: -1, p: roof(-1), k: PETALROOF(), at: [0, 69], a: 0, rub: [-7, 1], ra: 11, d: 0.68 }, { tile: 1, p: roof(1), k: PETALROOF(), at: [0, 69], a: 0, rub: [7, 1], ra: -7, d: 0.72 }, { p: [[-7, 0], [-5, 8], [0, 14], [5, 8], [7, 0]], k: BRASS, at: [0, 88], a: 0, rub: [-26, 3], ra: 100, d: 0.84 });
function PETALROOF() { return ramp(0x2a1a34, 0x54304e, 0x8c4868, 0xc87088, 0xf0b0b0); }
const flower = (c, o, t, lit) => { const b = [0, 28]; c.poly([[-18, 6], [-16, 11], [16, 11], [18, 6]], ROCK, { round: 4, tone: grime(0.2, 4) }); c.limb([0, 10], [0, 26], 4, 3, ROCK, { tone: grime(0.2, 4) }); c.limb([-4, 14], [4, 22], 1.3, 1, VERD);
  for (const s of [-1, 1]) c.poly([add(b, [0, -4]), add(b, [s * 12, -1 - o * 2]), add(b, [s * 17, 4 - o * 3]), add(b, [s * 5, 3])], MOSS, { round: 3 });
  const col = o > 0.05 || lit ? PETAL : ROCK; if (o > 0.4) c.ball(add(b, [0, 9]), 7 + S(t * TAU) * 0.6, 8, HOT, { bias: 0.2, glow: 1, noEdge: true });
  for (const [a, k] of [[-62, 0.8], [62, 0.8], [-34, 0.95], [34, 0.95], [0, 1]]) { const q = 90 - a * lerp(0.18, 1.12, o), L = 24 * k, m = add(b, pol(q, L * 0.55)); if (o > 0.4 && a === 0) continue; c.poly([b, add(m, pol(q + 90, 6)), add(b, pol(q, L)), add(m, pol(q - 90, 6))], col, { round: 5, bias: a === 0 ? 0.08 : 0 }); }
  if (o <= 0.4 && lit) { c.ball([0, 50 + S(t * TAU) * 0.8], 2.2, 2.2, HOT, { glow: 1, noEdge: true }); } };
const temple = (c, k, t, o, lit) => {
  const moved = BLOCKS.map((b, i) => { const u = ease((k - b.d * 0.8) / 0.2), h = S(u * Math.PI) * 16; return { b, u, i, x: lerp(b.rub[0], b.at[0], u), y: lerp(b.rub[1], b.at[1], u) + h, a: lerp(b.ra, b.a, u) }; });
  // khối đã dựng nằm sau hoa, đống đổ nát nằm trước bệ
  const put = (m) => c.poly(m.b.p.map((p) => add(rot(p, m.a), [m.x, m.y])), m.b.k, { round: 4, tone: m.b.tile ? (x, y) => { const q = rot([x - m.x, y - m.y], -m.a), r = (((q[0] - q[1] * 0.18 * m.b.tile) % 7) + 7) % 7; return (r < 1 ? -0.24 : r < 2.4 ? 0.12 : 0) + (((q[1] % 5) + 5) % 5 < 0.8 ? -0.12 : 0); } : grime(k > 0.99 ? 0.14 : 0.24, 5, m.i * 9, m.i * 5), bias: m.u > 0.02 && m.u < 0.98 ? 0.22 : m.u <= 0.02 ? -0.12 : 0, glow: m.u > 0.02 && m.u < 0.98 ? 1 : 0 });
  if (k > 0.9) c.poly([[-31, 6], [-31, 62], [31, 62], [31, 6]], ramp(0x120e1c, 0x1e182c, 0x2c223c, 0x3c2e4c), { round: 14, bias: -0.1 });
  for (const m of moved) if (m.u > 0.5) put(m);
  if (k > 0.97) { for (const s of [-1, 1]) { c.limb([s * 24, 63], [s * 24, 55], 0.5, 0.5, BRASS); c.ball([s * 24, 51 + S(t * TAU + s) * 0.4], 3.2, 4, HOT, { glow: 1 }); c.limb([s * 38, 20], [s * 38, 44], 1, 1, BRASS); } c.ball([0, 76], 3.4, 3.4, HOT, { glow: 1 }); }
  c.poly([[-52, 0], [-49, 6], [49, 6], [52, 0]], ROCK, { round: 4, tone: grime(k > 0.9 ? 0.16 : 0.3, 4) });
  flower(c, o, t, lit);
  for (const m of moved) if (m.u <= 0.5) put(m);
  if (k < 0.5) { for (const [x, r] of [[-44, 4], [-30, 3], [29, 4.4], [45, 3]]) c.ball([x, 4], r * 1.6, r, MOSS, { tone: grime(0.2, 3) }); c.limb([-36, 24], [-30, 8], 1, 1.4, MOSS); }
};
const Z = cell(144, 116, 72, 110);
def('temple_ruin', Z, 1, 1, (c) => temple(c, 0, 0, 0, false));
def('temple_lit', Z, 6, 6, (c, t) => temple(c, 0, t, 0.18, true));
def('temple_rise', Z, 20, 12, (c, t, i) => temple(c, i / 19 * 1.02, t, 0.18 + 0.82 * ease((i - 13) / 6), true), false);
def('temple_open', Z, 6, 7, (c, t) => temple(c, 1.02, t, 1, true));
export const CELL = cell(28, 28); export const CLIPS = P; export const PREVIEW = 2;
