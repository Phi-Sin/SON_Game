// Quái Kim chương 1: vaybac (thú giáp thép), ret (rết bánh răng), chim (chim lửa thân đồng), maygac (robot bắn), khien (Tinh Anh khiên).
import { Cel, add, pol, rot, ik, lerp, clamp } from '../lib/raster.mjs';
import { STEEL, DARK, BRASS, RUST, VERD, FLESH, HOT, INK, gear, rivet, eye, grime } from '../lib/metal.mjs';
const TAU = Math.PI * 2, S = Math.sin, C = Math.cos;
const cells = { vaybac: { w: 104, h: 72, ox: 50, oy: 64 }, ret: { w: 136, h: 64, ox: 68, oy: 56 }, chim: { w: 96, h: 80, ox: 48, oy: 44 }, maygac: { w: 88, h: 88, ox: 42, oy: 80 }, khien: { w: 136, h: 120, ox: 62, oy: 110 } };
const cel = (k) => { const q = cells[k]; return new Cel(q.w, q.h, q.ox, q.oy); };
const mix = (a, b, t) => a.map((v, i) => lerp(v, b[i], t));

function beastLeg(c, hip, f, l1, l2, bend, col, plate) {
  const k = ik(hip, add(f, [0, 2]), l1, l2, bend);
  c.limb(hip, k.mid, 4.6, 3, col); c.limb(k.mid, k.end, 2.8, 1.9, plate); c.ball(k.mid, 2.6, 2.6, BRASS);
  c.poly([add(f, [-2.4, 3]), add(f, [2, 3]), add(f, [5.4, 0]), add(f, [-2.4, 0])], DARK, { round: 2, bias: 0.1 });
}
export function vaybac(p) {
  const c = cel('vaybac'), { by = 0, jaw = 0, lean = 0, dx = 0, legs, crouch = 0, hd = 0 } = p, B = (x, y) => add([dx, 21 + by - crouch], rot([x, y], lean));
  const L = legs || [[16, 0], [11, 0], [-13, 0], [-18, 0]];
  beastLeg(c, B(11, -3), L[1], 9, 9, -1, FLESH.slice(0, 4), DARK); beastLeg(c, B(-11, -2), L[3], 9, 9, 1, FLESH.slice(0, 4), DARK);
  // đuôi chùy
  let a = B(-19, 3); for (let i = 0; i < 5; i++) { const n = add(a, pol(160 - i * 14 + S((p.t || 0) * TAU + i * 0.7) * 10, 4.4)); c.limb(a, n, 2.6 - i * 0.3, 2.3 - i * 0.3, i % 2 ? STEEL : DARK); a = n; } gear(c, a, 4, 6, p.t || 0, RUST);
  c.poly([B(-21, 1), B(-17, 9), B(-4, 11), B(11, 11), B(18, 6), B(17, -5), B(6, -8), B(-10, -6), B(-19, -5)], FLESH, { round: 8, tone: grime(0.12, 4) });
  // vảy thép xếp lớp
  for (const [x, y, r] of [[-17, 5, 6], [-10, 8, 7], [-2, 9.5, 7.6], [6, 10, 7.8], [13, 8, 7]]) { const id = c.poly([B(x - r, y - 3), B(x - r * 0.9, y + r * 0.55), B(x, y + r * 0.9), B(x + r * 0.4, y + r * 1.35), B(x + r * 0.8, y + r * 0.3), B(x + r * 0.7, y - 4)], STEEL, { round: 4, bias: 0.02, tone: grime(0.16, 3, x, y) }); rivet(c, B(x, y), STEEL); }
  beastLeg(c, B(13, -3), L[0], 9.4, 9.4, -1, FLESH, STEEL); beastLeg(c, B(-13, -2), L[2], 9.4, 9.4, 1, FLESH, STEEL);
  // đầu
  const H = (x, y) => add(B(19, 5), rot([x, y], hd + lean * 0.3));
  c.poly([H(-2, -4), H(9, -5 - jaw * 0.4), H(14, -6 - jaw), H(13, -8.4 - jaw), H(4, -9 - jaw * 0.6), H(-3, -8)], DARK, { round: 3, bias: 0.08 });
  for (let i = 0; i < 4; i++) c.poly([H(5 + i * 2.4, -5.6 - jaw * 0.6), H(6 + i * 2.4, -2.8 - jaw * 0.6), H(7 + i * 2.4, -5.8 - jaw * 0.6)], STEEL, { round: 1, bias: 0.4, noEdge: true });
  c.poly([H(-5, -4), H(-5, 6), H(2, 8), H(10, 3), H(17, 0), H(17, -3), H(8, -4)], STEEL, { round: 5, bias: 0.03, tone: grime(0.14, 3) });
  c.poly([H(-3, 5), H(-8, 13), H(2, 8)], BRASS, { round: 2 }); c.poly([H(14, 0), H(20, 7), H(17, -2)], BRASS, { round: 1.6, bias: 0.1 });
  eye(c, H(6, 1.6), 1, p.hot ? HOT : VERD); c.outline(INK); return c;
}
const walkLegs = (t, st = 7, up = 4) => [[16, 0], [11, 0.5], [-13, 0.5], [-18, 0]].map(([x, o]) => { const q = (t + o) * TAU; return [x + S(q) * st, Math.max(0, C(q)) * up]; });

export function ret(p) {
  const c = cel('ret'), n = 9, { t = 0, amp = 2.4, rear = 0, jaw = 0, stretch = 1 } = p, P = [];
  for (let i = 0; i < n; i++) { const u = i / (n - 1), x = lerp(-50, 42, u) * stretch, r = Math.max(0, u - 0.62) / 0.38; P.push([x, 11 + S(t * TAU + i * 0.9) * amp]); }
  for (let i = 1; i < n; i++) if (i > n - 5) { const w = (i - (n - 5)) / 4, an = w * rear * 78; P[i] = add(P[i - 1], [Math.cos(an * Math.PI / 180) * 11.4 * stretch, Math.sin(an * Math.PI / 180) * 11.4 * stretch + (P[i][1] - 11) * 0.2 * (1 - rear)]); }
  for (const far of [true, false]) for (let i = 1; i < n - 1; i++) { const a = P[i], q = t * TAU * 2 + i * 1.3 + (far ? 2 : 0), f = [a[0] + S(q) * 4 + (far ? 3 : -1), a[1] > 20 ? a[1] - 14 : Math.max(0, C(q)) * 3]; const k = add(mix(a, f, 0.45), [3, 3]); c.limb(a, k, 1.6, 1.3, far ? DARK : BRASS); c.limb(k, f, 1.3, 0.8, far ? DARK : STEEL); }
  c.limb(P[0], add(P[0], [-9, 5]), 2, 0.8, BRASS); c.limb(P[0], add(P[0], [-9, 1]), 2, 0.8, BRASS);
  for (let i = 0; i < n - 1; i++) { const r = 7.6 - Math.abs(i - 4) * 0.35; gear(c, P[i], r, 9, t * 4 * (i % 2 ? 1 : -1), i % 2 ? RUST : DARK, { depth: 0.22 }); c.poly([add(P[i], [-r * 0.8, 0]), add(P[i], [-r * 0.7, r * 0.8]), add(P[i], [r * 0.3, r * 1.05]), add(P[i], [r * 0.95, r * 0.3]), add(P[i], [r * 0.7, -1])], STEEL, { round: 4, tone: grime(0.16, 3, P[i][0]) }); c.ball(add(P[i], [0, -1.4]), 1.7, 1.7, VERD, { bias: 0.15, glow: 1 }); }
  const h = P[n - 1], H = (x, y) => add(h, rot([x, y], rear * 14));
  for (const s of [1, 0]) c.poly([H(6, -2 - s), H(14, -4 - jaw * (s ? 3 : -2)), H(18, -1 - jaw * (s ? 1 : -1)), H(12, -7 - jaw * 2), H(5, -6)], BRASS, { round: 2, bias: s ? -0.15 : 0.05 });
  c.poly([H(-7, -5), H(-7, 5), H(0, 9), H(8, 6), H(11, 0), H(7, -5)], STEEL, { round: 5, tone: grime(0.14, 3) }); c.limb(H(3, 7), H(14, 15), 1.1, 0.7, BRASS); c.limb(H(0, 8), H(8, 18), 1.1, 0.7, BRASS);
  eye(c, H(6, 2), 1); eye(c, H(2, 3), 1); c.outline(INK); return c;
}
export function chim(p) {
  const c = cel('chim'), { wing = 0, pitch = 0, tuck = 0, t = 0 } = p, B = (x, y) => rot([x, y], pitch);
  const W = (far) => { const w = wing + (far ? 14 : 0), s = far ? B(3, 4) : B(-1, 4), col = far ? RUST : BRASS; for (let i = 0; i < 6; i++) { const a = 180 - w - i * (13 - tuck * 8) + pitch, L = (30 - i * 3.2) * (1 - tuck * 0.15); const m = add(s, pol(a, L * 0.5)), e = add(s, pol(a + 7, L)); c.poly([add(s, pol(a + 60, 2)), add(m, pol(a + 90, 2.4)), e, add(m, pol(a - 90, 2.6)), add(s, pol(a - 60, 2))], i % 2 ? col : (far ? DARK : STEEL), { round: 2.2, bias: far ? -0.12 : 0.05 }); } c.limb(s, add(s, pol(180 - w + pitch, 15)), 3, 1.6, far ? DARK : STEEL); };
  W(true);
  for (let i = 0; i < 4; i++) { const e = add(B(-12, -1), pol(172 + i * 9 + pitch + S(t * TAU + i) * 5, 17 - i * 2)); c.limb(B(-9, -1), e, 2.2, 1, i % 2 ? HOT.slice(0, 4) : RUST, { glow: i % 2 }); }
  c.poly([B(-12, 0), B(-6, 6), B(5, 7), B(12, 5), B(10, -3), B(2, -7), B(-7, -5)], BRASS, { round: 6, tone: grime(0.14, 3) });
  c.ball(B(3, 0), 3, 3, HOT, { bias: 0.2, glow: 1 }); for (let i = -1; i < 2; i++) c.line(B(3 + i * 2, 3), B(3 + i * 2, -3), DARK[0]);
  c.poly([B(8, 2), B(8, 9), B(14, 11), B(19, 8), B(17, 3), B(12, 1)], STEEL, { round: 4 }); c.poly([B(17, 9), B(27, 5), B(23, 3.4), B(16, 4)], DARK, { round: 2, bias: 0.15 });
  c.poly([B(10, 9), B(3, 16), B(14, 11)], HOT, { round: 2, glow: 1 }); eye(c, B(15, 7.4), 1);
  for (const x of [-1, 4]) { const q = B(x, -6); c.limb(q, add(q, [tuck ? 4 : -1, -6]), 1.2, 1, DARK); c.limb(add(q, [tuck ? 4 : -1, -6]), add(q, [tuck ? 8 : 3, -8]), 1, 0.6, STEEL); }
  W(false); c.outline(INK); return c;
}
export function maygac(p) {
  const c = cel('maygac'), { t = 0, step = 0, aim = 0, kick = 0, charge = 0, by = 0 } = p, b = [0, 32 + by], q = t * TAU;
  const leg = (h, o, col, far) => { const f = [h[0] * 1.6 + S(q + o) * 7 * step, Math.max(0, C(q + o)) * 5 * step], k = ik(h, add(f, [0, 3]), 13, 14, -1); c.limb(h, k.mid, 3.4, 2.6, col); c.limb(k.mid, k.end, 2.6, 2.2, far ? DARK : STEEL); gear(c, k.mid, 4, 7, q, far ? DARK : BRASS); c.poly([add(f, [-5, 0]), add(f, [-3, 4]), add(f, [3, 4]), add(f, [7, 0])], far ? DARK : STEEL, { round: 2 }); };
  leg(add(b, [4, -5]), Math.PI, DARK, true);
  c.ball(b, 14, 12, STEEL, { round: 12, tone: grime(0.16, 4) }); c.poly([add(b, [-14, -1]), add(b, [-14, 2]), add(b, [14, 2]), add(b, [14, -1])], BRASS, { round: 2 });
  for (const x of [-10, -5, 0, 5, 10]) rivet(c, add(b, [x, 0.6]), BRASS);
  c.limb(add(b, [-7, 9]), add(b, [-10, 22]), 2.6, 2, DARK); c.limb(add(b, [-1, 11]), add(b, [-2, 19]), 2.2, 1.8, RUST); // ống khói
  c.ball(add(b, [6, 5]), 5, 5, DARK); eye(c, add(b, [7, 5]), 2, charge > 0.3 ? HOT : VERD);
  leg(add(b, [-3, -6]), 0, STEEL, false);
  const g = add(b, [2, -5]), G = (x, y) => add(g, rot([x - kick * 6, y], aim)); c.limb(G(0, 0), G(20, 0), 4.6, 3.8, STEEL); c.limb(G(18, 0), G(24, 0), 5, 5, BRASS); c.ball(G(26, 0), 2.6, 3.4, charge > 0 ? HOT : DARK, { bias: charge * 0.5, glow: charge > 0 ? 1 : 0 }); gear(c, g, 6, 8, q, BRASS, { hub: 0.4, hubCol: DARK });
  c.outline(INK); return c;
}
export function khien(p) {
  const c = cel('khien'), { t = 0, by = 0, lean = 0, step = 0, sh = [20, 34], shA = 0, arm = -60, ham = -30, open = 0 } = p, q = t * TAU, hip = [0, 34 + by], R = (x, y) => add(hip, rot([x, y], -lean));
  const leg = (h, o, far) => { const f = [(far ? 9 : -9) + S(q + o) * 9 * step, Math.max(0, C(q + o)) * 5 * step], k = ik(h, add(f, [0, 5]), 15, 16, 1); c.limb(h, k.mid, 6.4, 5, far ? DARK : STEEL, { tone: grime(0.14, 4) }); c.limb(k.mid, k.end, 5.4, 6, far ? DARK : STEEL); c.ball(k.mid, 5, 5, far ? RUST : BRASS); c.poly([add(f, [-7, 0]), add(f, [-6, 7]), add(f, [4, 7]), add(f, [10, 0])], far ? DARK : STEEL, { round: 3 }); };
  leg(R(5, 0), Math.PI, true);
  const s2 = R(-6, 30), e2 = add(s2, pol(arm - lean, 15)), h2 = add(e2, pol(arm + 40 - lean, 14)), D = (x, y) => add(h2, rot([x, y], ham));
  leg(R(-5, 0), 0, false);
  c.poly([R(-15, 34), R(-9, 40), R(8, 40), R(15, 34), R(12, 12), R(9, -3), R(-9, -3), R(-12, 12)], STEEL, { round: 12, tone: grime(0.18, 5) });
  c.poly([R(-9, 0), R(9, 0), R(6, -9), R(-6, -9)], BRASS, { round: 3 }); c.ball(R(3, 20), 6, 6, DARK); c.ball(R(3, 20), 4, 4, VERD, { bias: 0.1 + open * 0.3, glow: 1 }); for (const a of [0, 60, 120]) c.line(add(R(3, 20), pol(a, 4)), add(R(3, 20), pol(a + 180, 4)), DARK[1]);
  for (const y of [8, 30]) for (const x of [-9, 9]) rivet(c, R(x, y), STEEL);
  c.poly([R(-6, 39), R(-7, 49), R(-1, 54), R(6, 53), R(10, 47), R(9, 39)], STEEL, { round: 6 }); c.poly([R(0, 53), R(-10, 60), R(-9, 50)], RUST, { round: 3 }); c.poly([R(1, 48), R(11, 48), R(11, 45), R(1, 45)], DARK, { round: 1 }); eye(c, R(6, 46.6), 1); eye(c, R(9, 46.6), 1);
  c.limb(s2, e2, 7, 5, STEEL); c.limb(e2, h2, 5.4, 5, DARK); c.limb(D(-12, 0), D(26, 0), 1.8, 1.8, RUST); c.poly([D(20, -9), D(20, 9), D(32, 10), D(32, -10)], STEEL, { round: 5, tone: grime(0.16, 3) }); c.poly([D(24, -10), D(24, 10), D(28, 10), D(28, -10)], BRASS, { round: 3 }); c.ball(h2, 4.4, 4.4, BRASS); c.ball(s2, 9, 8, STEEL, { bias: 0.04 }); c.ball(add(s2, [0, 1]), 3, 3, BRASS);
  const K = (x, y) => add(sh, rot([x, y], shA)); c.limb(R(9, 30), K(-2, 2), 6, 4.6, DARK); c.poly([K(-3, -24), K(-4, 18), K(2, 26), K(9, 20), K(11, 0), K(8, -20), K(3, -28)], STEEL, { round: 7, bias: 0.05, tone: grime(0.2, 5) }); c.poly([K(0, -20), K(-1, 15), K(2, 20), K(5, 15), K(6.4, 0), K(4.6, -16), K(2, -22)], BRASS, { round: 4 }); gear(c, K(3, 0), 6, 8, q, DARK, { hub: 0.45, hubCol: VERD });
  c.outline(INK); return c;
}
const seq = (n, f, d) => Array.from({ length: n }, (_, i) => d(f(i / n, i)));
const K = (d, n, ks) => { const num = (a, b, t) => Array.isArray(a) ? a.map((v, i) => num(v, b[i], t)) : typeof a === 'number' ? lerp(a, b, t) : a; return Array.from({ length: n }, (_, i) => { let a = ks[0], b = ks.at(-1); for (let k = 0; k < ks.length - 1; k++) if (i >= ks[k][0] && i <= ks[k + 1][0]) { a = ks[k]; b = ks[k + 1]; break; } const t = a === b ? 0 : clamp((i - a[0]) / (b[0] - a[0]), 0, 1), o = {}; for (const q of Object.keys({ ...a[1], ...b[1] })) o[q] = num(a[1][q] ?? b[1][q], b[1][q] ?? a[1][q], t); return d(o); }); };
const stand = [[16, 0], [11, 0], [-13, 0], [-18, 0]], A = (cell, fps, loop, make) => ({ cell: cells[cell], fps, loop, make });
export const CELL = cells.vaybac;
export const CLIPS = {
  vaybac_idle: A('vaybac', 7, true, () => seq(6, (t) => ({ t, by: S(t * TAU) * 0.8, hd: S(t * TAU) * 3 }), vaybac)),
  vaybac_walk: A('vaybac', 12, true, () => seq(8, (t) => ({ t, by: Math.abs(S(t * TAU * 2)) * 1.2, legs: walkLegs(t), hd: S(t * TAU) * 3 }), vaybac)),
  vaybac_wind: A('vaybac', 10, false, () => K(vaybac, 4, [[0, { crouch: 0, dx: 0, lean: 0, jaw: 0, hot: 1, legs: stand }], [3, { crouch: 6, dx: -6, lean: 8, jaw: 5, hot: 1, legs: stand }]])),
  vaybac_attack: A('vaybac', 16, false, () => K(vaybac, 5, [[0, { crouch: 4, dx: -2, lean: 4, jaw: 6, hot: 1, legs: stand }], [2, { crouch: -2, dx: 8, lean: -8, jaw: 8, hot: 1, legs: [[25, 6], [22, 8], [-16, 0], [-20, 0]] }], [4, { crouch: 1, dx: 4, lean: 0, jaw: 0, hot: 1, legs: stand }]])),
  vaybac_hurt: A('vaybac', 12, false, () => K(vaybac, 3, [[0, { dx: -5, lean: 10, hd: 20, jaw: 5, legs: stand }], [2, { dx: -1, lean: 2, hd: 0, jaw: 0, legs: stand }]])),
  ret_idle: A('ret', 8, true, () => seq(6, (t) => ({ t, amp: 1 }), ret)), ret_walk: A('ret', 14, true, () => seq(8, (t) => ({ t, amp: 2.8 }), ret)),
  ret_wind: A('ret', 10, false, () => K(ret, 4, [[0, { rear: 0, jaw: 0, stretch: 1 }], [3, { rear: 1, jaw: 1.6, stretch: 0.88 }]])), ret_attack: A('ret', 16, false, () => K(ret, 5, [[0, { rear: 0.7, jaw: 1.6, stretch: 0.92 }], [2, { rear: 0, jaw: 1, stretch: 1.12, t: 0.4 }], [4, { rear: 0, jaw: 0, stretch: 1, t: 0.7 }]])),
  ret_hurt: A('ret', 12, false, () => K(ret, 3, [[0, { rear: 0.5, amp: 5, jaw: 1 }], [2, { rear: 0, amp: 2, jaw: 0 }]])),
  chim_idle: A('chim', 14, true, () => seq(8, (t) => ({ t, wing: 20 + S(t * TAU) * 48 }), chim)), chim_wind: A('chim', 10, false, () => K(chim, 4, [[0, { wing: 40, pitch: 0 }], [3, { wing: 74, pitch: 26 }]])), chim_attack: A('chim', 14, true, () => seq(2, (t) => ({ t, wing: -6 + t * 6, pitch: -34, tuck: 1 }), chim)), chim_hurt: A('chim', 12, false, () => K(chim, 3, [[0, { wing: 80, pitch: 40 }], [2, { wing: 30, pitch: 8 }]])),
  maygac_idle: A('maygac', 7, true, () => seq(6, (t) => ({ t, by: S(t * TAU) * 0.7 }), maygac)), maygac_walk: A('maygac', 11, true, () => seq(8, (t) => ({ t, step: 1, by: Math.abs(S(t * TAU)) * 1.4 }), maygac)), maygac_wind: A('maygac', 10, false, () => K(maygac, 5, [[0, { charge: 0, by: 0, aim: 0 }], [4, { charge: 1, by: -4, aim: 3 }]])), maygac_attack: A('maygac', 16, false, () => K(maygac, 5, [[0, { charge: 1, kick: 0, by: -4 }], [1, { charge: 1, kick: 1.4, by: -3 }], [4, { charge: 0, kick: 0, by: 0 }]])), maygac_hurt: A('maygac', 12, false, () => K(maygac, 3, [[0, { by: -5, aim: 24 }], [2, { by: 0, aim: 0 }]])),
  khien_idle: A('khien', 7, true, () => seq(6, (t) => ({ t, by: S(t * TAU) * 0.8, sh: [20, 36 + S(t * TAU)] }), khien)), khien_walk: A('khien', 10, true, () => seq(8, (t) => ({ t, step: 1, by: Math.abs(S(t * TAU)) * 1.6, lean: 4, sh: [22, 36] }), khien)),
  khien_wind: A('khien', 9, false, () => K(khien, 5, [[0, { arm: -60, ham: -30, lean: 0, sh: [20, 36], open: 0 }], [4, { arm: 120, ham: 140, lean: -10, sh: [16, 32], open: 1 }]])), khien_attack: A('khien', 15, false, () => K(khien, 6, [[0, { arm: 100, ham: 120, lean: -8, sh: [16, 32], by: 0 }], [2, { arm: -30, ham: -34, lean: 20, sh: [10, 28], by: -5 }], [5, { arm: -50, ham: -36, lean: 14, sh: [14, 32], by: -3 }]])), khien_hurt: A('khien', 12, false, () => K(khien, 3, [[0, { lean: -16, sh: [12, 40], shA: 20, open: 1 }], [2, { lean: -3, sh: [19, 36], shA: 0, open: 0 }]])),
};
