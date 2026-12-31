// Cửa nguyên tố cao tới trần: mỗi cửa có khúc gốc (chạm đất) và khúc `_up` xếp tiếp lên trên. Hình lặp đúng mỗi 132 điểm ảnh nên các khúc liền nhau, không thấy mối nối.
import { add, pol } from './raster.mjs';
import { STEEL, DARK, BRASS, RUST, VERD, HOT, gear, rivet, grime } from './metal.mjs';
import { R } from './regions.mjs';
const TAU = Math.PI * 2, S = Math.sin;
/** Chiều cao một khúc, cũng là chu kỳ lặp (8,25 đơn vị). */
export const STEP = 132;
const wrap = (y) => ((y % STEP) + STEP) % STEP;
/** Vết bẩn lặp liền mạch theo chiều cao. */
const soot = (a, s) => { const g = grime(a, s); return (x, y) => { const u = wrap(y), k = u / STEP; return g(x, u) * k + g(x, u + STEP) * (1 - k); }; };
const rnd = (i, k) => { const v = S(i * 127.1 + k * 311.7) * 43758.5453; return v - Math.floor(v); };
/** Gọi f(dy) cho mọi bản lặp chạm vào khúc, luôn từ dưới lên để thứ tự chồng giống nhau ở hai đầu. */
const rep = (f, p = STEP) => { for (let d = -p * Math.ceil(80 / p); d < STEP + 80; d += p) f(d); };
const wall = (c, w, k, o) => c.shape((x, y) => Math.abs(x) - w(x, y), [-40, -20, 40, STEP + 20], k, o);

function thorn(c) {
  const V = [[-21, 0, 1, 0], [19, 2.4, 1, 0], [0, 1.2, 2, 1], [-9, 4, 1, 1], [11, 5.2, 1, 0]], N = 16;
  wall(c, (x, y) => 20 + 4 * S(y / 66 * TAU), [R.bark[0], R.bark[1]], { round: 14, tone: soot(0.3, 6) });
  for (const [x, a, n, b] of V) {
    const at = (y) => [x + S(y / STEP * TAU * n + a) * 9, y], r = b ? 4.6 : 6.4;
    c.shape((X, Y) => { const s = 9 / STEP * TAU * n * Math.cos(Y / STEP * TAU * n + a); return Math.abs(X - at(Y)[0]) / Math.hypot(1, s) - r; }, [x - 18, -20, x + 18, STEP + 20], b ? R.bark : R.leaf.slice(0, 5), { round: r, tone: soot(0.18, 5) });
    rep((d) => { for (let i = 0; i < N; i += 2) { const q = at(d + i * STEP / N), s = i % 4 ? 1 : -1; c.poly([add(q, [s * 3, -4]), add(q, [s * 15, 4]), add(q, [s * 3, 4])], STEEL, { round: 2, bias: 0.1 }); } });
  }
  rep((d) => { for (const [x, y] of [[-16, 22], [17, 52], [-10, 86], [19, 116]]) { for (const an of [200, 335]) c.poly([[x, d + y], add([x, d + y], pol(an + 24, 8)), add([x, d + y], pol(an, 14)), add([x, d + y], pol(an - 24, 8))], R.leaf, { round: 3 }); for (let i = 0; i < 5; i++) c.ball(add([x, d + y], pol(i * 72 + 18, 5)), 3.6, 3.6, R.rose); c.ball([x, d + y], 2.4, 2.4, HOT, { glow: 1 }); } });
}
function boulder(c) {
  wall(c, (x, y) => 27 + 3 * S(y / 66 * TAU + 1), R.rock.slice(0, 2), { round: 10 });
  const L = [[-16, 8, 17, 15], [15, 14, 18, 17], [-3, 36, 15, 13], [-21, 46, 14, 16], [20, 49, 15, 16], [2, 66, 17, 14], [-18, 80, 17, 16], [18, 88, 17, 18], [-4, 104, 15, 13], [-22, 114, 13, 14], [20, 121, 14, 13]];
  rep((d) => L.forEach(([x, y, rx, ry], i) => { const p = Array.from({ length: 8 }, (_, j) => { const a = (j + rnd(i, j) * 0.5) / 8 * TAU, m = 0.88 + rnd(i, j + 9) * 0.26; return [x + Math.cos(a) * rx * m, d + y + S(a) * ry * m]; }); c.poly(p, R.rock, { round: 8, bias: (rnd(i, 30) - 0.5) * 0.14, tone: soot(0.26, 6) }); }));
  const Z = [[2, 0], [-6, 20], [5, 34], [-4, 52], [8, 70], [-2, 88], [6, 110], [2, STEP]];
  rep((d) => { for (let i = 0; i + 1 < Z.length; i++) c.limb([Z[i][0], d + Z[i][1]], [Z[i + 1][0], d + Z[i + 1][1]], 1.7, 1.7, R.amber, { glow: 1, noEdge: true }); for (const [a, b] of [[[5, 34], [22, 40]], [[8, 70], [-14, 76]], [[-2, 88], [-20, 98]]]) c.limb([a[0], d + a[1]], [b[0], d + b[1]], 1.5, 0.8, R.amber, { glow: 1, noEdge: true }); });
  rep((d) => { for (const [x, y] of [[-24, 26], [25, 32], [-26, 62], [24, 70], [-25, 96], [27, 106]]) for (let i = 0; i < 3; i++) { const b = [x + i * 3 - 3, d + y], an = 60 + i * 32; c.poly([b, add(b, pol(an + 26, 5)), add(b, pol(an, 10)), add(b, pol(an - 26, 5))], R.leaf, { round: 2 }); } });
}
function tide(c, t) {
  const lane = (x, y) => S(x * 0.62 + S(y / STEP * TAU) * 0.7) * 0.17 + S(x * 0.27 + 1) * 0.1 + S((y / 66 + t) * TAU + x * 0.3) * 0.05;
  wall(c, (x, y) => 29 + 1.4 * S((y / 66 + t) * TAU + (x > 0 ? 2 : 0)), R.sea, { round: 13, glow: 1, tone: lane });
  rep((d) => { for (let i = 0; i < 13; i++) { const x = -25 + i * 4.2, y = d - t * STEP + rnd(i, 2) * STEP, l = 14 + rnd(i, 5) * 26; c.limb([x, y], [x, y - l], 1.6, 0.6, i % 3 ? R.foam.slice(1) : R.sea.slice(2), { noEdge: true, glow: 1 }); } });
  for (const s of [-1, 1]) rep((d) => { for (let i = 0; i < 4; i++) c.ball([s * (29 + rnd(i, s + 3) * 3), d - t * STEP + i * 33 + rnd(i, 8) * 12], 2.6 + rnd(i, 4) * 1.6, 4.5, R.foam, { noEdge: true, glow: 1 }); });
}
const tongue = (c, x, y, w, h, lean, k, o) => c.poly([[x - w * 0.5, y - w * 0.5], [x - w, y + h * 0.22], [x - w * 0.62 + lean * 0.3, y + h * 0.56], [x + lean, y + h], [x + w * 0.7 + lean * 0.3, y + h * 0.5], [x + w, y + h * 0.18], [x + w * 0.5, y - w * 0.5]], k, { round: w, noEdge: true, glow: 1, ...o });
function fire(c, t) {
  const M = R.magma, P = 66;
  wall(c, (x, y) => 25 + 3 * S((y / 66 - t) * TAU + (x > 0 ? 2 : 0)) + 2 * S((y / 44 - t * 2) * TAU + (x > 0 ? 0 : 1)), M.slice(0, 3), { round: 12, glow: 1, bias: 0.1 });
  const up = t * P;
  rep((d) => { for (const [x, y, w, h, l] of [[-24, 4, 9, 44, -9], [24, 36, 9, 46, 9], [-13, 40, 10, 48, -2], [13, 10, 10, 50, 3]]) tongue(c, x, d + y + up, w, h, l, M.slice(0, 4)); }, P);
  rep((d) => { for (const [x, y, w, h, l] of [[-17, 14, 7, 38, -3], [16, 46, 7, 38, 4], [0, 30, 9, 44, S(t * TAU) * 3]]) tongue(c, x, d + y + up, w, h, l, M.slice(1), { bias: 0.06 }); }, P);
  rep((d) => { for (const [x, y, w, h, l] of [[-7, 56, 5.5, 30, 2], [7, 20, 5.5, 30, -2]]) tongue(c, x, d + y + up, w, h, l, M.slice(2), { bias: 0.18 }); }, P);
}
function steel(c) {
  wall(c, () => 32, STEEL, { round: 9, tone: soot(0.24, 8) });
  rep((d) => { for (const y of [4, 48, 92]) { c.poly([[-33, d + y], [-33, d + y + 8], [33, d + y + 8], [33, d + y]], RUST, { round: 3, tone: soot(0.2, 4) }); for (const x of [-26, -12, 12, 26]) rivet(c, [x, d + y + 4], BRASS); } });
  c.line([0, -8], [0, STEP + 8], DARK[0]);
}
function chain(c) {
  for (let x = -28; x <= 28; x += 14) c.limb([x, -20], [x, STEP + 20], 2.6, 2.6, DARK, { tone: soot(0.2, 4) });
  rep((d) => { for (const y of [14, 58, 102]) c.poly([[-32, d + y], [-32, d + y + 6], [32, d + y + 6], [32, d + y]], STEEL, { round: 3 }); });
}

export function gateProps(def, cell) {
  const G = cell(80, STEP + 4, 40, STEP);
  const two = (n, frames, fps, body, foot) => { def(n, G, frames, fps, (c, t) => { body(c, t); foot(c, t); }); def(n + '_up', G, frames, fps, body); };
  two('gate_thorn', 1, 1, thorn, (c) => { for (const [x, h] of [[-28, 14], [-12, 20], [8, 17], [27, 13]]) c.poly([[x - 9, -4], [x - 4, h], [x + 4, h - 3], [x + 9, -4]], R.bark, { round: 5, tone: grime(0.2, 5) }); });
  two('gate_boulder', 1, 1, boulder, (c) => { for (const [x, w, h] of [[-26, 11, 13], [26, 11, 12], [-6, 13, 9], [12, 9, 8]]) c.poly([[x - w, -4], [x - w * 0.7, h * 0.8], [x, h], [x + w * 0.8, h * 0.7], [x + w, -4]], R.rock, { round: 6, bias: 0.06, tone: grime(0.24, 5) }); });
  two('gate_tide', 6, 10, tide, (c, t) => { for (const [k, n, r, y0] of [[R.foam, 9, 7, 5], [R.foam.slice(1), 7, 5, 3]]) for (let i = 0; i < n; i++) c.ball([-34 + i * 68 / (n - 1), y0 + S(t * TAU + i * 1.7) * 3], r + 1, r, k, { noEdge: true, glow: 1 }); });
  two('gate_flame', 6, 11, fire, (c, t) => { for (let i = 0; i < 6; i++) tongue(c, -30 + i * 12, 2, 7, 26 + 8 * S(t * TAU + i * 2.1), (i - 2.5) * 1.6, R.magma.slice(i % 2 ? 1 : 2)); for (let i = 0; i < 7; i++) c.poly([[-37 + i * 11, -4], [-35 + i * 11, 5 + i % 3 * 2], [-28 + i * 11, 6 + i % 2 * 2], [-25 + i * 11, -4]], R.ash, { round: 4, tone: grime(0.2, 5) }); });
  two('gate_steel', 1, 1, steel, (c) => { gear(c, [0, 70], 20, 10, 0.3, BRASS, { hub: 0.5, hubCol: DARK }); c.ball([0, 70], 6, 6, HOT, { bias: -0.2, glow: 1 }); });
  two('gate_chain', 1, 1, chain, (c) => { for (const s of [1, -1]) for (let i = 0; i < 9; i++) c.ball([s * (-28 + i * 7), 30 + i * 9], 5, i % 2 ? 2.4 : 4, STEEL, { bias: 0.06 }); c.ball([0, 66], 12, 12, STEEL, { bias: 0.1 }); c.ball([0, 66], 6, 6, VERD, { glow: 1 }); });
}
