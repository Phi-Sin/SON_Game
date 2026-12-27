// Bốn khu của chương 5, vùng Hỏa: Rừng Cháy, Đồng Tro, Sườn Lửa, Miệng Lửa.
// Rừng Cháy cho Lượn Nhiệt (cưỡi cột khí nóng), Đồng Tro là chỗ thử tay, Sườn Lửa cho Thức Tỉnh Mặt Trời cùng hệ Chân Hỏa.
import { Canvas } from './canvas.mjs'; import { arena } from './arena.mjs';
const bud = (c, x, y, up = 5) => c.e('anchor', x, y + up);
/** Cột khí nóng rộng w ô, cao h ô, tâm ở x. */
const hot = (c, x, y, w, h) => c.e('updraft', x, y, { w, h });
const gust = (c, x, y, w, o = {}) => c.e('gust', x, y, { w, h: 18, dx: -4.4, period: 9, time: 3.8, ...o });
export function RungChay() {
  const c = new Canvas('RungChay', 330, 90, { theme: 'TroNui', backdrop: 'HoaTro', title: 'Rừng Cháy', music: 'music_hoa_ash', air: ' ', tint: '#f0cfba', ambient: 0.72 });
  c.run(3, 34, 'f12 @exit:to=HanhLang,entry=start,w=4,h=12,need=hoa_restored f5', { dir: -1, clear: 28 });
  let [x, y] = c.run(4, 34, 'f3 @entry:id=start f5 @sign:text=sign_rungchay f5 @entry:id=from_boss f4 @npc:id=nhat f8 @enemy:kind=g f7 g5~ f6 u2 f6 @enemy:kind=f>1^5 f7 d2 f6 g6~ f7 @event:id=danger_hoa,w=7,h=9 f14 @npc:id=thophao f9 @shrine:id=rungchay f8', { clear: 28 });
  const g0 = x; [x, y] = c.run(x, y, 'f6 @enemy:kind=g f6 u2 f5 g6~ f5 u2 f5 @enemy:kind=r f7 d3 f6 g5~ f6 @enemy:kind=a f7', { clear: 28 }); gust(c, (g0 + x) / 2, y - 4, x - g0, { h: 22 });
  bud(c, x + 4, y); bud(c, x + 13, y); [x, y] = c.run(x, y, 'g8~/6 f2 g7~/6 f7 @enemy:kind=g f6 u2 f6', { clear: 26 });
  let q = [x, y]; [x, y] = c.run(x, y, 'f10 d2 f8 @zone:id=zone_rong,w=28,h=15,waves=caotro+caotro|ngaithan+ngaithan+kydong|rongthan>10 f24 @stele:id=stele_14,text=stele14 f7 @ability:kind=ThermalGlide,id=ab_glide f6 @hint:text=glide f5', { clear: 28 });
  c.sol(q[0] + 1, q[1] + 4, 7, 1); c.e('relic', q[0] + 5, q[1] + 5, { id: 'relic_fuse', kind: 'relic_fuse', text: 'item.relic_fuse' });
  // hai hồ lửa rộng: lượn từ cột khí này sang cột khí kia
  let px = x; [x, y] = c.run(x, y, 'g14~/6 f3 g14~/6 f7 @enemy:kind=f>1^5 f7', { clear: 30 }); hot(c, px + 7, y - 5, 5, 16); hot(c, px + 24, y - 5, 5, 16);
  [x, y] = c.run(x, y, '@shrine:id=bohoa f9 @enemy:kind=a f8 @entry:id=from_dongtro f4 @exit:to=DongTro,entry=start,w=4,h=12 f5', { clear: 26 });
  c.room('Rừng cháy', -90, 18, 460, 78);
  c.ledges({ seed: 112, chance: 0.4 }); c.deco([['rock', 2], ['dead_bush', 2], ['dead_tree', 8], ['dead_tree', 8]], { every: 6, seed: 113 }); return c;
}
export function DongTro() {
  const c = new Canvas('DongTro', 300, 90, { theme: 'TroNui', backdrop: 'HoaTro', title: 'Đồng Tro', music: 'music_hoa_ash', air: ' ', tint: '#eccabc', ambient: 0.7 });
  const br = (o) => `@chime:kind=brazier,order=${o},done=braziers,need=tro_ask,text=braziers_done,id=brazier_${o},time=8`;
  let [x, y] = c.run(4, 34, `f3 @entry:id=start f5 @sign:text=sign_dongtro f8 @enemy:kind=g f7 u2 f6 @enemy:kind=r f7 d2 f6 g6~ f7 @npc:id=trobay f8 ${br(0)} f8 ${br(1)} f8 ${br(2)} f8 @shrine:id=dongtro f8`, { clear: 28 });
  let px = x; [x, y] = c.run(x, y, 'g24~/6 f6 u2 f6 @enemy:kind=f>1^5 f6', { clear: 30 }); hot(c, px + 6, y - 7, 4, 15); hot(c, px + 17, y - 7, 4, 17);
  const g0 = x; [x, y] = c.run(x, y, 'f6 @enemy:kind=a f7 g5~ f5 u2 f6 @enemy:kind=g f7 d2 f5 g6~ f7', { clear: 28 }); gust(c, (g0 + x) / 2, y - 4, x - g0, { h: 22, dx: -5 });
  // đảo treo: lượn lên cao lấy sợi than của Nhật
  px = x; [x, y] = c.run(x, y, 'g20~/6 f6', { clear: 34 }); hot(c, px + 9, y - 5, 5, 24); c.sol(px + 13, y + 9, 5, 1); c.e('relic', px + 15, y + 10, { id: 'relic_ember', kind: 'relic_ember', text: 'item.relic_ember' }); c.e('ore', px + 17, y + 10, { kind: 'than_loi_do', n: 2 });
  [x, y] = c.run(x, y, 'f6 @event:id=wonder_hoa,w=12,h=9 f16 @zone:id=zone_te,w=28,h=14,waves=kydong+caotro|bophao+ngaithan+ngaithan|tegiac>10 f24 @stele:id=stele_15,text=stele15 f8 @enemy:kind=r f7 @shrine:id=channui f9 @entry:id=from_suonlua f4 @exit:to=SuonLua,entry=start,w=4,h=12 f5', { clear: 26 });
  c.room('Đồng tro', -90, 18, 460, 78);
  c.ledges({ seed: 122, chance: 0.35 }); c.deco([['rock', 2], ['dead_bush', 2], ['dead_tree', 8], ['statue', 7]], { every: 7, seed: 123 }); return c;
}
export function SuonLua() {
  const c = new Canvas('SuonLua', 220, 150, { theme: 'MiengLua', backdrop: 'HoaTro', title: 'Sườn Lửa', music: 'music_hoa_volcano', tint: '#f4c8a8', ambient: 0.66 });
  let [x, y] = c.run(4, 20, 'f3 @entry:id=start f5 @sign:text=sign_suonlua f8 @enemy:kind=g f7 g5~ f6 u2 f6 @enemy:kind=a f7 @shrine:id=suonlua f8', { clear: 13 });
  // ống khói thứ nhất: cột khí nóng nâng lên, rẽ vào gờ bên phải
  const up = (X, Y, w, h) => { c.hole(X, Y - 4, w, h + 14); c.tox(X, Y - 4, w, 3); hot(c, X + w / 2 - 0.5, Y - 4, w - 2, h + 5); };
  up(x, y, 14, 30); c.e('dew', x + 1, y + 16, { id: 'dew_hoa' }); c.sol(x, y + 13, 3, 3); [x, y] = c.run(x + 14, y + 30, 'f8 @enemy:kind=r f8 u2 f6 @event:id=wonder_suonlua,w=12,h=9 f10 g6~ f7 @enemy:kind=f>1^5 f7 @zone:id=zone_dao,w=26,h=13,waves=kydong+kydong|bophao+caotro+ngaithan|daophu>10 f24 @shrine:id=lungnui f8', { clear: 14 });
  // buồng ấn Mặt Trời: mang lửa chạy qua bảy mốc trước khi nó tắt
  const ax = x; c.hole(ax, y, 34, 30); c.win(ax + 9, y + 10, 16, 16); c.e('stele', ax + 3, y, { id: 'stele_16', text: 'stele16' }); c.e('ability', ax + 9, y, { kind: 'Hoa', id: 'ab_hoa' });
  for (const [a, b, n] of [[14, 2, 5], [21, 4, 5], [28, 6, 6], [20, 9, 5], [12, 11, 5], [4, 13, 6]]) c.plat(ax + a, y + b, n);
  [[16, 3], [23, 5], [30, 7], [22, 10], [14, 12], [6, 14]].forEach(([a, b], i) => c.e('stop', ax + a, y + b, { key: 'ab_hoa', order: i }));
  // cửa thép chỉ Chân Hỏa nung chảy, rồi ống khói cuối lên miệng núi
  [x, y] = c.run(ax + 34, y, '@gate:kind=steel,key=Hoa,id=gate_lua f8 @enemy:kind=a f8 d2 f6', { clear: 13 });
  up(x, y, 14, 34); c.sol(x + 11, y + 15, 3, 3); [x, y] = c.run(x + 14, y + 34, 'f7 @enemy:kind=g f7 @shrine:id=truocphuong f9 @entry:id=from_boss f4 @exit:to=MiengLua,entry=start,w=4,h=10 f5', { clear: 12 });
  c.room('Chân sườn', -90, -10, 200, 44).room('Sườn lửa', -90, 34, 420, 64).room('Vành miệng núi', ax + 40, 74, 200, 90);
  c.ledges({ seed: 132, chance: 0.35 }); c.lights({ lamp: 15 }); c.deco([['rock', 2], ['statue', 7], ['rock', 2]], { every: 7, seed: 133 }); return c;
}
export function MiengLua() {
  const c = new Canvas('MiengLua', 116, 48, { theme: 'MiengLua', backdrop: 'HoaTro', title: 'Miệng Lửa', music: 'music_hoa_volcano', tint: '#f8c8a0', ambient: 0.68 });
  arena(c, { boss: 'phuong', core: 'core_hoa', to: 'RungChay', names: ['Hành lang tro', 'Miệng lửa', 'Buồng Lõi Hỏa'],
    hall: 'f4 @entry:id=start f6 @npc:id=nhat,need=nhat_here,done=boss_phuong f4 @event:id=meet_nhat,w=8,h=9,need=ab_hoa f12', after: '@npc:id=nhat,need=boss_phuong f8 @npc:id=trobay,need=boss_phuong f6' });
  c.lights({ lamp: 14 }); return c;
}
export const AREAS = [RungChay, DongTro, SuonLua, MiengLua];
export const CAST = {
  RungChay: { g: ['caotro', 'kydong'], a: ['kydong'], r: ['bophao'], f: ['ngaithan'], more: 3 }, DongTro: { g: ['kydong', 'caotro'], a: ['kydong'], r: ['bophao'], f: ['ngaithan'], more: 2 },
  SuonLua: { g: ['kydong', 'caotro'], a: ['kydong'], r: ['bophao'], f: ['ngaithan'], more: 2 }, MiengLua: { g: ['caotro'], a: ['kydong'], r: ['bophao'], f: ['ngaithan'], more: 0 },
};
export const PAL = { kydong: 'caotro', caotro: 'kydong', bophao: 'ngaithan', ngaithan: 'ngaithan' }, FLY = ['ngaithan'];
export const WILD = {
  RungChay: { hoa_tan_lua: 3, reu_than: 3, than_loi_do: 3, ca_dung_nham: 2 }, DongTro: { hoa_tan_lua: 3, reu_than: 2, than_loi_do: 3, ca_dung_nham: 2 },
  SuonLua: { reu_than: 2, thuy_tinh_dung_nham: 3, than_loi_do: 3 }, MiengLua: {},
};
export const PLANTS = ['hoa_tan_lua', 'reu_than'], CRITTERS = ['ca_dung_nham'], WATER = ['ca_dung_nham'];
