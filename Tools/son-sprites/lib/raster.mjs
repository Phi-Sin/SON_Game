// Bộ vẽ sprite pixel theo xương: mỗi bộ phận là một hình (SDF) có ramp màu, tô theo pháp tuyến, viền chọn lọc 1 px.
// Tọa độ vẽ tính theo pixel gốc (16 px = 1 u); ảnh xuất ra mịn gấp k lần nên khối tròn hơn, viền mảnh hơn.
// Hệ tọa độ: x sang phải (hướng nhìn), y LÊN, gốc = giữa hai bàn chân.
export const hex = (h) => [(h >> 16) & 255, (h >> 8) & 255, h & 255];
export const ramp = (...cs) => cs.map(hex);
export const clamp = (v, a, b) => (v < a ? a : v > b ? b : v);
export const lerp = (a, b, t) => a + (b - a) * t;
export const DEG = Math.PI / 180;

const L = (() => { const v = [0.42, 0.78, 0.46]; const n = Math.hypot(...v); return v.map((c) => c / n); })();

/** Ramp kim loại (metal.mjs khai): mặt lớn có nét khắc chạy theo mép, vệt bóng chéo và gờ sáng gắt. */
export const METAL = new Set();
/** Vệt bóng chéo trên kim loại. */
const gloss = (x, y) => { const v = (x * 0.55 + y) * 0.075, q = v - Math.floor(v); return q > 0.62 && q < 0.78 ? 0.15 : q > 0.84 && q < 0.89 ? 0.12 : 0; };

const fine = new Map();
/** Chèn sắc trung gian vào ramp để chuyển sáng tối mượt hơn ở độ phân giải cao. */
function refine(cs, k) {
  if (k < 2 || !RES.smooth || cs.length < 2) return cs;
  let r = fine.get(cs); if (r) return r;
  r = []; cs.forEach((c, i) => { r.push(c); if (i + 1 < cs.length) for (let q = 1; q < 4; q++) r.push(c.map((v, j) => Math.round(v + (cs[i + 1][j] - v) * q / 4))); });
  fine.set(cs, r); return r;
}

/** Số điểm vẽ cho mỗi pixel gốc. 1 = vẽ thẳng trên lưới pixel nghệ thuật, lúc xuất mới nhân đôi. smooth: kiểu cũ, chèn sắc trung gian (chỉ còn hiệu ứng dùng). */
export const RES = { k: 1, smooth: false };
export class Cel {
  constructor(w, h, ox, oy, k = RES.k) {
    this.k = k; this.w = w * k; this.h = h * k; this.ox = (ox + 0.5) * k - 0.5; this.oy = (oy + 0.5) * k - 0.5; // ox, oy: ô pixel của gốc (y từ trên xuống)
    w = this.w; h = this.h;
    this.data = new Uint8Array(w * h * 4);
    this.id = new Int16Array(w * h).fill(-1);
    this.glow = new Uint8Array(w * h);
    this.next = 0;
  }
  /** Tô lại các điểm của một hình: fn(x, y) trả về màu hoặc null. */
  recolor(id, fn, glow = 0) {
    for (let py = 0; py < this.h; py++) for (let px = 0; px < this.w; px++) if (this.id[py * this.w + px] === id) {
      const c = fn((px - this.ox) / this.k, (this.oy - py) / this.k); if (c) this.set(px, py, c, 255, id, glow);
    }
  }
  /** Một ô pixel gốc = khối k×k điểm ảnh thật. */
  put(X, Y, c, a = 255, id = -2, glow = 0) { const k = this.k; for (let j = 0; j < k; j++) for (let i = 0; i < k; i++) this.set(X * k + i, Y * k + j, c, a, id, glow); }
  set(px, py, c, a = 255, id = -2, glow = 0) {
    if (px < 0 || py < 0 || px >= this.w || py >= this.h) return;
    const i = py * this.w + px;
    this.data.set([c[0], c[1], c[2], a], i * 4);
    if (id !== -2) this.id[i] = id;
    this.glow[i] = glow;
  }
  dot(x, y, c, glow = 0) { const k = this.k, h = (k - 1) / 2, X = Math.round(this.ox + x * k - h), Y = Math.round(this.oy - y * k - h); for (let j = 0; j < k; j++) for (let i = 0; i < k; i++) this.set(X + i, Y + j, c, 255, this.next, glow); }

  /** Vẽ một hình: sdf(x,y) < 0 ở trong; tone(x,y,nx,ny,d) → 0..1; edge: viền tối của chính bộ phận. */
  shape(sdf, box, colors, o = {}) {
    const id = ++this.next, K = this.k, base = colors.length, src = colors; colors = refine(colors, K); const n = colors.length, e = 0.6 / K;
    const x0 = Math.max(0, Math.floor(this.ox + (box[0] - 2) * K)), x1 = Math.min(this.w - 1, Math.ceil(this.ox + (box[2] + 2) * K));
    const y0 = Math.max(0, Math.floor(this.oy - (box[3] + 2) * K)), y1 = Math.min(this.h - 1, Math.ceil(this.oy - (box[1] - 2) * K));
    const round = o.round ?? 3, bias = o.bias ?? 0, edge = (o.edge ?? 0.9) * (K > 1 ? 0.62 : 1), metal = METAL.has(src) && !o.glow, span = Math.min(box[2] - box[0], box[3] - box[1]), carve = metal && span > 22, rim = !o.glow && !o.noEdge && span > 7;
    for (let py = y0; py <= y1; py++) for (let px = x0; px <= x1; px++) {
      const x = (px - this.ox) / K, y = (this.oy - py) / K, d = sdf(x, y);
      if (d > 0) continue;
      let gx = sdf(x + e, y) - sdf(x - e, y), gy = sdf(x, y + e) - sdf(x, y - e);
      const gl = Math.hypot(gx, gy) || 1; gx /= gl; gy /= gl;
      const k = clamp(1 + d / round, 0, 1), nz = Math.sqrt(Math.max(0, 1 - k * k));
      let t = (gx * k * L[0] + gy * k * L[1] + nz * L[2]) * 0.62 + (metal ? 0.3 : 0.36) + bias;
      if (o.tone) t += o.tone(x, y, d) * (metal ? 0.4 : 1);
      const up = gx * L[0] + gy * L[1];
      if (metal && span > 12) t += gloss(x, y);
      if (carve && d > -4.7 && d < -2.7) t += d > -3.7 ? -0.26 : up < 0 ? 0.16 : 0; // nét khắc quanh tấm giáp
      let c = K > 1 && RES.smooth ? clamp(Math.round((t * base - 0.5) * 4), 0, n - 1) : clamp(Math.floor(t * n), 0, n - 1);
      if (d > -edge && !o.noEdge) { if (gy < 0.35 || gx < -0.2) c = 0; else if (rim) c = Math.min(n - 1, c + (metal ? Math.ceil(n / 3) : 1)); }
      this.set(px, py, colors[c], 255, id, o.glow ?? 0);
    }
    return id;
  }
  /** Khúc chi thon: a→b bán kính r0→r1. */
  limb(a, b, r0, r1, colors, o) {
    const dx = b[0] - a[0], dy = b[1] - a[1], ll = dx * dx + dy * dy || 1;
    const sdf = (x, y) => { const t = clamp(((x - a[0]) * dx + (y - a[1]) * dy) / ll, 0, 1); return Math.hypot(x - a[0] - dx * t, y - a[1] - dy * t) - lerp(r0, r1, t); };
    const r = Math.max(r0, r1);
    return this.shape(sdf, [Math.min(a[0], b[0]) - r, Math.min(a[1], b[1]) - r, Math.max(a[0], b[0]) + r, Math.max(a[1], b[1]) + r], colors, { round: r, ...o });
  }
  ball(c, rx, ry, colors, o) {
    const m = Math.min(rx, ry);
    return this.shape((x, y) => (Math.hypot((x - c[0]) / rx, (y - c[1]) / ry) - 1) * m, [c[0] - rx, c[1] - ry, c[0] + rx, c[1] + ry], colors, { round: m, ...o });
  }
  poly(p, colors, o) {
    const sdf = polySdf(p); let b = [1e9, 1e9, -1e9, -1e9];
    for (const [x, y] of p) b = [Math.min(b[0], x), Math.min(b[1], y), Math.max(b[2], x), Math.max(b[3], y)];
    return this.shape(sdf, b, colors, o);
  }
  line(a, b, c, only = -2) {
    const K = this.k, n = Math.ceil(Math.max(Math.abs(b[0] - a[0]), Math.abs(b[1] - a[1])) * K) || 1;
    for (let i = 0; i <= n; i++) {
      const px = Math.round(this.ox + lerp(a[0], b[0], i / n) * K), py = Math.round(this.oy - lerp(a[1], b[1], i / n) * K);
      if (px < 0 || py < 0 || px >= this.w || py >= this.h) continue;
      if (only !== -2 && this.id[py * this.w + px] !== only) continue;
      this.set(px, py, c);
    }
  }
  /** Viền ngoài 1 px quanh cả nhân vật, giúp đọc rõ trên nền tối lẫn sáng. */
  outline(c) {
    const src = this.data.slice(), { w, h } = this;
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
      const i = (y * w + x) * 4; if (src[i + 3]) continue;
      const on = (X, Y) => X >= 0 && Y >= 0 && X < w && Y < h && src[(Y * w + X) * 4 + 3] === 255;
      if (on(x - 1, y) || on(x + 1, y) || on(x, y - 1) || on(x, y + 1)) this.data.set([...c, 254], i);
    }
    for (let i = 3; i < this.data.length; i += 4) if (this.data[i] === 254) this.data[i] = 255;
  }
}

export function polySdf(p) {
  return (x, y) => {
    let d = 1e9, s = 1;
    for (let i = 0, j = p.length - 1; i < p.length; j = i++) {
      const [xi, yi] = p[i], [xj, yj] = p[j], ex = xj - xi, ey = yj - yi, wx = x - xi, wy = y - yi;
      const t = clamp((wx * ex + wy * ey) / (ex * ex + ey * ey || 1), 0, 1);
      d = Math.min(d, Math.hypot(wx - ex * t, wy - ey * t));
      if ((yi > y) !== (yj > y) && x < ((xj - xi) * (y - yi)) / (yj - yi) + xi) s = -s;
    }
    return s * d;
  };
}
export const add = (a, b) => [a[0] + b[0], a[1] + b[1]];
export const pol = (a, r) => [Math.cos(a * DEG) * r, Math.sin(a * DEG) * r];
export const rot = (p, a) => { const c = Math.cos(a * DEG), s = Math.sin(a * DEG); return [p[0] * c - p[1] * s, p[0] * s + p[1] * c]; };
/** IK hai khúc: trả về khớp giữa; bend = +1 gập về trước. */
export function ik(a, b, l1, l2, bend) {
  let dx = b[0] - a[0], dy = b[1] - a[1], d = Math.hypot(dx, dy) || 0.01; const m = l1 + l2 - 0.05;
  if (d > m) { b = [a[0] + (dx * m) / d, a[1] + (dy * m) / d]; dx = b[0] - a[0]; dy = b[1] - a[1]; d = m; }
  const c = clamp((l1 * l1 + d * d - l2 * l2) / (2 * l1 * d), -1, 1), an = Math.atan2(dy, dx) + Math.acos(c) * bend;
  return { mid: [a[0] + Math.cos(an) * l1, a[1] + Math.sin(an) * l1], end: b };
}
