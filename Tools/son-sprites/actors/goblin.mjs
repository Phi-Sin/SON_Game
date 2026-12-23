// Goblin Thép Khổng Lồ: lưng gù mang lò hơi, tay phải là búa bánh răng, ngực có Lõi Kim sau cửa sập.
import { Cel, add, pol, rot, ik, lerp, clamp } from '../lib/raster.mjs';
import { STEEL, DARK, BRASS, RUST, VERD, HOT, INK, gear, eye, grime, vnoise } from '../lib/metal.mjs';
export const CELL = { w: 580, h: 440, ox: 260, oy: 408 }; export const PREVIEW = 1;
const TAU = Math.PI * 2, S = Math.sin, C = Math.cos;
const SKIN = [[18, 26, 30], [34, 52, 50], [54, 82, 70], [82, 116, 88], [122, 154, 108], [170, 194, 138]];
const P0 = { t: 0, hip: [0, 104], lean: 26, jaw: 0, head: 0, fN: [-46, 0], fF: [44, 0], aN: [-70, 30], aF: [-40, 40], open: 0, ears: 0, heat: 0, eyeOn: 1 };
const rv = (c, p) => { c.shape((x, y) => Math.hypot(x - p[0], y - p[1]) - 2.4, [p[0] - 3, p[1] - 3, p[0] + 3, p[1] + 3], STEEL, { round: 2.4, bias: 0.12 }); };
const plate = (c, pts, col, o = {}) => c.poly(pts, col, { round: 9, edge: 1.6, tone: grime(0.2, 9, pts[0][0], pts[0][1]), ...o });
function pipe(c, a, b, r, col) { c.limb(a, b, r, r, col, { edge: 1.4, tone: grime(0.14, 7) }); for (const u of [0.15, 0.5, 0.85]) { const q = [lerp(a[0], b[0], u), lerp(a[1], b[1], u)], d = Math.hypot(b[0] - a[0], b[1] - a[1]), n = [(b[0] - a[0]) / d * 1.2, (b[1] - a[1]) / d * 1.2]; c.limb(add(q, [-n[0], -n[1]]), add(q, n), r * 0.3 + 1, r * 0.3 + 1, BRASS, { edge: 1.2 }); } }
export function goblin(p0) {
  const p = { ...P0, ...p0 }, c = new Cel(CELL.w, CELL.h, CELL.ox, CELL.oy), hip = p.hip, R = (x, y) => add(hip, rot([x, y], -p.lean)), q = p.t * TAU;
  const leg = (h, f, far) => {
    const k = ik(h, add(f, [0, 20]), 52, 50, 1), A = far ? DARK : SKIN, B = far ? DARK : STEEL;
    c.limb(h, k.mid, 27, 19, A, { edge: 1.6, tone: grime(0.16, 8) }); c.limb(k.mid, k.end, 18, 21, B, { edge: 1.6, tone: grime(0.2, 8) });
    gear(c, k.mid, 20, 12, q, far ? RUST : BRASS, { edge: 1.4, hub: 0.42, hubCol: DARK });
    plate(c, [add(f, [-26, 0]), add(f, [-24, 18]), add(f, [-8, 30]), add(f, [14, 28]), add(f, [40, 12]), add(f, [46, 0])], B); if (!far) { for (const x of [-16, 0, 16]) rv(c, add(f, [x, 9])); for (const x of [30, 38]) c.line(add(f, [x, 0]), add(f, [x - 3, 12]), DARK[0]); }
  };
  const arm = (s, a, far) => { const e = add(s, pol(a[0] - p.lean * 0.4, 74)), h = add(e, pol(a[0] + a[1] - p.lean * 0.4, 70)); return { s, e, h, dir: a[0] + a[1] - p.lean * 0.4, far }; };
  const ground = (A, r) => { if (A.h[1] < r) A.h = [A.h[0], r]; return A; };
  const F = arm(R(38, 104), p.aF, true), N = arm(R(-24, 112), p.aN, false); ground(F, 30); ground(N, 48); if (N.h[1] <= 48.01) N.dir = -10;
  // tay xa: vuốt goblin
  c.limb(F.s, F.e, 22, 16, DARK, { edge: 1.6 }); c.limb(F.e, F.h, 17, 14, SKIN.slice(0, 4), { edge: 1.6, bias: -0.1, tone: grime(0.16, 8) }); c.ball(F.e, 17, 17, RUST, { edge: 1.4 });
  for (let i = 0; i < 4; i++) { const d = F.dir - 36 + i * 24, m = add(F.h, pol(d, 22)); c.limb(F.h, m, 9, 7, SKIN.slice(0, 5), { edge: 1.4, bias: -0.05 }); c.poly([add(m, pol(d + 90, 6)), add(m, pol(d - 16, 26)), add(m, pol(d - 90, 6))], STEEL, { round: 4 }); }
  leg(R(18, 0), p.fF, true);
  // ống khói và bình hơi trên lưng
  pipe(c, R(-54, 92), add(R(-74, 172), [0, 6]), 12, DARK); pipe(c, R(-34, 118), add(R(-42, 196), [0, 4]), 14, RUST); pipe(c, R(-74, 60), R(-104, 118), 10, DARK);
  for (const [x, y, r] of [[-74, 178, 12], [-42, 201, 14]]) c.ball(add(R(x, y), [0, 0]), r, 5, HOT, { bias: p.heat * 0.5 - 0.1, glow: 1 });
  c.ball(R(-50, 70), 50, 58, DARK, { round: 46, edge: 1.8, tone: grime(0.24, 11) }); for (const y of [36, 62, 90]) c.limb(R(-96 + Math.abs(y - 62) * 0.4, y), R(-10, y + 12), 4, 4, BRASS, { edge: 1.2 });
  c.ball(R(-62, 76), 15, 15, BRASS, { edge: 1.4 }); c.ball(R(-62, 76), 10, 10, VERD, { bias: 0.1, glow: 1 }); c.line(R(-62, 76), add(R(-62, 76), pol(100 + p.heat * 120 + S(q) * 8, 9)), INK);
  leg(R(-20, 0), p.fN, false);
  // thân
  plate(c, [R(-44, -14), R(-60, 30), R(-52, 84), R(-26, 128), R(16, 134), R(50, 112), R(62, 70), R(56, 24), R(38, -14)], SKIN, { round: 40, tone: grime(0.2, 10) });
  plate(c, [R(-44, 58), R(-48, 96), R(-22, 130), R(18, 136), R(52, 114), R(62, 74), R(46, 58), R(0, 50)], STEEL, { round: 30 });
  plate(c, [R(-50, -16), R(-54, 8), R(48, 8), R(44, -16)], BRASS, { round: 10 }); for (let x = -42; x < 44; x += 14) rv(c, R(x, -4));
  plate(c, [R(-26, -14), R(22, -14), R(14, -52), R(-4, -60), R(-20, -50)], RUST, { round: 8 }); c.line(R(-3, -16), R(-4, -56), RUST[0]);
  for (const y of [18, 32, 44]) c.line(R(-34, y), R(40, y + 2), SKIN[1]);
  // lõi ngực
  const K = R(24, 88); gear(c, K, 33, 14, q * 0.5, BRASS, { depth: 0.14, edge: 1.4 }); c.ball(K, 24, 24, DARK, { edge: 1.6 });
  c.ball(K, 20, 20, p.heat > 0.6 ? HOT : [...VERD.slice(1), [255, 255, 255]], { round: 20, bias: 0.12 + p.open * 0.25 + S(q) * 0.04, glow: 1, noEdge: true });
  const sh = 20 * (1 - p.open); if (sh > 1) for (const s of [1, -1]) c.shape((x, y) => { const d = rot([x - K[0], y - K[1]], p.lean); return Math.max(Math.hypot(...d) - 21, -(s * d[1] - (20 - sh))); }, [K[0] - 22, K[1] - 22, K[0] + 22, K[1] + 22], STEEL, { round: 8, edge: 1.4, tone: grime(0.2, 5) });
  for (const a of [0, 45, 90, 135, 180, 225, 270, 315]) rv(c, add(K, pol(a + 20, 27)));
  c.limb(R(-30, 122), R(-6, 60), 4, 4, VERD, { edge: 1.2, glow: 1 }); c.limb(R(-6, 60), R(10, 72), 4, 4, VERD, { edge: 1.2, glow: 1 });
  // đầu
  const h = R(48, 134), H = (x, y) => add(h, rot([x, y], p.head - p.lean * 0.25)), ear = p.ears + S(q) * 3;
  plate(c, [H(-16, 10), add(H(-74, 34), [0, ear]), add(H(-98, 18), [0, ear * 1.4]), add(H(-66, 6), [0, ear]), H(-18, -10)], SKIN, { round: 9, bias: -0.12 });
  plate(c, [H(-20, -16 - p.jaw), H(-6, -34 - p.jaw), H(34, -38 - p.jaw * 1.2), H(58, -26 - p.jaw * 1.3), H(56, -12 - p.jaw * 1.3), H(0, -10)], STEEL, { round: 10 });
  c.poly([H(-4, -12), H(52, -14), H(52, -16 - p.jaw * 1.2), H(0, -16 - p.jaw)], HOT.slice(0, 3), { round: 6, noEdge: true, glow: 1 });
  for (let i = 0; i < 6; i++) { c.poly([H(4 + i * 9, -20 - p.jaw * 1.1), H(8 + i * 9, -6 - p.jaw * 1.1), H(12 + i * 9, -20 - p.jaw * 1.1)], BRASS, { round: 3 }); }
  plate(c, [H(-30, -10), H(-32, 18), H(-16, 38), H(12, 42), H(36, 30), H(46, 12), H(56, -4), H(54, -16), H(6, -14)], SKIN, { round: 22 });
  for (let i = 0; i < 6; i++) c.poly([H(8 + i * 8, -12), H(12 + i * 8, -25), H(16 + i * 8, -12)], STEEL, { round: 3, bias: 0.15 });
  plate(c, [H(36, 16), H(52, 16), H(78, 2), H(86, -14), H(70, -8), H(46, -4)], SKIN, { round: 8, bias: 0.06 }); // mũi
  plate(c, [H(-34, 14), H(-20, 42), H(12, 48), H(40, 34), H(44, 20), H(10, 26)], STEEL, { round: 10 }); for (const [x, y] of [[-20, 27], [-2, 34], [18, 34], [34, 27]]) rv(c, H(x, y));
  for (const [x, l] of [[-18, 22], [0, 30], [18, 24]]) { const b = H(x, 42 - Math.abs(x) * 0.15); c.poly([add(b, [-7, -2]), add(b, [x * 0.2, l]), add(b, [8, -2])], BRASS, { round: 4, edge: 1.4 }); }
  c.ball(H(28, 12), 12, 9, DARK, { edge: 1.4 }); if (p.eyeOn) eye(c, H(30, 12), 5, HOT); else c.line(H(22, 12), H(36, 11), BRASS[2]);
  plate(c, [H(-22, 6), add(H(-70, 44), [-8, ear]), add(H(-112, 38), [-6, ear * 1.6]), add(H(-78, 16), [0, ear]), H(-26, -14)], SKIN, { round: 10 }); c.line(H(-28, 2), add(H(-92, 32), [0, ear * 1.4]), SKIN[1]); gear(c, add(H(-74, 14), [0, ear]), 9, 8, q, BRASS, { hole: 0.5 });
  // tay gần: búa bánh răng
  c.limb(N.s, N.e, 26, 19, SKIN, { edge: 1.8, tone: grime(0.18, 9) }); c.limb(N.e, N.h, 20, 26, STEEL, { edge: 1.8, tone: grime(0.2, 9) }); gear(c, N.e, 25, 12, -q, BRASS, { edge: 1.4, hub: 0.44, hubCol: DARK });
  pipe(c, add(N.e, pol(N.dir + 90, 20)), add(N.h, pol(N.dir + 90, 22)), 6, RUST);
  const G = add(N.h, pol(N.dir, 26)); gear(c, G, 46, 12, q + p.aN[0] * 0.05, STEEL, { depth: 0.24, edge: 1.8, tone: grime(0.22, 8) }); c.ball(G, 30, 30, DARK, { edge: 1.6, tone: grime(0.2, 7) }); gear(c, G, 22, 10, -q, BRASS, { edge: 1.4, hub: 0.5, hubCol: p.heat > 0.3 ? HOT : VERD });
  for (let i = 0; i < 8; i++) rv(c, add(G, pol(i * 45 + p.aN[0], 26)));
  plate(c, [add(N.s, [-40, -8]), add(N.s, [-34, 26]), add(N.s, [-4, 40]), add(N.s, [28, 28]), add(N.s, [36, -4]), add(N.s, [8, -18])], STEEL, { round: 20 });
  for (const [x, y] of [[-26, 6], [-14, 24], [6, 29], [22, 16]]) rv(c, add(N.s, [x, y])); c.poly([add(N.s, [-20, 30]), add(N.s, [-24, 62]), add(N.s, [4, 36])], BRASS, { round: 6, edge: 1.4 });
  c.outline(INK); return c;
}
const num = (a, b, t) => Array.isArray(a) ? a.map((v, i) => num(v, b[i], t)) : lerp(a, b, t);
const K = (n, ks) => () => Array.from({ length: n }, (_, i) => { let a = ks[0], b = ks.at(-1); for (let k = 0; k < ks.length - 1; k++) if (i >= ks[k][0] && i <= ks[k + 1][0]) { a = ks[k]; b = ks[k + 1]; break; } const A = { ...P0, ...a[1] }, B = { ...P0, ...b[1] }, u = a === b ? 0 : clamp((i - a[0]) / (b[0] - a[0]), 0, 1), t = u * u * (3 - 2 * u), o = {}; for (const q of Object.keys(P0)) o[q] = num(A[q], B[q], t); o.eyeOn = A.eyeOn; o.t = i / n; return goblin(o); });
const L = (n, f) => () => Array.from({ length: n }, (_, i) => goblin({ t: i / n, ...f(i / n) }));
const UP = { hip: [-10, 112], lean: 2, aN: [110, 30], aF: [60, 40], jaw: 10, head: 10, heat: 0.4, ears: 14 }, DOWN = { hip: [16, 84], lean: 50, aN: [-28, -8], aF: [-70, 30], jaw: 16, head: 10, heat: 0.4, fN: [-60, 0], fF: [60, 0], ears: -16 };
export const CLIPS = {
  idle: { fps: 7, loop: true, make: L(8, (t) => ({ hip: [0, 104 + S(t * TAU) * 2.5], lean: 26 + S(t * TAU) * 1.5, aN: [-70 + S(t * TAU) * 3, 30], aF: [-40 - S(t * TAU) * 3, 40], jaw: 2 + S(t * TAU) * 2 })) },
  walk: { fps: 9, loop: true, make: L(8, (t) => { const f = (o) => [S((t + o) * TAU) * 40, Math.max(0, C((t + o) * TAU)) * 20]; return { fN: f(0), fF: f(0.5), hip: [0, 103 + Math.abs(C(t * TAU)) * 4], lean: 28, aN: [-74 - S(t * TAU) * 14, 30], aF: [-50 + S(t * TAU) * 16, 40] }; }) },
  slam_wind: { fps: 8, loop: false, make: K(6, [[0, {}], [4, UP], [5, { ...UP, lean: -2 }]]) },
  slam: { fps: 14, loop: false, make: K(6, [[0, UP], [2, DOWN], [5, { ...DOWN, hip: [14, 86], open: 0.4 }]]) },
  sweep_wind: { fps: 8, loop: false, make: K(5, [[0, {}], [4, { hip: [-14, 98], lean: 10, aN: [-150, 0], aF: [-10, 50], jaw: 6, heat: 0.3, fN: [-56, 0], fF: [52, 0] }]]) },
  sweep: { fps: 14, loop: false, make: K(6, [[0, { hip: [-14, 98], lean: 10, aN: [-150, 0], aF: [-10, 50], heat: 0.3 }], [3, { hip: [22, 92], lean: 36, aN: [2, 4], aF: [-120, 30], jaw: 12, heat: 0.3, fN: [-60, 0], fF: [64, 0] }], [5, { hip: [14, 96], lean: 30, aN: [24, 30], aF: [-90, 30] }]]) },
  // quỵ gối, chúi ngực xuống thấp để SON đánh tới lõi (lõi ở khoảng 5,7 u trên sàn)
  stunned: { fps: 7, loop: true, make: L(6, (t) => ({ hip: [-6, 60 + S(t * TAU) * 2], lean: 52 + S(t * TAU) * 1.5, head: -34 + S(t * TAU) * 3, jaw: 14 + S(t * TAU) * 2, aN: [-118, 6], aF: [-10, -30], open: 1, eyeOn: 0, ears: 26, heat: 1, fN: [-70, 0], fF: [34, 0] })) },
  roar: { fps: 10, loop: true, make: L(6, (t) => ({ hip: [-6, 108], lean: 2, head: 24, jaw: 24 + S(t * TAU * 2) * 3, aN: [-130, 40], aF: [-20, 50], heat: 1, ears: 16 + S(t * TAU * 3) * 5, open: 0.5 })) },
  hurt: { fps: 12, loop: false, make: K(3, [[0, { hip: [-14, 100], lean: 8, head: 16, jaw: 12, open: 0.6 }], [2, {}]]) },
  death: { fps: 8, loop: false, make: K(10, [[0, { hip: [-10, 106], lean: 0, head: 26, jaw: 24, open: 1, heat: 1 }], [4, { hip: [0, 82], lean: 22, head: 0, jaw: 14, open: 1, aN: [-92, 6], aF: [-80, 10], eyeOn: 0 }], [9, { hip: [-4, 62], lean: 58, head: -22, jaw: 8, open: 1, heat: 0, aN: [-52, -20], aF: [-40, -16], fN: [-60, 0], fF: [48, 0], eyeOn: 0, ears: -30 }]]) },
};
