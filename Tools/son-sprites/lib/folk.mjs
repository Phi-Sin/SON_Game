// Tàn linh gặp dọc đường: mỗi người một chất liệu (tro, lá, gỉ sét, nước, đồng hồ, mực, giấy, khiên, giáp rỗng, đồng, đá, tiếng vọng, thép con) và Lép, hạt giống lép bay theo SON.
// Mọi hàm nhận (t 0..1, talk 0/1). Vẽ bằng Cel nên chân dung hộp thoại dùng lại đúng hàm này ở độ phân giải cao hơn (actors/face.mjs).
import { Cel, ramp, add, pol, rot, hex } from './raster.mjs';
import { STEEL, DARK, BRASS, RUST, VERD, HOT, INK, gear, grime, rivet } from './metal.mjs';
import moc from './folk-moc.mjs'; import sau from './folk-sau.mjs';
export const BIG = { w: 88, h: 96, ox: 44, oy: 88 }; const TAU = Math.PI * 2, S = Math.sin, C = Math.cos;
/** Chân dung: view = khung cắt quanh mặt, mouth 0/1, blink 0/1. */
export const VIEW = { cel: null, mouth: null, blink: null };
export const cel = (o = BIG) => (VIEW.cel ? VIEW.cel() : new Cel(o.w, o.h, o.ox, o.oy));
const lid = (t, a = 0.42) => (VIEW.blink !== null ? VIEW.blink : t > a && t < a + 0.11 ? 1 : 0);
const jaw = (t, talk) => (VIEW.mouth !== null ? VIEW.mouth : talk && S(t * TAU * 3) > 0 ? 1 : 0);
const ASH = ramp(0x1a171c, 0x363038, 0x5c545c, 0x8c8288, 0xc0b6b4), LEAF = ramp(0x10281e, 0x1e4a30, 0x3a7a42, 0x74b050, 0xc4e088), STEM = ramp(0x2a2414, 0x544a24, 0x8a7c3a, 0xc4b45e, 0xece2a0);
const WATER = ramp(0x103048, 0x1c5a7c, 0x3490b4, 0x7accdc, 0xd8f8f6), CLAY = ramp(0x2e1a18, 0x5c342a, 0x935840, 0xc48860, 0xe8bc90), PAPER = ramp(0x5a5464, 0x908a98, 0xc4bec4, 0xe8e2de, 0xfffaf0);
const INKY = ramp(0x07070f, 0x12121f, 0x20203a, 0x363a5e, 0x5c6690), MASK = ramp(0x6a6272, 0xa69ca4, 0xdcd2d0, 0xf8f0e8), GHOST = ramp(0x0e3038, 0x1c5a5c, 0x38928a, 0x7cd8c4, 0xd6fff0), ROCK = ramp(0x201c28, 0x3c3644, 0x625a64, 0x928a8c, 0xc4bcb4);
const CRYS = ramp(0x3a2460, 0x6c48a4, 0xa884e0, 0xd8c0ff, 0xffffff), BRONZE = ramp(0x2c1612, 0x5e3020, 0xa05a2e, 0xdc9444, 0xffd884), CLOTH = ramp(0x2a1420, 0x54243a, 0x8a3c50, 0xc06a6c), WINE = ramp(0x180e20, 0x321c3c, 0x543060, 0x7e5088), PINK = ramp(0x5c2240, 0x9a3c60, 0xd8628c, 0xf48cbf, 0xffd4e4);
const WHITE = hex(0xfff8ec), DOT = hex(0x120c16);
/** Mắt tròn to có tròng: đọc rõ ở cả cỡ nhỏ lẫn chân dung. */
function look(c, p, r, iris, blink, line = INK) { if (blink) { c.limb(add(p, [-r, 0]), add(p, [r, 0]), 0.5, 0.5, [line]); return; } c.ball(p, r, r * 1.1, [WHITE], { noEdge: true, glow: 1 }); c.ball(add(p, [r * 0.28, -r * 0.05]), r * 0.62, r * 0.72, iris, { glow: 1 }); c.ball(add(p, [r * 0.34, -r * 0.05]), r * 0.28, r * 0.34, [DOT], { noEdge: true }); c.ball(add(p, [r * 0.02, r * 0.4]), r * 0.2, r * 0.2, [WHITE], { noEdge: true, glow: 1 }); }
const glowEye = (c, p, r, col, blink) => (blink ? c.limb(add(p, [-r, 0]), add(p, [r, 0]), 0.45, 0.45, [col[Math.min(2, col.length - 1)]], { glow: 1 }) : c.ball(p, r, r * 1.15, col, { bias: 0.35, noEdge: true, glow: 1 }));
const mouth = (c, p, w, open, dark = hex(0x2a0e14)) => (open ? c.ball(add(p, [0, -0.5]), w * 0.62, w * 0.55, [dark], { noEdge: true }) : c.limb(add(p, [-w * 0.6, 0]), add(p, [w * 0.6, 0.2]), 0.42, 0.42, [dark], { noEdge: true }));

export const LEP = { w: 44, h: 44, ox: 22, oy: 30 };
/** Lép: hạt giống lép. Chùm lông tơ bồ công anh, thân hạt nâu có đốm than, hai mắt to. */
export function lep(t, talk = 0, glad = 0) {
  const c = cel(LEP), b = S(t * TAU) * 1.2, w = S(t * TAU - 1), o = [0, 4 + b];
  for (let i = 0; i < 11; i++) { const a = 90 + (i - 5) * 15 + w * 4, r = 13 + (i % 2) * 2.4 + glad * S(t * TAU * 2 + i) * 1.6, q = add(o, pol(a, r)); c.limb(add(o, pol(a, 5)), q, 0.55, 0.35, [PAPER[2], PAPER[3]]); c.ball(q, 1.7, 1.7, ramp(0xf48a22, 0xffd36a, 0xfff6d0), { bias: 0.3, noEdge: true, glow: 1 }); }
  c.poly([add(o, [-1.4, -5]), add(o, [1.4, -5]), add(o, [2 + w, -11])], BRASS, { round: 1.4 });
  for (const s of [-1, 1]) { const f = S(t * TAU * 2 + s) * 12; c.poly([add(o, [s * 5, -1]), add(o, add([s * 5, -1], pol(s > 0 ? 14 + f : 166 - f, 8))), add(o, [s * 5, -3.6])], LEAF, { round: 1.8, bias: 0.05 }); }
  c.ball(o, 6.6, 7, CLAY, { tone: grime(0.1, 3) }); c.ball(add(o, [0, -3.4]), 3, 2.2, HOT, { bias: 0.15, glow: 1, noEdge: true });
  const bl = lid(t, 0.5) || (glad && !VIEW.cel); for (const x of [-1.6, 3.4]) look(c, add(o, [x, 1.4]), 1.9, HOT, bl); mouth(c, add(o, [1.2, -1.6]), 1.8, jaw(t, talk) || glad);
  c.outline(INK); return c;
}
/** Ông Vùi: đống tro ngủ quên quanh một hòn than. */
export function vui(t, talk = 0) {
  const c = cel(), b = S(t * TAU) * 1.1;
  c.poly([[-26, 0], [-22, 10], [-13, 19 + b], [-3, 24 + b], [9, 22 + b], [18, 13], [25, 0]], ASH, { round: 14, tone: grime(0.3, 4) });
  for (const [x, y, r] of [[-17, 6, 5], [14, 5, 6], [2, 3, 5]]) c.ball([x, y], r * 1.3, r, ASH, { tone: grime(0.3, 3), bias: 0.04 });
  const h = [2, 30 + b * 1.4]; c.ball(h, 13, 11.4, ASH, { tone: grime(0.26, 4), bias: 0.03 }); c.line(add(h, [-9, 5]), add(h, [-5, 1]), HOT[2]); c.line(add(h, [-5, 1]), add(h, [-7, -5]), HOT[1]); c.line(add(h, [8, 7]), add(h, [10, 2]), HOT[2]);
  c.poly([add(h, [-13, 4]), add(h, [-11, 12]), add(h, [-2, 17]), add(h, [8, 13]), add(h, [14, 5]), add(h, [2, 8])], WINE, { round: 4, tone: grime(0.14, 3) }); c.limb(add(h, [-1, 16]), add(h, [-10, 21 + b]), 2.8, 1.4, WINE); c.ball(add(h, [-11, 20 + b]), 2.6, 2.6, HOT, { bias: 0.2, glow: 1 });
  for (let i = 0; i < 5; i++) c.limb(add(h, [-5 + i * 3, -5]), add(h, [-6 + i * 3.6, -13 - (i % 2) * 2]), 2.6, 0.9, i % 2 ? PAPER : ASH, { bias: 0.1 });
  for (const x of [-2.5, 6]) { glowEye(c, add(h, [x, 1.4]), 2, HOT, lid(t, 0.3)); c.limb(add(h, [x - 3, 4.6]), add(h, [x + 2.6, 5.4]), 1.2, 0.8, PAPER); } mouth(c, add(h, [2.6, -4]), 3, jaw(t, talk));
  c.outline(INK); return c;
}
/** Mien: thầy lang của rừng. Nón lá to, áo choàng lá, gùi thuốc. */
export function mien(t, talk = 0) {
  const c = cel(), b = S(t * TAU) * 0.8, w = S(t * TAU - 1);
  c.poly([[-19, 16], [-20, 36 + b], [-8, 38 + b], [-7, 15]], ramp(0x2e1e14, 0x5a3c22, 0x8e6436, 0xc09656), { round: 4 }); for (let y = 18; y < 36; y += 4) c.line([-19, y], [-8, y], hex(0x4a3020)); for (let i = 0; i < 4; i++) c.limb([-17 + i * 3, 36 + b], [-19 + i * 4 + w, 45 + b + (i % 2) * 3], 1.3, 2, i % 2 ? PINK : LEAF);
  for (const x of [-4, 4]) c.limb([x, 14], [x + 1, 1], 2, 1.8, STEM);
  for (let r = 0; r < 3; r++) for (let i = 0; i < 5; i++) { const x = -11 + i * 5.4 + (r % 2) * 1.6; c.poly([[x - 3.6, 34 - r * 8 + b], [x + 3.6, 34 - r * 8 + b], [x + 1 + w * 0.8, 20 - r * 7.4]], LEAF, { round: 3, bias: 0.05 - r * 0.05 }); }
  c.poly([[-9, 36 + b], [-6, 41 + b], [7, 41 + b], [10, 35 + b], [2, 31 + b]], PINK, { round: 3 });
  const h = [2, 48 + b]; c.ball(h, 7.6, 8, STEM, { bias: 0.12 }); for (const [x, y] of [[-6, -2], [-7, 3]]) c.limb(add(h, [x, y]), add(h, [x - 3 + w * 0.6, y - 10]), 1.8, 0.8, LEAF);
  c.poly([add(h, [-17, 2]), add(h, [-8, 9]), add(h, [1, 15]), add(h, [10, 9]), add(h, [18, 1]), add(h, [8, 4]), add(h, [-7, 4.6])], LEAF, { round: 5, bias: 0.08 }); c.line(add(h, [1, 14]), add(h, [-12, 4]), LEAF[1]); c.line(add(h, [1, 14]), add(h, [13, 4]), LEAF[1]); for (let i = 0; i < 5; i++) c.ball(add(h, add([-9, 7], pol(i * 72 + 18, 2.4))), 1.6, 1.6, PINK, { bias: 0.1 }); c.ball(add(h, [-9, 7]), 1.2, 1.2, HOT, { bias: 0.3 });
  for (const x of [0.4, 5.2]) look(c, add(h, [x, 0]), 1.7, LEAF, lid(t)); mouth(c, add(h, [3.4, -4]), 2, jaw(t, talk), hex(0x3a2a14)); c.ball(add(h, [-1.4, -2.6]), 1.2, 0.8, [PINK[3]], { noEdge: true });
  c.limb([8, 33 + b], [14, 26 + b], 2.4, 2, STEM); c.limb([14, 26 + b], [19, 31 + b + w], 2, 1.7, STEM); c.limb([19, 31 + b + w], [21, 38 + b + w], 0.8, 0.7, LEAF); c.ball([21, 40 + b + w], 2.8, 2.4, PINK, { bias: 0.1 });
  c.outline(INK); return c;
}
/** Rỉ: rô bốt nhặt rác bé tí, một mắt, cụt một bánh. */
export function rii(t, talk = 0) {
  const c = cel(), b = Math.abs(S(t * TAU)) * 1.2, w = S(t * TAU);
  c.ball([-8, 5], 5, 5, DARK); c.ball([-8, 5], 2, 2, BRASS); c.poly([[4, 0], [4, 4], [12, 4], [13, 0]], RUST, { round: 2 }); c.limb([8, 4], [7, 10], 1.6, 1.6, STEEL);
  c.poly([[-13, 9], [-14, 26 + b], [-9, 30 + b], [9, 30 + b], [13, 26 + b], [12, 9]], RUST, { round: 6, tone: grime(0.3, 4) }); c.poly([[-6, 12], [-6, 21 + b], [6, 21 + b], [6, 12]], DARK, { round: 2 }); for (let i = 0; i < 3; i++) c.ball([-3 + i * 3.2, 16 + b * 0.6], 1.1, 1.1, i === Math.floor(t * 3) ? VERD : DARK, { bias: 0.3, glow: 1 }); for (const p of [[-11, 12], [10, 12], [-11, 25], [10, 25]]) rivet(c, p, BRASS);
  const h = [1, 38 + b * 1.6 + talk * w]; c.limb([0, 29 + b], add(h, [0, -7]), 2, 2, DARK); c.poly([add(h, [-11, -7]), add(h, [-12, 4]), add(h, [-7, 9]), add(h, [8, 9]), add(h, [12, 4]), add(h, [11, -7])], BRASS, { round: 6, tone: grime(0.24, 4) });
  c.ball(add(h, [2.4, 1]), 6.4, 6.4, DARK); look(c, add(h, [2.6, 1]), 4.6, VERD, lid(t, 0.6)); for (let i = 0; i < 4; i++) c.line(add(h, [-1.5 + i * 2.6, -5.8]), add(h, [-1.5 + i * 2.6, jaw(t, talk) ? -4 : -5]), INK);
  c.limb(add(h, [-5, 8]), add(h, [-8 + w * 1.4, 16]), 0.8, 0.6, STEEL); c.ball(add(h, [-8 + w * 1.4, 17]), 2, 2, HOT, { bias: 0.2, glow: 1 });
  c.limb([12, 22 + b], [18, 16 + b + w], 1.8, 1.5, STEEL); c.poly([[17, 17 + b + w], [22, 19 + b + w], [21, 15 + b + w], [23, 12 + b + w], [17, 13 + b + w]], STEEL, { round: 1.5 }); c.limb([-13, 22 + b], [-18, 14 + b - w], 1.8, 1.5, STEEL); c.ball([-18, 13 + b - w], 2.4, 2.4, STEEL);
  c.outline(INK); return c;
}
/** Bà Đong: linh hồn nước sống trong chum sành nứt. */
export function badong(t, talk = 0) {
  const c = cel(), b = S(t * TAU), w = S(t * TAU - 1.2);
  const h = [2, 47 + b]; for (let i = 0; i < 4; i++) c.limb(add(h, [-7 + i, 2]), add(h, [-13 + i * 1.6 + w, -14 - i * 2]), 3.4, 1.2, WATER, { bias: -0.04 });
  c.poly([[-11, 24], [-9, 36 + b], [-4, 41 + b], [8, 41 + b], [12, 35 + b], [13, 24]], WATER, { round: 9 }); c.ball(h, 9.6, 9.4, WATER, { bias: 0.1 }); c.poly([add(h, [-10, 3]), add(h, [-8, 10]), add(h, [0, 14 + w * 0.5]), add(h, [8, 10]), add(h, [10, 3]), add(h, [2, 6])], WATER, { round: 4, bias: 0.16 }); c.ball(add(h, [-2, 15 + w * 0.5]), 4, 4, WATER, { bias: 0.12 }); c.limb(add(h, [-7, 17]), add(h, [4, 13.6]), 0.7, 0.7, BRASS);
  for (const x of [-0.6, 5.4]) look(c, add(h, [x, 0.6]), 2, WATER, lid(t)); mouth(c, add(h, [3, -4.4]), 2.6, jaw(t, talk), hex(0x123a54)); c.line(add(h, [-3, 4]), add(h, [1, 4.8]), WATER[4]); c.line(add(h, [4, 4.8]), add(h, [7.4, 4]), WATER[4]);
  c.poly([[-18, 4], [-21, 14], [-17, 25], [-12, 28], [14, 28], [19, 25], [23, 14], [19, 4], [13, 0], [-12, 0]], CLAY, { round: 13, tone: grime(0.14, 5) }); c.limb([-14, 28], [16, 28], 2.6, 2.6, CLAY, { bias: 0.08 }); for (const [p, q] of [[[-6, 25], [-2, 18]], [[-2, 18], [-7, 12]], [[-7, 12], [-4, 6]], [[-2, 18], [3, 14]]]) c.line(p, q, INK); c.ball([-4, 6 - ((t * 2) % 1) * 4], 1.2, 1.6, WATER, { bias: 0.2, glow: 1 }); for (let i = 0; i < 5; i++) c.poly([[-13 + i * 6, 21], [-10 + i * 6, 24], [-7 + i * 6, 21]], WATER, { round: 1.4 });
  c.limb([12, 34 + b], [19, 33 + b], 2.8, 2.2, WATER); c.limb([19, 33 + b], [21, 39 + b + w], 2.2, 1.8, WATER); c.outline(INK); return c;
}
/** Tích Tắc: người máy đồng hồ, mặt là mặt số, quả lắc trong ngực. */
export function tictac(t, talk = 0) {
  const c = cel(), b = S(t * TAU) * 0.6, sw = S(t * TAU) * 24;
  for (const x of [-5, 5]) { c.limb([x, 16], [x + 1, 3], 1.8, 1.6, DARK); c.poly([[x - 3, 0], [x - 2, 4], [x + 3, 4], [x + 6, 0]], INKY, { round: 2 }); }
  c.poly([[-12, 38 + b], [-15, 12], [-9, 9], [0, 14], [9, 9], [15, 12], [11, 38 + b]], WINE, { round: 8, tone: grime(0.1, 4) }); c.poly([[-6, 34 + b], [-7, 16], [7, 16], [6, 34 + b]], DARK, { round: 2 }); const q = add([0, 33 + b], pol(-90 + sw, 12)); c.limb([0, 33 + b], q, 0.7, 0.7, BRASS); c.ball(q, 3, 3, BRASS, { bias: 0.12 }); for (const x of [-10, 10]) for (let y = 16; y < 36; y += 6) c.dot(x, y + b, BRASS[4]);
  c.poly([[-3, 38 + b], [-8, 41 + b], [-8, 35 + b]], CLOTH, { round: 1.6 }); c.poly([[3, 38 + b], [8, 41 + b], [8, 35 + b]], CLOTH, { round: 1.6 });
  const h = [1, 52 + b + talk * S(t * TAU * 3) * 0.7]; gear(c, add(h, [-1, 0]), 15, 14, t * TAU / 14, BRASS, { depth: 0.13 }); c.ball(h, 11.4, 11.4, MASK, { bias: 0.1 }); for (let i = 0; i < 12; i++) { const a = i * 30; c.limb(add(h, pol(a, 9)), add(h, pol(a, 10.2)), i % 3 ? 0.3 : 0.7, i % 3 ? 0.3 : 0.7, [INK], { noEdge: true }); }
  for (const x of [-3.4, 4]) glowEye(c, add(h, [x, 2]), 1.7, [DOT], lid(t)); c.limb(h, add(h, pol(200 - t * 360, 4)), 0.6, 0.4, [CLOTH[2]], { noEdge: true }); c.limb(add(h, [-5.4, -4.4]), add(h, [0.4, -2.8]), 1.1, 0.7, BRASS); c.limb(add(h, [6, -4.4]), add(h, [0.4, -2.8]), 1.1, 0.7, BRASS); if (jaw(t, talk)) mouth(c, add(h, [0.4, -5.2]), 2.4, 1);
  c.poly([add(h, [-9, 11]), add(h, [-7, 21]), add(h, [6, 22]), add(h, [8, 12])], INKY, { round: 3 }); c.limb(add(h, [-12, 11]), add(h, [11, 12.6]), 1.5, 1.5, INKY); c.limb(add(h, [-8, 14]), add(h, [7.6, 15]), 0.8, 0.8, CLOTH);
  c.limb([-12, 34 + b], [-18, 24 + b], 2.6, 2, WINE); c.ball([-18, 22 + b], 2.2, 2.2, MASK); c.limb([11, 34 + b], [18, 28 + b], 2.6, 2, WINE); c.ball([19, 29 + b], 2.2, 2.2, MASK); c.limb([20, 32 + b], [21, 0], 0.9, 0.9, RUST); c.ball([20, 33 + b], 1.9, 1.9, BRASS);
  c.outline(INK); return c;
}
/** Cô Mực: thủ thư bằng mực, mặt nạ sứ, bút lông cài tóc. */
export function muc(t, talk = 0) {
  const c = cel(), b = S(t * TAU) * 1, w = S(t * TAU - 1);
  c.poly([[-20 - w, 0], [-14, 8], [-10, 26], [-9, 38 + b], [8, 39 + b], [11, 24], [16, 8], [22 + w, 0], [10, 2.4], [2, 0], [-8, 2.6]], INKY, { round: 11 }); for (const [x, k] of [[-15, 0], [18, 0.4], [4, 0.7]]) { const q = (t + k) % 1; c.ball([x, 3 + q * 9], 1.6 * (1 - q), 1.8 * (1 - q), INKY); } for (const x of [-6, 0, 6]) c.line([x * 1.6, 4], [x, 26], INKY[3]);
  const h = [2, 48 + b]; for (let i = 0; i < 5; i++) c.limb(add(h, [-6, 5 - i * 2]), add(h, [-15 - i + w * 1.4, -4 - i * 5]), 4, 1, INKY, { bias: 0.02 }); c.ball(add(h, [-1, 2]), 10.4, 10.4, INKY, { bias: 0.05 }); c.ball(add(h, [-7, 11]), 5, 4.6, INKY, { bias: 0.08 });
  c.poly([add(h, [-4.6, 5]), add(h, [1, 7]), add(h, [7.4, 5]), add(h, [8, -1]), add(h, [3, -8]), add(h, [-2.6, -4.6])], MASK, { round: 5, bias: 0.1 }); c.limb(add(h, [-14, 8]), add(h, [2, 17]), 0.6, 0.6, BRASS); c.poly([add(h, [1, 16]), add(h, [7, 23]), add(h, [12, 23]), add(h, [4, 14.6])], PAPER, { round: 2 });
  for (const x of [-0.4, 5]) { glowEye(c, add(h, [x, 0.8]), 1.4, [INKY[2]], lid(t)); c.line(add(h, [x, -1]), add(h, [x + 0.2, -4]), INKY[2]); } mouth(c, add(h, [2.8, -4.6]), 1.7, jaw(t, talk), CLOTH[1]);
  c.poly([[4, 22 + b], [5, 32 + b], [13, 30 + b], [13, 20 + b]], CLOTH, { round: 2 }); c.poly([[13, 20 + b], [13, 30 + b], [21, 33 + b], [21, 23 + b]], CLOTH, { round: 2, bias: 0.05 }); c.poly([[6, 24 + b], [6.6, 32.6 + b], [13, 31 + b], [20, 34 + b], [20, 25.6 + b], [13, 22 + b]], PAPER, { round: 2, bias: 0.05 }); for (let i = 0; i < 3; i++) { c.line([8, 30 - i * 2 + b], [11.6, 29 - i * 2 + b], INKY[2]); c.line([14.6, 29.4 - i * 2 + b], [18.6, 31 - i * 2 + b], INKY[2]); } c.limb([-8, 34 + b], [6, 24 + b], 3, 2, INKY, { bias: 0.08 }); c.ball([6.4, 23.6 + b], 1.8, 1.8, MASK);
  c.outline(hex(0x4a5080)); return c;
}
/** Hạc Giấy: con hạc gấp từ trang sách cuối cùng, mê câu đố. */
export function hac(t, talk = 0) {
  const c = cel(), b = S(t * TAU) * 1, f = S(t * TAU) * 5; const P = (p, bias) => c.poly(p, PAPER, { round: 2.2, bias });
  c.limb([-2, 16], [-3, 1], 1, 0.8, RUST); c.limb([4, 16], [5, 1], 1, 0.8, RUST); c.limb([-3, 1], [2, 0.6], 0.8, 0.7, RUST); c.limb([5, 1], [10, 0.6], 0.8, 0.7, RUST);
  P([[-10, 22 + b], [-30, 34 + b + f], [-20, 18 + b]], -0.12); P([[-4, 26 + b], [-24, 46 + b + f], [6, 32 + b]], -0.08); P([[-12, 20 + b], [0, 14 + b], [12, 20 + b], [8, 30 + b], [-4, 30 + b]], 0.05); P([[2, 28 + b], [-10, 52 + b + f], [10, 30 + b]], 0.1); c.line([-10, 21 + b], [9, 28 + b], PAPER[1]); c.line([-8, 47 + b + f], [5, 30 + b], PAPER[1]);
  P([[6, 26 + b], [12, 24 + b], [14, 50 + b], [10, 50 + b]], 0.08); const h = [13, 52 + b + talk * S(t * TAU * 3) * 0.6]; P([add(h, [-6, -3]), add(h, [-4, 5]), add(h, [4, 5]), add(h, [7, 0]), add(h, [2, -4])], 0.14); const o = jaw(t, talk) ? 2.4 : 0.5; c.poly([add(h, [5, 2]), add(h, [17, -1 + o * 0.4]), add(h, [5.6, -0.4])], BRASS, { round: 1.4 }); c.poly([add(h, [5, -0.6]), add(h, [14, -2 - o]), add(h, [4, -2.6])], BRASS, { round: 1.4, bias: -0.1 }); c.poly([add(h, [-4, 4]), add(h, [-10, 11]), add(h, [1, 5.4])], CLOTH, { round: 1.8 });
  look(c, add(h, [1.6, 1.4]), 2, INKY, lid(t)); for (let i = 0; i < 14; i++) { const a = add(h, add([1.6, 1.4], pol(i * 25.7, 3.1))); c.ball(a, 0.5, 0.5, [BRASS[3]], { noEdge: true }); } for (let i = 0; i < 4; i++) c.line([-5 + i * 0.4, 18 + i * 2.6 + b], [5 + i, 19 + i * 2.4 + b], INKY[3]);
  c.outline(INK); return c;
}
/** Khiên Già: tấm khiên tháp mọc chân, râu bằng xích. */
export function khien(t, talk = 0) {
  const c = cel(), b = S(t * TAU) * 0.7;
  c.limb([-22, 2], [-22, 66], 1.3, 1.3, RUST); c.poly([[-26, 64], [-22, 78], [-18, 64]], STEEL, { round: 2, bias: 0.1 }); for (const x of [-8, 8]) { c.limb([x, 10], [x, 5], 4, 4, DARK); c.poly([[x - 6, 0], [x - 5, 5], [x + 5, 5], [x + 8, 0]], STEEL, { round: 2 }); }
  c.limb([-16, 34 + b], [-23, 30 + b], 4, 3.6, DARK); c.poly([[-19, 60 + b], [-12, 66 + b], [0, 69 + b], [12, 66 + b], [19, 60 + b], [18, 24 + b], [10, 11 + b], [0, 7 + b], [-10, 11 + b], [-18, 24 + b]], STEEL, { round: 8, tone: grime(0.26, 6) }); c.poly([[-15, 57 + b], [0, 64 + b], [15, 57 + b], [14, 26 + b], [0, 13 + b], [-14, 26 + b]], CLOTH, { round: 5, tone: grime(0.24, 5) }); for (const p of [[-16.4, 58], [16, 58], [-16, 38], [15.6, 38], [-12, 17], [11, 17]]) rivet(c, [p[0], p[1] + b], BRASS); for (const [p, q] of [[[-13, 30], [-5, 40]], [[7, 60], [12, 50]], [[4, 22], [10, 30]]]) c.line(add(p, [0, b]), add(q, [0, b]), STEEL[4]);
  gear(c, [0, 59 + b], 5, 8, 0, BRASS, { hub: 0.45, hubCol: HOT }); for (const x of [-6, 7]) { look(c, [x, 47 + b], 3, BRASS, lid(t)); c.limb([x - 4.6, 52.6 + b - (x > 0 ? 0 : 1)], [x + 4.6, 51.6 + b + (x > 0 ? 1 : 0)], 1.7, 1.2, PAPER); } c.poly([[-1.6, 47 + b], [2.6, 47 + b], [4, 39 + b], [-2.4, 39 + b]], BRASS, { round: 2 }); mouth(c, [1, 34 + b], 4.4, jaw(t, talk)); for (let i = 0; i < 7; i++) for (let k = 0; k < 4 - Math.abs(i - 3) * 0.6; k++) c.ball([-10 + i * 3.6, 32 - k * 3.4 + b - Math.abs(i - 3) * 0.6 + S(t * TAU + i) * 0.3], 1.7, 1.5, k % 2 ? STEEL : PAPER); c.limb([-7, 37 + b], [0.6, 38.4 + b], 1.9, 1.3, PAPER); c.limb([9, 37 + b], [1.4, 38.4 + b], 1.9, 1.3, PAPER);
  c.outline(INK); return c;
}
/** Vô Danh: bộ giáp rỗng ngồi chờ một cái tên. */
export function vodanh(t, talk = 0) {
  const c = cel(), b = S(t * TAU) * 0.8, w = S(t * TAU - 1);
  c.poly([[-14, 34 + b], [-26 + w, 4], [-20, 0], [-12, 3], [-6, 0], [-2, 32 + b]], CLOTH, { round: 6, tone: grime(0.12, 4) }); c.limb([-6, 14], [10, 15], 5.4, 5, DARK); c.limb([10, 15], [12, 3], 4.6, 4, STEEL); c.poly([[7, 0], [7, 5], [16, 5], [20, 0]], STEEL, { round: 2 }); c.limb([-2, 13], [14, 9], 5.4, 5, STEEL); c.limb([14, 9], [20, 2], 4.4, 3.8, STEEL); c.ball([14, 10], 4.6, 4.6, STEEL, { bias: 0.06 });
  c.poly([[-13, 34 + b], [-8, 40 + b], [7, 40 + b], [11, 33 + b], [8, 15], [-9, 14]], STEEL, { round: 9, tone: grime(0.2, 5) }); c.line([-1, 38 + b], [0, 17], STEEL[0]); c.poly([[-5, 24 + b], [-5, 31 + b], [4, 31 + b], [4, 24 + b]], DARK, { round: 1.4 }); c.ball([-12, 36 + b], 6.4, 5.4, STEEL, { bias: 0.05 }); c.ball([10, 35 + b], 5.4, 4.8, STEEL, { bias: -0.03 });
  const h = [2, 49 + b]; c.poly([add(h, [-9, -8]), add(h, [-10, 5]), add(h, [-4, 11]), add(h, [5, 10.6]), add(h, [10, 4]), add(h, [8, -8]), add(h, [3, -10])], STEEL, { round: 7, tone: grime(0.16, 4) }); c.poly([add(h, [-3, 3.6]), add(h, [9.4, 3.6]), add(h, [8.4, -1.6]), add(h, [4.6, -8.6]), add(h, [1.6, -8.6]), add(h, [1, -1.4]), add(h, [-3, -1])], [INK], { noEdge: true }); for (const x of [0, 6.2]) glowEye(c, add(h, [x, 1.2]), 1.4, GHOST, lid(t)); if (jaw(t, talk)) c.ball(add(h, [3.4, -5]), 1.1, 1.7, GHOST, { bias: 0.1, noEdge: true, glow: 1 }); for (let i = 0; i < 5; i++) c.limb(add(h, [-2 - i, 10 - i * 0.6]), add(h, [-9 - i * 1.6 + w, 17 - i * 3]), 2, 1, CLOTH, { bias: 0.08 });
  c.limb([-13, 34 + b], [-10, 22 + b], 4, 3.4, STEEL); c.limb([-10, 22 + b], [3, 19 + b], 3.4, 3, DARK); c.limb([10, 33 + b], [13, 23 + b], 3.6, 3.2, STEEL); c.limb([13, 23 + b], [6, 18 + b], 3.2, 2.8, DARK); c.ball([5, 18 + b], 3, 2.6, STEEL);
  c.outline(INK); return c;
}
/** Đồng: đứa trẻ canh mặt trời, đĩa đồng sau lưng, tóc là ngọn lửa bấc đèn. */
export function dongcon(t, talk = 0) {
  const c = cel(), b = S(t * TAU) * 0.8, w = S(t * TAU * 2);
  for (let i = 0; i < 12; i++) { const a = i * 30 + t * 30; c.poly([add([-3, 30 + b], pol(a - 7, 16)), add([-3, 30 + b], pol(a, 22)), add([-3, 30 + b], pol(a + 7, 16))], BRASS, { round: 2 }); } c.ball([-3, 30 + b], 17, 17, BRONZE, { round: 5, tone: grime(0.18, 5) }); c.ball([-3, 30 + b], 11.6, 11.6, BRASS, { round: 3 });
  for (const x of [-4, 4]) c.limb([x, 12], [x + 0.6, 2], 2.6, 2.4, BRONZE); c.poly([[-10, 9], [-6, 26 + b], [6, 26 + b], [10, 9]], CLOTH, { round: 5 }); for (let i = 0; i < 5; i++) c.dot(-8 + i * 4, 11, BRASS[4]); c.limb([6, 23 + b], [13, 19 + b], 2.2, 1.8, BRONZE); c.limb([13, 19 + b], [15, 26 + b + w * 0.4], 1.8, 1.6, BRONZE); c.limb([-6, 23 + b], [-11, 15 + b], 2.2, 1.8, BRONZE);
  const h = [1, 35 + b]; c.ball(h, 9.4, 9, BRONZE, { bias: 0.12 }); for (let i = 0; i < 5; i++) { const x = -5 + i * 2.8; c.limb(add(h, [x, 6]), add(h, [x * 1.1 - 1 + w * 0.7, 14 + (2 - Math.abs(i - 2)) * 3 + S(t * TAU * 2 + i) * 1.4]), 3, 0.7, HOT, { bias: 0.12, glow: 1, noEdge: true }); } for (const x of [-1.4, 5.2]) look(c, add(h, [x, 0]), 2.3, HOT, lid(t)); mouth(c, add(h, [2, -4.6]), 2.4, jaw(t, talk)); c.ball(add(h, [-4, -3]), 1.3, 0.8, [HOT[2]], { noEdge: true }); c.ball(add(h, [7.4, -3]), 1.1, 0.8, [HOT[2]], { noEdge: true });
  c.outline(INK); return c;
}
/** Thạch: gã khổng lồ đá đi rong, pha lê mọc trên vai. */
export function thach(t, talk = 0) {
  const c = cel(), b = S(t * TAU) * 0.8; const R = { round: 9, tone: grime(0.2, 5) };
  for (const [x, y, a, l] of [[-20, 46, 118, 15], [-15, 50, 100, 20], [-9, 50, 82, 13], [19, 46, 60, 12]]) { const o = [x, y + b], q = add(o, pol(a, l)); c.poly([add(o, pol(a + 90, 3)), add(o, add(pol(a, l * 0.7), pol(a + 90, 3))), q, add(o, add(pol(a, l * 0.7), pol(a - 90, 3))), add(o, pol(a - 90, 3))], CRYS, { round: 3, bias: 0.1, glow: 1 }); }
  for (const x of [-12, 13]) c.poly([[x - 9, 0], [x - 8, 12], [x + 7, 12], [x + 10, 0]], ROCK, R); c.poly([[-24, 40 + b], [-18, 50 + b], [0, 54 + b], [18, 50 + b], [24, 38 + b], [19, 10], [-19, 10]], ROCK, { round: 15, tone: grime(0.24, 6) }); c.poly([[-22, 44 + b], [-14, 52 + b], [-2, 54 + b], [-8, 46 + b], [-14, 40 + b]], ramp(0x1c2a20, 0x34503a, 0x5a7c50, 0x8cae6c), { round: 3 }); c.line([4, 34 + b], [10, 26], ROCK[0]); c.line([10, 26], [7, 18], ROCK[0]);
  const h = [4, 53 + b + talk * 0.4 * S(t * TAU * 3)]; c.poly([add(h, [-11, -9]), add(h, [-13, 2]), add(h, [-7, 11]), add(h, [5, 12]), add(h, [12, 5]), add(h, [12, -7]), add(h, [4, -11])], ROCK, { round: 9, tone: grime(0.18, 5), bias: 0.06 }); c.limb(add(h, [-7, 4.6]), add(h, [11, 4.4]), 2.2, 2, ROCK, { bias: 0.05 }); for (const x of [-1.6, 7]) glowEye(c, add(h, [x, 0]), 1.8, CRYS, lid(t)); mouth(c, add(h, [2.6, -5.6]), 3.6, jaw(t, talk)); c.limb(add(h, [-6, 11]), add(h, [-9, 16]), 0.7, 0.5, LEAF); c.poly([add(h, [-9, 15]), add(h, [-14, 19]), add(h, [-7, 20])], LEAF, { round: 1.6 }); c.poly([add(h, [-9, 15]), add(h, [-4, 20]), add(h, [-8, 21])], LEAF, { round: 1.6, bias: 0.1 });
  c.limb([-22, 38 + b], [-27, 22 + b], 6.4, 6, ROCK, R); c.limb([-27, 22 + b], [-19, 10 + b], 6, 7, ROCK, R); c.limb([22, 36 + b], [27, 22 + b], 6.4, 6, ROCK, R); c.limb([27, 22 + b], [20, 10 + b], 6, 7, ROCK, R); c.outline(INK); return c;
}
/** Tiếng Vọng: người thợ cả đã rèn ra Goblin Thép, chỉ còn là tiếng vọng. */
export function vong(t, talk = 0) {
  const c = cel(), b = S(t * TAU) * 1.4 + 3, w = S(t * TAU - 1); const G = { bias: -0.02, glow: 1 };
  for (let i = 0; i < 5; i++) c.limb([-10 + i * 5, 16 + b], [-12 + i * 5.6 + w * (i % 2 ? 1.4 : -1.4), 3 + (i % 2) * 4 + b * 0.4], 3.4, 0.6, GHOST, { ...G, bias: -0.14 });
  c.poly([[-15, 40 + b], [-9, 46 + b], [9, 46 + b], [15, 40 + b], [12, 14 + b], [-12, 14 + b]], GHOST, { round: 11, ...G }); c.poly([[-8, 38 + b], [8, 38 + b], [10, 15 + b], [-9, 15 + b]], GHOST, { round: 5, bias: -0.14, glow: 1 }); const h = [2, 54 + b]; c.ball(h, 8.4, 9, GHOST, { ...G, bias: 0.06 }); c.poly([add(h, [-7, -2]), add(h, [-6, -12]), add(h, [2, -20 + w]), add(h, [9, -11]), add(h, [9, -2]), add(h, [2, -4.4])], GHOST, { round: 5, bias: 0.12, glow: 1 }); c.poly([add(h, [-9, 3]), add(h, [-7, 10]), add(h, [4, 11]), add(h, [9.4, 4]), add(h, [0, 5])], GHOST, { round: 4, bias: -0.1, glow: 1 });
  for (const x of [-0.6, 5.2]) { glowEye(c, add(h, [x, 0.8]), 1.5, [WHITE], lid(t)); c.limb(add(h, [x - 2.4, 3.6]), add(h, [x + 2, 3.8]), 0.9, 0.7, [GHOST[4]], { noEdge: true, glow: 1 }); } mouth(c, add(h, [3, -5.4]), 2.4, jaw(t, talk), GHOST[0]);
  c.limb([-14, 39 + b], [-17, 26 + b], 4.6, 3.8, GHOST, G); c.limb([14, 39 + b], [19, 29 + b], 4.6, 3.8, GHOST, G); c.limb([19, 18 + b], [19, 40 + b], 1.2, 1.2, GHOST, { bias: -0.1, glow: 1 }); c.poly([[12, 38 + b], [12, 45 + b], [26, 45 + b], [26, 38 + b]], GHOST, { round: 3, bias: 0.08, glow: 1 }); c.outline(GHOST[1]); return c;
}
/** Thép Con: phần còn nhỏ dại trong lồng ngực Goblin Thép. */
export function thepcon(t, talk = 0) {
  const c = cel(), b = S(t * TAU) * 0.8, w = S(t * TAU - 1);
  for (const x of [-5, 5]) { c.limb([x, 9], [x, 4], 2.8, 2.6, DARK); c.poly([[x - 4, 0], [x - 3, 4], [x + 3, 4], [x + 5, 0]], STEEL, { round: 1.8 }); }
  c.poly([[-11, 10], [-12, 20 + b], [-6, 25 + b], [6, 25 + b], [12, 20 + b], [11, 10], [5, 7], [-5, 7]], STEEL, { round: 8, tone: grime(0.18, 4) }); c.ball([0, 15 + b], 5, 5, DARK); c.ball([0, 15 + b], 3.4, 3.4, HOT, { bias: 0.1 + w * 0.1, glow: 1 }); for (const y of [13.4, 16.6]) c.line([-4, y + b], [4, y + b], DARK[1]);
  const h = [1, 35 + b]; for (const s of [-1, 1]) c.poly([add(h, [s * 9, 4]), add(h, [s * 22, 9 + w * s]), add(h, [s * 10, -4])], s < 0 ? DARK : STEEL, { round: 3 }); c.poly([add(h, [-11, -6]), add(h, [-12, 4]), add(h, [-6, 11]), add(h, [6, 11]), add(h, [12, 4]), add(h, [11, -6]), add(h, [4, -9]), add(h, [-4, -9])], STEEL, { round: 8, tone: grime(0.16, 4), bias: 0.05 }); c.line(add(h, [0, 10]), add(h, [-2, 5]), STEEL[0]); c.line(add(h, [-2, 5]), add(h, [1, 3]), STEEL[0]);
  for (const x of [-3.4, 5]) look(c, add(h, [x, -0.4]), 3, HOT, lid(t)); mouth(c, add(h, [1, -5.4]), 2.8, jaw(t, talk)); c.poly([add(h, [3, -5.4]), add(h, [4, -3]), add(h, [5, -5.4])], [WHITE], { noEdge: true });
  c.limb([-11, 20 + b], [-9, 12 + b], 2.4, 2.2, STEEL); c.limb([11, 20 + b], [10, 12 + b], 2.4, 2.2, STEEL); gear(c, [0.6, 9 + b], 5, 8, t * TAU / 8, BRASS, { hub: 0.4, hubCol: DARK }); c.ball([-6, 10 + b], 2.4, 2.2, STEEL); c.ball([7, 10 + b], 2.4, 2.2, STEEL); c.outline(INK); return c;
}
/** id → [hàm vẽ, tâm mặt, nửa cạnh khung chân dung] (đơn vị pixel gốc). */
export const FOLK = { vui: [vui, [2, 32], 19], mien: [mien, [2, 51], 19], rii: [rii, [1, 40], 17], badong: [badong, [2, 50], 18], tictac: [tictac, [1, 55], 20], muc: [muc, [2, 50], 18], hac: [hac, [14, 52], 18], khien: [khien, [1, 48], 22], vodanh: [vodanh, [1, 49], 18], dongcon: [dongcon, [1, 38], 18], thach: [thach, [3, 56], 21], vong: [vong, [2, 56], 18], thepcon: [thepcon, [1, 35], 17] };
for (const more of [moc, sau]) Object.assign(FOLK, more({ cel, look, glowEye, mouth, lid, jaw }));
