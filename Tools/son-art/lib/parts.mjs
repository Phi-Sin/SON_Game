// Đóng gói các khúc của boss khổng lồ thành một atlas Props_<tên>, kèm bản ghép thử tư thế đứng (--preview dir). 32 px = 1 u, gốc mỗi khúc là khớp nối.
import path from 'node:path'; import fs from 'node:fs'; import { fileURLToPath } from 'node:url';
import { Buf, mix, hex } from './sky.mjs'; import * as A from './things.mjs';
const here = path.dirname(fileURLToPath(import.meta.url)), OUT = path.resolve(here, '../../../Assets/_Project/Art/Props'), { box } = A, S = Math.sin, C = Math.cos;
export function parts({ moss = null, rim = hex(0xffd8a0) } = {}) {
const items = [];
const add = (n, w, h, ox, oy, fn, o = {}) => { const b = new Buf(w, h); fn(b); A.finish(b, { moss: o.moss ? moss : null, cover: 0.44, depth: 12, rim, rimK: 0.7, foot: 0, seed: n.length + 5, keep: true }); let edge = 0; for (let y = 0; y < h; y++) if (b.d[y * w * 4 + 3] > 0.05 || b.d[(y * w + w - 1) * 4 + 3] > 0.05) edge = 1; for (let x = 0; x < w; x++) if (b.d[x * 4 + 3] > 0.05 || b.d[((h - 1) * w + x) * 4 + 3] > 0.05) edge = 1; if (edge) console.log('  ! chạm mép', n); items.push({ n, b, w, h, ox, oy: h - oy, lamps: (b.lamps ?? []).map(([x, y, r, c]) => ({ x: (x - ox) / 32, y: (oy - y) / 32, r: r / 32, cr: c[0], cg: c[1], cb: c[2] })) }); };
const publish = (name) => {
const args = process.argv.slice(2), pi = args.indexOf('--preview'), prev = pi >= 0 ? args[pi + 1] : null;
items.sort((a, c) => c.h - a.h); const AW = 2048; let x = 2, y = 2, rh = 0; for (const i of items) { if (x + i.w + 2 > AW) { x = 2; y += rh + 4; rh = 0; } i.x = x; i.y = y; x += i.w + 4; rh = Math.max(rh, i.h); } const AH = Math.ceil((y + rh + 2) / 64) * 64;
const at = new Buf(AW, AH); for (const i of items) at.over(i.b, 1, i.x, i.y); console.log(name, AW + 'x' + AH, items.map((i) => i.n).join(' '));
if (!args.includes('--dry')) { at.save(path.join(OUT, `Props_${name}.png`)); fs.writeFileSync(path.join(OUT, `Props_${name}.json`), JSON.stringify({ w: AW, h: AH, items: items.map(({ n, x, y, w, h, ox, oy, lamps }) => ({ n, x, y, w, h, ox, oy, k: 'part', act: '', vx: 0, vy: 0, lamps })) })); }
if (prev) { // ghép thử tư thế đứng, thu nhỏ một nửa
  const p = new Buf(2400, 1500); p.fill((x, y) => mix(hex(0x4a3438), hex(0xc88858), y / 1500)); const G = Object.fromEntries(items.map((i) => [i.n, i])), put = (n, X, Y, an = 0, flip = 1) => { const i = G[n], oy = i.h - i.oy, R = Math.hypot(i.w, i.h), c = C(-an), s = S(-an); for (let y = Math.max(0, Math.floor(Y - R)); y < Math.min(p.h, Y + R); y++) for (let x = Math.max(0, Math.floor(X - R)); x < Math.min(p.w, X + R); x++) { const dx = (x - X), dy = y - Y, u = Math.round((dx * c - dy * s) * flip + i.ox), v = Math.round(dx * s + dy * c + oy); if (u < 0 || v < 0 || u >= i.w || v >= i.h) continue; const k = (v * i.w + u) * 4, a = i.b.d[k + 3]; if (a > 0.01) p.px(x, y, i.b.d[k] / a, i.b.d[k + 1] / a, i.b.d[k + 2] / a, a); } };
  const cx = 1200, hip = 1500; for (const d of [-1, 1]) { put('upper', cx + d * 400, hip - 600, -d * 0.6, d); } put('torso', cx, hip); put('core', cx, hip - 508); put('jaw', cx, hip - 800 + 0); put('head', cx, hip - 740); for (const d of [-1, 1]) { const e = [cx + d * 620, hip - 285]; put('fore', ...e, -d * 0.12, d); put(d < 0 ? 'fist' : 'palm', e[0] + d * 48, e[1] + 395 - 330, 0, d); put('pauldron', cx + d * 400, hip - 640, d * 0.12, d); put('weak', cx + d * 430, hip - 690); put('weak', e[0], e[1]); } put('weak', cx, hip - 1100); p.shape(1186, 1420, 1214, 1500, box(1200, 1460, 14, 40, 10), () => [0.05, 0.05, 0.08]); p.half().save(path.join(prev, `boss_${name}.png`)); }
};
return { add, publish };
}
