// Năm Thử Thách Đền (spec §7.2), mỗi vùng một đền: không quái, không boss, chỉ chạy. Một thứ đuổi sát sau lưng từ đầu tới cuối
// (bão từ, gai, sập hang, nước xoáy, dung nham), chạm vào thì làm lại từ cửa đền. Cuối đường là Hạt Sương Lõi và một danh hiệu.
// Vào bằng cổng đá (door) đặt ở một khu cũ của vùng, mở khi đã có Lướt Khí Nóng và vùng đã hồi sinh.
import { Canvas } from './canvas.mjs';
const bud = (c, x, y, up = 5) => c.e('anchor', x, y + up), hot = (c, x, y, w, h) => c.e('updraft', x, y, { w, h });
const crumble = (c, ...at) => at.forEach(([x, y]) => c.e('crumble', x, y));
/** Vùng rượt đuổi: hình chữ nhật (ô), hướng dx/dy, thứ đuổi. need = bước qua vạch cách mép đầu chừng này u thì nó bắt đầu. */
const chase = (c, kind, el, x, y, w, h, o) => c.e('chase', x + w / 2 - 0.5, y, { id: 'chase_' + el, kind, done: 'dew_' + el, w, h, ...o });
const door = (from, sign, o = '') => `f3 @exit:to=${from},entry=door_den,w=4,h=9 f4 @entry:id=start f5 @sign:text=${sign} ${o}f6`;
const end = (el, from) => `f7 @dew:id=dew_${el} f8 @exit:to=${from},entry=door_den,w=4,h=9 f5`;
/** Đền Kim: bão từ quét từ trái sang. Hố gai, cưa chạy, bánh răng, bệ mục. */
export function DenKim() {
  const c = new Canvas('DenKim', 290, 70, { theme: 'DaiTanTich', backdrop: 'ThanhPho', title: 'Đền Từ Trường', music: 'music_ruins', tint: '#cfe0ff', ambient: 0.7 });
  let [x, y] = c.run(4, 30, door('DaiTanTich', 'sign_denkim'), { clear: 12 }); const x0 = x;
  [x, y] = c.run(x, y, 'f12 g4^ f6 u2 f5 g5^ f5 u2 f4 g6^/5 f6 @saw:dx=8,time=2.2 f9 d3 f5 g5^ f6', { clear: 13 });
  // vực bánh răng: ba bệ mục nối nhau, bệ nào cũng rơi ngay sau khi đạp
  crumble(c, [x + 4, y + 1], [x + 9, y + 2], [x + 14, y + 1]); [x, y] = c.run(x, y, 'g18^/7 f6 u2 f5 t2 f6 u3 f5 g7^ f6', { clear: 15 });
  bud(c, x + 5, y); bud(c, x + 14, y); [x, y] = c.run(x, y, 'g19^/7 f7 d2 f4 @saw:dx=8,time=2 f9 g5^ f5 d2 f5 g5^ f5 d2 f6', { clear: 14 });
  // cầu thang vỡ đi lên rồi rơi thẳng xuống cửa cuối
  [x, y] = c.run(x, y, 'f4 u3 f4 g4^ f4 u3 f4 g5^ f4 u3 f5', { clear: 13 }); const dx = x; c.hole(dx, y - 14, 8, 27); [x, y] = c.run(dx, y - 14, 'f12 g6^ f6 t2 f5 g7^ f7', { clear: 11 });
  const x1 = x; [x, y] = c.run(x, y, 'g9^/6 f3', { clear: 13 }); [x, y] = c.run(x, y, end('kim', 'DaiTanTich'), { clear: 13 });
  chase(c, 'storm', 'kim', x0 - 14, -10, x1 - x0 + 16, 90, { dx: 1, speed: 6, phase: 28 });
  c.room('Đền Từ Trường', -90, -10, 480, 100); c.ruin({ seed: 211 }); c.lights({ lamp: 15 }); c.deco([['statue', 7], ['rock', 2]], { every: 11, seed: 212 }); return c;
}
/** Đền Mộc: rừng gai khép lại sau lưng. Đu nụ hoa, nhảy nở hoa, luồn dưới cành thấp. Chạy sang TRÁI. */
export function DenMoc() {
  const c = new Canvas('DenMoc', 290, 80, { theme: 'ReCay', backdrop: 'MocRung', title: 'Đền Gai', music: 'music_moc_roots', tint: '#d6ecc0', ambient: 0.68 }), L = { dir: -1, clear: 14 };
  let [x, y] = c.run(286, 26, door('RungGia', 'sign_denmoc'), L); const x0 = x;
  [x, y] = c.run(x, y, 'f12 u2 f5 g5^ f5 u2 f4 u2 f5 g6^/5 f6', L);
  bud(c, x - 5, y); bud(c, x - 13, y + 1); bud(c, x - 21, y + 1); [x, y] = c.run(x, y, 'g26^/7 f6 d2 f5 t2 f6 g5^ f5', { dir: -1, clear: 16 });
  // ba tai nấm lên cao, mỗi bậc phải nhảy kép
  [x, y] = c.run(x, y, 'f5 u4 f5 u4 f5 g5^ f5 u4 f6', L);
  bud(c, x - 5, y); [x, y] = c.run(x, y, 'g11^/7 f4 d3 f5 g6^ f5 d3 f5', L); bud(c, x - 5, y); bud(c, x - 14, y); [x, y] = c.run(x, y, 'g19^/7 f6 t3 f6 g6^ f5 d2 f4 g5^ f6', { dir: -1, clear: 15 });
  const x1 = x; [x, y] = c.run(x, y, 'g9^/6 f3', L); [x, y] = c.run(x, y, end('moc', 'RungGia'), L);
  chase(c, 'thorn', 'moc', x1 - 1, -10, x0 - x1 + 16, 100, { dx: -1, speed: 5.7, phase: 28 });
  c.room('Đền Gai', -90, -10, 480, 110); c.ruin({ seed: 221 }); c.lights({ lamp: 16 }); c.deco([['rock', 2], ['dead_bush', 2], ['statue', 7]], { every: 9, seed: 222 }); return c;
}
/** Đền Thổ: trần hang sập xuống, chạy bằng cách RƠI. Bệ so le, gai hai vách, vài chỗ phải lách ngang. */
export function DenTho() {
  const c = new Canvas('DenTho', 90, 210, { theme: 'MoQuang', backdrop: 'ThoHem', title: 'Đền Lở', music: 'music_tho_cave', tint: '#f4d8a8', ambient: 0.68 });
  let [x, y] = c.run(4, 176, door('MoQuang', 'sign_dentho'), { clear: 12 }); const w = 24, sx = x, top = y; const bot = 26; c.hole(sx, bot, w, top - bot + 14);
  // mỗi tầng một sàn đá hở một khe; khe đổi bên, có tầng gai chực sẵn dưới khe nên phải lái khi rơi
  let k = 0; for (let yy = top - 7; yy > bot + 8; yy -= 9, k++) {
    const gap = 5, g = [16, 3, 10, 18, 1, 13, 6][k % 7]; c.sol(sx, yy - 1, w, 2); c.hole(sx + g, yy - 1, gap, 2);
    if (k % 3 === 1) c.spike(sx + (g > 11 ? g - 4 : g + gap + 1), yy + 1, 3); if (k % 3 === 2) { const s = g > 11 ? g - 6 : g + gap + 3; c.sol(sx + s, yy + 1, 1, 2); }
  }
  c.sol(sx, top - 1, 7, 1); const y1 = bot; [x, y] = c.run(sx + w, bot, 'f5 g6^ f5', { clear: 9 }); [x, y] = c.run(x, y, end('tho', 'MoQuang'), { clear: 11 });
  chase(c, 'cave', 'tho', sx - 1, y1 + 1, w + 2, top - y1 + 14, { dy: -1, speed: 4.2, phase: 30 });
  c.room('Cửa đền', -90, top - 5, sx + 90, 30).room('Giếng lở', sx - 1, bot - 4, w + 2, top - bot + 30).room('Đáy đền', sx + w, 0, 200, 60); c.lights({ lamp: 14 }); return c;
}
/** Giếng leo: tầng nào cũng có hai lối, chỗ rộng thì an toàn mà vòng, chỗ hẹp thì nhanh. */
function climb(c, sx, w, y0, h, rows) { c.hole(sx, y0 - 4, w, h + 16); for (const [a, b, n, k] of rows) k === 's' ? c.sol(sx + a, y0 + b, n, 1) : k === '^' ? (c.sol(sx + a, y0 + b, n, 1), c.spike(sx + a, y0 + b + 1, n)) : k === 'c' ? c.e('crumble', sx + a + 1, y0 + b + 1) : k === 'o' ? c.e('anchor', sx + a, y0 + b) : c.plat(sx + a, y0 + b, n); }
/** Đền Thủy: nước xoáy dâng trong lòng tháp. */
export function DenThuy() {
  const c = new Canvas('DenThuy', 90, 170, { theme: 'ThanhPhoChim', backdrop: 'ThuyThac', title: 'Đền Triều', music: 'music_thuy_deep', tint: '#c4e6f4', ambient: 0.7 });
  let [x, y] = c.run(4, 20, door('ThacNuoc', 'sign_denthuy'), { clear: 12 }); const w = 22, sx = x, h = 104; const rows = [];
  for (let b = 3, k = 0; b < h - 3; b += 4, k++) { const m = k % 8;
    if (m === 0) rows.push([2, b, 7]); else if (m === 1) rows.push([12, b, 7], [0, b + 1, 4]); else if (m === 2) rows.push([5, b, 6, 's'], [17, b, 5]); else if (m === 3) rows.push([13, b, 5], [0, b, 3, '^']);
    else if (m === 4) rows.push([6, b, 3, 'c'], [18, b, 4]); else if (m === 5) rows.push([0, b, 6], [11, b, 3, 'c']); else if (m === 6) rows.push([8, b, 8, 's'], [19, b, 3, '^']); else rows.push([1, b, 5], [16, b, 5]); }
  c.hole(sx, y, w, 4); climb(c, sx, w, y, h, rows); c.sol(sx, y - 5, w, 5); const top = y + h; [x, y] = c.run(sx + w, top, 'f4 ' + end('thuy', 'ThacNuoc'), { clear: 12 }); c.plat(sx + w - 7, top - 1, 7);
  chase(c, 'tide', 'thuy', sx - 1, 12, w + 2, h + 7, { dy: 1, speed: 3.3, phase: 24 });
  c.room('Cửa đền', -90, 8, sx + 90, 40).room('Tháp triều', sx - 1, 10, w + 2, h + 30).room('Đỉnh đền', sx + w, top - 8, 200, 40); c.lights({ lamp: 13 }); return c;
}
/** Đền Hỏa: dung nham dâng trong ống khói, cưỡi khí nóng giữa các gờ đá. */
export function DenHoa() {
  const c = new Canvas('DenHoa', 100, 190, { theme: 'MiengLua', backdrop: 'HoaTro', title: 'Đền Dung Nham', music: 'music_hoa_volcano', tint: '#f8c8a0', ambient: 0.66 });
  let [x, y] = c.run(4, 20, door('DongTro', 'sign_denhoa'), { clear: 12 }); const w = 26, sx = x, h = 120, y0 = y; c.hole(sx, y0, w, h + 13);
  const rows = []; for (let b = 3, k = 0; b < 36; b += 4, k++) rows.push([[3, 14, 8, 17][k % 4], b, 6, k % 4 === 2 ? 's' : ''], ...(k % 3 === 1 ? [[[0, 21][k % 2], b + 1, 4, '^']] : []));
  // khoang giữa: một cột khí nóng, chui qua ba cửa hẹp lệch nhau
  rows.push([0, 38, 9, 's'], [17, 38, 9, 's'], [0, 52, 12, 's'], [19, 52, 7, 's'], [0, 66, 6, 's'], [13, 66, 13, 's'], [18, 45, 5], [2, 45, 4], [14, 59, 4], [2, 59, 5]);
  for (let b = 71, k = 0; b < h - 3; b += 4, k++) rows.push([[4, 13, 19, 10, 2][k % 5], b, k % 2 ? 5 : 6, k % 5 === 3 ? 'c' : ''], ...(k % 4 === 2 ? [[1, b, 4, '^']] : []));
  climb(c, sx, w, y0, h, rows); c.sol(sx, y0 - 5, w, 5); hot(c, sx + 12.5, y0 + 34, 5, 17); hot(c, sx + 15, y0 + 50, 5, 15); hot(c, sx + 9, y0 + 64, 5, 12);
  const top = y0 + h; [x, y] = c.run(sx + w, top, 'f4 ' + end('hoa', 'DongTro'), { clear: 12 }); c.plat(sx + w - 7, top - 1, 7);
  chase(c, 'lava', 'hoa', sx - 1, 12, w + 2, h + 7, { dy: 1, speed: 3.3, phase: 24 });
  c.room('Cửa đền', -90, 8, sx + 90, 40).room('Ống khói', sx - 1, 10, w + 2, h + 30).room('Đỉnh đền', sx + w, top - 8, 200, 40); c.lights({ lamp: 13 }); return c;
}
export const DEN = { 1: DenKim, 2: DenMoc, 3: DenTho, 4: DenThuy, 5: DenHoa };
/** Cổng đá: đứng trên bản đồ đã dựng xong, bấm F để bước qua. [khu, x, y, khu tới, lối vào bên kia, cờ cần, tên lối vào ở bên này]. */
const gate = (to, x, y, need, entry, back, kind) => ['door', x, y, { id: 'door_' + to, to, entry, need, kind, back }];
const link = (a, ax, ay, b, bx, by, ab, kind) => [[a, gate(b, ax, ay, `${ab}|visit_${b}`, 'door_' + a, 'door_' + b, kind)], [b, gate(a, bx, by, `${ab}|visit_${a}`, 'door_' + b, 'door_' + a, kind)]];
const temple = (a, x, y, den, need, kind) => [[a, gate(den, x, y, need, 'start', 'door_den', kind)]];
export const DOORS = [
  ...temple('DaiTanTich', 145, 13, 'DenKim', 'ab_glide|kim_restored', 'Kim'), ...temple('RungGia', 260, 13, 'DenMoc', 'ab_glide|moc_restored', 'Moc'), ...temple('MoQuang', 108, 11, 'DenTho', 'ab_glide|tho_restored', 'Tho'),
  ...temple('ThacNuoc', 110, 18, 'DenThuy', 'ab_glide|thuy_restored', 'Thuy'), ...temple('DongTro', 133, 15, 'DenHoa', 'ab_glide|hoa_restored', 'Hoa'),
  // vòng ngoài đi theo tương sinh: Kim sinh Thủy, Thủy sinh Mộc, Mộc sinh Hỏa, Hỏa sinh Thổ, Thổ sinh Kim
  ...link('NgoaiO', 27, 9, 'BoSuoi', 131, 19, 'ab_dive', 'Thuy'), ...link('BoSuoi', 65, 17, 'DongCo', 227, 38, 'ab_vine', 'Moc'), ...link('DongCo', 204, 36, 'RungChay', 103, 12, 'ab_glide', 'Hoa'),
  ...link('RungChay', 143, 14, 'HemNui', 89, 33, 'ab_slam', 'Tho'), ...link('HemNui', 130, 36, 'NgoaiO', 44, 30, 'ab_wall', 'Kim'),
];
