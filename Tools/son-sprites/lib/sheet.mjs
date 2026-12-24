// Ghép các khung thành sheet PNG + JSON cùng dạng pixelfx để dùng chung bộ nhập của Unity.
import fs from 'node:fs'; import path from 'node:path'; import { pathToFileURL } from 'node:url'; import os from 'node:os';
const PC = process.env.PIXELCORE_DIR || path.join(os.homedir(), '.claude/skills/pixelcore');
const { encodePNG } = await import(pathToFileURL(path.join(PC, 'scripts/lib/png.mjs')).href);
export { encodePNG };
export function saveSheet(dir, name, cels, { fps, loop, pivot, id }) {
  const { w, h, k = 1 } = cels[0], cols = Math.min(cels.length, Math.floor(4096 / w)), rows = Math.ceil(cels.length / cols);
  const W = w * cols, H = h * rows, data = new Uint8Array(W * H * 4), frames = [];
  cels.forEach((c, i) => {
    const X = (i % cols) * w, Y = Math.floor(i / cols) * h;
    for (let y = 0; y < h; y++) data.set(c.data.subarray(y * w * 4, (y + 1) * w * 4), ((Y + y) * W + X) * 4);
    frames.push({ filename: `${name}_${i}`, frame: { x: X, y: Y, w, h } });
  });
  fs.mkdirSync(dir, { recursive: true });
  fs.writeFileSync(path.join(dir, `${name}.png`), encodePNG({ width: W, height: H, data }));
  fs.writeFileSync(path.join(dir, `${name}.json`), JSON.stringify({ frames, meta: { image: `${name}.png`, size: { w: W, h: H }, pixelfx: { id: id || `son-sprites/${name}`, fps, loop, ppu: 16 * k, pivot: pivot.map((v) => v * k), ...(cels[0].hand ? { hands: cels.flatMap((c) => c.hand) } : {}) } } }, null, 1));
}
/** Ảnh xem thử: nhiều hàng khung phóng to trên nền màu. */
export function contact(file, rows, scale = 3, bg = [58, 54, 70]) {
  const pad = 2, W = Math.max(...rows.map((r) => r.reduce((s, c) => s + c.w + pad, pad))), H = rows.reduce((s, r) => s + Math.max(...r.map((c) => c.h)) + pad, pad);
  const out = new Uint8Array(W * scale * H * scale * 4);
  for (let i = 0; i < out.length; i += 4) out.set([...bg, 255], i);
  let y0 = pad;
  for (const r of rows) { let x0 = pad; for (const c of r) {
    for (let y = 0; y < c.h; y++) for (let x = 0; x < c.w; x++) { const k = (y * c.w + x) * 4; if (!c.data[k + 3]) continue;
      for (let sy = 0; sy < scale; sy++) for (let sx = 0; sx < scale; sx++) out.set([c.data[k], c.data[k + 1], c.data[k + 2], 255], (((y0 + y) * scale + sy) * W * scale + (x0 + x) * scale + sx) * 4); }
    x0 += c.w + pad; } y0 += Math.max(...r.map((c) => c.h)) + pad; }
  fs.mkdirSync(path.dirname(file), { recursive: true });
  fs.writeFileSync(file, encodePNG({ width: W * scale, height: H * scale, data: out }));
}
