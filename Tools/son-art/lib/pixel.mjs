// Bước "họa sĩ pixel": biến hình tô mượt thành pixel art. Mỗi điểm ảnh nghệ thuật = f×f điểm của sheet nên kích thước, gốc và khớp nối trong game giữ nguyên.
// 1 thu nhỏ theo khối, bỏ mép mờ → 2 tăng tương phản cục bộ, bóng ngả tím, sáng ngả ấm → 3 bảng màu ít sắc chung cho cả con → 4 dọn điểm lẻ → 5 nét viền tối cùng tông.
const clamp = (v, a = 0, b = 1) => (v < a ? a : v > b ? b : v), step = (a, b, v) => { v = clamp((v - a) / (b - a)); return v * v * (3 - 2 * v); };
const LIN = new Float32Array(256); for (let i = 0; i < 256; i++) { const c = i / 255; LIN[i] = c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4; }
const gam = (c) => Math.round(255 * clamp(c <= 0.0031308 ? c * 12.92 : 1.055 * Math.max(0, c) ** (1 / 2.4) - 0.055));
export function lab(r, g, b, o, i) { r = LIN[r]; g = LIN[g]; b = LIN[b]; const l = Math.cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b), m = Math.cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b), s = Math.cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b); o[i] = 0.2104542553 * l + 0.793617785 * m - 0.0040720468 * s; o[i + 1] = 1.9779984951 * l - 2.428592205 * m + 0.4505937099 * s; o[i + 2] = 0.0259040371 * l + 0.7827717662 * m - 0.808675766 * s; }
export function rgb(L, a, b) { const l = (L + 0.3963377774 * a + 0.2158037573 * b) ** 3, m = (L - 0.1055613458 * a - 0.0638541728 * b) ** 3, s = (L - 0.0894841775 * a - 1.291485548 * b) ** 3; return [gam(4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s), gam(-1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s), gam(-0.0041960863 * l - 0.7034186147 * m + 1.707614701 * s)]; }

/** Thu nhỏ f lần: khối phủ quá nửa thì đặc hẳn; màu lấy trung bình phần đặc. → { w, h, lab, on } */
export function shrink(data, w, h, f) {
  const W = Math.floor(w / f), H = Math.floor(h / f), o = new Float32Array(W * H * 3), on = new Uint8Array(W * H), t = [0, 0, 0];
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    let A = 0, r = 0, g = 0, b = 0; for (let j = 0; j < f; j++) for (let i = 0; i < f; i++) { const p = ((y * f + j) * w + x * f + i) * 4, a = data[p + 3]; if (a < 64) continue; A += a; r += data[p] * a; g += data[p + 1] * a; b += data[p + 2] * a; }
    if (A < 255 * f * f * 0.42) continue; const k = y * W + x; on[k] = 1; lab(Math.round(r / A), Math.round(g / A), Math.round(b / A), t, 0); o[k * 3] = t[0]; o[k * 3 + 1] = t[1]; o[k * 3 + 2] = t[2];
  }
  return { w: W, h: H, lab: o, on };
}
/** Tương phản cục bộ và lệch sắc theo độ sáng. */
export function grade(im, { sharp = 0.75, r = 2, gain = 1.12, cool = 1, sat = 1.1 } = {}) {
  const { w, h, on } = im, src = im.lab, out = new Float32Array(src.length);
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const k = y * w + x; if (!on[k]) continue; let s = 0, n = 0; for (let j = -r; j <= r; j++) for (let i = -r; i <= r; i++) { const X = x + i, Y = y + j; if (X < 0 || Y < 0 || X >= w || Y >= h || !on[Y * w + X]) continue; s += src[(Y * w + X) * 3]; n++; }
    const l0 = src[k * 3]; let l = l0 + (l0 - s / n) * sharp; l = clamp(0.47 + (l - 0.47) * gain, 0.1, 0.99); const d = step(0.55, 0.15, l) * cool, u = step(0.62, 0.95, l) * cool, c = sat;
    out[k * 3] = l; out[k * 3 + 1] = src[k * 3 + 1] * c + d * 0.014; out[k * 3 + 2] = src[k * 3 + 2] * c - d * 0.03 + u * 0.016;
  }
  im.lab = out; return im;
}
/** Bảng màu chung của nhiều khung: chia đôi trung vị rồi k-means; màu rực được tính nặng hơn để đốm sáng không bị nuốt. */
export function palette(ims, n) {
  const pts = []; let tot = 0; for (const m of ims) for (let k = 0; k < m.on.length; k++) tot += m.on[k]; const st = Math.max(1, Math.floor(tot / 24000)); let c = 0;
  for (const m of ims) for (let k = 0; k < m.on.length; k++) if (m.on[k] && c++ % st === 0) { const L = m.lab[k * 3], a = m.lab[k * 3 + 1], b = m.lab[k * 3 + 2]; pts.push([L, a * 1.5, b * 1.5, 1 + 18 * Math.max(0, Math.hypot(a, b) - 0.08) * (0.4 + 0.6 * L) + 3 * Math.max(0, L - 0.8)]); }
  if (!pts.length) return [];
  let boxes = [pts]; const size = (q) => { let v = 0, ax = 0; for (let i = 0; i < 3; i++) { let m = 0, W = 0, s = 0; for (const p of q) { m += p[i] * p[3]; W += p[3]; } m /= W; for (const p of q) s += (p[i] - m) ** 2 * p[3]; if (s > v) { v = s; ax = i; } } return [v, ax]; };
  let info = [size(pts)]; while (boxes.length < n) { let b = 0; for (let i = 1; i < boxes.length; i++) if (info[i][0] > info[b][0]) b = i; if (boxes[b].length < 2 || info[b][0] < 1e-6) break; const ax = info[b][1], q = boxes[b].slice().sort((p, r) => p[ax] - r[ax]), h = q.length >> 1; boxes.splice(b, 1, q.slice(0, h), q.slice(h)); info.splice(b, 1, size(boxes[b]), size(boxes[b + 1])); }
  let cs = boxes.map((q) => { const s = [0, 0, 0, 0]; for (const p of q) { for (let i = 0; i < 3; i++) s[i] += p[i] * p[3]; s[3] += p[3]; } return [s[0] / s[3], s[1] / s[3], s[2] / s[3]]; });
  for (let it = 0; it < 8; it++) { const s = cs.map(() => [0, 0, 0, 0]); for (const p of pts) { let bd = 9, bi = 0; for (let i = 0; i < cs.length; i++) { const d = (p[0] - cs[i][0]) ** 2 + (p[1] - cs[i][1]) ** 2 + (p[2] - cs[i][2]) ** 2; if (d < bd) { bd = d; bi = i; } } const q = s[bi]; q[0] += p[0] * p[3]; q[1] += p[1] * p[3]; q[2] += p[2] * p[3]; q[3] += p[3]; } cs = cs.map((k, i) => (s[i][3] ? [s[i][0] / s[i][3], s[i][1] / s[i][3], s[i][2] / s[i][3]] : k)); }
  return cs;
}
/** Gán màu gần nhất rồi dọn điểm lẻ; điểm sáng hẳn (mắt, đinh tán, tia lóe) thì giữ. */
export function snap(im, cs) {
  const { w, h, on, lab: L } = im, id = new Int16Array(w * h).fill(-1);
  for (let k = 0; k < on.length; k++) if (on[k]) { let bd = 9, bi = 0; const l = L[k * 3], a = L[k * 3 + 1] * 1.5, b = L[k * 3 + 2] * 1.5; for (let i = 0; i < cs.length; i++) { const d = (l - cs[i][0]) ** 2 + (a - cs[i][1]) ** 2 + (b - cs[i][2]) ** 2; if (d < bd) { bd = d; bi = i; } } id[k] = bi; }
  for (let p = 0; p < 2; p++) { const s = id.slice(); for (let y = 1; y < h - 1; y++) for (let x = 1; x < w - 1; x++) { const k = y * w + x, c = s[k]; if (c < 0) continue; const q = [s[k - 1], s[k + 1], s[k - w], s[k + w]]; if (q.includes(c)) continue; let same = 0; for (const j of [-w - 1, -w + 1, w - 1, w + 1]) if (s[k + j] === c) same++; if (same > 1) continue; const cnt = {}; let bi = -1, bn = 0; for (const v of q) if (v >= 0) { cnt[v] = (cnt[v] ?? 0) + 1; if (cnt[v] > bn) { bn = cnt[v]; bi = v; } } if (bi >= 0 && bn >= 2 && cs[c][0] - cs[bi][0] < 0.2) id[k] = bi; } }
  im.id = id; im.cs = cs; return im;
}
/** Ghi ra RGBA cỡ gốc: nét viền ngoài 1 điểm, tối và cùng tông với phần nó ôm. */
export function emit(im, W, H, f, { line = 1 } = {}) {
  const { w, h, id, cs } = im, out = new Uint8Array(W * H * 4), col = cs.map((c) => rgb(c[0], c[1] / 1.5, c[2] / 1.5)), ink = cs.map((c) => rgb(0.09 + c[0] * 0.13, c[1] / 1.5 * 0.4 + 0.006, c[2] / 1.5 * 0.35 - 0.02));
  const put = (x, y, c) => { for (let j = 0; j < f; j++) for (let i = 0; i < f; i++) { const p = ((y * f + j) * W + x * f + i) * 4; out[p] = c[0]; out[p + 1] = c[1]; out[p + 2] = c[2]; out[p + 3] = 255; } };
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const c = id[y * w + x]; if (c >= 0) { put(x, y, col[c]); continue; } if (!line) continue; let n = -1; for (const [i, j] of [[0, 1], [-1, 0], [1, 0], [0, -1]]) { const X = x + i, Y = y + j; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; const v = id[Y * w + X]; if (v >= 0) { n = v; break; } } if (n >= 0) put(x, y, ink[n]); }
  return bleed(out, W, H);
}
/** Màu lan ra ngoài mép (alpha 0) để bộ lọc của game không kéo viền đen. */
function bleed(o, w, h) { for (let pass = 0; pass < 3; pass++) { const s = o.slice(); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = (y * w + x) * 4; if (s[i] | s[i + 1] | s[i + 2] | s[i + 3]) continue; for (const [a, b] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const X = x + a, Y = y + b; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; const j = (Y * w + X) * 4; if (s[j] | s[j + 1] | s[j + 2]) { o[i] = s[j]; o[i + 1] = s[j + 1]; o[i + 2] = s[j + 2]; break; } } } } return o; }
/** Cả bộ khung của một con: frames = [{ data (RGBA 8 bit), w, h }] → mảng RGBA cùng cỡ, chung bảng màu. */
export function pixelate(frames, { f = 2, up = f, colors = 28, line = 1, ...o } = {}) { const ims = frames.map((c) => grade(shrink(c.data, c.w, c.h, f), o)), cs = palette(ims, colors); return ims.map((m) => emit(snap(m, cs), m.w * up, m.h * up, up, { line })); }
/** Nhiều Buf của tranh cọ (32 px = 1 u) → pixel art cỡ 16 px = 1 u, chung một bảng màu; đặt kết quả vào b.out. */
export function pixelBufs(bufs, o = {}) { const fs = bufs.map((b) => ({ w: b.w, h: b.h, data: b.bytes(false) })), r = pixelate(fs, o); bufs.forEach((b, i) => { b.out = pad(r[i], b.w, b.h); const d = b.d; for (let k = 0; k < d.length; k += 4) { const a = b.out[k + 3] / 255; d[k] = b.out[k] / 255 * a; d[k + 1] = b.out[k + 1] / 255 * a; d[k + 2] = b.out[k + 2] / 255 * a; d[k + 3] = a; } }); }
/** Cỡ lẻ thì chừa lại một hàng trống ở mép. */
function pad(o, w, h) { const W = w - (w % 2), H = h - (h % 2); if (o.length === w * h * 4) return o; const r = new Uint8Array(w * h * 4); for (let y = 0; y < H; y++) r.set(o.subarray(y * W * 4, (y + 1) * W * 4), y * w * 4); return r; }
const TONE = new Map();
/** Lệch sắc theo độ sáng cho hình đã vẽ sẵn trên lưới pixel (son-sprites): đổi từng màu một nên bảng màu giữ nguyên qua mọi khung, rồi nhân đôi điểm ảnh. plain: mặt nạ trắng nhuộm màu lúc chạy, giữ nguyên màu. */
export function crisp(c, up = 2, plain = false) {
  const W = c.w * up, H = c.h * up, out = new Uint8Array(W * H * 4), im = { w: 1, h: 1, on: [1], lab: new Float32Array(3) };
  for (let y = 0; y < c.h; y++) for (let x = 0; x < c.w; x++) { const p = (y * c.w + x) * 4, a = c.data[p + 3]; if (!a) continue; const key = (c.data[p] << 16) | (c.data[p + 1] << 8) | c.data[p + 2]; let q = plain ? [c.data[p], c.data[p + 1], c.data[p + 2]] : TONE.get(key);
    if (!q) { im.lab = new Float32Array(3); lab(c.data[p], c.data[p + 1], c.data[p + 2], im.lab, 0); grade(im, { sharp: 0, gain: 1.06, sat: 1.08 }); TONE.set(key, (q = rgb(im.lab[0], im.lab[1], im.lab[2]))); }
    for (let j = 0; j < up; j++) for (let i = 0; i < up; i++) { const o = ((y * up + j) * W + x * up + i) * 4; out[o] = q[0]; out[o + 1] = q[1]; out[o + 2] = q[2]; out[o + 3] = a; } }
  return { w: W, h: H, k: c.k * up, data: bleed(out, W, H), hand: c.hand };
}
