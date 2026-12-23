// node Tools/son-art/build-backdrops.mjs [Chủ đề…] [--preview dir] [--dry]  → Assets/_Project/Art/Backdrops/<Chủ đề>_<lớp>.png
import path from 'node:path'; import { fileURLToPath, pathToFileURL } from 'node:url'; import fs from 'node:fs'; import { Buf, flat, mod, clamp } from './lib/buf.mjs';
const here = path.dirname(fileURLToPath(import.meta.url)), OUT = path.resolve(here, '../../Assets/_Project/Art/Backdrops'), a = process.argv.slice(2);
const pi = a.indexOf('--preview'), prev = pi >= 0 ? a.splice(pi, 2)[1] : null, dry = a.includes('--dry'), want = a.filter((x) => !x.startsWith('--'));
const all = {}; for (const f of fs.readdirSync(path.join(here, 'backdrops'))) Object.assign(all, await import(pathToFileURL(path.join(here, 'backdrops', f)).href));
export const LAYERS = ['sky', 'far', 'mid', 'near'];
for (const n of want.length ? want : Object.keys(all).filter((k) => /^[A-Z]/.test(k))) {
  const t = Date.now(), o = all[n](); if (!dry) for (const l of LAYERS) o[l].save(path.join(OUT, `${n}_${l}.png`));
  if (prev) { const W = 960, H = 540, b = new Buf(W, H); for (const sx of [0]) for (const l of LAYERS) { const s = o[l], u = s.h / 42; for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const X = mod(Math.floor((x / 16 + (l === 'sky' ? 0 : 6)) * u), s.w), Y = clamp(Math.floor((y / 16 + 4.1) * u), 0, s.h - 1), i = (Y * s.w + X) * 4, k = s.d[i + 3]; if (k > 0) b.px(x, y, s.d[i] / k, s.d[i + 1] / k, s.d[i + 2] / k, k); } } b.save(path.join(prev, `bd_${n}.png`)); }
  console.log(n, Date.now() - t, 'ms');
}
