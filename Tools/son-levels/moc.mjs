// Năm khu của chương 2, vùng Mộc. SON đi về phía TÂY nên phần lớn đường chạy từ phải sang trái (dir: -1).
// Tới đây đã có Dash + Bám Tường. Bìa Rừng cho Dây Leo (mắt neo, tầm 10 u), Rừng Già cho Nhảy Nở Hoa (nhảy kép), Rễ Cổ Thụ cho hệ Mộc.
import { Canvas } from './canvas.mjs';
/** Mắt neo dây leo ở giữa hố, cao `up` ô trên miệng hố. */
const bud = (c, x, y, up = 5) => c.e('anchor', x, y + up);
export function DongCo() {
  const c = new Canvas('DongCo', 340, 70, { theme: 'DongCo', backdrop: 'MocDong', title: 'Đồng Cỏ Lớn', music: 'music_moc_field', air: ' ', tint: '#eef0cc', ambient: 0.84 });
  let [x, y] = c.run(302, 32, 'f4 @entry:id=start f5 @sign:text=sign_dongco f6 @npc:id=mien f5 @entry:id=from_boss f7 u1 f7 @event:id=wonder_moc,w=12,h=9 f8 u1 f8 @enemy:kind=g f10 d2 f7 g4^ f7 @enemy:kind=g f8 u2 f5 u2 f9 @shrine:id=dongco f9 @npc:id=sao f9 d1 f8 d2 f6 @enemy:kind=f>1^5 f7 g5^ f7 @enemy:kind=r f10', { dir: -1, clear: 28 });
  // phía đông: lối sang hẻm núi, vách đá chỉ hệ Mộc phá được, mở khi rừng đã hồi sinh
  c.run(303, 32, 'f6 @gate:kind=rock,key=Moc,id=gate_tho f8 @exit:to=HemNui,entry=start,w=4,h=12,need=moc_restored f5', { clear: 28 });
  // hố sụt: đồng cỏ rỗng ruột, bên dưới là hang của bầy heo
  const wx = x - 7, yt = y; c.hole(wx, yt, 8, 28); c.hole(wx, 8, 8, yt - 8, '.'); for (let q = 0; q < 6; q++) if (yt - 2 - q * 4 > 10) c.plat(wx + (q % 2 ? 4 : 0), yt - 2 - q * 4, 4);
  c.air = '.'; [x, y] = c.run(wx - 1, 8, 'f8 @enemy:kind=g f8 g4^ f6 u2 f7 @enemy:kind=a f8 @ore:kind=sat_re,n=2 f6 d2 f6 @zone:id=zone_heo,w=26,h=12,waves=nhim+nhen|ong+ong+nhim|heo>10 f22 @gate:kind=thorn,key=Kim,id=gate_gai f8 @stele:id=stele_4,text=stele4 f6', { dir: -1, clear: 11 });
  // giếng leo ngược lên mặt đất
  const sx = x - 12; c.hole(sx, 8, 13, 24); let s = 1; for (let yy = 9; yy < 31; yy += 2, s ^= 1) c.plat(sx + (s ? 7 : 1), yy, 5); c.e('enemy', sx + 6, 22, { kind: 'f' });
  c.air = ' '; c.hole(sx, 32, 13, 28); [x, y] = c.run(sx - 1, 32, 'f6 @shrine:id=bangtay f9 @enemy:kind=g f8 u2 f7 @enemy:kind=f>1^5 f6 g5^/6 f8 u1 f8 @enemy:kind=r f8 @entry:id=from_biarung f4 @exit:to=BiaRung,entry=start,w=4,h=12 f5', { dir: -1, clear: 28 });
  c.room('Đồng cỏ lớn', -90, 20, 420, 60).room('Hang heo', -90, -20, 420, 40);
  c.ledges({ seed: 14, chance: 0.4 }); c.deco([['rock', 2], ['dead_bush', 2], ['dead_tree', 8], ['rock', 2], ['statue', 7]], { every: 7, seed: 15 }); return c;
}
export function BiaRung() {
  const c = new Canvas('BiaRung', 310, 96, { theme: 'Rung', backdrop: 'MocRung', title: 'Bìa Rừng', music: 'music_moc_forest', air: ' ', tint: '#d6e8cc', ambient: 0.74 });
  let [x, y] = c.run(302, 44, 'f4 @entry:id=start f5 @sign:text=sign_biarung f8 @enemy:kind=g f7 u2 f3 u2 f6 d2 f4 g5~ f7 @npc:id=hat f9 d2 f6 @enemy:kind=a f8 g4^ f5 u2 f4 u2 f5 @enemy:kind=f>1^5 f5 g4^/6 f6 d2 f7 @shrine:id=biarung f9 @event:id=danger_moc,w=7,h=9 f15 @enemy:kind=g f6 u2 f4 g3^/6 f4 u1 f6 d3 f6 d2 f6 g6~ f7 @npc:id=domdom f9 @enemy:kind=r f8 @zone:id=zone_bia,w=22,h=12,waves=nhen+nhim|ong+ong+hoa>9 f20 @stele:id=stele_5,text=stele5 f7 @ability:kind=VineGrapple,id=ab_vine f6 @hint:text=vine f4', { dir: -1, clear: 24 });
  // từ đây phải đu dây: ba hố gai, hố cuối có hai mắt neo
  bud(c, x - 4, y); [x, y] = c.run(x, y, 'g9^/7 f6 u2 f5 @enemy:kind=g f6 d2 f6', { dir: -1, clear: 24 });
  // hốc cao có chiếc đèn của Đom Đóm Út: đu lên từ dưới
  c.sol(x - 9, y + 4, 9, 1); bud(c, x + 2, y, 6); c.e('relic', x - 6, y + 5, { id: 'ut_lantern', kind: 'relic_lantern', text: 'item.ut_lantern' }); c.e('ore', x - 8, y + 5, { kind: 'sat_re', n: 2 });
  [x, y] = c.run(x, y, 'f12 u2 f5', { dir: -1, clear: 24 }); c.sol(x + 9, y + 2, 9, 1);
  bud(c, x - 4, y); [x, y] = c.run(x, y, 'g9^/7 f7 @enemy:kind=a f8 d2 f6', { dir: -1, clear: 24 });
  bud(c, x - 4, y); bud(c, x - 12, y); const mid = [x - 9, y - 1]; [x, y] = c.run(x, y, 'g17^/7 f8 @enemy:kind=f>2^5 f8 @entry:id=from_runggia f4 @exit:to=RungGia,entry=start,w=4,h=12 f5', { dir: -1, clear: 24 }); c.plat(mid[0], mid[1], 3);
  c.room('Bìa rừng', -90, 20, 440, 60);
  c.ledges({ seed: 22, chance: 0.4 }); c.deco([['rock', 2], ['dead_bush', 2], ['dead_tree', 8], ['rock', 2]], { every: 6, seed: 23 }); return c;
}
export function RungGia() {
  const c = new Canvas('RungGia', 230, 130, { theme: 'Rung', backdrop: 'MocRung', title: 'Rừng Già', music: 'music_moc_forest', air: ' ', tint: '#cbe2cc', ambient: 0.7 });
  let [x, y] = c.run(226, 24, 'f4 @entry:id=start f5 @sign:text=sign_runggia f7 @npc:id=mien f8 @enemy:kind=g f8 u2 f6', { dir: -1, clear: 26 });
  bud(c, x - 4, y); [x, y] = c.run(x, y, 'g9~/6 f7 @enemy:kind=r f6 u2 f4 u2 f5 d2 f7 @event:id=wonder_gia,w=12,h=9 f9 @npc:id=cureu f7 @chime:kind=season,order=2,done=seasons,need=reu_ask,text=seasons_done,id=season_2 f5 @chime:kind=season,order=0,done=seasons,need=reu_ask,text=seasons_done,id=season_0 f5 @chime:kind=season,order=3,done=seasons,need=reu_ask,text=seasons_done,id=season_3 f5 @chime:kind=season,order=1,done=seasons,need=reu_ask,text=seasons_done,id=season_1 f8 @enemy:kind=a f7 g5~ f7 @shrine:id=runggia f9 @zone:id=zone_gia,w=26,h=13,waves=nhen+ong|hoa+nhim+nhim|bongua>11 f24 d2 f8 @ability:kind=BloomJump,id=ab_bloom f6 @hint:text=bloom f5', { dir: -1, clear: 26 });
  // thân cây khổng lồ: leo giữa các tai nấm cách nhau 3 ô, vách hai bên có gờ nên phải nhảy kép
  const tx = x - 25, y0 = y; c.hole(tx, y0, 26, 74, '.'); c.win(tx + 5, y0 + 14, 16, 50); let k = 0, yy = y0 + 3;
  for (; yy < y0 + 62; yy += 3, k++) { const p = [3, 11, 18, 10][k % 4]; c.plat(tx + p, yy, k % 5 === 4 ? 4 : 6); if (k % 4 === 3) { c.sol(tx, yy + 1, 3, 1); c.sol(tx + 23, yy + 1, 3, 1); } }
  for (const [a, b, r] of [[14, 13, 'f'], [13, 24, 'g'], [6, 33, 'f'], [20, 44, 'f']]) c.e('enemy', tx + a, y0 + b, { kind: r }); c.e('dew', tx + 20, y0 + 28, { id: 'dew_gia' }); c.plat(tx + 18, y0 + 27, 5);
  // tán cây: chạy trên cành, xuống miệng hốc rỗng dẫn vào rễ
  const top = yy - 3; c.hole(tx - 4, top + 1, 6, 24); [x, y] = c.run(tx + 1, top + 1, 'f7 @stele:id=stele_6,text=stele6 f6 @enemy:kind=f>1^5 f6 g8^/6 f7 @enemy:kind=g f7', { dir: -1, clear: 22 });
  bud(c, x - 4, y); [x, y] = c.run(x, y, 'g9^/6 f7 u2 f6 @shrine:id=tancay f8 @entry:id=from_reco f4 @exit:to=ReCo,entry=start,w=4,h=12 f5', { dir: -1, clear: 20 });
  c.room('Rừng già', tx + 26, 0, 260, 60).room('Thân cây khổng lồ', tx - 1, 0, 27, top + 30).room('Tán cây', -90, top - 14, tx - 1 + 90, 60);
  c.ledges({ seed: 32, chance: 0.4 }); c.lights({ lamp: 17 }); c.deco([['rock', 2], ['dead_bush', 2], ['dead_tree', 8], ['statue', 7]], { every: 6, seed: 33 }); return c;
}
export function ReCo() {
  const c = new Canvas('ReCo', 190, 130, { theme: 'ReCay', backdrop: 'MocRung', title: 'Rễ Cổ Thụ', music: 'music_moc_roots', tint: '#ecdfb8', ambient: 0.68 });
  let [x, y] = c.run(150, 92, 'f4 @entry:id=start f5 @sign:text=sign_reco f8 @enemy:kind=g f8 g4^ f6 d2 f7 @enemy:kind=a f8 u4 f7 @enemy:kind=f>1^4 f7 g8^/6 f7 @shrine:id=reco f8', { dir: -1, clear: 11 });
  // giếng rễ thứ nhất, rơi xuống tầng giữa
  let sx = x - 9; c.hole(sx, 60, 10, y - 60 + 11); for (let q = 0; q < 8; q++) if (y - 3 - q * 4 > 62) c.plat(sx + (q % 2 ? 5 : 0), y - 3 - q * 4, 5);
  [x, y] = c.run(sx + 10, 60, 'f8 @enemy:kind=r f8 u2 f7 @npc:id=domdom,need=ut_done f6 @event:id=wonder_reco,w=12,h=9 f9 g4^ f6 @enemy:kind=g f7 u4 f8 @ore:kind=sat_re,n=2 f5', { clear: 12 });
  bud(c, x + 4, y); [x, y] = c.run(x, y, 'g9^/6 f8 @enemy:kind=a f7 d2 f8', { clear: 12 });
  // giếng thứ hai, xuống buồng ấn Mộc
  c.hole(x, 22, 10, y - 22 + 12); for (let q = 0; q < 9; q++) if (y - 3 - q * 4 > 24) c.plat(x + (q % 2 ? 5 : 0), y - 3 - q * 4, 5);
  [x, y] = c.run(x + 9, 22, 'f10 @shrine:id=buongan f9 @npc:id=bala f6', { dir: -1, clear: 11 });
  const ax = x - 25; c.hole(ax, 22, 26, 30); c.win(ax + 7, 30, 12, 18); c.e('ability', ax + 20, 22, { kind: 'Moc', id: 'ab_moc' });
  [[15, 24], [10, 26], [14, 28], [19, 30], [15, 32], [9, 34], [4, 36]].forEach(([a, b], i) => c.e('stop', ax + a, b, { key: 'ab_moc', order: i })); c.sol(ax, 38, 3, 1); c.e('dew', ax + 1, 39, { id: 'dew_moc' });
  // rào đá phải dùng hệ Mộc, rồi phòng của Bướm Nguyệt
  [x, y] = c.run(ax - 1, 22, '@gate:kind=rock,key=Moc,id=gate_re f8 @enemy:kind=g f8 @zone:id=zone_buom,w=26,h=13,waves=nhim+hoa|ong+ong+nhen|buom>10 f24 u2 f7 @enemy:kind=a f7 g5^ f6 @ore:kind=sat_re,n=2 f5 d2 f8', { dir: -1, clear: 14 });
  // đi hẳn qua phía tây giếng rễ thứ nhất rồi mới leo, kẻo giếng này ăn vào tầng giữa. Ụ gieo hạt: vách có gờ, chỉ lên được bằng dây leo tự trồng
  sx = x - 15; c.hole(sx, 22, 16, 44); for (const h of [28, 38, 48]) { c.sol(sx, h, 4, 1); c.sol(sx + 12, h, 4, 1); }
  c.e('hint', sx + 11, 22, { text: 'seed' }); c.e('seed', sx + 7, 22, { id: 'seed_1', need: 'ab_moc', n: 9, dir: 1 }); c.sol(sx + 8, 39, 4, 1); c.e('seed', sx + 9.5, 40, { id: 'seed_2', need: 'ab_moc', n: 9, dir: -1 }); c.e('enemy', sx + 5, 46, { kind: 'f' });
  c.sol(sx, 57, 7, 1); [x, y] = c.run(sx - 1, 58, 'f7 @stele:id=stele_7,text=stele7 f7 @shrine:id=truocvien f9 @entry:id=from_boss f4 @exit:to=LongCay,entry=start,w=4,h=10 f5', { dir: -1, clear: 10 }); c.hole(sx, 58, 5, 8);
  c.room('Miệng hốc', -90, 80, 420, 60).room('Tầng rễ giữa', -90, 53, 420, 27).room('Buồng ấn', sx - 90, -10, 420, 63);
  c.ledges({ seed: 42, chance: 0.45 }); c.lights(); c.deco([['rock', 2], ['dead_bush', 2], ['statue', 7], ['rock', 2]], { every: 7, seed: 43 }); return c;
}
export function LongCay() {
  const c = new Canvas('LongCay', 116, 48, { theme: 'ReCay', backdrop: 'MocRung', title: 'Lòng Cây', music: 'music_moc_roots', tint: '#f2e2b0', ambient: 0.66 });
  c.run(2, 12, 'f4 @entry:id=start f7 @prop:name=statue,order=-30 f5 @npc:id=bala,need=bala_here,done=boss_vien f3 @event:id=meet_bala,w=8,h=9,need=ab_moc f9', { clear: 10 });
  c.hole(28, 12, 50, 28); c.win(36, 18, 34, 20);
  for (const [x, y, n] of [[32, 13, 5], [37, 15, 5], [32, 17, 5], [37, 19, 5], [43, 21, 5], [46, 13, 3]]) { c.plat(x, y, n); c.plat(106 - x - n, y, n); } c.plat(50, 15, 6);
  c.e('boss', 52.5, 12, { id: 'vien', x0: 28 * 2, x1: 78 * 2 });
  c.run(78, 12, '@gate:kind=arena,key=None,id=gate_after f8 @core:id=core_moc f7 @npc:id=bala,need=boss_vien f7 @npc:id=mien,need=boss_vien f6 @exit:to=DongCo,entry=from_boss,w=4,h=10,kind=heal f8', { clear: 10 });
  c.room('Hành lang rễ', 0, 4, 28, 34).room('Lòng cây', 28, 10.5, 50, 29.5).room('Buồng Lõi Mộc', 78, 4, 40, 34); c.lights({ lamp: 14 }); return c;
}
export const AREAS = [DongCo, BiaRung, RungGia, ReCo, LongCay];
export const CAST = {
  DongCo: { g: ['nhim', 'nhim', 'nhen'], a: ['nhim'], r: ['hoa'], f: ['ong'], more: 3 }, BiaRung: { g: ['nhen', 'nhim'], a: ['nhim', 'nhen'], r: ['hoa'], f: ['ong'], more: 3 },
  RungGia: { g: ['nhen', 'nhim', 'hoa'], a: ['nhim'], r: ['hoa'], f: ['ong'], more: 2 }, ReCo: { g: ['nhen', 'nhen', 'nhim'], a: ['nhim'], r: ['hoa'], f: ['ong'], more: 3 }, LongCay: { g: ['nhen'], a: ['nhim'], r: ['hoa'], f: ['ong'], more: 0 },
};
export const PAL = { nhim: 'nhen', nhen: 'nhim', hoa: 'ong', ong: 'ong' }, FLY = ['ong'];
export const WILD = {
  DongCo: { duong_xi_bac: 4, da_den: 3, sat_re: 2, tho: 2, co: 1 }, BiaRung: { duong_xi_bac: 3, nhua_hoa_thach: 3, sat_re: 2, co: 1, ca_la: 2 },
  RungGia: { lan_dem: 3, nhua_hoa_thach: 2, sat_re: 2, tho: 1, ca_la: 2 }, ReCo: { lan_dem: 3, nhua_hoa_thach: 3, sat_re: 3 }, LongCay: {},
};
export const PLANTS = ['lan_dem', 'duong_xi_bac'], CRITTERS = ['ca_la'], WATER = ['ca_la'];
