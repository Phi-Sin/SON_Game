// NPC, vật nhiệm vụ, chuông câu đố và phân cảnh đặt lên bản đồ đã dựng xong (ô của file JSON, y = ô ngay trên sàn). Không đổi địa hình.
// npc: need = chỉ có mặt khi đủ cờ, done = có cờ thì đi khỏi. event: id = phân cảnh trong Tools/son-story/story.mjs, w × h theo đơn vị u.
const npc = (id, x, y, o = {}) => ['npc', x, y, { id, ...o }], ev = (id, x, y, w = 12, o = {}) => ['event', x, y, { id, w, h: 9, ...o }], relic = (id, kind, x, y, text) => ['relic', x, y, { id, kind, text }];
const site = (kind, x, y) => ['site', x, y, { id: 'site_' + kind.toLowerCase(), kind }];
const chime = (kind, order, x, y, o) => ['chime', x, y, { id: `${o.done}_${order}`, kind, order, ...o }];
const bells = { done: 'bells', need: 'tictac_ask', text: 'bells_done' }, sun = { done: 'sun', need: 'dongcon_ask', text: 'sun_done', time: 7 };
// hai trận giữ thung lũng dùng chung một cái chuông bên phải đài hoa; dx = tâm phòng khóa so với chuông (u), w × h theo ô
const siege = (id, text, need, waves) => ['siege', 94, 12, { id, done: id, text, need, waves, dx: -12, w: 42, h: 14 }];
// quái hai màu chờ đúng chỗ phòng khóa cũ, khi vùng đã hồi sinh và đã qua trận giữ thung lũng đầu tiên
const MUTANTS = { KhoVuKhi: ['zone_elite', 'kiemsi_x', 'kim'], ReCo: ['zone_buom', 'buom_x', 'moc'], MoQuang: ['zone_da', 'nguoida_x', 'tho'], ThacNuoc: ['zone_thac', 'bachtuoc_x', 'thuy'], SuonLua: ['zone_dao', 'daophu_x', 'hoa'] };
import { DOORS } from './den.mjs';
export const STORY = {
  LongThan: [npc('lep', 30, 9, { done: 'lep_met' }), ev('lep', 27, 9, 7), npc('vui', 151, 21), ev('wonder_than', 165, 41)],
  DatHoang: [site('Hoa', 44, 11), site('Tho', 61, 13), site('Moc', 70, 13), site('Kim', 78, 12), site('Thuy', 107, 13), ev('wonder_hoang', 53, 12), npc('mien', 69, 13, { done: 'visit_DongCo' }), npc('thepcon', 99, 12, { need: 'kim_restored|thepcon_ask' }), npc('lep', 105, 13, { need: 'loi_restored' }), ev('siege1_call', 82, 12, 44, { need: 'moc_restored|mien_mocend' }), ev('siege2_call', 82, 12, 44, { need: 'siege_1|thuy_restored|luu_thuyend' }),
    siege('siege_1', 'siege1_end', 'moc_restored|scene_siege1_call', 'soi+nhim+soi+nhim|doi+ong+bo+nhen|nhim+soi+heo'), siege('siege_2', 'siege2_end', 'siege_1|scene_siege2_call', 'bocap+sam+nhen+soi|kenken+cachuon+ong+tete|tomtit+bocap+nguoida')],
  NgoaiO: [npc('badong', 8, 9), relic('pearl', 'relic_pearl', 53, 11, 'item.pearl'), ev('danger_ngoaio', 122, 13, 7), npc('rii', 134, 11), relic('wheel', 'relic_wheel', 157, 29, 'item.wheel'), ev('wonder_ngoaio', 148, 11)],
  XuongGiaKim: [ev('wonder_xuong', 41, 67, 8), npc('tictac', 99, 11), chime('chime', 1, 81, 11, bells), chime('chime', 2, 86, 11, bells), chime('chime', 0, 91, 11, bells)],
  ThuVien: [relic('page_1', 'relic_page', 104, 11, 'item.page'), relic('page_2', 'relic_page', 88, 23, 'item.page'), ev('wonder_thuvien', 116, 37), npc('muc', 65, 41), relic('page_3', 'relic_page', 10, 41, 'item.page'), npc('hac', 65, 134, { need: 'hac_here' }), ev('meet_hac', 61, 134, 10)],
  KhoVuKhi: [npc('vodanh', 17, 69, { need: 'vodanh_here' }), ev('meet_vodanh', 13, 69, 8), relic('tag', 'relic_tag', 68, 86, 'item.tag'), npc('khien', 134, 71), ev('wonder_kho', 230, 7)],
  DaiTanTich: [ev('danger_tantich', 75, 15, 9), npc('dongcon', 94, 13), chime('sun_mirror', 0, 103, 13, sun), chime('sun_mirror', 1, 109, 13, sun), chime('sun_mirror', 2, 115, 13, sun), npc('thach', 211, 13, { need: 'thach_here' }), ev('meet_thach', 205, 15, 10)],
  LoPhanUng: [npc('vong', 14, 7, { need: 'vong_here', done: 'boss_goblin' }), ev('meet_vong', 11, 7, 8), npc('vong', 86, 7, { need: 'boss_goblin' }), npc('thepcon', 96, 7, { need: 'boss_goblin', done: 'kim_restored' })],
};
/** Thêm vào JSON của khu; báo lỗi nếu đặt giữa không trung hoặc trong tường. */
export function addStory(j) {
  for (const [t, x, y, o] of STORY[j.name] ?? []) {
    if (j.rows[y][x] === '#' || j.rows[y - 1][x] !== '#') throw new Error(`${j.name}: ${t} ${o.id} ở ${x},${y} không đứng trên sàn`);
    j.ents.push({ t, x: (x + 0.5) * 2, y: y * 2, ...o });
  }
  // cổng đá: mỗi cổng kèm một lối vào đứng ngay trước nó, để bên kia bước về đúng chỗ
  for (const [a, [t, x, y, { back, ...o }]] of DOORS) {
    if (a !== j.name) continue;
    if (j.rows[y][x] === '#' || j.rows[y - 1][x] !== '#') throw new Error(`${j.name}: ${o.id} ở ${x},${y} không đứng trên sàn`);
    j.ents.push({ t, x: (x + 0.5) * 2, y: y * 2, ...o }, { t: 'entry', id: back, x: (x + 0.5) * 2, y: y * 2 });
  }
  const m = MUTANTS[j.name];
  if (m) { const z = j.ents.find((e) => e.id === m[0]); j.ents.push({ ...z, id: 'mutant_' + m[2], waves: m[1], need: `siege_1|${m[2]}_restored|${z.done || `zone_${j.name}_${z.id}`}`, done: 'mutant_' + m[2] }); }
  return j;
}
