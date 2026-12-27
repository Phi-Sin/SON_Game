// Người dân vùng Mộc: Cụ Rêu, Đom Đóm Út, Bé Hạt, Sáo Tre, Bà Lá. Cùng cách vẽ với folk.mjs.
import { hex, ramp, add, pol } from './raster.mjs';
import { HOT, INK, BRASS, grime } from './metal.mjs';
const TAU = Math.PI * 2, S = Math.sin;
export default ({ cel, look, glowEye, mouth, lid, jaw }) => {
  const BARK = ramp(0x1e1412, 0x40291e, 0x6b4830, 0x9c7048, 0xd0a472), MOSS = ramp(0x142a1c, 0x28502c, 0x4c843a, 0x8cb850, 0xdcec94), LEAF = ramp(0x10281e, 0x1e4a30, 0x3a7a42, 0x74b050, 0xc4e088), PINK = ramp(0x5c2240, 0x9a3c60, 0xd8628c, 0xf48cbf, 0xffd4e4), GOLD = ramp(0x6a3a08, 0xb87414, 0xf0b030, 0xffe070, 0xfffbd8), NIGHT = ramp(0x12142c, 0x262a50, 0x444c80, 0x7480b4, 0xb8c4e8), BAM = ramp(0x2a3414, 0x566420, 0x8c9c34, 0xc8cc60, 0xf4f0ac), SEED = ramp(0x3a2010, 0x70421c, 0xac7030, 0xdca458, 0xffe0a4), GH = ramp(0x103c34, 0x206a50, 0x48a478, 0xa0e0a8, 0xf0ffdc), SKIN = ramp(0x5a4a30, 0x94805a, 0xccb888, 0xf4e8c0);
  const lf = (c, p, a, l, w, k, o = {}) => { const m = add(p, pol(a, l * 0.45)); c.poly([p, add(m, pol(a + 90, w)), add(p, pol(a, l)), add(m, pol(a - 90, w))], k, { round: Math.max(1.5, w * 0.7), ...o }); };
  /** Cụ Rêu: gốc cây già đội cả vườn rêu, chống gậy, quên mùa. */
  const cureu = (t, talk = 0) => {
    const c = cel(), b = S(t * TAU) * 0.8, w = S(t * TAU - 1);
    for (const [x, d] of [[-14, -13], [-5, -6], [7, 7], [14, 14]]) c.limb([x, 9], [x + d, 0], 5, 1.6, BARK, { tone: grime(0.2, 4) });
    c.poly([[-19, 4], [-17, 26], [-20, 44 + b], [-12, 56 + b], [8, 58 + b], [18, 46 + b], [16, 26], [18, 4]], BARK, { round: 13, tone: (x, y) => S(x * 0.9 + S(y * 0.16) * 1.6) * 0.1 }); for (const [x, y] of [[-12, 15], [10, 20]]) { c.ball([x, y], 3.4, 4.4, BARK, { bias: -0.16 }); c.ball([x, y], 1.6, 2.4, BARK, { bias: -0.3 }); }
    const h = [2, 42 + b]; for (const x of [-4.6, 5]) { c.ball(add(h, [x, 1]), 4, 3.6, BARK, { bias: -0.2 }); look(c, add(h, [x + 0.4, 0.8]), 2, GOLD, lid(t)); } c.ball(add(h, [1.6, -3.6]), 3.4, 3, BARK, { bias: 0.1 }); mouth(c, add(h, [1, -9]), 3.4, jaw(t, talk));
    for (let i = 0; i < 9; i++) c.limb(add(h, [-10 + i * 2.7, -7 - S(i / 8 * 3.14) * 2]), add(h, [-11 + i * 2.9 + w * 0.8, -19 - S(i / 8 * 3.14) * 9]), 2.6, 0.8, MOSS, { bias: (i & 1) * 0.08 }); for (const x of [-5, 5.6]) for (let i = 0; i < 3; i++) c.limb(add(h, [x - 3 + i * 2.4, 5.4]), add(h, [x - 4 + i * 2.6, 3.4]), 1.7, 0.9, MOSS, { bias: 0.1 });
    for (let i = 0; i < 8; i++) c.ball([-16 + i * 4.7, 55 + b + S(i / 7 * 3.14) * 5], 5, 4, MOSS, { bias: (i % 2) * 0.06, tone: grime(0.16, 2) }); for (const [x, a, l] of [[-13, 112, 12], [-2, 96, 16], [9, 70, 13]]) { c.limb([x, 58 + b], [x + w * 0.6, 58 + b + l * 0.6], 1, 0.8, LEAF); lf(c, [x + w * 0.6, 57 + b + l * 0.6], a, l * 0.7, 3, LEAF); lf(c, [x + w * 0.6, 57 + b + l * 0.6], a - 60, l * 0.5, 2.4, LEAF); } c.ball([4, 65 + b], 3, 3, PINK, { bias: 0.08 }); c.ball([4, 65 + b], 1.2, 1.2, HOT, { bias: 0.3 });
    c.limb([15, 33 + b], [24, 28 + b], 3, 2.4, BARK); c.limb([26, 0], [25, 40 + b], 1.8, 2.2, BARK); lf(c, [25, 39 + b], 60, 9, 3, LEAF); lf(c, [25, 39 + b], 124, 7, 2.4, LEAF); c.outline(INK); return c;
  };
  /** Đom Đóm Út: em út lạc đàn, bụng là chiếc đèn quá to so với thân. */
  const domdom = (t, talk = 0) => {
    const c = cel(), b = 7 + S(t * TAU) * 2, f = S(t * TAU * 3) * 14;
    for (const s of [-1, 1]) c.poly([[s * 3, 27 + b], add([s * 3, 27 + b], pol(90 - s * (46 + f), 21)), add([s * 3, 27 + b], pol(90 - s * (82 + f), 17)), [s * 3, 22 + b]], [NIGHT[3], NIGHT[4], hex(0xffffff)], { round: 4, glow: 1 });
    c.ball([-1, 10 + b], 10.4, 11.6, GOLD, { bias: 0.12 + S(t * TAU) * 0.06, glow: 1 }); for (const y of [5, 11]) c.limb([-10, y + b], [8, y + b], 0.5, 0.5, [GOLD[1]], { noEdge: true }); c.ball([-2, 11 + b], 4, 5, [GOLD[4]], { noEdge: true, glow: 1 });
    c.poly([[-7, 18 + b], [-6, 27 + b], [6, 27 + b], [7, 18 + b]], NIGHT, { round: 4 }); for (const s of [-1, 1]) { c.limb([s * 6, 23 + b], [s * 10, 18 + b], 1.5, 1.2, NIGHT); c.limb([s * 3, 0.5 + b], [s * 4, -3 + b], 1.2, 1, NIGHT); }
    const h = [1, 34 + b]; c.ball(h, 10.6, 9.6, NIGHT, { bias: 0.05 }); c.poly([add(h, [-8, -11]), add(h, [-7, -7.4]), add(h, [8, -7.4]), add(h, [9, -11]), add(h, [1, -14])], PINK, { round: 3 }); for (const s of [-1, 1]) { c.limb(add(h, [s * 4, 8]), add(h, [s * 9, 18 + S(t * TAU + s)]), 0.9, 0.7, NIGHT); c.ball(add(h, [s * 9, 19 + S(t * TAU + s)]), 2, 2, GOLD, { bias: 0.2, glow: 1 }); }
    for (const x of [-3.2, 5]) look(c, add(h, [x, 0.6]), 3, GOLD, lid(t)); mouth(c, add(h, [1.4, -4.6]), 2, jaw(t, talk)); for (const x of [-7, 8.4]) c.ball(add(h, [x, -3]), 1.4, 0.9, [PINK[3]], { noEdge: true }); c.outline(INK); return c;
  };
  /** Bé Hạt: hạt giống không chịu nảy mầm, đội mũ quả sồi, ôm chăn lá. */
  const hat = (t, talk = 0) => {
    const c = cel(), b = Math.abs(S(t * TAU)) * 1.2, w = S(t * TAU - 1);
    for (const x of [-5, 5]) c.poly([[x - 4, 0], [x - 3, 4], [x + 3, 4], [x + 5, 0]], SEED, { round: 2, bias: -0.1 }); c.poly([[-13, 12 + b], [-15, 24 + b], [-10, 34 + b], [10, 34 + b], [15, 24 + b], [13, 12 + b], [0, 3 + b]], SEED, { round: 11, bias: 0.04 });
    const h = [1, 25 + b]; for (const x of [-3.6, 5]) look(c, add(h, [x, 0]), 2.7, LEAF, lid(t, 0.3)); mouth(c, add(h, [1, -5]), 2, jaw(t, talk)); for (const x of [-7.4, 8.6]) c.ball(add(h, [x, -3.6]), 1.6, 1, [PINK[2]], { noEdge: true });
    c.poly([[-17, 32 + b], [-14, 41 + b], [-5, 46 + b], [7, 46 + b], [15, 41 + b], [18, 32 + b], [1, 29.6 + b]], BARK, { round: 7, tone: (x, y) => S(x * 1.5) * S(y * 1.5) * 0.14 }); c.limb([1, 45 + b], [3 + w * 0.6, 52 + b], 1.4, 1.2, BARK); lf(c, [3 + w * 0.6, 51 + b], 40, 8, 2.4, LEAF);
    c.poly([[-16, 6 + b], [-17, 16 + b], [-7, 13 + b], [1, 16 + b], [9, 13 + b], [17, 16 + b], [16, 6 + b], [0, 2 + b]], LEAF, { round: 5 }); c.line([0, 3 + b], [0, 14 + b], LEAF[1]); for (const s of [-1, 1]) c.ball([s * 11, 14.6 + b], 2.4, 2.2, SEED); c.outline(INK); return c;
  };
  /** Sáo Tre: người hát rong thân tre, tóc lá dài, cây sáo bên môi. */
  const sao = (t, talk = 0) => {
    const c = cel(), b = S(t * TAU) * 1, w = S(t * TAU - 1);
    for (const x of [-4, 5]) { c.limb([x, 17], [x, 9], 2.2, 2, BAM); c.limb([x, 8], [x + 1, 1], 2, 1.8, BAM, { bias: 0.06 }); }
    c.poly([[-10, 13], [-9, 38 + b], [8, 38 + b], [11, 13], [1, 9]], NIGHT, { round: 6 }); for (let i = 0; i < 4; i++) lf(c, [-8 + i * 5.4, 15], 270 + (i - 1.5) * 9 + w * 3, 12, 3, NIGHT, { bias: 0.06 }); c.limb([-9, 24 + b], [10, 22 + b], 1.6, 1.6, PINK);
    const h = [2, 48 + b]; c.poly([add(h, [-7, -8]), add(h, [-7, 9]), add(h, [8, 9]), add(h, [8, -8])], BAM, { round: 5, bias: 0.06 }); c.limb(add(h, [-7, 6.6]), add(h, [8, 6.6]), 0.9, 0.9, BAM, { bias: -0.12 }); for (let i = 0; i < 8; i++) lf(c, add(h, [-5 + i * 1.7, 8]), 158 - i * 17 + w * 3, 17 - Math.abs(i - 3), 2.7, LEAF, { bias: (i & 1) * 0.08 });
    if (lid(t, 0.2) || !jaw(t, talk)) for (const x of [-0.6, 5]) c.limb(add(h, [x - 1.6, 0.6]), add(h, [x + 1.6, 1.2]), 0.6, 0.5, [INK], { noEdge: true }); else for (const x of [-0.6, 5]) look(c, add(h, [x, 1]), 1.7, LEAF, 0); mouth(c, add(h, [3, -4]), 1.9, jaw(t, talk)); c.ball(add(h, [-3.6, -2.6]), 1.4, 0.9, [PINK[3]], { noEdge: true });
    const fy = 36 + b + w * 0.6; c.limb([5, fy + 5], [27, fy - 1], 1.5, 1.5, BAM, { bias: 0.1 }); for (let i = 0; i < 4; i++) c.dot(13 + i * 3, fy + 3.4 - i * 0.8, INK); c.limb([-8, 35 + b], [3, 29 + b], 2.4, 2, BAM); c.limb([3, 29 + b], [13, fy + 1], 2, 1.7, BAM); c.limb([8, 35 + b], [18, 30 + b], 2.4, 2, BAM); c.limb([18, 30 + b], [21, fy], 2, 1.6, BAM); c.outline(INK); return c;
  };
  /** Bà Lá: ký ức của mẹ Mien, dệt từ lá và ánh sáng xanh. */
  const bala = (t, talk = 0) => {
    const c = cel(), b = 3 + S(t * TAU) * 1.6, w = S(t * TAU - 1);
    for (let r = 0; r < 4; r++) for (let i = 0; i < 6 - (r > 2 ? 1 : 0); i++) lf(c, [-9 + i * 3.8 + (r & 1), 37 - r * 8 + b], 258 + i * 5 + w * 4, 17, 4, GH, { glow: 1, bias: 0.02 + r * 0.05 }); c.poly([[-8, 38 + b], [-6, 43 + b], [8, 43 + b], [10, 37 + b], [1, 32 + b]], GH, { round: 4, glow: 1, bias: 0.12 });
    const h = [2, 50 + b]; for (let i = 0; i < 6; i++) c.limb(add(h, [-7, 4 - i]), add(h, [-14 - i * 0.7 + w * 1.6, -8 - i * 3.6]), 3, 0.9, GH, { glow: 1, bias: -0.04 }); c.ball(h, 8.4, 8.8, GH, { bias: 0.2, glow: 1 }); c.poly([add(h, [-9, 1]), add(h, [-8, 8]), add(h, [0, 11]), add(h, [8, 8]), add(h, [9, 2]), add(h, [1, 6])], GH, { round: 4, glow: 1 });
    for (let i = 0; i < 7; i++) { const p = add(h, pol(158 - i * 23, 11)); for (let k = 0; k < 5; k++) c.ball(add(p, pol(k * 72 + i * 20, 1.6)), 1.4, 1.4, i & 1 ? PINK : GOLD, { bias: 0.1, glow: 1 }); }
    for (const x of [-0.6, 5]) { if (lid(t, 0.5)) c.limb(add(h, [x - 1.5, 0]), add(h, [x + 1.5, 0]), 0.5, 0.5, [GH[0]], { noEdge: true }); else c.ball(add(h, [x, 0.4]), 1.3, 1.8, [GH[0]], { noEdge: true }); } mouth(c, add(h, [3, -4.2]), 2, jaw(t, talk), GH[1]);
    c.limb([-8, 36 + b], [-14, 27 + b], 2.2, 1.6, GH, { glow: 1, bias: 0.1 }); c.limb([9, 36 + b], [17, 31 + b], 2.2, 1.6, GH, { glow: 1, bias: 0.1 }); lf(c, [18, 32 + b + w], 100, 10, 3, LEAF, { glow: 1 }); lf(c, [18, 32 + b + w], 46, 9, 3, LEAF, { glow: 1 }); c.outline(INK); return c;
  };
  return { cureu: [cureu, [2, 43], 19], domdom: [domdom, [1, 42], 18], hat: [hat, [1, 31], 19], sao: [sao, [2, 50], 18], bala: [bala, [2, 53], 18] };
};
