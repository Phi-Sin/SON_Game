import { ramp, hex, lerp, clamp, rot, add, pol, DEG, METAL } from './raster.mjs';
export const STEEL = ramp(0x141826, 0x2a3146, 0x47526c, 0x72809a, 0xa6b4c6, 0xe2eaf0);
export const DARK = ramp(0x0d0f1a, 0x1b2030, 0x2d3448, 0x434d64, 0x606c84);
export const BRASS = ramp(0x2e1a14, 0x5e3a1e, 0x96652a, 0xcd9a3e, 0xffd36a, 0xfff0b0);
export const RUST = ramp(0x24100f, 0x4a2018, 0x7a3a22, 0xa85a30, 0xcf8650);
export const VERD = ramp(0x0e2a2a, 0x1a4a46, 0x2f7a6c, 0x6fe0c2, 0xc8fff0);
for (const r of [STEEL, DARK, BRASS, RUST]) METAL.add(r);
export const FLESH = ramp(0x1c1428, 0x38284a, 0x5a3f6c, 0x86608e, 0xb890b0);
export const HOT = ramp(0x5a1a14, 0xb8401c, 0xf48a22, 0xffd36a, 0xfff6d0);
export const INK = hex(0x07080f);
const h2 = (x, y) => { let n = (x * 374761393 + y * 668265263) | 0; n = Math.imul(n ^ (n >>> 13), 1274126177); return ((n ^ (n >>> 16)) >>> 0) / 4294967296; };
export const vnoise = (x, y) => { const X = Math.floor(x), Y = Math.floor(y), u = x - X, v = y - Y, s = (t) => t * t * (3 - 2 * t); return lerp(lerp(h2(X, Y), h2(X + 1, Y), s(u)), lerp(h2(X, Y + 1), h2(X + 1, Y + 1), s(u)), s(v)); };
/** Vân da, vải, vỏ: từng cụm nét ngắn chảy xuôi và hơi lượn, ba mức sáng rõ rệt thay cho vệt loang mờ. */
export const grime = (k = 0.18, sc = 5, ox = 0, oy = 0) => (x, y) => {
  x -= ox; y -= oy; const bend = (vnoise(x / (sc * 2.2) + 11, y / (sc * 2.2) + 7) - 0.5) * sc * 2.4, u = x + y * 0.45 + bend, v = vnoise(u / (sc * 0.42) + 40, y / (sc * 1.7) + 40), w = vnoise(x / (sc * 1.8) + 90, y / (sc * 1.8) + 20) - 0.5;
  return (v > 0.68 ? 1 : v < 0.3 ? -1.1 : 0) * k * 0.85 + w * k * 0.7;
};
export function gear(c, o, r, teeth, ang, col, op = {}) {
  const sdf = (x, y) => { const dx = x - o[0], dy = y - o[1], d = Math.hypot(dx, dy), a = Math.atan2(dy, dx) + ang; const t = Math.cos(a * teeth) > 0 ? r : r * (1 - (op.depth ?? 0.2)); const e = d - t; return op.hole ? Math.max(e, r * op.hole - d) : e; };
  c.shape(sdf, [o[0] - r, o[1] - r, o[0] + r, o[1] + r], col, { round: Math.max(1.6, r * 0.16), bias: 0.06, ...op });
  if (op.spokes) for (let i = 0; i < op.spokes; i++) { const a = -ang + (i / op.spokes) * Math.PI * 2; c.limb([o[0] + Math.cos(a) * r * 0.1, o[1] + Math.sin(a) * r * 0.1], [o[0] + Math.cos(a) * r * 0.66, o[1] + Math.sin(a) * r * 0.66], r * 0.07 + 0.6, r * 0.06 + 0.6, col); }
  if (op.hub) c.ball(o, r * op.hub, r * op.hub, op.hubCol || col, { bias: 0.1 });
}
export const rivet = (c, p, col) => { c.dot(p[0], p[1], col[col.length - 1]); c.dot(p[0] + 1, p[1], col[2]); c.dot(p[0], p[1] - 1, col[1]); };
export const eye = (c, p, r = 1, col = HOT) => { for (let y = -r; y <= r; y++) for (let x = -r; x <= r; x++) { const d = Math.hypot(x, y); if (d <= r + 0.3) c.dot(p[0] + x, p[1] + y, col[d < 0.8 ? 4 : d < 1.6 ? 3 : 2], 1); } };
