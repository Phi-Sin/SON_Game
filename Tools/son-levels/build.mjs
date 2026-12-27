// node Tools/son-levels/build.mjs [--preview dir]  → Assets/_Project/Data/Levels/ch<chương>/<Khu>.json
import fs from 'node:fs'; import path from 'node:path'; import { fileURLToPath } from 'node:url';
import { AREAS } from './levels.mjs'; import { addStory } from './story.mjs'; import { encodePNG } from '../son-sprites/lib/sheet.mjs';
const here = path.dirname(fileURLToPath(import.meta.url)), OUT = path.resolve(here, '../../Assets/_Project/Data/Levels');
const i = process.argv.indexOf('--preview'), dir = i > 0 ? process.argv[i + 1] : null; const total = {};
for (const f of AREAS) {
  const c = f().crop(), j = addStory(c.json()), to = path.join(OUT, 'ch' + c.chapter); fs.mkdirSync(to, { recursive: true }); fs.writeFileSync(path.join(to, c.name + '.json'), JSON.stringify(j));
  const en = j.ents.filter((e) => e.t === 'enemy').length + j.ents.filter((e) => e.t === 'zone').reduce((a, z) => a + z.waves.split(/[+|]/).length, 0); total[c.name] = [c.w, c.h, en, j.ents.length];
  if (dir) { const S = 6, W = c.w * S, H = c.h * S, d = new Uint8Array(W * H * 4); const col = { '#': [70, 66, 84], '.': [28, 26, 38], ' ': [46, 66, 90], '-': [200, 150, 70], '^': [230, 60, 60], v: [230, 60, 60], '~': [90, 210, 90] };
    const px = (x, y, k) => { if (x >= 0 && y >= 0 && x < W && y < H) d.set([...k, 255], ((H - 1 - y) * W + x) * 4); };
    for (let y = 0; y < c.h; y++) for (let x = 0; x < c.w; x++) for (let b = 0; b < S; b++) for (let a = 0; a < S; a++) { const ch = c.g[y][x]; px(x * S + a, y * S + b, ch === '-' && b < 4 ? col['.'] : col[ch]); }
    const ec = { enemy: [255, 80, 80], entry: [80, 255, 120], exit: [255, 255, 255], shrine: [255, 140, 220], gate: [255, 200, 0], zone: [255, 0, 255], npc: [0, 255, 255], stele: [150, 150, 255], saw: [255, 120, 0], press: [255, 120, 0], magnet: [120, 120, 255], vent: [255, 160, 60], gearplat: [255, 230, 120], crumble: [180, 120, 60], ore: [200, 220, 255], ability: [0, 255, 0], prop: [100, 96, 110], lamp: [255, 230, 150], hang: [255, 230, 150] };
    for (const e of j.ents) { const k = ec[e.t] ?? [240, 240, 240], X = Math.round(e.x / 2 * S), Y = Math.round(e.y / 2 * S); const r = e.t === 'prop' || e.t === 'lamp' || e.t === 'hang' ? 1 : 3; for (let b = 0; b < r * 2; b++) for (let a = -r; a < r; a++) px(X + a, Y + b, k); }
    for (const r of j.rooms) { for (let x = r.x / 2 * S; x < (r.x + r.w) / 2 * S; x++) { px(x, r.y / 2 * S, [255, 255, 0]); px(x, (r.y + r.h) / 2 * S - 1, [255, 255, 0]); } for (let y = r.y / 2 * S; y < (r.y + r.h) / 2 * S; y++) { px(r.x / 2 * S, y, [255, 255, 0]); px((r.x + r.w) / 2 * S - 1, y, [255, 255, 0]); } }
    fs.writeFileSync(path.join(dir, `lv_${c.name}.png`), encodePNG({ width: W, height: H, data: d })); }
}
console.table(total);
