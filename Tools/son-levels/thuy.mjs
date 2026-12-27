// Bốn khu của chương 4, vùng Thủy: Bờ Suối, Thác Nước, Đáy Sâu, Thành Phố Chìm.
// Bờ Suối cho Lướt Thủy Triều (bơi, lướt dưới nước), Thác Nước cho Dội Sóng (bật khỏi giọt nước), Đáy Sâu cho hệ Thủy.
import { Canvas } from './canvas.mjs'; import { arena, area, shaft } from './arena.mjs';
const bud = (c, x, y, up = 5) => c.e('anchor', x, y + up), drop = (c, x, y) => c.e('drop', x, y), air = (c, x, y) => c.e('bubble', x, y);
const gust = (c, x, y, w, o = {}) => c.e('gust', x, y, { w, h: 18, dx: -4, period: 10, time: 4, ...o });
/** Hồ bơi được: khoét lòng từ (x, y) rộng w cao h rồi đổ nước tới mặt. */
const pool = (c, x, y, w, h, o = {}) => { c.hole(x, y, w, h); area(c, 'water', x, y, w, h, o); };
export function BoSuoi() {
  const c = new Canvas('BoSuoi', 330, 80, { theme: 'ThacNuoc', backdrop: 'ThuyThac', title: 'Bờ Suối', music: 'music_thuy_river', air: ' ', tint: '#d8e8ee', ambient: 0.8 });
  c.run(3, 34, 'f7 @gate:kind=flame,key=Thuy,id=gate_hoa f7 @exit:to=RungChay,entry=start,w=4,h=12,need=thuy_restored f5', { dir: -1, clear: 28 });
  let [x, y] = c.run(4, 34, 'f3 @entry:id=start f5 @sign:text=sign_bosuoi f5 @entry:id=from_boss f4 @npc:id=luu f9 @enemy:kind=g f7 g5~ f6 u2 f6 @enemy:kind=f>1^5 f6 d2 f6 g6~ f7 @event:id=wonder_thuy,w=12,h=9 f9 @shrine:id=bosuoi f8', { clear: 28 });
  const g0 = x; [x, y] = c.run(x, y, 'f6 @enemy:kind=g f6 u2 f5 g5~ f5 u2 f5 @enemy:kind=r f7 d2 f5 g6~ f6 @enemy:kind=a f7', { clear: 28 }); gust(c, (g0 + x) / 2, y - 4, x - g0, { h: 22 });
  bud(c, x + 4, y); [x, y] = c.run(x, y, 'g9~/6 f7 @enemy:kind=f>1^5 f6 u2 f6', { clear: 26 });
  let q = [x, y]; [x, y] = c.run(x, y, 'f10 d2 f8 @zone:id=zone_suoi,w=26,h=13,waves=sam+sam|cachuon+cachuon+tomtit|caugai+tomtit+sam>9 f24 @stele:id=stele_11,text=stele11 f7 @ability:kind=HydroDash,id=ab_dive f6 @hint:text=dive f5', { clear: 26 });
  c.sol(q[0] + 1, q[1] + 4, 7, 1); c.e('relic', q[0] + 5, q[1] + 5, { id: 'relic_oar', kind: 'relic_oar', text: 'item.relic_oar' });
  // suối ngầm: phải lặn qua đoạn đường hầm ngập nước
  const px = x; c.hole(px, y - 1, 36, 20); pool(c, px, y - 12, 9, 11); pool(c, px + 9, y - 12, 18, 5, { dx: 2 }); pool(c, px + 27, y - 12, 9, 11); c.sol(px + 9, y - 7, 18, 26); air(c, px + 13, y - 8); air(c, px + 24, y - 9);
  c.e('ore', px + 18, y - 12, { kind: 'san_ho_thep', n: 2 }); c.plat(px + 31, y - 1, 5);
  [x, y] = c.run(px + 36, y, 'f7 @enemy:kind=g f7 u2 f6 @shrine:id=cuasuoi f8 @enemy:kind=a f7 @entry:id=from_thacnuoc f4 @exit:to=ThacNuoc,entry=start,w=4,h=12 f5', { clear: 22 });
  c.room('Bờ suối', -90, 14, 460, 76);
  c.ledges({ seed: 82, chance: 0.4 }); c.deco([['rock', 2], ['dead_bush', 2], ['dead_tree', 8], ['rock', 2]], { every: 7, seed: 83 }); return c;
}
export function ThacNuoc() {
  const c = new Canvas('ThacNuoc', 250, 140, { theme: 'ThacNuoc', backdrop: 'ThuyThac', title: 'Thác Nước', music: 'music_thuy_river', air: ' ', tint: '#d4e6f0', ambient: 0.78 });
  const sl = (o) => `@chime:kind=sluice,order=${o},done=sluices,need=trai_ask,text=sluices_done,id=sluice_${o}`;
  let [x, y] = c.run(4, 24, `f3 @entry:id=start f5 @sign:text=sign_thacnuoc f7 @enemy:kind=g f7 g5~ f6 @npc:id=ngoctrai f8 ${sl(1)} f6 ${sl(2)} f6 ${sl(0)} f8 @enemy:kind=f>1^5 f7 @shrine:id=thacnuoc f8`, { clear: 28 });
  // hồ dưới chân thác, dòng chảy đẩy ngược
  pool(c, x, y - 11, 26, 10, { dx: -2 }); c.hole(x, y - 1, 26, 30); air(c, x + 8, y - 9); air(c, x + 18, y - 8); c.e('ore', x + 13, y - 11, { kind: 'san_ho_thep', n: 2 }); c.plat(x + 11, y - 1, 4); x += 26;
  [x, y] = c.run(x, y, 'f9 @event:id=danger_thuy,w=7,h=9 f14 @zone:id=zone_thac,w=28,h=14,waves=sam+tomtit|cachuon+cachuon+caugai|bachtuoc>10 f24 @stele:id=stele_12,text=stele12 f7 @ability:kind=TidalBash,id=ab_bash f6 @hint:text=bash f6', { clear: 28 });
  // giếng thác: vách có gờ, chỉ lên được bằng cách bật qua từng giọt nước
  const tx = x, y0 = y; c.hole(tx, y0, 24, 70); let yy = y0;
  for (let k = 0; k < 4; k++) { const L = k % 2 === 0; c.sol(tx, yy + 11, 7, 1); c.sol(tx + 17, yy + 11, 7, 1); if (k) c.plat(tx + 8, yy - 1, 8); drop(c, tx + (L ? 14 : 9), yy + 4.2); drop(c, tx + (L ? 9 : 14), yy + 7.6); drop(c, tx + 11.5, yy + 10.6); yy += 14; }
  c.plat(tx + 8, yy - 1, 8); c.e('dew', tx + 2, y0 + 12, { id: 'dew_thac' }); c.e('enemy', tx + 4, y0 + 27, { kind: 'f' });
  c.hole(tx + 17, yy, 8, 18); c.sol(tx + 17, yy - 3, 7, 3);
  [x, y] = c.run(tx + 24, yy, 'f8 @event:id=wonder_thac,w=12,h=9 f9 @enemy:kind=r f8 u2 f6 g5~ f7 @enemy:kind=f>1^5 f7 @shrine:id=dinhthac f9', { clear: 20 });
  // miệng vực: nhảy xuống cột nước dẫn thẳng tới đáy sâu
  pool(c, x, y - 40, 12, 38); c.hole(x, y - 2, 12, 22); for (const h of [8, 18, 28]) air(c, x + (h % 4 ? 3 : 9), y - 40 + h);
  c.air = '.'; pool(c, x + 12, y - 40, 14, 7); c.hole(x + 26, y - 40, 24, 16); area(c, 'water', x + 26, y - 40, 8, 7); c.sol(x + 34, y - 40, 16, 6); c.run(x + 34, y - 34, 'f6 @entry:id=from_daysau f4 @exit:to=DaySau,entry=start,w=4,h=10 f5', { clear: 10 });
  c.room('Chân thác', -90, -10, tx + 90, 80).room('Giếng thác', tx, y0 - 8, 24, 66).room('Đỉnh thác', tx + 24, y - 50, 260, 90);
  c.ledges({ seed: 92, chance: 0.35 }); c.lights({ lamp: 17 }); c.deco([['rock', 2], ['dead_bush', 2], ['dead_tree', 8]], { every: 7, seed: 93 }); return c;
}
export function DaySau() {
  const c = new Canvas('DaySau', 240, 120, { theme: 'ThanhPhoChim', backdrop: 'ThuyThac', title: 'Đáy Sâu', music: 'music_thuy_deep', tint: '#c4e4ee', ambient: 0.6 });
  let [x, y] = c.run(4, 80, 'f3 @entry:id=start f5 @sign:text=sign_daysau f8 @enemy:kind=g f7 @npc:id=gacden f8 u2 f6 @enemy:kind=a f7 @shrine:id=daysau f8', { clear: 12 });
  // hang ngập thứ nhất: lặn xuống rồi trồi lên ở hốc khí
  pool(c, x, y - 30, 12, 29); c.hole(x, y - 1, 12, 12); pool(c, x + 12, y - 30, 34, 13); for (const [a, b] of [[4, 16], [8, 6], [22, 5], [34, 8]]) air(c, x + a, y - 30 + b);
  c.e('relic', x + 28, y - 30, { id: 'relic_wick', kind: 'relic_wick', text: 'item.relic_wick' }); c.e('ore', x + 18, y - 30, { kind: 'san_ho_thep', n: 2 }); for (const a of [20, 31]) c.sol(x + a, y - 22, 3, 5);
  area(c, 'dark', x + 12, y - 32, 36, 16, { done: 'den_done', id: 'vuc' });
  const ux = x + 46; pool(c, ux, y - 30, 10, 17); c.hole(ux, y - 13, 10, 12); [x, y] = c.run(ux + 10, y - 13, 'f8 @enemy:kind=g f7 @event:id=wonder_daysau,w=12,h=9 f9 @zone:id=zone_den,w=26,h=13,waves=cachuon+cachuon+sam|caugai+tomtit|longden>10 f24 @stele:id=stele_13,text=stele13 f8 @shrine:id=buongthuy f8', { clear: 14 });
  // buồng ấn Thủy: hồ tròn, bơi theo bảy mốc sáng thuận dòng
  const ax = x; c.hole(ax, y, 30, 12); pool(c, ax + 6, y - 22, 24, 21); c.hole(ax + 6, y - 1, 24, 2); c.sol(ax, y - 3, 6, 3); c.e('ability', ax + 3, y, { kind: 'Thuy', id: 'ab_thuy' });
  [[8, -4], [11, -8], [15, -11], [19, -14], [23, -11], [26, -7], [22, -4]].forEach(([a, b], i) => c.e('stop', ax + a, y + b, { key: 'ab_thuy', order: i })); air(c, ax + 9, y - 16); air(c, ax + 27, y - 15); c.e('dew', ax + 18, y - 22, { id: 'dew_thuy' });
  [x, y] = c.run(ax + 30, y, 'f6 @gate:kind=flame,key=Thuy,id=gate_ngoc f8 @enemy:kind=a f8 d2 f6 g5^ f7 @enemy:kind=r f7 @shrine:id=truocca f9 @entry:id=from_boss f4 @exit:to=ThanhPhoChim,entry=start,w=4,h=10 f5', { clear: 12 });
  c.room('Miệng vực', -90, 72, 200, 40).room('Hang ngập', -90, 40, ux + 100, 32).room('Buồng ấn Thủy', ux + 10, 34, 260, 60);
  c.ledges({ seed: 102, chance: 0.35 }); c.lights({ lamp: 15 }); c.deco([['rock', 2], ['statue', 7], ['rock', 2]], { every: 7, seed: 103 }); return c;
}
export function ThanhPhoChim() {
  const c = new Canvas('ThanhPhoChim', 116, 48, { theme: 'ThanhPhoChim', backdrop: 'ThuyThac', title: 'Thành Phố Chìm', music: 'music_thuy_deep', tint: '#c8ecf0', ambient: 0.64 });
  arena(c, { boss: 'megalo', core: 'core_thuy', to: 'BoSuoi', names: ['Phố chìm', 'Đền vòm', 'Buồng Lõi Thủy'],
    hall: 'f28', after: '@npc:id=luu,need=boss_megalo f8 @npc:id=gacden,need=boss_megalo f6' });
  c.run(1, 12, 'f8 @event:id=meet_luu,w=8,h=9,need=ab_thuy f5 @npc:id=luu,need=luu_here,done=boss_megalo f16 @zone:id=zone_giao,w=26,h=12,waves=tomtit+sam|cachuon+cachuon+cachuon|giaolong>10 f22 @enemy:kind=g f8 @entry:id=start f6', { dir: -1, clear: 12 });
  c.lights({ lamp: 14 }); return c;
}
export const AREAS = [BoSuoi, ThacNuoc, DaySau, ThanhPhoChim];
export const CAST = {
  BoSuoi: { g: ['sam', 'tomtit'], a: ['sam'], r: ['caugai'], f: ['cachuon'], more: 3 }, ThacNuoc: { g: ['tomtit', 'sam'], a: ['sam'], r: ['caugai'], f: ['cachuon'], more: 2 },
  DaySau: { g: ['sam', 'caugai', 'tomtit'], a: ['sam'], r: ['caugai'], f: ['cachuon'], more: 2 }, ThanhPhoChim: { g: ['tomtit'], a: ['sam'], r: ['caugai'], f: ['cachuon'], more: 0 },
};
export const PAL = { sam: 'tomtit', tomtit: 'sam', caugai: 'cachuon', cachuon: 'cachuon' }, FLY = ['cachuon'];
export const WILD = {
  BoSuoi: { sen_mua: 4, san_ho_thep: 3, tho: 1, co: 2, sua_kinh: 2 }, ThacNuoc: { sen_mua: 3, san_ho_thep: 3, co: 1 },
  DaySau: { rong_sang: 4, ngoc_bien_sau: 3, san_ho_thep: 3 }, ThanhPhoChim: { rong_sang: 1, ngoc_bien_sau: 1 },
};
export const PLANTS = ['sen_mua', 'rong_sang'], CRITTERS = ['sua_kinh'], WATER = ['sua_kinh'];
