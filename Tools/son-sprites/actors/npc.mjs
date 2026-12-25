// NPC: oru (Lão Nhụy giữ lửa) và kiem (Thợ Rèn Bạc). Tàn linh nguyên tố, không phải người.
import { ramp, add, pol, rot, lerp } from '../lib/raster.mjs';
import { STEEL, DARK, BRASS, RUST, VERD, HOT, INK, gear, eye, grime } from '../lib/metal.mjs';
import { FOLK, LEP, VIEW, cel, lep } from '../lib/folk.mjs';
export const CELL = { w: 88, h: 96, ox: 44, oy: 88 }; const TAU = Math.PI * 2, S = Math.sin;
const ROBE = ramp(0x1e1626, 0x3a2a40, 0x5c4358, 0x866474, 0xb08c90), BARK = ramp(0x20141a, 0x40282c, 0x6a463e, 0x96705a, 0xc4a080), PETAL = ramp(0x5c2240, 0x9a3c60, 0xd8628c, 0xf48cbf, 0xffd4e4), MOSS = ramp(0x1c2a20, 0x34503a, 0x5a7c50, 0x8cae6c);
export function oru(t, talk = 0) {
  const c = cel(CELL), b = S(t * TAU) * 0.8, w = S(t * TAU - 1);
  c.limb([17, 0], [15, 52 + b], 1.8, 1.5, BARK); c.limb([15, 52 + b], [21, 58 + b], 1.5, 1, BARK); c.limb([21, 58 + b], [24, 53 + b], 1, 0.8, BARK); c.line([24, 52 + b], [24, 48 + b], BRASS[2]);
  c.poly([[20, 47 + b], [28, 47 + b], [29, 38 + b], [19, 38 + b]], BRASS, { round: 3 }); c.ball([24, 42 + b], 3, 3.4, HOT, { bias: 0.25 + w * 0.08, glow: 1 });
  c.poly([[-15 - w, 0], [-12, 20], [-9, 38 + b], [4, 40 + b], [10, 22], [14 + w, 0]], ROBE, { round: 11, tone: grime(0.16, 4) }); for (const x of [-9, -3, 3, 8]) c.line([x, 1], [x * 0.5, 26], ROBE[1]);
  c.poly([[-12, 30], [-15, 38 + b], [-6, 44 + b], [6, 43 + b], [10, 35 + b], [2, 28]], MOSS, { round: 4 });
  for (let i = 0; i < 5; i++) c.poly([[-11 + i * 5, 38 + b], [-14 + i * 5.4, 29 + b], [-8 + i * 5, 30 + b]], PETAL, { round: 2.4, bias: 0.06 });
  const h = [3, 48 + b + talk * S(t * TAU * 3) * 0.6]; c.ball(h, 8, 8.4, BARK, { tone: grime(0.16, 3) }); c.limb(add(h, [5, 0]), add(h, [11, -3]), 2, 1.2, BARK);
  for (let i = 0; i < 6; i++) c.limb(add(h, [3 + i * 0.7, -5]), add(h, [2 + i * 1.4 + w * 0.6, -15 - (i % 3) * 2]), 1.8, 0.6, i % 2 ? ramp(0x8a8494, 0xb8b2bc, 0xe2dee0, 0xffffff) : ramp(0x6c6878, 0x9a94a2, 0xccc6cc, 0xf0ecec));
  for (let i = 0; i < 5; i++) { const a = 150 - i * 30; c.poly([add(h, pol(a + 14, 7)), add(h, pol(a, 15 + (i % 2) * 2)), add(h, pol(a - 14, 7))], PETAL, { round: 3, bias: 0.02 }); } c.ball(add(h, [0, 9]), 3, 2.4, HOT, { bias: 0.1, glow: 1 });
  eye(c, add(h, [5, 1]), VIEW.blink ?? (0.4 < t && t < 0.5) ? 0 : 1); c.limb([-2, 33 + b], [10, 27 + b], 3.2, 2.8, ROBE); c.limb([10, 27 + b], [15, 31 + b], 2.4, 2, BARK); c.outline(INK); return c;
}
export function kiem(t, pose = 0, ham = 0) {
  const c = cel(CELL), b = S(t * TAU) * 0.8;
  for (const x of [6, -7]) { c.limb([x, 20], [x + 1, 6], 5, 4.4, x > 0 ? DARK : STEEL); c.poly([[x - 5, 0], [x - 4, 6], [x + 4, 6], [x + 9, 0]], x > 0 ? DARK : RUST, { round: 2.4 }); }
  const sF = [10, 40 + b], hF = [20, 30 + b]; c.limb(sF, [17, 32 + b], 4.6, 4, DARK); c.limb([17, 32 + b], hF, 4, 3.6, DARK);
  c.poly([[-14, 41 + b], [-8, 47 + b], [8, 47 + b], [14, 41 + b], [12, 20], [-12, 20]], STEEL, { round: 10, tone: grime(0.16, 4) });
  c.poly([[-9, 38 + b], [9, 38 + b], [11, 9], [-10, 9]], ramp(0x2a1814, 0x54301e, 0x865030, 0xb47a48), { round: 6, tone: grime(0.14, 4) }); c.line([-9, 24], [10, 24], RUST[0]); gear(c, [0, 32 + b], 5, 8, t * TAU, BRASS, { hub: 0.5, hubCol: HOT });
  const h = [2, 55 + b]; c.poly([add(h, [-8, -8]), add(h, [-9, 5]), add(h, [-3, 10]), add(h, [6, 9]), add(h, [9, 3]), add(h, [8, -7])], STEEL, { round: 7 }); c.poly([add(h, [-1, 3]), add(h, [10, 3]), add(h, [10, -2]), add(h, [-1, -2])], DARK, { round: 2 }); eye(c, add(h, [6, 0.6]), 1, VERD);
  for (let i = 0; i < 5; i++) c.limb(add(h, [1 + i * 2, -6]), add(h, [i * 2.4, -13 - (i % 2) * 3]), 1.8, 1, i % 2 ? BRASS : STEEL); c.poly([add(h, [-9, 6]), add(h, [-14, 13]), add(h, [-3, 10])], BRASS, { round: 2 });
  if (pose) { c.limb([-13, 38 + b], [-12, 24 + b], 5, 4.4, STEEL); c.limb([-12, 24 + b], [-3, 20 + b], 4.4, 4, DARK); for (let y = 0; y < 5; y++) c.ball([-12 + y * 6, 14 + (y % 2) * 2], 3, 2.2, RUST); }
  else { const e = add([-13, 40 + b], pol(-80 + ham * 1.4, 13)), k = add(e, pol(-10 + ham, 12)); c.limb([-13, 40 + b], e, 5.4, 4.6, STEEL); c.limb(e, k, 4.6, 4, DARK); const D = (x, y) => add(k, rot([x, y], ham)); c.limb(D(-3, -4), D(4, 12), 1.5, 1.5, RUST); c.poly([D(-3, 10), D(-3, 18), D(12, 18), D(12, 10)], STEEL, { round: 3 }); }
  c.ball([-13, 41 + b], 6, 5.6, STEEL, { bias: 0.04 }); c.outline(INK); return c;
}
const seq = (n, f) => () => Array.from({ length: n }, (_, i) => f(i / n));
export const CLIPS = { oru_idle: { fps: 7, loop: true, make: seq(10, (t) => oru(t)) }, oru_talk: { fps: 10, loop: true, make: seq(8, (t) => oru(t, 1)) }, kiem_bound: { fps: 6, loop: true, make: seq(6, (t) => kiem(t, 1)) }, kiem_idle: { fps: 7, loop: true, make: seq(8, (t) => kiem(t)) }, kiem_forge: { fps: 12, loop: true, make: seq(10, (t) => kiem(t, 0, t < 0.5 ? t * 160 : t < 0.65 ? 80 - (t - 0.5) * 680 : -22 + (t - 0.65) * 62)) } };
for (const [id, [draw]] of Object.entries(FOLK)) { CLIPS[id + '_idle'] = { fps: 7, loop: true, make: seq(10, (t) => draw(t)) }; CLIPS[id + '_talk'] = { fps: 10, loop: true, make: seq(8, (t) => draw(t, 1)) }; }
Object.assign(CLIPS, { lep_idle: { fps: 9, loop: true, cell: LEP, make: seq(10, (t) => lep(t)) }, lep_talk: { fps: 10, loop: true, cell: LEP, make: seq(8, (t) => lep(t, 1)) }, lep_glad: { fps: 12, loop: true, cell: LEP, make: seq(8, (t) => lep(t, 0, 1)) } });
