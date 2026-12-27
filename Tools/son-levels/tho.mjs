// Bốn khu của chương 3, vùng Thổ: Hẻm Núi, Sa Mạc, Mỏ Quặng, Lòng Núi. Tới đây đã có Dash, Bám Tường, Dây Leo, Nhảy Nở Hoa.
// Hẻm Núi cho Dậm Địa Chấn (phá nền nứt), Sa Mạc cho Cột Hổ Phách (bệ hổ phách), Mỏ Quặng cho hệ Thổ.
import { Canvas } from './canvas.mjs'; import { arena, area, crack, shaft } from './arena.mjs';
const bud = (c, x, y, up = 5) => c.e('anchor', x, y + up);
/** Gió cát thổi ngược hướng đi trên một đoạn dài w ô, tâm ở x. */
const gust = (c, x, y, w, o = {}) => c.e('gust', x, y, { w, h: 16, dx: -4.2, period: 9, time: 3.6, ...o });
export function HemNui() {
  const c = new Canvas('HemNui', 330, 84, { theme: 'HemNui', backdrop: 'ThoHem', title: 'Hẻm Núi', music: 'music_tho_canyon', air: ' ', tint: '#f6e2bc', ambient: 0.86 });
  // phía tây: bờ suối, chỉ sang được khi đất đã hồi sinh
  c.run(3, 34, 'f7 @gate:kind=tide,key=Tho,id=gate_thuy f7 @exit:to=BoSuoi,entry=start,w=4,h=12,need=tho_restored f5', { dir: -1, clear: 28 });
  let [x, y] = c.run(4, 34, 'f3 @entry:id=start f5 @sign:text=sign_hemnui f5 @entry:id=from_boss f3 @npc:id=thach,need=tho_restored f6 @npc:id=chuot f8 @enemy:kind=g f7 u2 f4 u2 f5 @enemy:kind=f>1^5 f6 d2 f5 g5^ f7 @event:id=wonder_tho,w=12,h=9 f9 @shrine:id=hemnui f8', { clear: 28 });
  const g0 = x; [x, y] = c.run(x, y, 'f6 @enemy:kind=g f6 u3 f4 t3 f7 d2 f5 @enemy:kind=a f7 g4^/6 f6 u2 f6 @enemy:kind=f>1^5 f5 d3 f6 g5^ f7', { clear: 28 }); gust(c, (g0 + x) / 2, y - 4, x - g0, { h: 22 });
  // hai trụ đá giữa vực, đu dây hoặc nhảy ba bước
  bud(c, x + 4, y); [x, y] = c.run(x, y, 'g9^/8 f5 u2 f5 @enemy:kind=r f6', { clear: 26 });
  let q = [x, y]; [x, y] = c.run(x, y, 'f12 d2 f6 @event:id=danger_tho,w=7,h=9 f15 @zone:id=zone_rua,w=28,h=14,waves=bocap+tete|kenken+kenken+bocap|ruanui>10 f26 @stele:id=stele_8,text=stele8 f7 @ability:kind=SeismicSlam,id=ab_slam f6 @hint:text=slam f5', { clear: 26 });
  c.sol(q[0] + 1, q[1] + 4, 8, 1); c.e('relic', q[0] + 5, q[1] + 5, { id: 'relic_map1', kind: 'relic_map', text: 'item.relic_map1' }); c.e('ore', q[0] + 7, q[1] + 5, { kind: 'quang_sau', n: 2 });
  // nền nứt: dậm vỡ mới rơi xuống hang gió
  const sx = x; c.hole(sx, y, 7, 26); c.hole(sx, 12, 7, y - 12, '.'); crack(c, sx, y, 7, 'gate_nut'); shaft(c, sx, 7, y - 2, 12); c.sol(sx + 7, y - 2, 6, 24);
  c.air = '.'; [x, y] = c.run(sx, 12, 'f13 @enemy:kind=a f7 u2 f6 g4^ f6 @npc:id=bagom f8 @enemy:kind=g f7 d2 f7 @enemy:kind=f>1^4 f7 @shrine:id=hanggio f8 u2 f4 u2 f6', { clear: 11 });
  c.air = ' '; c.run(x, y, 'f6 @entry:id=from_samac f4 @exit:to=SaMac,entry=start,w=4,h=12 f5', { clear: 14 });
  c.room('Hẻm núi', -90, 22, 460, 64).room('Hang gió', sx - 60, -20, 300, 42);
  c.ledges({ seed: 52, chance: 0.4 }); c.lights({ lamp: 17 }); c.deco([['rock', 2], ['dead_bush', 2], ['statue', 7], ['rock', 2]], { every: 7, seed: 53 }); return c;
}
export function SaMac() {
  const c = new Canvas('SaMac', 330, 90, { theme: 'HemNui', backdrop: 'ThoHem', title: 'Sa Mạc Nuốt Tiếng', music: 'music_tho_canyon', air: ' ', tint: '#fbe6b4', ambient: 0.9 });
  let [x, y] = c.run(4, 34, 'f3 @entry:id=start f5 @sign:text=sign_samac f8 @enemy:kind=g f7 u1 f6 u1 f7 g5~ f6 d1 f6 @enemy:kind=r f7 g6~ f7 @shrine:id=samac f8', { clear: 28 });
  // cồn cát: bão thổi, cát lún giữa các mỏm đá
  const g0 = x; [x, y] = c.run(x, y, 'f5 @enemy:kind=g f7 u2 f5 g5~ f4 g5~ f5 u2 f6 @enemy:kind=f>1^5 f6 d3 f5 g6~ f6 @enemy:kind=a f8', { clear: 28 }); gust(c, (g0 + x) / 2, y - 6, x - g0, { h: 24, dx: -5, period: 8, time: 3.4 });
  c.sol(x - 9, y + 4, 7, 1); c.e('relic', x - 5, y + 5, { id: 'relic_shard1', kind: 'relic_shard', text: 'item.relic_shard' });
  [x, y] = c.run(x, y, 'f9 @event:id=wonder_samac,w=12,h=9 f16 @zone:id=zone_giun,w=28,h=14,waves=bocap+xuong|tete+kenken+kenken|giun>10 f22 @stele:id=stele_9,text=stele9 f7 @ability:kind=AmberPillar,id=ab_pillar f6 @hint:text=pillar f5 @socket: f5', { clear: 28 });
  // vách bảy ô có gờ: chỉ lên được từ đầu cột hổ phách
  const lip = (X, Y, h) => { c.sol(X - 1, Y + h - 1, 1, 1); };
  lip(x, y, 8); [x, y] = c.run(x, y + 8, 'f8 @enemy:kind=g f7 @enemy:kind=f>1^5 f7 g5^/6 f7 @socket: f5', { clear: 22 });
  c.e('relic', x - 9, y + 0, { id: 'relic_shard2', kind: 'relic_shard', text: 'item.relic_shard' });
  lip(x, y, 8); [x, y] = c.run(x, y + 8, 'f7 @shrine:id=mieumo f8 @enemy:kind=r f8 d2 f7 @enemy:kind=a f8 u2 f6', { clear: 18 });
  // lối vào mỏ: ngôi mộ cổ rỗng ruột
  const sx = x; c.hole(sx, y - 34, 8, 34, '.'); c.hole(sx, y, 8, 18); shaft(c, sx, 8, y, y - 34, 5); c.air = '.';
  [x, y] = c.run(sx, y - 34, 'f14 @enemy:kind=g f6 @event:id=meet_thach_home,w=8,h=9 f9 @relic:id=relic_shard3,kind=relic_shard,text=item.relic_shard f7 @entry:id=from_moquang f4 @exit:to=MoQuang,entry=start,w=4,h=10 f5', { clear: 10 });
  c.room('Sa mạc', -90, 22, 420, 90).room('Mộ cổ', sx - 30, y - 12, 200, 28);
  c.ledges({ seed: 62, chance: 0.3 }); c.lights({ lamp: 15 }); c.deco([['rock', 2], ['dead_bush', 2], ['statue', 7], ['dead_bush', 2]], { every: 8, seed: 63 }); return c;
}
export function MoQuang() {
  const c = new Canvas('MoQuang', 230, 130, { theme: 'MoQuang', backdrop: 'ThoHem', title: 'Mỏ Quặng Bỏ Hoang', music: 'music_tho_cave', tint: '#f0dcb8', ambient: 0.6 });
  let [x, y] = c.run(4, 92, 'f3 @entry:id=start f5 @sign:text=sign_moquang f7 @npc:id=thach,need=thach_home,done=tho_restored f8 @chime:kind=weight,order=1,done=weights,need=thach_weigh,text=weights_done,id=weight_1 f5 @chime:kind=weight,order=2,done=weights,need=thach_weigh,text=weights_done,id=weight_2 f5 @chime:kind=weight,order=0,done=weights,need=thach_weigh,text=weights_done,id=weight_0 f8 @enemy:kind=g f7 g4^ f6 @shrine:id=moquang f8', { clear: 12 });
  // giếng lồng thứ nhất dẫn xuống tầng tối
  let sx = x; c.hole(sx, 58, 9, y - 58 + 12); shaft(c, sx, 9, y, 58, 5);
  const d0 = sx; [x, y] = c.run(sx, 58, 'f14 @enemy:kind=a f8 u2 f6 g4^ f6 @enemy:kind=f>1^4 f7 d2 f7 @event:id=wonder_moquang,w=10,h=9 f9 @npc:id=chuot,need=chuot_ask f8 @relic:id=relic_map2,kind=relic_map,text=item.relic_map2 f7 @enemy:kind=r f7 u2 f5 @socket: f5', { clear: 11 });
  c.sol(x - 1, y + 7, 1, 1); [x, y] = c.run(x, y + 8, 'f7 @ore:kind=quang_sau,n=2 f5 @enemy:kind=g f8 @shrine:id=tangtoi f8', { clear: 10 }); area(c, 'dark', d0 + 10, 50, x - d0 - 24, 24, { done: 'weights', id: 'mo' });
  // giếng thứ hai, buồng ấn Thổ: sàn phẳng rộng cho ba vòng sóng địa chấn
  c.hole(x, 24, 10, y - 24 + 10); shaft(c, x, 10, y, 24, 5);
  [x, y] = c.run(x + 9, 24, 'f11 @enemy:kind=g f8 @stele:id=stele_10,text=stele10 f16 @ability:kind=Tho,id=ab_tho f15', { dir: -1, clear: 13 });
  [x, y] = c.run(x, y, '@gate:kind=tide,key=Tho,id=gate_mo f8 @enemy:kind=a f8 @zone:id=zone_da,w=26,h=13,waves=bocap+tete|kenken+kenken+xuong|nguoida>11 f24 d2 f7 g6~ f7 @enemy:kind=r f6 u2 f7 @shrine:id=truocret f9 @entry:id=from_boss f4 @exit:to=LongNui,entry=start,w=4,h=10 f5', { dir: -1, clear: 13 });
  c.room('Cửa mỏ', -90, 84, 320, 60).room('Tầng tối', -90, 46, 420, 38).room('Buồng ấn Thổ', -90, -10, 420, 56);
  c.ledges({ seed: 72, chance: 0.4 }); c.lights({ lamp: 15 }); c.deco([['rock', 2], ['statue', 7], ['rock', 2], ['dead_bush', 2]], { every: 7, seed: 73 }); return c;
}
export function LongNui() {
  const c = new Canvas('LongNui', 116, 48, { theme: 'MoQuang', backdrop: 'ThoHem', title: 'Lòng Núi', music: 'music_tho_cave', tint: '#f4deb0', ambient: 0.62 });
  arena(c, { boss: 'ret', core: 'core_tho', to: 'HemNui', names: ['Hành lang đá', 'Lòng núi', 'Buồng Lõi Thổ'],
    hall: 'f4 @entry:id=start f6 @npc:id=chuot,need=chuot_here,done=boss_ret f4 @event:id=meet_chuot,w=8,h=9,need=ab_tho f12', after: '@npc:id=thach,need=boss_ret f8 @npc:id=chuot,need=boss_ret f6' });
  c.lights({ lamp: 14 }); return c;
}
export const AREAS = [HemNui, SaMac, MoQuang, LongNui];
export const CAST = {
  HemNui: { g: ['bocap', 'tete', 'bocap'], a: ['tete'], r: ['xuong'], f: ['kenken'], more: 3 }, SaMac: { g: ['bocap', 'xuong', 'tete'], a: ['tete'], r: ['xuong'], f: ['kenken'], more: 2 },
  MoQuang: { g: ['tete', 'bocap'], a: ['tete'], r: ['xuong'], f: ['kenken'], more: 2 }, LongNui: { g: ['bocap'], a: ['tete'], r: ['xuong'], f: ['kenken'], more: 0 },
};
export const PAL = { bocap: 'tete', tete: 'bocap', xuong: 'kenken', kenken: 'kenken' }, FLY = ['kenken'];
export const WILD = {
  HemNui: { xuong_rong_hoa: 3, co_cat: 3, ho_phach: 3, quang_sau: 2, tho: 2, co: 1 }, SaMac: { xuong_rong_hoa: 4, co_cat: 3, ho_phach: 3, quang_sau: 2, tho: 1 },
  MoQuang: { ho_phach: 4, quang_sau: 4, ca_hang_trang: 1 }, LongNui: {},
};
export const PLANTS = ['xuong_rong_hoa', 'co_cat'], CRITTERS = ['ca_hang_trang'], WATER = ['ca_hang_trang'];
