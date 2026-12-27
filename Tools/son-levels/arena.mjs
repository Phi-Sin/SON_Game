// Sân đấu boss khổng lồ dùng chung cho các vùng sau: hành lang, lòng sân 50 x 28 ô có bệ hai bên, cửa sau, buồng Lõi.
// Kích thước lòng sân giống hệt Lòng Cây và Lò Phản Ứng để ColossusBoss và test đứng bệ dùng chung số đo.
export function arena(c, { boss, core, hall = 'f4 @entry:id=start f7 @prop:name=statue,order=-30 f15', after = '', to, entry = 'from_boss', names }) {
  c.run(2, 12, hall, { clear: 10 });
  c.hole(28, 12, 50, 28); c.win(36, 18, 34, 20);
  for (const [x, y, n] of [[32, 13, 5], [37, 15, 5], [32, 17, 5], [37, 19, 5], [43, 21, 5], [46, 13, 3]]) { c.plat(x, y, n); c.plat(106 - x - n, y, n); } c.plat(50, 15, 6);
  c.e('boss', 52.5, 12, { id: boss, x0: 28 * 2, x1: 78 * 2 });
  c.run(78, 12, `@gate:kind=arena,key=None,id=gate_after f8 @core:id=${core} f7 ${after} @exit:to=${to},entry=${entry},w=4,h=10,kind=heal f8`, { clear: 10 });
  c.room(names[0], -90, 4, 118, 34).room(names[1], 28, 10.5, 50, 29.5).room(names[2], 78, 4, 60, 34); return c;
}
/** Vùng tính từ góc trái dưới theo ô (nước, bóng tối): bù nửa ô mà Canvas.e cộng thêm. */
export const area = (c, t, x, y, w, h, o = {}) => c.e(t, x - 0.5, y, { w, h, ...o });
/** Nền nứt chặn miệng giếng rộng w ô bắt đầu ở ô x, mặt nền ở cao độ y. */
export const crack = (c, x, y, w, id) => c.e('gate', x + w / 2 - 0.5, y, { kind: 'crack', key: 'None', id, w });
/** Bệ so le trong giếng đứng, từ `top` xuống `bottom`. */
export const shaft = (c, x, w, top, bottom, n = 4, gap = 4) => { let s = 0; for (let y = top - 3; y > bottom + 2; y -= gap, s ^= 1) c.plat(s ? x + w - n : x, y, n); };
