// Đóng gói các khúc của boss khổng lồ thành một atlas Props_<tên>, kèm bản ghép thử tư thế đứng (--preview dir). 32 px = 1 u, gốc mỗi khúc là khớp nối.
import path from 'node:path'; import fs from 'node:fs'; import { fileURLToPath } from 'node:url';
import { Buf, mix, hex } from './sky.mjs'; import * as A from './things.mjs'; import { pixelBufs, pixelate } from './pixel.mjs'; import { png } from './buf.mjs';
const here = path.dirname(fileURLToPath(import.meta.url)), OUT = path.resolve(here, '../../../Assets/_Project/Art/Props'), { box } = A, S = Math.sin, C = Math.cos;
A.STYLE.px = true;
/** Tên người nói trong lời thoại (Tools/son-story/cast.mjs): chân dung face_<id> cắt từ bản ghép, cùng cỡ với chân dung NPC. */
const FACE = { Colossus: 'goblin', Vien: 'vien', Ret: 'ret', Megalo: 'megalo', Phuong: 'phuong', HonMang: 'than' }, FW = 168, FH = 120, UP = 4;
export function parts({ moss = null, rim = hex(0xffd8a0) } = {}) {
const items = [];
const add = (n, w, h, ox, oy, fn, o = {}) => { const b = new Buf(w, h); fn(b); A.finish(b, { moss: o.moss ? moss : null, cover: 0.44, depth: 12, rim, rimK: 0.35, foot: 0, seed: n.length + 5, keep: true }); let edge = 0; for (let y = 0; y < h; y++) if (b.d[y * w * 4 + 3] > 0.05 || b.d[(y * w + w - 1) * 4 + 3] > 0.05) edge = 1; for (let x = 0; x < w; x++) if (b.d[x * 4 + 3] > 0.05 || b.d[((h - 1) * w + x) * 4 + 3] > 0.05) edge = 1; if (edge) console.log('  ! chạm mép', n); items.push({ n, b, w, h, ox, oy: h - oy, lamps: (b.lamps ?? []).map(([x, y, r, c]) => ({ x: (x - ox) / 32, y: (oy - y) / 32, r: r / 32, cr: c[0], cg: c[1], cb: c[2] })) }); };
const publish = (name) => {
const args = process.argv.slice(2), pi = args.indexOf('--preview'), prev = pi >= 0 ? args[pi + 1] : null;
pixelBufs(items.map((i) => i.b), { colors: 56 }); items.sort((a, c) => c.h - a.h); const AW = 2048; let x = 2, y = 2, rh = 0; for (const i of items) { if (x + i.w + 2 > AW) { x = 2; y += rh + 4; rh = 0; } i.x = x; i.y = y; x += i.w + 4; rh = Math.max(rh, i.h); } const AH = Math.ceil((y + rh + 2) / 64) * 64;
const at = new Buf(AW, AH); for (const i of items) at.over(i.b, 1, i.x, i.y); console.log(name, AW + 'x' + AH, items.map((i) => i.n).join(' '));
if (!args.includes('--dry')) { at.save(path.join(OUT, `Props_${name}.png`), false); fs.writeFileSync(path.join(OUT, `Props_${name}.json`), JSON.stringify({ w: AW, h: AH, items: items.map(({ n, x, y, w, h, ox, oy, lamps }) => ({ n, x, y, w, h, ox, oy, k: 'part', act: '', vx: 0, vy: 0, lamps })) })); }
// ghép tư thế đứng: thu nhỏ một nửa để xem thử, cắt nửa người trên làm chân dung hộp thoại
const pose = (p) => { const G = Object.fromEntries(items.map((i) => [i.n, i])), put = (n, X, Y, an = 0, flip = 1) => { const i = G[n], oy = i.h - i.oy, R = Math.hypot(i.w, i.h), c = C(-an), s = S(-an); for (let y = Math.max(0, Math.floor(Y - R)); y < Math.min(p.h, Y + R); y++) for (let x = Math.max(0, Math.floor(X - R)); x < Math.min(p.w, X + R); x++) { const dx = (x - X), dy = y - Y, u = Math.round((dx * c - dy * s) * flip + i.ox), v = Math.round(dx * s + dy * c + oy); if (u < 0 || v < 0 || u >= i.w || v >= i.h) continue; const k = (v * i.w + u) * 4, a = i.b.d[k + 3]; if (a > 0.01) p.px(x, y, i.b.d[k] / a, i.b.d[k + 1] / a, i.b.d[k + 2] / a, a); } };
  const cx = 1200, hip = 1500; for (const d of [-1, 1]) { put('upper', cx + d * 400, hip - 600, -d * 0.6, d); } put('torso', cx, hip); put('core', cx, hip - 508); put('jaw', cx, hip - 800 + 0); put('head', cx, hip - 740); for (const d of [-1, 1]) { const e = [cx + d * 620, hip - 285]; put('fore', ...e, -d * 0.12, d); put(d < 0 ? 'fist' : 'palm', e[0] + d * 48, e[1] + 395 - 330, 0, d); put('pauldron', cx + d * 400, hip - 640, d * 0.12, d); put('weak', cx + d * 430, hip - 690); put('weak', e[0], e[1]); } put('weak', cx, hip - 1100); return p; };
if (!args.includes('--dry') && FACE[name]) { const p = pose(new Buf(2400, 1500)), all = p.bytes(false), w = FW * 8, h = FH * 8, X = 1200 - w / 2, Y = 170, cut = new Uint8Array(w * h * 4); for (let y = 0; y < h; y++) cut.set(all.subarray(((Y + y) * 2400 + X) * 4, ((Y + y) * 2400 + X + w) * 4), y * w * 4);
  const [d] = pixelate([{ data: cut, w, h }], { f: 8, up: UP, colors: 36, sharp: 0.55 }), n = `face_${FACE[name]}`, dir = path.resolve(OUT, '../Sprites/Generated'), size = { w: FW * UP, h: FH * UP };
  fs.writeFileSync(path.join(dir, n + '.png'), png(size.w, size.h, d)); fs.writeFileSync(path.join(dir, n + '.json'), JSON.stringify({ frames: [{ filename: n + '_0', frame: { x: 0, y: 0, ...size } }], meta: { image: n + '.png', size, pixelfx: { id: 'son-art/' + n, fps: 1, loop: false, ppu: 16 * UP, pivot: [size.w / 2, size.h] } } }, null, 1)); }
if (prev) {
  const p = new Buf(2400, 1500); p.fill((x, y) => mix(hex(0x4a3438), hex(0xc88858), y / 1500)); pose(p); p.shape(1186, 1420, 1214, 1500, box(1200, 1460, 14, 40, 10), () => [0.05, 0.05, 0.08]); p.half().save(path.join(prev, `boss_${name}.png`)); }
};
return { add, publish };
}
