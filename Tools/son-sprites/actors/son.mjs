// SON: tướng vai rộng, áo bó ngắn tay, quần hakama rộng, tóc ngắn rối; ngọn tóc tàn lửa, khăn cánh hoa, đốm Tàn Hỏa ở ngực.
import { Cel, ramp, hex, add, pol, rot, ik, lerp, clamp } from '../lib/raster.mjs';
export const CELL = { w: 96, h: 88, ox: 44, oy: 78 };
const SKIN = ramp(0x5a2f33, 0x96584a, 0xc98a68, 0xeab88f, 0xf8dab4);
const TOP = ramp(0x0d0d18, 0x181a2a, 0x252a40, 0x38405c, 0x56628a);
const PANT = ramp(0x4a4658, 0x77738a, 0xa5a2b4, 0xcfccd6, 0xf0ece8);
const PANTF = ramp(0x37344a, 0x55526a, 0x777389, 0x9a97a9, 0xb8b5c2);
const SASH = ramp(0x3a1420, 0x6a2030, 0x9c3440, 0xc85a50);
const HAIR = ramp(0x0b0a14, 0x17162a, 0x2a2744, 0x453f66);
const EMB = ramp(0x8a2c1c, 0xd85a24, 0xf99a3a, 0xffd36a, 0xfff2b8);
const SCARF = ramp(0x5c2240, 0x9a3c60, 0xd8628c, 0xf48cbf, 0xffc4dc);
const SHOE = ramp(0x0c0b12, 0x1c1a26, 0x322e3e, 0x4c475a);
const WRAP = ramp(0x3a3440, 0x6c6470, 0x9c94a0, 0xc8c0c4);
const INK = hex(0x08070e);

export const POSE0 = { hip: [0, 25], lean: 4, head: 0, nA: [-75, 25], fA: [-100, 25], nF: [4, 0], fF: [-5, 0], nFt: 0, fFt: 0, scarf: 0, scarfLift: 0, blade: 0, bladeA: 0, eye: 1, puff: 0, breath: 0, slim: 0 };

const KIM = { on: false };
let view = null; /** Chân dung hộp thoại đổi khung vẽ (actors/face.mjs). */ export const setCel = (f) => { view = f; };
export function drawSon(p0) {
  const p = { ...POSE0, kim: KIM.on, ...p0 }, c = view ? view() : new Cel(CELL.w, CELL.h, CELL.ox, CELL.oy);
  const hip = p.hip, R = (v) => add(hip, rot(v, -p.lean));
  const neck = R([0.5, 18 + p.breath]), shN = R([-2.5, 14.6 + p.breath]), shF = R([4.2, 14.8 + p.breath]);
  const head = add(neck, rot([1.2, 5.2], -p.lean * 0.5 - p.head));
  const arm = (s, a) => { const e = add(s, pol(a[0], 8)); return { e, h: add(e, pol(a[0] + a[1], 7.6)) }; };
  const aN = arm(shN, p.nA), aF = arm(shF, p.fA);
  const hN = add(hip, [-1.6, 0]), hF = add(hip, [1.8, 0]);
  const lN = ik(hN, add(p.nF, [0, 3.2]), 12, 12, 1), lF = ik(hF, add(p.fF, [0, 3.2]), 12, 12, 1);

  scarfTail(c, neck, p);
  const palm = (h, a) => add(h, pol(a[0] + a[1], 1.4)), r2 = (v) => Math.round(v * 100) / 100, hn = palm(aN.h, p.nA), hf = palm(aF.h, p.fA);
  c.hand = [r2(hn[0]), r2(hn[1]), r2(p.wA ?? p.nA[0] + p.nA[1]), r2(hf[0]), r2(hf[1]), r2(p.wB ?? p.fA[0] + p.fA[1])];
  if (p.blade && !p.bladeNear) blade(c, aF.h, p);
  // tay xa
  c.limb(shF, aF.e, 2.9, 2.3, SKIN, { bias: -0.2 }); c.limb(aF.e, aF.h, 2.3, 1.7, SKIN, { bias: -0.2 });
  c.limb(lerpP(aF.e, aF.h, 0.45), aF.h, 2.1, 1.9, WRAP, { bias: -0.2 });
  c.ball(add(aF.h, pol(p.fA[0] + p.fA[1], 1.2)), 1.9, 1.9, SKIN, { bias: -0.15 });
  c.limb(shF, lerpP(shF, aF.e, 0.4), 3.3, 3, TOP, { bias: -0.15 });
  leg(c, hF, lF, PANTF, p, true); foot(c, lF.end, p.fFt, true);
  leg(c, hN, lN, PANT, p, false); foot(c, lN.end, p.nFt, false);
  torso(c, R, p);
  // đai lưng
  c.poly([R([-5.2, 1.6]), R([5.2, 1.6]), R([5, -2]), R([-5.4, -2])], SASH, { round: 2, bias: 0.05 });
  c.limb(R([-3.6, -0.6]), add(R([-6.2 - p.scarf * 1.4, -7]), [0, p.scarfLift * 3]), 1.3, 1, SASH);
  c.limb(R([-4.4, -0.4]), add(R([-8.4 - p.scarf * 2, -5]), [0, p.scarfLift * 4]), 1.2, 0.9, SASH);
  // cổ, đầu
  c.limb(add(neck, [0, -1]), add(head, [-0.8, -2]), 2.2, 2, SKIN, { bias: -0.22 });
  drawHead(c, head, p);
  collar(c, R, neck);
  // tay gần
  if (p.blade && p.bladeNear) blade(c, aN.h, p);
  c.limb(shN, aN.e, 3.3, 2.6, SKIN); c.limb(aN.e, aN.h, 2.6, 1.9, SKIN);
  c.limb(lerpP(aN.e, aN.h, 0.45), aN.h, 2.3, 2, WRAP);
  c.ball(add(aN.h, pol(p.nA[0] + p.nA[1], 1.3)), 2, 2, SKIN, { bias: 0.05 });
  c.limb(add(shN, [0, 0.4]), lerpP(shN, aN.e, 0.42), 3.7, 3.3, TOP);
  c.outline(INK);
  return c;
}
const lerpP = (a, b, t) => [lerp(a[0], b[0], t), lerp(a[1], b[1], t)];

function torso(c, R, p) {
  const b = p.breath;
  const id = c.poly([R([-6.2, 14.2 + b]), R([-4, 17.6 + b]), R([1, 18.4 + b]), R([5.4, 16.8 + b]), R([7, 13 + b]), R([6.2, 8.6]), R([4.7, 3]), R([4.8, 0]), R([-4.8, 0]), R([-4.6, 4]), R([-6.4, 9.4])], TOP, { round: 6, bias: 0.03 });
  const d = TOP[0], l = TOP[3];
  c.line(R([0.2, 10.2 + b]), R([5.8, 10.6 + b]), d, id); c.line(R([0.2, 10.2 + b]), R([-1, 12 + b]), d, id); // ngực
  c.line(R([1.6, 9]), R([1.6, 2.4]), d, id); c.line(R([-0.6, 6.4]), R([4, 6.4]), TOP[1], id); c.line(R([-0.6, 4]), R([4, 4]), TOP[1], id);
  c.line(R([2.6, 13.6 + b]), R([5, 13.2 + b]), l, id);
  // Tàn Hỏa ở ngực
  const e = R([3, 12 + b]);
  if (view) { for (let i = 0; i < 6; i++) { const q = add(e, pol(90 + i * 60, 1.5)); c.poly([add(e, pol(60 + i * 60, 0.7)), add(e, pol(90 + i * 60, 3)), add(e, pol(120 + i * 60, 0.7))], EMB, { round: 1.2, bias: 0.12, noEdge: true, glow: 1 }); c.ball(q, 0.5, 0.5, [EMB[3]], { noEdge: true, glow: 1 }); } c.ball(e, 1, 1, [EMB[4]], { noEdge: true, glow: 1 }); return; }
  for (const [x, y, k] of [[0, 0, 4], [1, 0, 3], [-1, 0, 3], [0, 1, 3], [0, -1, 2], [1, 1, 2], [-1, -1, 1], [1, -1, 1], [-1, 1, 2], [2, 0, 1], [-2, 0, 1], [0, 2, 1]]) c.dot(e[0] + x, e[1] + y, EMB[k], 1);
}
function leg(c, hip, L, col, p, far) {
  const k = L.mid, sl = Math.hypot(L.end[0] - L.mid[0], L.end[1] - L.mid[1]) || 1, f = add(L.end, [(k[0] - L.end[0]) / sl * 1.8, (k[1] - L.end[1]) / sl * 1.8]), dx = f[0] - k[0], dy = f[1] - k[1], n = Math.hypot(dx, dy) || 1, ux = -dy / n, uy = dx / n;
  const hx = k[0] - hip[0], hy = k[1] - hip[1], m = Math.hypot(hx, hy) || 1, vx = -hy / m, vy = hx / m;
  const wK = (p.slim ? 3.8 : 4.8) + p.puff * 0.5, wF = (p.slim ? 4 : 5) + p.puff * 0.8, back = 1 + clamp(p.scarf, 0, 1) * 0.35;
  const pts = [[hip[0] + vx * 4.4, hip[1] + vy * 4.4 + 1], [k[0] + ux * wK, k[1] + uy * wK], [f[0] + ux * wF * 0.75 + 0.4, f[1] + uy * wF * 0.75], [f[0], f[1] - 0.8], [f[0] - ux * wF * back, f[1] - uy * wF * back + 0.4], [k[0] - ux * wK, k[1] - uy * wK], [hip[0] - vx * 4.2, hip[1] - vy * 4.2 + 1]];
  const id = c.poly(pts, col, { round: 5, bias: far ? -0.02 : 0.05 });
  // nếp gấp hakama chạy dọc ống quần
  for (const s of [-0.5, 0.05, 0.55]) {
    const a = add(hip, [vx * 3 * s, vy * 3 * s - 3]), b2 = [k[0] + ux * wK * s, k[1] + uy * wK * s], g = [f[0] + ux * wF * s, f[1] + uy * wF * s + 1];
    c.line(lerpP(a, b2, 0.35), b2, col[1], id); c.line(b2, g, col[s < 0.3 ? 1 : 2], id);
  }
}
function foot(c, a, ang, far) {
  const o = add(a, [0, -1.6]), r = (v) => add(o, rot(v, ang));
  c.poly([r([-2.6, 1.8]), r([1.4, 1.8]), r([5.4, -0.2]), r([5.4, -1.5]), r([-2.8, -1.5])], SHOE, { round: 2, bias: far ? -0.1 : 0.08 });
}
/** Mặt nghiêng vẽ kỹ cho chân dung hộp thoại: sống mũi, môi, cằm, tai, mắt vàng có tròng. */
function face(c, r) {
  const L = (a, b, w0, w1, col) => c.limb(r(...a), r(...b), w0, w1, [col], { noEdge: true }), P = (l, col, o) => c.poly(l.map((q) => r(...q)), col, o);
  P([[-3.6, 3.4], [3.2, 3.6], [3.5, 1.9], [3.25, 1.1], [4.9, -0.5], [4.5, -0.85], [3.85, -0.95], [4.05, -1.4], [3.7, -1.7], [3.95, -2.1], [3.45, -2.5], [3.6, -3.3], [3.1, -4], [2, -4.4], [-0.6, -3.1], [-1.8, -1.6], [-3.6, -1]], SKIN, { round: 2.6, bias: 0.16 });
  P([[-0.8, -3], [2, -4.4], [3.1, -4], [1.6, -3.3], [-0.2, -2]], [SKIN[1]], { noEdge: true });
  c.ball(r(-1.7, -0.1), 0.95, 1.3, SKIN, { bias: 0.05 }); L([-1.9, 0.4], [-1.6, -0.6], 0.16, 0.2, SKIN[1]);
  P([[1.1, 0.8], [1.8, 1.35], [2.9, 1.25], [3.05, 0.5], [2.3, 0.05], [1.5, 0.25]], [hex(0xfff4e2)], { noEdge: true, glow: 1 });
  c.ball(r(2.5, 0.68), 0.52, 0.66, [hex(0xb8560e), hex(0xff9a24), hex(0xffd768)], { noEdge: true, glow: 1, bias: 0.1 }); c.ball(r(2.58, 0.68), 0.2, 0.36, [INK], { noEdge: true }); c.ball(r(2.32, 0.98), 0.17, 0.17, [hex(0xffffff)], { noEdge: true, glow: 1 });
  L([0.9, 0.85], [1.9, 1.5], 0.2, 0.26, INK); L([1.9, 1.5], [3.15, 1.3], 0.26, 0.18, INK); L([1.6, 0.2], [2.7, 0.1], 0.1, 0.12, SKIN[0]);
  L([0.9, 2.35], [3.35, 1.95], 0.26, 0.3, HAIR[0]); L([2.7, -1.75], [3.75, -1.65], 0.1, 0.14, SKIN[0]); L([4.1, -0.75], [4.4, -0.7], 0.1, 0.1, SKIN[0]);
}
function drawHead(c, h, p) {
  const r = (x, y) => add(h, rot([x, y], -p.head - p.lean * 0.3));
  if (view) face(c, r); else {
  c.poly([r(-3.6, 3.4), r(3.2, 3.6), r(3.9, 0.6), r(4.6, -0.6), r(3.6, -1.4), r(3.5, -3), r(1.6, -4.4), r(-1.4, -3.4), r(-3.6, -1)], SKIN, { round: 4, bias: 0.08 });
  c.dot(...r(-1.4, -0.4), SKIN[1]); c.dot(...r(-1.4, 0.6), SKIN[2]);
  if (p.eye) { c.dot(...r(2.6, 0.8), hex(0xffb347), 1); c.dot(...r(1.6, 0.8), INK); c.dot(...r(1.6, 1.8), HAIR[0]); c.dot(...r(2.6, 1.8), HAIR[0]); c.dot(...r(3.4, 1.6), HAIR[1]); }
  else { c.dot(...r(1.6, 0.6), SKIN[0]); c.dot(...r(2.6, 0.6), SKIN[0]); }
  c.dot(...r(2.8, -2.4), SKIN[1]); c.dot(...r(3.2, -2.4), SKIN[1]); if (p.mouth) { c.dot(...r(2.8, -2.9), SKIN[0]); c.dot(...r(3.2, -2.9), SKIN[0]); }
  }
  // tóc ngắn rối: khối nền liền mảng, các mớ to gốc rộng chĩa ra sau; chỉ vài ngọn bén ánh tàn lửa
  const w = p.scarf, up = p.scarfLift;
  const lock = (a, t, b, bias, ember) => {
    const A = r(...a), B = r(...b), T = r(t[0] - w * 0.8, t[1] + up * 1.5), id = c.poly([A, T, B], HAIR, { round: 2.4, noEdge: true, bias });
    if (!ember) return;
    const L = Math.hypot(T[0] - (A[0] + B[0]) / 2, T[1] - (A[1] + B[1]) / 2);
    c.recolor(id, (x, y) => { const d = Math.hypot(x - T[0], y - T[1]) / L; return d < 0.42 ? EMB[d < 0.24 ? 2 : 1] : null; }, 1);
  };
  lock([-2.5, -0.5], [-6.4, -3.6], [-4.8, 3], -0.05, false);
  lock([-3, 1], [-8.2, -0.4], [-4.4, 5], 0.05, true);
  lock([-2.4, 3], [-8, 4.2], [-2.6, 6.6], 0.1, true);
  c.poly([r(-4.9, -0.4), r(-5.4, 3), r(-4, 6), r(-0.4, 7.4), r(3, 6.6), r(4.6, 4), r(3.6, 2.8), r(1.4, 3.4), r(-1.2, 2.4), r(-1.8, -0.2), r(-3, -2.4)], HAIR, { round: 4.4, bias: 0.04, noEdge: true });
  lock([-4.6, 4.4], [-5.8, 8.8], [-0.4, 6.8], 0.08, true);
  lock([-2.4, 6], [-1, 9.8], [2, 6.4], 0.16, false);
  lock([0.4, 6.4], [4.2, 8.6], [4.2, 4.4], 0.12, false);
  lock([1.8, 5.4], [6.2, 4], [3.2, 3], 0.1, false);
  lock([1.4, 5], view ? [4.9, 2.3] : [4.6, 1.2], [3.6, 4.6], 0.02, false);
  lock([-1, 5], view ? [1, 2.1] : [1.4, 1], [1.8, 4.6], -0.02, false);
  lock([-2.6, 4], view ? [-0.7, 0.9] : [-1.4, -0.6], [-0.2, 4], 0, false);
}
function collar(c, R, neck) {
  c.poly([R([-5, 15.4]), R([-4.4, 19]), R([0, 20.4]), R([4, 19.4]), R([5.2, 16.6]), R([2, 14.8]), R([-2, 14.4])], SCARF, { round: 3.2, bias: 0.02 });
  c.line(R([-3.6, 17]), R([3.6, 17.4]), SCARF[1]); c.line(R([-1, 15.6]), R([3, 16]), SCARF[1]);
  // cánh hoa cài vai
  c.poly([R([-3, 17.4]), R([-8.6, 16.6]), R([-9.6, 13.4]), R([-6, 13])], SCARF, { round: 2.4, bias: 0.1 });
}
function scarfTail(c, neck, p) {
  const s = p.scarf, u = p.scarfLift, ph = p.phase ?? 0;
  for (const [k, len, dy] of [[0, 17, 0], [1, 13, -3]]) {
    const L = len * (0.75 + s * 0.45), pts = [], top = [], bot = [];
    for (let i = 0; i <= 7; i++) {
      const t = i / 7, hang = 1 - clamp(s, 0, 1);
      pts.push([neck[0] - 3 - L * t * (0.42 + 0.58 * clamp(s, 0, 1)), neck[1] - 2 + dy * t - L * t * hang * 0.85 + u * 13 * t + Math.sin(t * 5 - ph * 6.283 + k) * (0.6 + 1.6 * s) * t]);
    }
    pts.forEach(([x, y], i) => { const w = 2.5 * (1 - (i / 7) ** 2 * 0.65), q = pts[Math.min(i + 1, 7)], r = pts[Math.max(i - 1, 0)], a = Math.atan2(q[1] - r[1], q[0] - r[0]) + Math.PI / 2; top.push([x + Math.cos(a) * w, y + Math.sin(a) * w]); bot.unshift([x - Math.cos(a) * w, y - Math.sin(a) * w]); });
    c.poly([...top, ...bot], k ? SCARF.slice(0, 4) : SCARF, { round: 2.6, bias: k ? -0.12 : 0 });
  }
}
/** Vũ khí Mầm Than Hồng: lưỡi than hồng mọc từ nắm tay. */
function blade(c, h, p) {
  const a = p.bladeA, L = 17 * p.blade, P = (x, y) => add(h, rot([x, y], a));
  c.limb(P(-3.6, 0), P(2, 0), 1.2, 1.2, SHOE);
  c.poly([P(2, -1.7), P(L * 0.75, -1.9), P(L + 2, 0.8), P(L * 0.6, 2.2), P(2, 1.6)], p.kim ? ramp(0x2a3048, 0x5a6680, 0x9aa8bc, 0xdde3ea, 0xffffff) : ramp(0x2a1218, 0x6a2018, 0xd85a24, 0xffb347, 0xfff2b8), { round: 2, bias: 0.12, glow: 1 });
}

// ---- hoạt ảnh ----
const TAU = Math.PI * 2, S = Math.sin, C = Math.cos;
const seq = (n, f) => Array.from({ length: n }, (_, i) => drawSon(f(i / n, i)));
const key = (n, ks) => seq(n, (_, i) => { // nội suy giữa các tư thế chính [khung, pose]
  let a = ks[0], b = ks[ks.length - 1];
  for (let k = 0; k < ks.length - 1; k++) if (i >= ks[k][0] && i <= ks[k + 1][0]) { a = ks[k]; b = ks[k + 1]; break; }
  const t = b[0] === a[0] ? 0 : clamp((i - a[0]) / (b[0] - a[0]), 0, 1), out = {}, A = { ...POSE0, ...a[1] }, B = { ...POSE0, ...b[1] };
  for (const q of Object.keys(B)) out[q] = Array.isArray(B[q]) ? B[q].map((v, j) => lerp(A[q][j], v, t)) : typeof B[q] === 'number' ? lerp(A[q] ?? B[q], B[q], t) : B[q];
  out.eye = A.eye; out.phase = i / n; return out;
});
export const run = (t) => {
  const a = t * TAU, st = (q) => { const s = S(q), up = Math.max(0, C(q)); return [s * 11 + 1, up * 7.5 + (s < -0.6 ? (-s - 0.6) * 9 : 0)]; };
  return { hip: [0, 23.4 + Math.abs(C(a)) * 1.8], lean: 17, head: -8, nF: st(a), fF: st(a + Math.PI), nFt: S(a) < -0.3 ? -45 : S(a) > 0.7 ? 14 : 0, fFt: S(a) > 0.3 ? -45 : S(a) < -0.7 ? 14 : 0,
    nA: [-95 - S(a) * 48, 78 - S(a) * 18], fA: [-95 + S(a) * 48, 78 + S(a) * 18], scarf: 1, scarfLift: 0.12 * S(a * 2), puff: 1, phase: t };
};
const GUARD = { hip: [0, 23], lean: 10, nF: [-8, 0], fF: [7, 0], nA: [-110, 70], fA: [-40, 60], blade: 1, bladeA: 60 };
export const CLIPS = {
  idle: { fps: 8, loop: true, make: () => seq(8, (t) => ({ breath: S(t * TAU) * 0.6, hip: [0, 25 + S(t * TAU - 0.5) * 0.35], nA: [-82 + S(t * TAU) * 2, 16], fA: [-98 - S(t * TAU) * 2, 22], scarf: 0.12 + 0.06 * S(t * TAU), phase: t, eye: t > 0.8 && t < 0.9 ? 0 : 1 })) },
  run: { fps: 16, loop: true, make: () => seq(10, run) },
  jump: { fps: 14, loop: false, make: () => key(4, [[0, { hip: [0, 21], lean: 12, nF: [-4, 0], fF: [4, 0], nA: [-130, 40], fA: [-120, 40] }], [1, { hip: [0, 27], lean: 6, nF: [-6, 1], fF: [3, 6], nFt: -50, nA: [-20, 60], fA: [30, 40], scarf: 0.3, scarfLift: -0.9 }], [3, { hip: [0, 27], lean: 4, nF: [-5, 5], fF: [6, 11], nFt: -40, fFt: -10, nA: [-140, 40], fA: [10, 60], scarf: 0.3, scarfLift: -0.8, puff: 1 }]]) },
  fall: { fps: 10, loop: true, make: () => seq(4, (t) => ({ hip: [0, 27], lean: -2, nF: [-6, 4 + S(t * TAU)], fF: [5, 8], nFt: -30, fFt: -12, nA: [-170 + S(t * TAU) * 6, -20], fA: [20 + S(t * TAU) * 6, 20], scarf: 0.35, scarfLift: 1.1, puff: 2, phase: t })) },
  land: { fps: 18, loop: false, make: () => key(3, [[0, { hip: [0, 17], lean: 22, nF: [-7, 0], fF: [7, 0], nA: [-120, 50], fA: [-60, 40], scarfLift: 0.9, puff: 2 }], [2, { hip: [0, 24], lean: 8 }]]) },
  dash: { fps: 18, loop: true, make: () => seq(3, (t) => ({ hip: [3, 19], lean: 56, head: -34, slim: 1, nF: [-20, 11], fF: [-15, 5], nFt: -70, fFt: -60, nA: [-190, 10], fA: [-170, 20], scarf: 1.35, scarfLift: 0.05 * S(t * TAU), puff: 1.5, phase: t })) },
  wall: { fps: 8, loop: true, make: () => seq(4, (t) => ({ hip: [-2, 25], lean: -6, head: 8, slim: 1, nF: [4, 3], fF: [4, 11], nFt: 55, fFt: 55, nA: [40, 40], fA: [62, 20], scarf: 0.1 + 0.05 * S(t * TAU), phase: t })) },
  climb: { fps: 10, loop: true, make: () => seq(6, (t) => ({ hip: [-2, 25], lean: -4, head: 6, slim: 1, nF: [4, 7 + S(t * TAU) * 5], fF: [4, 7 - S(t * TAU) * 5], nFt: 60, fFt: 60, nA: [50 + S(t * TAU) * 30, 30], fA: [50 - S(t * TAU) * 30, 30], scarf: 0.1, phase: t })) },
  attack1: { fps: 24, loop: false, make: () => key(8, [[0, { ...GUARD, nA: [150, 40], bladeNear: true, bladeA: 150, lean: -4 }], [1, { ...GUARD, nA: [130, 40], bladeNear: true, bladeA: 140, lean: -6 }], [3, { ...GUARD, nA: [-10, 5], bladeNear: true, bladeA: -20, lean: 22, nF: [-11, 0], fF: [10, 0], scarf: 0.9 }], [5, { ...GUARD, nA: [-50, 0], bladeNear: true, bladeA: -60, lean: 20, nF: [-11, 0], fF: [10, 0], scarf: 0.6 }], [7, { ...GUARD, nA: [-80, 30], bladeNear: true, bladeA: -40 }]]) },
  attack2: { fps: 24, loop: false, make: () => key(8, [[0, { ...GUARD, nA: [-120, 10], bladeNear: true, bladeA: -140, lean: 14 }], [1, { ...GUARD, nA: [-130, 0], bladeNear: true, bladeA: -150, lean: 16 }], [3, { ...GUARD, nA: [20, 10], bladeNear: true, bladeA: 40, lean: 6, nF: [-6, 0], fF: [11, 0], scarf: 0.9 }], [5, { ...GUARD, nA: [70, 20], bladeNear: true, bladeA: 100, lean: -4, fF: [11, 0], scarf: 0.5 }], [7, { ...GUARD, nA: [60, 40], bladeNear: true, bladeA: 90, lean: 4 }]]) },
  attack3: { fps: 22, loop: false, make: () => key(10, [[0, { ...GUARD, hip: [-2, 21], nA: [120, 50], fA: [100, 50], bladeNear: true, bladeA: 160, lean: -12 }], [2, { ...GUARD, hip: [-3, 20], nA: [130, 50], fA: [110, 50], bladeNear: true, bladeA: 170, lean: -16 }], [4, { ...GUARD, hip: [5, 18], nA: [-20, 0], fA: [-15, 0], bladeNear: true, bladeA: -30, blade: 1.4, lean: 36, nF: [-13, 0], fF: [14, 0], scarf: 1.1 }], [7, { ...GUARD, hip: [5, 18], nA: [-45, 0], fA: [-40, 0], bladeNear: true, bladeA: -50, blade: 1.3, lean: 36, nF: [-13, 0], fF: [14, 0], scarf: 0.6 }], [9, { ...GUARD, nA: [-70, 30], bladeNear: true, bladeA: -30 }]]) },
  cast: { fps: 16, loop: false, make: () => key(8, [[0, { hip: [-1, 22], lean: -8, nF: [-7, 0], fF: [6, 0], nA: [-160, 80], fA: [-170, 80] }], [3, { hip: [2, 22], lean: 16, nF: [-9, 0], fF: [8, 0], nA: [2, 0], fA: [6, 0], scarf: 1, scarfLift: 0.3 }], [7, { hip: [1, 23], lean: 8, nF: [-7, 0], fF: [6, 0], nA: [-30, 30], fA: [-20, 30], scarf: 0.3 }]]) },
  hurt: { fps: 14, loop: false, make: () => key(4, [[0, { hip: [-2, 23], lean: -24, head: -16, nF: [2, 1], fF: [8, 3], nA: [20, 40], fA: [40, 40], eye: 0, scarf: -0.2, scarfLift: 0.5 }], [3, { hip: [-1, 24], lean: -8, eye: 0, nA: [-60, 60], fA: [-50, 60] }]]) },
  death: { fps: 12, loop: false, make: () => key(12, [[0, { hip: [-2, 23], lean: -20, eye: 0, nA: [20, 40], fA: [40, 30] }], [4, { hip: [0, 14], lean: 12, head: 20, eye: 0, nF: [-10, 0], fF: [6, 0], nFt: -60, nA: [-95, 20], fA: [-85, 20] }], [8, { hip: [-2, 12], lean: 40, head: 30, eye: 0, nF: [-13, 0], fF: [5, 0], nFt: -70, nA: [-90, 10], fA: [-80, 10] }], [11, { hip: [-4, 11], lean: 52, head: 34, eye: 0, nF: [-14, 0], fF: [4, 0], nFt: -70, nA: [-95, 0], fA: [-88, 0] }]]) },
  rest: { fps: 6, loop: true, make: () => seq(6, (t) => ({ hip: [-2, 12.5], lean: 14 + S(t * TAU), head: 14, eye: 0, nF: [-13, 0], fF: [6, 0], nFt: -70, nA: [-70, 60], fA: [-80, 60], breath: S(t * TAU) * 0.6, scarf: 0.1, phase: t })) },
};

// ---- động tác theo kiểu vũ khí (tay không, vũ khí là lớp rời) ----
// wA góc vũ khí tay gần, wB tay xa. Khung cuối của nhịp trước trùng khung đầu của nhịp sau nên combo chảy liền;
// "thu thế" (flow) là động tác thừa sau nhịp cuối: vẫn vung vũ khí, bấm đánh lúc đó thì thành đòn nối.
const G = { hip: [0, 23], lean: 10, nF: [-8, 0], fF: [7, 0], scarf: 0.3 };
const LOW = { hip: [2, 20], lean: 24, nF: [-12, 0], fF: [11, 0], scarf: 0.9 }, BACK = { hip: [-3, 21], lean: -10, nF: [-8, 0], fF: [8, 0], scarf: 0.1 }, DEEP = { hip: [5, 18], lean: 34, nF: [-13, 0], fF: [14, 0], scarf: 1.1 };
const act = (n, fps, ks) => ({ fps, loop: false, make: () => key(n, ks) });
const MOVES = {
  // một tay: kiếm, đao. a chém xuống, b hất ngược, c xoay người bổ, flow múa lưỡi về thế
  slash_a: act(9, 30, [[0, { ...G, nA: [70, 50], fA: [-150, 60], wA: 130 }], [2, { ...BACK, nA: [110, 40], fA: [-20, 30], wA: 160 }], [4, { ...LOW, nA: [0, 8], fA: [-170, 30], wA: -10 }], [6, { ...LOW, nA: [-60, 0], fA: [-190, 20], wA: -75 }], [8, { ...G, lean: 18, nA: [-110, 0], fA: [-180, 40], wA: -130 }]]),
  slash_b: act(9, 30, [[0, { ...G, lean: 18, nA: [-110, 0], fA: [-180, 40], wA: -130 }], [2, { ...LOW, lean: 28, nA: [-140, 0], fA: [-60, 60], wA: -165 }], [4, { ...LOW, lean: 8, nA: [-5, 10], fA: [-160, 20], wA: 15 }], [6, { ...G, lean: -4, fF: [11, 0], nA: [70, 15], fA: [-170, 10], wA: 100 }], [8, { ...BACK, nA: [110, 30], fA: [-150, 40], wA: 165 }]]),
  slash_c: act(11, 30, [[0, { ...BACK, nA: [110, 30], fA: [-150, 40], wA: 165 }], [3, { ...BACK, hip: [-2, 26], lean: -16, nF: [-6, 3], fF: [6, 6], nA: [125, 40], fA: [110, 40], wA: 200 }], [5, { ...DEEP, nA: [-10, 0], fA: [-5, 0], wA: -15 }], [8, { ...DEEP, nA: [-55, 0], fA: [-50, 0], wA: -60 }], [10, { ...LOW, nA: [-70, 10], fA: [-60, 20], wA: -80 }]]),
  slash_flow: act(12, 26, [[0, { ...LOW, nA: [-70, 10], fA: [-60, 20], wA: -80 }], [3, { ...G, lean: 4, nA: [-40, 60], fA: [-120, 50], wA: 120 }], [6, { ...G, lean: 0, nA: [20, 60], fA: [-150, 40], wA: 300 }], [9, { ...G, lean: 6, nA: [40, 60], fA: [-150, 50], wA: 430 }], [11, { ...G, nA: [70, 50], fA: [-150, 60], wA: 490 }]]),
  // đâm: giáo, dao găm
  thrust_a: act(9, 30, [[0, { ...G, nA: [-130, 90], fA: [-60, 60], wA: 4 }], [2, { ...BACK, nA: [-165, 110], fA: [-60, 90], wA: 6 }], [4, { ...DEEP, hip: [4, 20], nA: [-4, 4], fA: [-30, 40], wA: 0 }], [6, { ...LOW, nA: [-14, 14], fA: [-40, 50], wA: 2 }], [8, { ...G, nA: [-120, 100], fA: [-60, 70], wA: 12 }]]),
  thrust_b: act(9, 30, [[0, { ...G, nA: [-120, 100], fA: [-60, 70], wA: 12 }], [2, { ...BACK, hip: [-2, 20], nA: [-170, 100], fA: [-70, 90], wA: 30 }], [4, { ...LOW, lean: 14, nA: [18, 6], fA: [-10, 40], wA: 26 }], [6, { ...LOW, lean: 10, nA: [30, 10], fA: [0, 40], wA: 60 }], [8, { ...BACK, nA: [80, 40], fA: [60, 50], wA: 130 }]]),
  thrust_c: act(11, 30, [[0, { ...BACK, nA: [80, 40], fA: [60, 50], wA: 130 }], [3, { ...BACK, nA: [40, 90], fA: [100, 20], wA: 260 }], [5, { ...BACK, lean: -14, nA: [-170, 90], fA: [-40, 60], wA: 358 }], [7, { ...DEEP, nA: [0, 0], fA: [-20, 20], wA: 358 }], [10, { ...LOW, nA: [-20, 10], fA: [-40, 40], wA: 352 }]]),
  thrust_flow: act(12, 26, [[0, { ...LOW, nA: [-20, 10], fA: [-40, 40], wA: -8 }], [3, { ...G, nA: [-60, 60], fA: [-30, 60], wA: 90 }], [6, { ...G, lean: 2, nA: [-30, 80], fA: [0, 70], wA: 230 }], [9, { ...G, lean: 6, nA: [-90, 80], fA: [-50, 60], wA: 345 }], [11, { ...G, nA: [-130, 90], fA: [-60, 60], wA: 364 }]]),
  // hai tay: găng đấm, song kiếm, khiên (tay xa cầm khiên / vũ khí thứ hai)
  dual_a: act(8, 32, [[0, { ...G, nA: [-110, 100], fA: [-60, 90] }], [1, { ...BACK, lean: 0, nA: [-160, 120], fA: [-50, 100] }], [3, { ...LOW, nA: [2, 0], fA: [-120, 110] }], [5, { ...LOW, nA: [-6, 10], fA: [-140, 120] }], [7, { ...G, lean: 14, nA: [-60, 80], fA: [-160, 120] }]]),
  dual_b: act(8, 32, [[0, { ...G, lean: 14, nA: [-60, 80], fA: [-160, 120] }], [1, { ...G, lean: 8, nA: [-70, 100], fA: [-170, 110] }], [3, { ...LOW, lean: 30, nA: [-140, 110], fA: [4, 0] }], [5, { ...LOW, lean: 26, nA: [-150, 110], fA: [0, 14] }], [7, { ...G, lean: 18, hip: [0, 20], nA: [-140, 60], fA: [-60, 100] }]]),
  dual_c: act(11, 30, [[0, { ...G, lean: 18, hip: [0, 20], nA: [-140, 60], fA: [-60, 100] }], [3, { ...LOW, hip: [-2, 17], lean: 30, nA: [-150, 40], fA: [-140, 40] }], [5, { ...G, hip: [2, 27], lean: -6, nF: [-5, 3], fF: [6, 2], nA: [40, 40], fA: [30, 50] }], [8, { ...G, hip: [2, 26], lean: -12, nA: [70, 30], fA: [60, 40] }], [10, { ...G, lean: 0, nA: [30, 70], fA: [20, 80] }]]),
  dual_flow: act(11, 26, [[0, { ...G, lean: 0, nA: [30, 70], fA: [20, 80] }], [3, { ...G, lean: 14, nA: [-30, 90], fA: [-150, 110] }], [6, { ...G, lean: 6, nA: [-140, 120], fA: [-20, 80] }], [10, { ...G, nA: [-110, 100], fA: [-60, 90] }]]),
  // múa xoáy: côn nhị khúc
  spin_a: act(9, 32, [[0, { ...G, nA: [-60, 100], fA: [-140, 100], wA: 200 }], [4, { ...LOW, nA: [10, 20], fA: [-150, 90], wA: -20 }], [8, { ...G, lean: 14, nA: [-70, 80], fA: [-150, 90], wA: -230 }]]),
  spin_b: act(9, 32, [[0, { ...G, lean: 14, nA: [-70, 80], fA: [-150, 90], wA: 130 }], [4, { ...LOW, lean: 6, nA: [20, 40], fA: [-160, 70], wA: 380 }], [8, { ...G, lean: 0, nA: [90, 60], fA: [-160, 80], wA: 560 }]]),
  spin_c: act(12, 32, [[0, { ...G, lean: 0, nA: [90, 60], fA: [-160, 80], wA: 200 }], [3, { ...BACK, nA: [110, 40], fA: [-150, 90], wA: 80 }], [6, { ...DEEP, nA: [5, 0], fA: [-160, 60], wA: -20 }], [9, { ...DEEP, nA: [-40, 0], fA: [-170, 60], wA: -100 }], [11, { ...LOW, nA: [-60, 40], fA: [-150, 90], wA: -170 }]]),
  spin_flow: act(12, 28, [[0, { ...LOW, nA: [-60, 40], fA: [-150, 90], wA: -170 }], [4, { ...G, nA: [-40, 90], fA: [-140, 100], wA: 80 }], [8, { ...G, lean: 6, nA: [-50, 100], fA: [-140, 100], wA: 380 }], [11, { ...G, nA: [-60, 100], fA: [-140, 100], wA: 560 }]]),
  // cung: tay xa cầm cung đưa thẳng, tay gần kéo dây
  bow_a: act(9, 28, [[0, { ...G, lean: 2, nA: [-20, 30], fA: [-4, 4], wB: 0 }], [3, { ...G, lean: -4, nA: [-160, 158], fA: [2, 0], wB: 0 }], [5, { ...G, lean: -6, nA: [-172, 166], fA: [2, 0], wB: 0 }], [6, { ...G, lean: -8, nA: [-200, 20], fA: [4, 0], wB: 3 }], [8, { ...G, lean: 0, nA: [-120, 80], fA: [0, 4], wB: 0 }]]),
  bow_c: act(11, 28, [[0, { ...G, lean: 0, nA: [-120, 80], fA: [0, 4], wB: 0 }], [3, { ...BACK, hip: [-2, 20], nA: [-165, 160], fA: [12, 0], wB: 12 }], [6, { ...BACK, hip: [-3, 19], nA: [-176, 168], fA: [12, 0], wB: 12 }], [7, { ...BACK, lean: -16, nA: [-210, 10], fA: [16, 0], wB: 18 }], [10, { ...G, lean: 2, nA: [-20, 30], fA: [-4, 4], wB: 0 }]]),
  bow_flow: act(10, 24, [[0, { ...G, lean: 2, nA: [-20, 30], fA: [-4, 4], wB: 0 }], [4, { ...G, lean: 4, nA: [-150, 60], fA: [-40, 60], wB: 180 }], [9, { ...G, lean: 2, nA: [-20, 30], fA: [-4, 4], wB: 360 }]]),
  // súng, nỏ: đưa thẳng, giật về
  gun_a: act(7, 30, [[0, { ...G, lean: 6, nA: [-4, 6], fA: [-20, 30], wA: 0 }], [1, { ...G, lean: -8, nA: [16, 26], fA: [-4, 40], wA: 26 }], [3, { ...G, lean: -4, nA: [10, 18], fA: [-10, 36], wA: 14 }], [6, { ...G, lean: 6, nA: [-4, 6], fA: [-20, 30], wA: 0 }]]),
  gun_c: act(11, 28, [[0, { ...G, lean: 6, nA: [-4, 6], fA: [-20, 30], wA: 0 }], [3, { ...LOW, lean: 10, nA: [-6, 6], fA: [-14, 18], wA: 0 }], [4, { ...BACK, lean: -18, nA: [30, 30], fA: [10, 50], wA: 44 }], [7, { ...BACK, lean: -10, nA: [20, 30], fA: [0, 50], wA: 30 }], [10, { ...G, lean: 6, nA: [-4, 6], fA: [-20, 30], wA: 0 }]]),
  gun_flow: act(12, 26, [[0, { ...G, lean: 6, nA: [-4, 6], fA: [-20, 30], wA: 0 }], [4, { ...G, lean: 2, nA: [-50, 90], fA: [-140, 80], wA: 180 }], [8, { ...G, lean: 2, nA: [-40, 80], fA: [-140, 80], wA: 390 }], [11, { ...G, lean: 6, nA: [-4, 6], fA: [-20, 30], wA: 360 }]]),
  // đại bác vác vai
  cannon_a: act(11, 26, [[0, { ...G, hip: [0, 21], lean: 4, nA: [-50, 110], fA: [-30, 90], wA: 0 }], [2, { ...LOW, hip: [1, 18], lean: 12, nA: [-50, 110], fA: [-30, 90], wA: -4 }], [3, { ...BACK, hip: [-6, 18], lean: -20, nA: [-20, 100], fA: [0, 90], wA: 16 }], [6, { ...BACK, hip: [-4, 19], lean: -12, nA: [-30, 104], fA: [-10, 90], wA: 9 }], [10, { ...G, hip: [0, 21], lean: 4, nA: [-50, 110], fA: [-30, 90], wA: 0 }]]),
  // tráo vũ khí: món cũ vung vòng ra sau lưng, món mới lộn từ vai xuống tay
  swap: act(9, 32, [[0, { ...G, lean: 6, nA: [-20, 40], fA: [-60, 60], wA: 20 }], [3, { ...G, lean: -4, nA: [140, 60], fA: [-40, 60], wA: 210 }], [5, { ...G, lean: 12, nA: [60, 30], fA: [-100, 60], wA: 400 }], [8, { ...G, nA: [-20, 50], fA: [-80, 60], wA: 380 }]]),
  // kỹ năng dùng chung
  lunge: act(8, 28, [[0, { ...BACK, nA: [-165, 60], fA: [-40, 60], wA: -10 }], [2, { hip: [4, 17], lean: 50, head: -30, nF: [-18, 4], fF: [12, 0], nFt: -50, nA: [0, 0], fA: [-170, 10], wA: 0, scarf: 1.3 }], [5, { hip: [4, 17], lean: 48, head: -28, nF: [-17, 3], fF: [12, 0], nFt: -50, nA: [-6, 0], fA: [-170, 10], wA: -4, scarf: 1.2 }], [7, { ...LOW, nA: [-30, 10], fA: [-150, 30], wA: -30 }]]),
  whirl: act(12, 30, [[0, { ...LOW, nA: [-170, 0], fA: [0, 0], wA: 180 }], [4, { ...G, hip: [0, 20], nA: [-20, 0], fA: [-170, 0], wA: 0, scarf: 1.2 }], [8, { ...G, hip: [0, 20], nA: [190, 0], fA: [10, 0], wA: -180, scarf: -0.6 }], [11, { ...LOW, nA: [-10, 0], fA: [-170, 10], wA: -360 }]]),
  slam: act(12, 28, [[0, { ...BACK, hip: [-1, 20], nA: [100, 40], fA: [90, 40], wA: 140 }], [3, { hip: [1, 30], lean: -14, nF: [-5, 9], fF: [5, 12], nA: [125, 40], fA: [115, 40], wA: 190, scarfLift: -0.6 }], [6, { ...DEEP, hip: [5, 15], lean: 44, nA: [-35, 0], fA: [-30, 0], wA: -45 }], [9, { ...DEEP, hip: [5, 15], lean: 44, nA: [-45, 0], fA: [-40, 0], wA: -55 }], [11, { ...LOW, nA: [-60, 20], fA: [-60, 30], wA: -50 }]]),
  brace: act(8, 20, [[0, { ...G, nA: [-80, 90], fA: [-40, 60], wA: 60, wB: 0 }], [2, { ...LOW, hip: [-1, 18], lean: 8, nA: [-120, 110], fA: [-10, 20], wA: 80, wB: 0 }], [7, { ...LOW, hip: [-1, 18], lean: 8, nA: [-120, 110], fA: [-10, 20], wA: 80, wB: 0 }]]),
  toss: act(8, 28, [[0, { ...BACK, nA: [130, 50], fA: [-30, 50], wA: 170 }], [3, { ...LOW, nA: [0, 0], fA: [-160, 40], wA: 0 }], [7, { ...G, nA: [-50, 20], fA: [-140, 60], wA: -30 }]]),
};
Object.assign(CLIPS, MOVES);

// bản hệ Kim: cùng động tác, lưỡi bạc
const kim = (make) => () => { KIM.on = true; try { return make(); } finally { KIM.on = false; } };
for (const n of ['attack1', 'attack2', 'attack3']) CLIPS[n + '_kim'] = { ...CLIPS[n], make: kim(CLIPS[n].make) };
