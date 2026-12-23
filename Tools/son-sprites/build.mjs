// node Tools/son-sprites/build.mjs [actor ...] [--preview dir]  → Art/Sprites/<Actor>/*.png + json
import path from 'node:path'; import { fileURLToPath } from 'node:url'; import fs from 'node:fs';
import { saveSheet, contact } from './lib/sheet.mjs';
const here = path.dirname(fileURLToPath(import.meta.url)), out = path.resolve(here, '../../Assets/_Project/Art/Sprites/Generated');
const args = process.argv.slice(2), pi = args.indexOf('--preview'), prev = pi >= 0 ? args.splice(pi, 2)[1] : null, only = args.includes('--dry') ? (args.splice(args.indexOf('--dry'), 1), true) : false;
const list = args.length ? args : fs.readdirSync(path.join(here, 'actors')).map((f) => f.replace('.mjs', ''));
for (const a of list) {
  const m = await import(`./actors/${a}.mjs`), rows = [];
  for (const [n, k] of Object.entries(m.CLIPS)) { const cels = k.make(); rows.push(cels); const cell = k.cell || m.CELL; if (!only) saveSheet(out, `${a}_${n}`, cels, { fps: k.fps, loop: k.loop, pivot: [cell.ox + 0.5, cell.oy + 1] }); }
  if (prev) contact(path.join(prev, `${a}.png`), rows, m.PREVIEW || 2);
  console.log(a, rows.length, 'clip');
}
