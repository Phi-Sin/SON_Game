// Chân dung hộp thoại: vẽ lại đúng nhân vật ở độ phân giải cao, cắt quanh mặt. Ba khung: ngậm miệng, mở miệng, chớp mắt.
import { Cel } from '../lib/raster.mjs';
import { FOLK, VIEW, lep } from '../lib/folk.mjs';
import { oru, kiem } from './npc.mjs';
import { drawSon, setCel } from './son.mjs';
const SIZE = 384; export const CELL = { w: SIZE / 2, h: SIZE / 2, ox: SIZE / 4, oy: SIZE / 2 - 1 }; export const PREVIEW = 1;
const shots = (draw, [x, y], r) => () => [[0, 0], [1, 0], [0, 1]].map(([m, b]) => { const k = SIZE / (r * 2), make = () => new Cel(r * 2, r * 2, r - x - 0.5, r + y - 0.5, k); VIEW.cel = make; setCel(make); VIEW.mouth = m; VIEW.blink = b; const c = draw(m ? 0.08 : 0); VIEW.cel = VIEW.mouth = VIEW.blink = null; setCel(null); return c; });
const L = { son: [() => drawSon({ eye: VIEW.blink ? 0 : 1, mouth: VIEW.mouth }), [3.4, 51], 12], oru: [oru, [4, 52], 18], kiem: [kiem, [2, 57], 17], lep: [lep, [0.5, 7], 16], ...FOLK };
export const CLIPS = Object.fromEntries(Object.entries(L).map(([id, [draw, at, r]]) => [id, { fps: 8, loop: true, make: shots(draw, at, r) }]));
