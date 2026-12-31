// Chân dung hộp thoại: MỘT hình tĩnh nửa người trên lưới pixel thô, vẽ lại đúng nhân vật ở cỡ lớn hơn trong game. Miệng ngậm, mắt mở, không có khung hoạt ảnh.
// Tự canh khung: vẽ thử một lần, lấy đỉnh đầu và trục đầu rồi cắt từ đỉnh đầu xuống ngang ngực; mép dưới khung chìm sau bảng tên.
import { Cel } from '../lib/raster.mjs';
import { FOLK, VIEW, lep } from '../lib/folk.mjs';
import { oru, kiem } from './npc.mjs';
import { drawSon, setCel } from './son.mjs';
/** Cao, rộng chân dung (pixel nghệ thuật), số điểm sheet cho mỗi pixel, số pixel cho mỗi đơn vị vẽ. */
const SIZE = 120, WIDE = 168, UP = 4; export const CELL = { w: WIDE, h: SIZE, ox: WIDE / 2, oy: SIZE - 1 }; export const PREVIEW = 1;
// at: lệch thêm [x, y] theo đơn vị vẽ; k: độ phóng
const O = { son: { k: 4 }, lep: { k: 4 }, khien: { k: 2 }, cureu: { k: 2 } };
function shot(id, draw) { return () => {
  const { k = 3, at = [0, 0] } = O[id] ?? {}, W = WIDE / k, view = (ox, oy, w, h, q) => { const make = () => new Cel(w, h, ox, oy, q); VIEW.cel = make; setCel(make); VIEW.mouth = 0; VIEW.blink = 0; const c = draw(0); VIEW.cel = VIEW.mouth = VIEW.blink = null; setCel(null); return c; };
  const t = view(60, 110, 120, 120, 1), on = (x, y) => t.data[(y * 120 + x) * 4 + 3] > 0; let top = 0; while (top < 119 && ![...Array(120).keys()].some((x) => on(x, top))) top++;
  let s = 0, n = 0; for (let y = top; y < top + 22; y++) for (let x = 0; x < 120; x++) if (on(x, y)) { s += x; n++; }
  const cx = s / n - 60 + at[0], ty = 110 - top + 1.5 + at[1]; // tâm đầu, đỉnh khung
  const lx = [...Array(120).keys()].find((x) => { for (let y = top; y < top + SIZE / k; y++) if (y < 120 && on(x, y)) return true; }) - 60, left = id === 'lep' ? cx - W / 2 : Math.max(cx - W / 2, lx - 2); // dồn về trái cho sát bảng tên
  const c = view(-left - 0.5, ty - 0.5, W, SIZE / k, k); c.k = 1; return [c];
}; }
const L = { son: () => drawSon({ eye: 1, mouth: 0 }), oru, kiem, lep }; for (const [id, [draw]] of Object.entries(FOLK)) L[id] = draw;
export const CLIPS = Object.fromEntries(Object.entries(L).map(([id, draw]) => [id, { fps: 1, loop: false, up: UP, make: shot(id, draw) }]));
