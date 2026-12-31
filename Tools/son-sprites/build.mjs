// node Tools/son-sprites/build.mjs [actor ...] [--preview dir] [--dry]  → Art/Sprites/Generated/*.png + json
// Vẽ trên lưới 16 px = 1 u rồi nhân đôi điểm ảnh (sheet vẫn 32 px = 1 u). SMOOTH: hiệu ứng mềm như quầng sáng, giữ nét mịn cũ.
import path from 'node:path'; import { fileURLToPath } from 'node:url'; import fs from 'node:fs';
import { saveSheet, contact } from './lib/sheet.mjs'; import { RES } from './lib/raster.mjs'; import { crisp } from '../son-art/lib/pixel.mjs';
const here = path.dirname(fileURLToPath(import.meta.url)), out = path.resolve(here, '../../Assets/_Project/Art/Sprites/Generated');
const args = process.argv.slice(2), pi = args.indexOf('--preview'), prev = pi >= 0 ? args.splice(pi, 2)[1] : null, only = args.includes('--dry') ? (args.splice(args.indexOf('--dry'), 1), true) : false;
const list = args.length ? args : fs.readdirSync(path.join(here, 'actors')).map((f) => f.replace('.mjs', ''));
/** Phần nguyên tố, vòng thần khí của vũ khí và khung sáng của đạn: hình trắng, game nhuộm màu. */
const mask = (a, n, i) => (a === 'weapon' && /_(el|myth)$/.test(n)) || (a === 'shot' && i === 1);
for (const a of list) {
  const m = await import(`./actors/${a}.mjs`), rows = [];
  for (const [n, k] of Object.entries(m.CLIPS)) { const smooth = k.smooth ?? m.SMOOTH; RES.smooth = !!smooth; RES.k = smooth ? 2 : 1; const cels = smooth ? k.make() : k.make().map((c, i) => crisp(c, k.up ?? 2, mask(a, n, i))); rows.push(cels); const cell = k.cell || m.CELL; if (!only) saveSheet(out, `${a}_${n}`, cels, { fps: k.fps, loop: k.loop, pivot: [cell.ox + 0.5, cell.oy + 1] }); }
  if (prev) contact(path.join(prev, `${a}.png`), rows, m.PREVIEW || 2);
  console.log(a, rows.length, 'clip');
}
