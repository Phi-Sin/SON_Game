// Chương cuối, Tâm Địa Cầu: hành lang bắt dùng lại kỹ năng của cả năm vùng, rồi Hỗn Mang Lõi.
import { Canvas } from './canvas.mjs'; import { arena, area, crack, shaft } from './arena.mjs';
const bud = (c, x, y, up = 5) => c.e('anchor', x, y + up);
export function HanhLang() {
  const c = new Canvas('HanhLang', 300, 130, { theme: 'TamDia', backdrop: 'Hall', title: 'Hành Lang Vực Sâu', music: 'music_core', tint: '#e6d4ee', ambient: 0.66 });
  let [x, y] = c.run(4, 84, 'f3 @entry:id=start f5 @sign:text=sign_hanhlang f8 @npc:id=mien,need=hoa_restored f8 @enemy:kind=g f8 @shrine:id=hanhlang f9', { clear: 14 });
  // cánh hoa Mộc: vực gai, hai nụ hoa
  c.e('stele', x + 1, y, { id: 'stele_17', text: 'stele17' }); [x, y] = c.run(x, y, 'f7', { clear: 14 });
  bud(c, x + 4, y); bud(c, x + 12, y); [x, y] = c.run(x, y, 'g17^/7 f7 @npc:id=thach,need=hoa_restored f8 @enemy:kind=f>1^5 f7', { clear: 16 });
  // cánh hoa Thổ: nền nứt, rồi bệ hổ phách dưới vách có gờ
  const sx = x; c.hole(sx, 58, 7, y - 58 + 14); crack(c, sx, y, 7, 'gate_loi'); shaft(c, sx, 7, y - 2, 58); c.sol(sx + 7, y - 4, 6, 20);
  [x, y] = c.run(sx, 58, 'f14 @enemy:kind=a f8 @enemy:kind=g f8 @event:id=wonder_loi,w=12,h=9 f10 @socket: f5', { clear: 12 }); c.sol(x - 1, y + 7, 1, 1);
  [x, y] = c.run(x, y + 8, 'f7 @npc:id=luu,need=hoa_restored f7 @shrine:id=giuahanhlang f8', { clear: 13 });
  // cánh hoa Thủy: đường hầm ngập
  c.hole(x, y - 1, 34, 13); for (const [a, w, h] of [[0, 8, 13], [8, 18, 5], [26, 8, 13]]) { c.hole(x + a, y - 14, w, h); area(c, 'water', x + a, y - 14, w, h); } c.sol(x + 8, y - 9, 18, 24); c.e('bubble', x + 12, y - 11); c.e('bubble', x + 22, y - 11); c.plat(x + 29, y - 1, 5); x += 34;
  [x, y] = c.run(x, y, 'f8 @enemy:kind=f>1^5 f8 @zone:id=zone_loi,w=28,h=14,waves=manh+manh+manh|vebinh+vebinh|vebinh+manh+manh+vebinh>9 f26', { clear: 15 });
  // cánh hoa Hỏa: hồ lửa rộng, hai cột khí nóng
  const px = x; [x, y] = c.run(x, y, 'g14~/6 f3 g14~/6 f8 @npc:id=nhat,need=hoa_restored f8', { clear: 22 }); c.e('updraft', px + 7, y - 5, { w: 5, h: 16 }); c.e('updraft', px + 24, y - 5, { w: 5, h: 16 });
  [x, y] = c.run(x, y, '@shrine:id=truochonmang f9 @stele:id=stele_18,text=stele18 f8 @event:id=before_core,w=8,h=9 f9 @entry:id=from_boss f4 @exit:to=TamLoi,entry=start,w=4,h=10 f5', { clear: 13 });
  c.room('Cánh hoa Mộc', -90, 76, sx + 97, 60).room('Cánh hoa Thổ và Thủy', sx - 30, 40, px - sx + 30, 36).room('Cánh hoa Hỏa', px, 50, 200, 60);
  c.ledges({ seed: 142, chance: 0.35 }); c.lights({ lamp: 15 }); c.deco([['rock', 2], ['statue', 7], ['rock', 2]], { every: 7, seed: 143 }); return c;
}
export function TamLoi() {
  const c = new Canvas('TamLoi', 116, 48, { theme: 'TamDia', backdrop: 'Hall', title: 'Tâm Lõi', music: 'music_core', tint: '#ecd8f4', ambient: 0.7 });
  arena(c, { boss: 'honmang', core: 'core_loi', to: 'DatHoang', names: ['Ngưỡng cửa', 'Tâm Lõi', 'Trái tim Trái Đất'], after: '@event:id=five_petals,w=8,h=9,need=core_loi f12' });
  c.lights({ lamp: 14 }); return c;
}
export const AREAS = [HanhLang, TamLoi];
export const CAST = { HanhLang: { g: ['vebinh', 'manh'], a: ['vebinh'], r: ['manh'], f: ['manh'], more: 3 }, TamLoi: { g: ['vebinh'], a: ['vebinh'], r: ['manh'], f: ['manh'], more: 0 } };
export const PAL = { vebinh: 'manh', manh: 'manh' }, FLY = ['manh'];
export const WILD = { HanhLang: { bui_sao_dat: 4, thep_nguyen_sinh: 4 }, TamLoi: {} };
export const PLANTS = [], CRITTERS = [], WATER = [];
