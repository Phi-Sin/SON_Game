// Vũ khí của SON, tách rời thân: nằm ngang, mũi hướng phải, gốc (0,0) = chỗ nắm tay. Mỗi sheet 7 khung = 7 bậc.
//   weapon_<id>        thân vũ khí, chất liệu và hoa văn theo vùng của bậc
//   weapon_<id>_el     phần nguyên tố (trắng, nhuộm màu lúc chạy, vẽ kiểu cộng)
//   weapon_<id>_myth   bậc 7: mảnh lưỡi và vòng sáng bay quanh, 8 khung lặp
import { Cel, ramp, add, pol, lerp } from '../lib/raster.mjs';
import { STEEL, DARK, BRASS, RUST, INK, grime } from '../lib/metal.mjs';
const TAU = Math.PI * 2, S = Math.sin, C = Math.cos;
const IDS = ['kiem', 'khien', 'giao', 'gang', 'con', 'daogam', 'dao', 'songkiem', 'cung', 'no', 'sung', 'phao'];
const Q = { w: 128, h: 72, ox: 44, oy: 36 };
const P = {};

const WOOD = ramp(0x241812, 0x4a3222, 0x7a5636, 0xa8804e, 0xd8b47c), CLOTH = ramp(0x3a1420, 0x6a2030, 0x9c3440, 0xd86a5c), JADE = ramp(0x123428, 0x22604a, 0x3c9670, 0x7cd0a0, 0xd8ffe4),
  STONE = ramp(0x2c2440, 0x54457a, 0x8468b0, 0xb89ae0, 0xf0e0ff), AMBER = ramp(0x5a2c0c, 0x9c5614, 0xe09428, 0xffcc5c, 0xfff4c0), SEA = ramp(0x1c3a5c, 0x347098, 0x6cb4cc, 0xb8e8ec, 0xffffff),
  GOLD = ramp(0x5c3a10, 0xa06a1c, 0xe0a838, 0xffdc78, 0xfffad0), OBS = ramp(0x14080e, 0x34121c, 0x64202a, 0xa83830, 0xf08050), LAVA = ramp(0x7a1c10, 0xc83c18, 0xf88028, 0xffc850, 0xfff6c0),
  PEARL = ramp(0x5c5880, 0x9a94c0, 0xd0cce8, 0xf4f0fc, 0xffffff), IVORY = ramp(0x6a5478, 0xa890b4, 0xdcc8dc, 0xf8ecf0, 0xffffff), WHITE = ramp(0x707070, 0xa8a8a8, 0xdcdcdc, 0xffffff);
// bậc:   1 tàn tích     2 Kim: bạc rèn  3 Mộc: ngọc rễ   4 Thổ: tinh thạch  5 Thủy: ngọc trai  6 Hỏa: hắc diện   7 Tâm Địa Cầu
const METAL = [RUST, STEEL, JADE, STONE, SEA, OBS, IVORY], TRIM = [DARK, BRASS, WOOD, AMBER, GOLD, LAVA, GOLD], GRIP = [WOOD, CLOTH, WOOD, DARK, PEARL, DARK, PEARL];

/** Nửa bề rộng lưỡi tại u = 0..1: mỗi bậc một dáng. side = +1 lưng, -1 lưỡi. */
function width(t, u, side, w) {
  const tip = u > 0.8 ? 1 - (u - 0.8) / 0.2 : 1;
  switch (t) {
    case 0: return w * 0.85 * tip * (side < 0 && ((u > 0.3 && u < 0.38) || (u > 0.62 && u < 0.68)) ? 0.45 : 1);       // sứt mẻ
    case 1: return w * tip;
    case 2: return w * (0.72 + 0.5 * S(u * Math.PI)) * Math.min(1, tip * 1.15);                                          // hình lá
    case 3: return w * (u < 0.7 ? 0.95 + u * 0.45 : 1.27 * (1 - (u - 0.7) / 0.3));                                       // tinh thể vát
    case 4: return w * (0.95 + 0.24 * S(u * 9 + (side > 0 ? 0 : 1.6))) * tip;                                             // sóng nước
    case 5: return w * (1 + 0.42 * Math.abs(S(u * 11 + (side > 0 ? 0 : 0.8))) * (1 - u * 0.3)) * tip;                      // ngọn lửa
    default: return w * (0.9 + 0.42 * S(u * Math.PI * 0.95)) * Math.min(1, tip * 1.1);
  }
}
/** Lưỡi: từ x0 dài L, cong bend px ở mũi; one = lưỡi một bên (đao). */
function blade(c, t, x0, L, w, o = {}) {
  const n = 18, y0 = o.y || 0, bend = o.bend || 0, mid = (u) => y0 + bend * u * u, up = [], dn = [];
  for (let i = 0; i <= n; i++) { const u = i / n; up.push([x0 + L * u, mid(u) + width(t, u, 1, w) * (o.one ? 0.55 : 1)]); dn.unshift([x0 + L * u, mid(u) - width(t, u, -1, w) * (o.one ? 1.35 + u * 0.5 : 1)]); }
  if (t === 6) return myth(c, x0, L, w, mid, o);
  if (o.el) {
    // gân sáng giữa lưỡi, khắc ấn từ bậc 3, mép sáng từ bậc 5
    c.limb([x0 + 1, y0], [x0 + L * 0.82, mid(0.82)], 0.35 + t * 0.1, 0.3, WHITE, { noEdge: true, bias: 0.3 });
    if (t >= 2) for (let i = 1; i <= Math.min(5, t); i++) { const u = i / (Math.min(5, t) + 1) * 0.8; c.ball([x0 + L * u, mid(u)], 1.1, w * 0.42, WHITE, { noEdge: true, bias: 0.25 }); }
    if (t >= 4) for (let i = 1; i < n; i++) c.line(dn[i - 1], dn[i], [255, 255, 255]);
    if (t >= 5) for (let i = 1; i < n; i++) c.line(up[i - 1], up[i], [220, 220, 220]);
    return;
  }
  const id = c.poly([...up, ...dn], METAL[t], { round: Math.max(2, w), bias: 0.08, tone: t === 0 ? grime(0.3, 3) : undefined });
  for (let i = 0; i < n * 0.82; i++) { const u = i / n, v = (i + 1) / n; c.line([x0 + L * u, mid(u)], [x0 + L * v, mid(v)], METAL[t][t === 6 ? 1 : 0], id); }
  if (t === 6) c.poly([[x0, y0 - 0.7], [x0 + L * 0.7, mid(0.7) - 0.5], [x0 + L * 0.78, mid(0.78)], [x0 + L * 0.7, mid(0.7) + 0.5], [x0, y0 + 0.7]], GOLD, { round: 1, bias: 0.2, noEdge: true });
}
/** Lưỡi bậc 7: hai phiến ngà viền vàng ôm một lõi ánh sáng, mũi tách rời và các mảnh vỡ bay sát lưỡi. */
function myth(c, x0, L, w, mid, o) {
  const p = (u, k) => [x0 + L * u, mid(u) + k * w], one = o.one ? 1.35 : 1;
  if (o.el) {
    c.poly([p(0, -0.3), p(0, 0.3), p(0.66, 0.34), p(0.8, 0), p(0.66, -0.34)], WHITE, { round: 1.2, noEdge: true, bias: 0.3 });
    for (const [a, b] of [[p(0.7, 0.9), p(1.06, 0)], [p(0.7, -0.9 * one), p(1.06, 0)], [p(0.1, 1.2), p(0.6, 1.3)], [p(0.1, -1.2 * one), p(0.6, -1.3 * one)]]) c.line(a, b, [235, 235, 235]);
    return;
  }
  for (const k of [1, -one]) {
    c.poly([p(0, 0.34 * k), p(0, 0.95 * k), p(0.12, 1.25 * k), p(0.4, 0.95 * k), p(0.62, 1.42 * k), p(0.7, 0.42 * k)], IVORY, { round: 2.2, bias: 0.05 });
    c.poly([p(0.02, 0.3 * k), p(0.02, 0.52 * k), p(0.68, 0.62 * k), p(0.7, 0.38 * k)], GOLD, { round: 1, bias: 0.12 });
    c.poly([p(0.3, 1.5 * k), p(0.42, 2.05 * k), p(0.52, 1.75 * k), p(0.4, 1.35 * k)], GOLD, { round: 1.2, bias: 0.1 });
  }
  c.poly([p(0.76, 0), p(0.8, 1.15), p(1.08, 0), p(0.8, -1.15 * one)], IVORY, { round: 2, bias: 0.1 });
  c.poly([p(0.8, 0), p(0.84, 0.4), p(1, 0), p(0.84, -0.4)], GOLD, { round: 1, bias: 0.15 });
}
/** Hoa văn chỗ nối, dày thêm theo bậc: thanh chắn → cánh hoa → lá cuộn → tinh thể → vây → sừng lửa → cánh thần. */
function crest(c, t, x, s = 1, el = false) {
  for (const k of [1, -1]) {
    const p = (a, b) => [x + a * s, k * b * s];
    if (el) { if (t >= 5) c.poly([p(-3, 9), p(-1, 6), p(-6, 5)], WHITE, { round: 1.5, noEdge: true, bias: 0.15 }); continue; }
    if (t === 0) c.limb([x, 0], p(0, 4), 1.2, 1, DARK);
    if (t === 1) c.poly([p(1, 0), p(3, 3), p(1, 6.5), p(-1.4, 3.4), p(-1.6, 0)], BRASS, { round: 2 });
    if (t === 2) { c.poly([p(1, 0), p(4, 4), p(0, 7.5), p(-2, 3.4), p(-2, 0)], WOOD, { round: 2 }); c.poly([p(0, 5), p(-4, 9), p(-6, 6), p(-3, 4)], JADE, { round: 2 }); }
    if (t === 3) { c.poly([p(2, 0), p(4, 6), p(0, 9), p(-3, 5), p(-2, 0)], STONE, { round: 2.4 }); c.poly([p(1, 5), p(3, 9), p(0, 12), p(-1.6, 8)], AMBER, { round: 2, glow: 1 }); }
    if (t === 4) { c.poly([p(2, 0), p(5, 4), p(2, 8), p(-6, 12), p(-3, 6), p(-3, 0)], SEA, { round: 2.6 }); c.poly([p(0, 3), p(-4, 6), p(-9, 7), p(-5, 3)], GOLD, { round: 2 }); }
    if (t === 5) { c.poly([p(2, 0), p(4, 5), p(9, 10), p(1, 10), p(-4, 6), p(-3, 0)], OBS, { round: 2.6 }); c.poly([p(0, 4), p(1, 8), p(-7, 13), p(-3, 7), p(-4, 3)], LAVA, { round: 2, glow: 1 }); }
    if (t === 6) { for (let i = 0; i < 4; i++) c.poly([p(2 - i, 1 + i), p(1 - i * 4.2, 17 - i * 3), p(-3 - i * 4, 11 - i * 2.4), p(-2 - i, 0.5)], i % 2 ? GOLD : IVORY, { round: 2, bias: 0.06 }); c.poly([p(2, 0), p(4, 4), p(0, 6), p(-3, 0)], GOLD, { round: 2 }); }
  }
  gem(c, t, [x, 0], 1.5 * s + t * 0.22, el);
}
const gem = (c, t, p, r, el) => { if (el) c.ball(p, r, r, WHITE, { noEdge: true, bias: 0.3 }); else if (t > 0) c.ball(p, r + 0.8, r + 0.8, TRIM[t], { round: 1.4 }); };
const grip = (c, t, a, b, r = 1.4) => { c.limb(a, b, r, r, GRIP[t]); const n = 4; for (let i = 1; i < n; i++) { const x = lerp(a[0], b[0], i / n), y = lerp(a[1], b[1], i / n); c.line([x - 0.6, y - r], [x + 0.6, y + r], GRIP[t][0]); } c.ball(a, r + 0.5 + t * 0.12, r + 0.5 + t * 0.12, TRIM[t]); };
const band = (c, x, y, r, w, k, o) => c.poly([[x, y - r], [x, y + r], [x + w, y + r], [x + w, y - r]], k, { round: r, ...o });
const g = (t, a, b) => lerp(a, b, t / 6);

const W = {
  kiem: (c, t, el) => { if (!el) grip(c, t, [-6, 0], [3, 0]); blade(c, t, 4, g(t, 21, 34), g(t, 2, 3), { el }); crest(c, t, 4, g(t, 0.7, 0.9), el); },
  dao: (c, t, el) => { if (!el) grip(c, t, [-9, 0], [4, 0], 1.6); blade(c, t, 5, g(t, 25, 38), g(t, 3, 4), { el, bend: 7, one: true }); crest(c, t, 5, g(t, 0.6, 0.85), el); if (!el) c.limb([-9, 0], [-13, -5 - t * 0.6], 0.9, 0.5, CLOTH); },
  daogam: (c, t, el) => { if (!el) grip(c, t, [-4, 0], [2, 0], 1.3); blade(c, t, 3, g(t, 12, 19), g(t, 1.8, 2.6), { el, bend: 1.5 }); crest(c, t, 3, g(t, 0.5, 0.65), el); },
  songkiem: (c, t, el) => { if (!el) grip(c, t, [-4, 0], [3, 0], 1.3); blade(c, t, 4, g(t, 15, 24), g(t, 1.7, 2.4), { el, bend: 4 }); crest(c, t, 4, g(t, 0.5, 0.65), el); },
  giao: (c, t, el) => { if (!el) { c.limb([-30, 0], [26, 0], 1.3, 1.3, t === 1 ? DARK : GRIP[t]); for (const x of [-28, -12, 12]) band(c, x, 0, 2, 2.6, TRIM[t]); c.poly([[-30, 1.6], [-35 - t, 0], [-30, -1.6]], METAL[t], { round: 1.5 }); if (t < 4) c.poly([[24, 0], [20, -6], [18, -5], [21, 0]], CLOTH, { round: 1.5 }); } blade(c, t, 27, g(t, 11, 20), g(t, 2.4, 3.8), { el }); crest(c, t, 27, g(t, 0.55, 0.8), el); },
  gang: (c, t, el) => {
    const r = g(t, 4.6, 6.4);
    if (!el) { c.limb([-7 - t * 0.5, 0], [-1, 0], r * 0.72, r * 0.9, METAL[t], { tone: t === 0 ? grime(0.3, 3) : undefined }); band(c, -9 - t * 0.5, 0, r * 0.9, 2, TRIM[t]); band(c, -4, 0, r * 0.95, 1.8, TRIM[t]); c.ball([2.4, 0], r, r * 0.92, METAL[t], { bias: 0.06 }); for (let i = 0; i < 4; i++) c.ball([r * 0.95 + 1.2, r * 0.66 - i * r * 0.44], 1.5 + t * 0.08, 1.4, TRIM[t]); if (t >= 2) for (let i = 0; i < 3; i++) c.poly([[r + 1.6, 3.4 - i * 3.2], [r + 5 + t * 0.9, 2.4 - i * 2.6], [r + 1.6, 1 - i * 3.2]], t === 5 ? LAVA : METAL[t], { round: 1.4, bias: 0.12 }); }
    crest(c, t, -5, g(t, 0.5, 0.75), el); if (el) c.ball([2.4, 0], r * 0.45, r * 0.45, WHITE, { noEdge: true, bias: 0.25 });
  },
  con: (c, t, el) => { // nửa côn: đầu xích ở gốc, thân vung ra xa
    const L = g(t, 15, 21), r = g(t, 1.8, 2.6);
    if (!el) { c.limb([2, 0], [L, 0], r * 0.85, r, t === 1 ? STEEL : GRIP[t]); for (const u of [0.1, 0.46, 0.84]) band(c, L * u, 0, r + 0.6, 1.8, TRIM[t]); c.ball([L + 1, 0], r + 0.4, r + 0.4, METAL[t]); if (t >= 3) for (const k of [1, -1]) c.poly([[L - 1, k * r], [L + 2, k * (r + 2 + t * 0.5)], [L + 3, k * r]], METAL[t], { round: 1.5 }); }
    if (el) { c.ball([L + 1, 0], r * 0.6, r * 0.6, WHITE, { noEdge: true, bias: 0.3 }); c.limb([L * 0.2, 0], [L * 0.45, 0], 0.5, 0.5, WHITE, { noEdge: true }); } if (t >= 5) crest(c, t, L * 0.94, 0.45, el);
  },
  khien: (c, t, el) => { // nhìn nghiêng ba phần tư, mặt khiên quay sang phải
    const h = g(t, 13, 18), w = g(t, 6.5, 9), face = [[w * 0.2, h], [w, h * 0.62], [w * 1.2, 0], [w * 0.8, -h * 0.62], [0, -h * 1.12], [-w * 0.7, -h * 0.55], [-w * 0.8, h * 0.1], [-w * 0.6, h * 0.8]];
    if (!el) {
      if (t === 5 || t === 6) for (const [x, y, a] of [[0, h * 0.8, 100], [w * 0.8, h * 0.6, 60], [-w * 0.6, h * 0.6, 140], [0, -h, -90]]) c.poly([add([x, y], pol(a + 90, 2.6)), add([x, y], pol(a, 7 + t * 0.6)), add([x, y], pol(a - 90, 2.6))], t === 5 ? LAVA : GOLD, { round: 2, glow: t === 5 ? 1 : 0 });
      c.poly(face, TRIM[t], { round: 3 }); c.poly(face.map(([x, y]) => [x * 0.78 + 0.3, y * 0.84]), METAL[t], { round: 6, bias: 0.05, tone: t === 0 ? grime(0.32, 4) : undefined });
      for (let i = 0; i < 5 && t >= 1; i++) c.poly([[1, 0], add([1, 0], pol(90 + i * 72 + 18, h * 0.42)), add([1, 0], pol(90 + i * 72, h * 0.62)), add([1, 0], pol(90 + i * 72 - 18, h * 0.42))], TRIM[t], { round: 2, bias: -0.04 });
      c.ball([1, 0], 3 + t * 0.2, 3.2 + t * 0.2, METAL[t], { bias: 0.1 });
    } else { c.ball([1, 0], 2, 2.2, WHITE, { noEdge: true, bias: 0.3 }); if (t >= 2) for (let i = 0; i < 5; i++) c.line([1, 0], add([1, 0], pol(90 + i * 72, h * 0.56)), [255, 255, 255]); if (t >= 4) face.forEach((p, i) => c.line(p.map((v) => v * 0.92), face[(i + 1) % face.length].map((v) => v * 0.92), [230, 230, 230])); }
  },
  cung: (c, t, el) => { // cánh cung dọc, bắn sang phải; dây vẽ lúc chạy
    const h = g(t, 19, 27), b = g(t, 7, 10);
    for (const k of [1, -1]) {
      const pt = (u) => [3 + S(u * Math.PI * 0.62) * b * 0.9 - u * b * 1.25, k * h * u], n = 8;
      for (let i = 0; i < n; i++) { const a = pt(i / n), d = pt((i + 1) / n), r = 2 + t * 0.12 - i * 0.14; if (!el) c.limb(a, d, r, r - 0.12, i % 3 === 2 ? TRIM[t] : METAL[t]); else if (i % 2 || t >= 4) c.limb(a, d, 0.45, 0.4, WHITE, { noEdge: true, bias: 0.25 }); }
      const e = pt(1); if (!el && t >= 2) c.poly([e, add(e, [5 + t, k * (2 + t * 0.6)]), add(e, [-1, k * (4 + t)]), add(e, [-2, 0])], t === 5 ? LAVA : t === 6 ? GOLD : METAL[t], { round: 2, bias: 0.08 });
      if (!el && t >= 4) { const m = pt(0.5); c.poly([add(m, [1, -k * 2]), add(m, [6 + t * 0.6, k * 2]), add(m, [1, k * 3])], TRIM[t], { round: 1.6 }); }
    }
    if (!el) c.limb([3, -3.4], [3, 3.4], 2, 2, GRIP[t]); gem(c, t, [4.6, 0], 1.3 + t * 0.2, el);
  },
  no: (c, t, el) => {
    const L = g(t, 18, 25), h = g(t, 9, 14);
    if (!el) { c.poly([[-13, -5], [-13, 0], [-4, 2], [L, 1.8], [L, -1.6], [0, -2], [-6, -5.4]], GRIP[t], { round: 2.4 }); c.limb([-1, -2], [-3, -6.4], 1.3, 1.1, GRIP[t]); c.limb([2, 2.4], [L, 2.2], 1, 1, TRIM[t]); }
    for (const k of [1, -1]) { const a = [L - 3, 1], m = [L - 1, 1 + k * h * 0.55], e = [L - 8, 1 + k * h]; if (!el) { c.limb(a, m, 2, 1.7, METAL[t]); c.limb(m, e, 1.7, 0.9, METAL[t]); if (t >= 3) c.poly([m, add(m, [6 + t * 0.4, k * 2]), add(m, [0, k * 3.4])], TRIM[t], { round: 1.6 }); if (t < 6) c.line(e, [2, 2.6], [225, 220, 205]); } else { c.limb(a, m, 0.5, 0.4, WHITE, { noEdge: true }); if (t >= 3) c.limb(m, e, 0.4, 0.3, WHITE, { noEdge: true }); if (t === 6) c.line(e, [2, 2.6], [255, 255, 255]); } }
    if (t >= 5) crest(c, t, L - 2, 0.5, el); gem(c, t, [4, 0], 1.2 + t * 0.15, el);
  },
  sung: (c, t, el) => {
    const L = g(t, 15, 23);
    if (!el) { c.poly([[-2, 1], [-6, -7], [-2.4, -8], [2, -1.6]], GRIP[t], { round: 2 }); c.limb([0, 1.6], [L, 1.8], 2.3, 2 + t * 0.06, METAL[t], { tone: t === 0 ? grime(0.3, 3) : undefined }); if (t >= 3) c.limb([4, -1.6], [L - 3, -1.4], 1.1, 1, TRIM[t]); c.ball([4, 1], 3.4 + t * 0.12, 3.4 + t * 0.12, TRIM[t]); band(c, L - 1, 1.8, 2.9 + t * 0.12, 2.6, TRIM[t]); c.limb([-1.4, 3], [-3.4, 5.6], 1, 0.7, METAL[t]); if (t >= 4) for (const k of [0, 1]) c.poly([[L - 5 - k * 5, 3.6], [L - 9 - k * 5, 8 + t * 0.4 - k * 2], [L - 9 - k * 4, 3.4]], t === 5 ? LAVA : t === 6 ? GOLD : METAL[t], { round: 1.5 }); }
    else { c.ball([4, 1], 1.6, 1.6, WHITE, { noEdge: true, bias: 0.3 }); if (t >= 2) c.limb([8, 1.8], [L - 2, 1.8], 0.5, 0.5, WHITE, { noEdge: true, bias: 0.2 }); }
  },
  phao: (c, t, el) => { // vác vai: nòng to, miệng loe
    const L = g(t, 25, 33), r = g(t, 5, 7);
    if (!el) { c.ball([-12, 2], r * 0.8, r * 0.8, TRIM[t]); band(c, -13, 2, r * 0.94, L + 9, METAL[t], { tone: t === 0 ? grime(0.32, 4) : undefined }); for (const x of [-13, 3, L - 11]) band(c, x, 2, r + 0.9, 2.6, TRIM[t]); c.poly([[L - 5, 2 + r], [L + 1, 4 + r + t * 0.3], [L + 1, -r - t * 0.3], [L - 5, 2 - r]], TRIM[t], { round: 3 }); c.ball([L + 0.6, 2], 1.6, r * 0.82, DARK); c.limb([1, 2 - r], [-1, -r - 3.4], 1.6, 1.4, GRIP[t]); if (t >= 3) for (const x of [-7, 6]) c.poly([[x, 2 + r], [x - 4, 6 + r + t * 0.7], [x + 4, 2 + r]], t === 5 ? LAVA : METAL[t], { round: 2 }); }
    else { c.ball([L + 0.6, 2], 1, r * 0.6, WHITE, { noEdge: true, bias: 0.2 }); if (t >= 1) for (let i = 0; i < Math.min(4, t); i++) c.ball([-5 + i * 5.4, 2], 1.1, 1.5, WHITE, { noEdge: true, bias: 0.2 }); if (t >= 4) c.limb([-10, 2 + r * 0.6], [L - 8, 2 + r * 0.6], 0.5, 0.5, WHITE, { noEdge: true }); }
  },
};
// tâm và cỡ quầng thần thoại của từng món
const HALO = { kiem: [20, 0, 15], dao: [24, 2, 17], daogam: [12, 0, 10], songkiem: [16, 1, 12], giao: [36, 0, 14], gang: [1, 0, 12], con: [20, 0, 10], khien: [1, 0, 22], cung: [2, 0, 26], no: [18, 1, 15], sung: [14, 2, 12], phao: [24, 2, 16] };
for (const id of IDS) {
  const strip = (el) => () => Array.from({ length: 7 }, (_, t) => { const c = new Cel(Q.w, Q.h, Q.ox, Q.oy); W[id](c, t, el); if (!el) c.outline(INK); return c; });
  P[id] = { cell: Q, fps: 1, loop: false, make: strip(false) };
  P[id + '_el'] = { cell: Q, fps: 1, loop: false, make: strip(true) };
  P[id + '_myth'] = { cell: Q, fps: 12, loop: true, make: () => Array.from({ length: 8 }, (_, f) => {
    const c = new Cel(Q.w, Q.h, Q.ox, Q.oy), [x, y, r] = HALO[id], q = f / 8;
    // vòng tinh tú nghiêng: 10 hạt chạy quanh, hạt gần to hơn
    for (let i = 0; i < 10; i++) { const a = (i / 10 + q / 10) * TAU, z = S(a); c.ball([x + C(a) * r, y + z * r * 0.42], 0.6 + (1 - z) * 0.45, 0.6 + (1 - z) * 0.45, WHITE, { noEdge: true, bias: 0.25 - z * 0.15 }); }
    // năm cánh hoa bay chậm ngược chiều, đập nhẹ
    for (let i = 0; i < 5; i++) { const a = (i / 5 - q / 5) * TAU, m = [x + C(a) * r * 1.22, y + S(a) * r * 0.66 + S(q * TAU + i) * 0.8], d = a * 180 / Math.PI + 90; c.poly([add(m, pol(d, 3)), add(m, pol(d + 90, 1.2)), add(m, pol(d + 180, 2)), add(m, pol(d - 90, 1.2))], WHITE, { round: 1.4, noEdge: true, bias: 0.1 }); }
    return c;
  }) };
}
export const CELL = Q; export const CLIPS = P; export const PREVIEW = 2;
