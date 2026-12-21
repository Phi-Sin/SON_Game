// node tools/recompose.mjs <dir> [frame]  — rebuilds the frame from manifest layers + animation phase, compares with preview.png
import fs from 'node:fs';
import path from 'node:path';
import { encodePNG, decodePNG } from 'file:///C:/Users/Phi/.claude/skills/pixelcore/scripts/lib/png.mjs';
const dir = process.argv[2], k = Number(process.argv[3] || 0);
const M = JSON.parse(fs.readFileSync(path.join(dir, 'manifest.json'), 'utf8'));
const [W, H] = M.size, out = new Uint8Array(W * H * 4);
const over = (img, ox, oy, fw, fx) => { for (let y = 0; y < img.height; y++) for (let x = 0; x < fw; x++) { const s = (y * img.width + fx + x) * 4; if (!img.data[s + 3]) continue; const X = ox + x, Y = oy + y; if (X < 0 || Y < 0 || X >= W || Y >= H) continue; out.set(img.data.subarray(s, s + 4), (Y * W + X) * 4); } };
for (const l of M.layers) {
  over(decodePNG(fs.readFileSync(path.join(dir, l.src))), 0, 0, W, 0);
  for (const a of M.animations.filter((a) => a.after === l.name)) over(decodePNG(fs.readFileSync(path.join(dir, a.src))), a.x, a.y, a.w, (k % a.frames) * a.w);
}
fs.writeFileSync(path.join(dir, `_recomposed${k}.png`), encodePNG({ width: W, height: H, data: out }));
if (k === 0 && fs.existsSync(path.join(dir, 'preview.png'))) {
  const p = decodePNG(fs.readFileSync(path.join(dir, 'preview.png'))); let diff = 0;
  for (let i = 0; i < W * H; i++) if (Math.abs(p.data[i * 4] - out[i * 4]) + Math.abs(p.data[i * 4 + 1] - out[i * 4 + 1]) + Math.abs(p.data[i * 4 + 2] - out[i * 4 + 2]) > 24) diff++;
  console.log(dir, 'px differing from preview:', (diff / (W * H) * 100).toFixed(2) + '%');
}
