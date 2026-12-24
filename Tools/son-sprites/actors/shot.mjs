// Đạn của vũ khí xa và đồ phóng: nằm ngang, mũi hướng phải, gốc ở giữa thân. Khung 0 = thân, khung 1 = phần nguyên tố (trắng, nhuộm lúc chạy).
import { Cel, ramp } from '../lib/raster.mjs';
import { STEEL, DARK, BRASS, INK } from '../lib/metal.mjs';
const Q = { w: 40, h: 24, ox: 20, oy: 12 }, WHITE = ramp(0x707070, 0xa8a8a8, 0xdcdcdc, 0xffffff), WOOD = ramp(0x241812, 0x4a3222, 0x7a5636, 0xa8804e, 0xd8b47c), CLOTH = ramp(0x3a1420, 0x6a2030, 0x9c3440, 0xd86a5c);
const el = { noEdge: true, bias: 0.3 };
const D = {
  // tên cung: thân gỗ, mũi thép lá, ba lông đuôi
  ten: (c, e) => {
    if (e) { c.poly([[8, 2.6], [15.5, 0], [8, -2.6]], WHITE, { round: 1.4, ...el }); c.limb([-10, 0], [7, 0], 0.5, 0.5, WHITE, el); return; }
    c.limb([-13, 0], [9, 0], 0.8, 0.8, WOOD); c.poly([[7, 0], [9, 2.8], [16, 0], [9, -2.8]], STEEL, { round: 1.6 });
    for (const k of [1, -1]) c.poly([[-14, 0], [-16, 3 * k], [-11, 3 * k], [-8, 0]], CLOTH, { round: 1 });
  },
  // tên nỏ: ngắn, dày, đầu ba cạnh
  tenno: (c, e) => {
    if (e) { c.poly([[4, 2], [10, 0], [4, -2]], WHITE, { round: 1.2, ...el }); return; }
    c.limb([-9, 0], [5, 0], 1.3, 1.3, DARK); c.poly([[3, 0], [4, 3], [11, 0], [4, -3]], STEEL, { round: 1.5 });
    for (const k of [1, -1]) c.poly([[-10, 0], [-11, 2.6 * k], [-6, 2.2 * k], [-5, 0]], BRASS, { round: 1 });
  },
  dan: (c, e) => { if (e) { c.ball([1, 0], 4.4, 1.5, WHITE, el); c.limb([-11, 0], [0, 0], 0.3, 1.1, WHITE, el); return; } c.ball([2, 0], 3, 1.6, BRASS); },
  daiphao: (c, e) => { if (e) { c.ball([0, 0], 6.4, 6.4, WHITE, { noEdge: true, bias: 0 }); return; } c.ball([0, 0], 5, 5, DARK); c.limb([-1.4, 4.2], [-1.4, -4.2], 0.9, 0.9, BRASS); },
  dao: (c, e) => {
    if (e) { c.limb([0, 0], [9, 0], 0.7, 0.5, WHITE, el); return; }
    c.poly([[-1, 1.7], [7, 1.7], [12, 0], [7, -1.7], [-1, -1.7]], STEEL, { round: 1.6 }); c.limb([-1, 2.4], [-1, -2.4], 0.9, 0.9, BRASS); c.limb([-7, 0], [-2, 0], 1.1, 1.1, CLOTH); c.ball([-8.4, 0], 1.3, 1.3, BRASS);
  },
};
export const CELL = Q; export const PREVIEW = 6; export const CLIPS = {};
for (const id of Object.keys(D)) CLIPS[id] = { cell: Q, fps: 1, loop: false, make: () => [0, 1].map((e) => { const c = new Cel(Q.w, Q.h, Q.ox, Q.oy); D[id](c, e === 1); if (!e) c.outline(INK); return c; }) };
