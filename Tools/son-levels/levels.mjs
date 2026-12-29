// Tám khu của chương 1. Đơn vị ô = 2 u. Giới hạn: trước Bám Tường, bậc <= 2 ô, hố <= 3 ô (nhảy) hoặc <= 6 ô (nhảy + dash).
import { Canvas, hash } from './canvas.mjs';
import * as moc from './moc.mjs'; import * as tho from './tho.mjs'; import * as thuy from './thuy.mjs'; import * as hoa from './hoa.mjs'; import * as loi from './loi.mjs'; import { DEN } from './den.mjs';
const REGIONS = [moc, tho, thuy, hoa, loi], all = (key) => Object.assign({}, ...REGIONS.map((r) => r[key]));
export function LongThan() {
  const c = new Canvas('LongThan', 176, 56, { theme: 'Than', backdrop: 'Than', title: 'Lòng Than', music: 'music_prologue', air: ' ', tint: '#ffd9c4', ambient: 0.7 });
  let [x, y] = c.run(3, 8, '@entry:id=start f5 @hint:text=move f9 u1 f3 u1 f4 @hint:text=jump f5 u2 f4 u2 f3 u2 f5 d2 f3 g3^ f5 g3^ f3 u2 f6 @hint:text=dash f3 g6^/5 f7 @prop:name=sword_stuck f6', { clear: 9 });
  c.hole(3, 13, 26, 7);
  [x, y] = c.run(x, y, 'c10 @hint:text=attack f6 @crate f2 @crate f2 @crate f4 @enemy:kind=vaybac,weak=1 f10 u2 f5 p5+3 f5 u2 f4 g5^/4 f5 @enemy:kind=vaybac,weak=1>2 f9 u2 f4', { clear: 10 });
  c.hole(x, y, 12, 32); let yy = y; for (let i = 0; i < 9; i++) { c.plat(x + (i % 2 ? 6 : 1), yy + 1 + i * 2, 5); } const top = yy + 20;
  [x, y] = c.run(x + 12, top, 'c9 f8 g4^ f5 @stele:id=stele_0,text=stele0>2 f8 u2 f6 @hint:text=rise f6 @exit:to=DatHoang,entry=start,w=6,h=12,kind=rise f5', { clear: 10 });
  c.room('Lòng Than', -90, -10, 400, 90); c.e('vista', 8, 8, { w: 24, h: 14, zoom: 0.12 });
  c.ledges({ seed: 8, chance: 0.5 }); c.deco([['rock', 2], ['rock', 2], ['dead_bush', 2], ['sword_stuck', 5]], { every: 6, seed: 4 }); return c;
}
export function DatHoang() {
  const c = new Canvas('DatHoang', 200, 46, { theme: 'HoangMac', backdrop: 'DatHoang', title: 'Vùng Đất Hoang', music: 'music_wasteland', air: ' ', tint: '#dcd6ea', ambient: 0.86 });
  c.sol(0, 16, 6, 30);
  c.run(6, 26, 'f4 @dew:id=dew_hoang f6', { clear: 14 }); c.sol(6, 16, 10, 10); c.hole(-6, 26, 12, 14); c.e('exit', -3, 26, { to: 'DongCo', entry: 'start', w: 4, h: 12, need: 'kim_restored' }); // vách trái: chỉ lên được khi có Bám Tường
  c.run(16, 16, 'f8 @entry:id=start f8 @hint:text=look f6 u1 f7 u1 f8 @tree f9 d1 f10 @shrine:id=hub,big=1 f6 @npc:id=oru f12 u1 f6 @entry:id=from_boss f5 d2 f8 g4^ f7 u2 f5 u2 f8 d2 f6 @enemy:kind=vaybac f12 g5^ f6 @enemy:kind=vaybac f10 u2 f7 @enemy:kind=vaybac f8 d1 f10 @hint:text=gate f4 @gate:kind=steel,key=Hoa,id=gate_city f9 @entry:id=from_city f6 @exit:to=NgoaiO,entry=start,w=4,h=12 f6', { clear: 26 });
  { const g = c.ents.find((e) => e.id === 'gate_city').x / 2 | 0; c.sol(g - 2, 24, 60, 30); c.wall(g - 2, 10, 60, 14); }
  c.room('Vùng đất hoang', -90, 6, 400, 38); c.e('vista', 38, 16, { w: 40, h: 16, zoom: 0.22 });
  c.ledges({ seed: 3, chance: 0.3 }); c.deco([['dead_bush', 2], ['rock', 2], ['dead_tree', 8], ['rock', 2], ['robot_head', 5], ['sword_stuck', 5], ['statue', 7]], { every: 7, seed: 9 }); return c;
}
export function NgoaiO() {
  const c = new Canvas('NgoaiO', 216, 92, { theme: 'NgoaiO', backdrop: 'ThanhPho', title: 'Ngoại Ô Đổ Nát', music: 'music_suburb', tint: '#e6ead2', ambient: 0.72 });
  // phòng 1: phố sụp (ngoài trời)
  c.hole(2, 56, 104, 34, ' ');
  let [x, y] = c.run(2, 56, '@entry:id=start f4 @sign:text=sign_ngoaio f8 @enemy:kind=vaybac f8 u2 f6 g4~ f5 @enemy:kind=vaybac f7 u2 f5 @ore:n=2 f5 @enemy:kind=chim>2^5 f6 d2 g5~ f6 u2 f4 @zone:id=zone_ngoaio,w=22,h=12,waves=soi+doi|coc+soi+nam|huou>8 f18', { clear: 28 });
  const yt = y; c.sol(x + 6, 56, 110 - x, 36);
  c.plat(24, 61, 5); c.plat(31, 63, 5); c.plat(38, 65, 7); c.e('stele', 41, 66, { id: 'stele_1', text: 'stele1' });
  // nhà đổ làm nền phía sau phố
  c.wall(8, 58, 12, 14).wall(30, 60, 16, 18).wall(62, 58, 14, 12);
  // giếng xuống cống ở cuối phố
  const wx = x; c.hole(wx, 30, 6, yt - 30, '.'); c.hole(wx, yt, 6, 20, ' '); for (let q = 0; q < 7; q++) if (yt - 1 - q * 4 > 31) c.plat(wx + (q % 2 ? 3 : 0), yt - 1 - q * 4, 3);
  // phòng 2a: cống trên, đi sang trái
  [x, y] = c.run(wx + 5, 30, 'f8 @enemy:kind=ret f7 g3~ f6 u1 f4 @enemy:kind=vaybac f6 g4~ f4 g4~ f6 @vent:h=5 f5 @enemy:kind=ret f8 d1 f4 @saw:dx=0,dy=8,time=2.4 f5 g5~ f7 @enemy:kind=vaybac f5 @lamp f3', { dir: -1, clear: 9 });
  // phòng 2b: cống dưới, đi sang phải
  c.hole(x - 6, 10, 8, y - 10 + 9); for (let q = 0; q < 5; q++) c.plat(x - 6 + (q % 2 ? 4 : 0), y - 2 - q * 4, 4);
  const x2 = x - 6; [x, y] = c.run(x2, 10, 'f8 @shrine:id=cong f8 @enemy:kind=vaybac f8 u2 f4 g4~ f3 g4~ f4 @enemy:kind=chim>1^4 f6 u2 f5 @ore:n=2 f4 @vent:h=5 f4 @vent:h=5,phase=1.2 f5 d2 f6 @enemy:kind=ret f7 g6~ f5 @enemy:kind=vaybac f6 u2 f6 @enemy:kind=ret f7 g4~ f8 d2 f6', { clear: 9 });
  // phòng 3: tháp cẩu, leo lên
  const tx = x; c.hole(tx, y, 26, 88 - y, '.'); c.win(tx + 3, y + 14, 20, 60);
  let s = 0; for (let yy = y + 1; yy < 76; yy += 2) { const k = Math.floor((yy - y) / 2); if (k % 9 === 8) { c.sol(tx + (s ? 0 : 6), yy, 20, 1); s ^= 1; } else if (k % 9 === 7) c.plat(tx + (s ? 22 : 0), yy, 4); else if (k % 9 === 6) c.plat(tx + (s ? 12 : 6), yy, 8); else c.plat(tx + (k % 2 === s ? 2 + (k % 3) : 14 - (k % 3)), yy, 8); }
  for (const [a, b, k] of [[6, 13, 'vaybac'], [16, 20, 'chim'], [15, 31, 'vaybac'], [12, 38, 'chim'], [16, 49, 'vaybac'], [5, 55, 'chim']]) c.e('enemy', tx + a, y + b, { kind: k });
  c.plat(tx + 14, y + 1 + 2 * Math.floor((74 - y) / 2), 5); // nối sang cầu treo
  c.e('ore', tx + 22, y, { n: 3 });
  c.hole(tx + 20, 77, 7, 9); [x, y] = c.run(tx + 20, 77, 'f8 @enemy:kind=chim>3^5 f8 g5^/6 f8 @enemy:kind=vaybac f8 @entry:id=from_xuong f3 @exit:to=XuongGiaKim,entry=start,w=4,h=12 f5', { clear: 12 }); c.win(tx + 27, 74, 60, 18);
  c.room('Phố sụp', -60, 50, 169, 42).room('Cống độc trên', -60, 24, 169, 26).room('Cống độc dưới', -60, -10, tx - 3 + 60, 34).room('Tháp cẩu', tx - 3, -10, 30, 112).room('Cầu treo', tx + 27, 66, 200, 36);
  c.ledges({ seed: c.w }); c.lights(); c.deco([['barrel', 2], ['crate', 2], ['rock', 2], ['dead_bush', 2], ['robot_head', 5], ['sign_post', 3], ['statue', 7]], { every: 6, seed: 12 }); c.ruin({ seed: 5 }); return c;
}
export function XuongGiaKim() {
  const c = new Canvas('XuongGiaKim', 236, 96, { theme: 'Xuong', backdrop: 'ThanhPho', title: 'Xưởng Giả Kim', music: 'music_factory', tint: '#f2dfc4', ambient: 0.68 });
  // phòng 1: đại sảnh bánh răng (đi xuống dần)
  c.hole(2, 48, 80, 42); c.win(12, 66, 18, 16).win(38, 66, 18, 16).win(64, 66, 12, 16);
  c.sol(2, 48, 14, 24); c.e('entry', 4, 72, { id: 'start' }); c.e('sign', 8, 72, { text: 'sign_xuong' });
  c.plat(18, 69, 6); c.e('gearplat', 28, 68, { dx: 8, dy: 0, time: 3 }); c.sol(35, 66, 8, 2); c.e('enemy', 39, 68, { kind: 'maygac' });
  c.e('gearplat', 47, 66, { dx: 0, dy: -10, time: 3.4 }); c.sol(52, 60, 10, 2); c.e('enemy', 57, 62, { kind: 'vaybac' }); c.e('ore', 60, 62, { n: 2 }); c.plat(64, 58, 5); c.plat(71, 55, 5); c.plat(64, 52, 4);
  c.sol(66, 66, 8, 1); c.e('stele', 70, 67, { id: 'stele_2', text: 'stele2' }); c.plat(54, 63, 4); c.plat(60, 65, 4);
  c.run(16, 48, 'f8 g4^/2 f6 @enemy:kind=ret f8 g4^/2 f6 @enemy:kind=vaybac f8 @saw:dx=10,dy=0,time=2.6 f12 @enemy:kind=chim>-6^7 f10', { clear: 12 });
  for (let k = 0; k < 10; k++) c.plat(16 + (k % 2 ? 5 : 0), 50 + k * 2, 4); // đường leo ngược lên tầng trên
  // phòng 2: hành lang cưa
  let [x, y] = c.run(82, 48, 'f5 @hint:text=saw f3 @saw:dx=0,dy=6,time=1.8 f5 @saw:dx=0,dy=6,time=1.8,phase=0.9 f5 @enemy:kind=maygac>2 f7 u2 f4 g5^ f4 @saw:dx=8,dy=0,time=2 f9 @enemy:kind=ret f7 d2 f4 g3^ f3 g3^ f4 @enemy:kind=vaybac f6 u2 f4 @saw:dx=0,dy=7,time=1.6 f6 @enemy:kind=chim>1^5 f8 @ore:n=2 f4', { clear: 10 });
  // giếng xuống, có bệ rơi
  const wx = x; c.hole(wx, 16, 10, y - 16 + 10); for (let q = 0; q < 8; q++) { const yy = y - 3 - q * 4; if (yy > 17) (q % 3 === 2 ? c.e('crumble', wx + (q % 2 ? 7 : 2), yy + 1, { w: 3 }) : c.plat(wx + (q % 2 ? 5 : 0), yy, 5)); }
  // phòng 3: dây chuyền máy dập, đi sang trái
  [x, y] = c.run(wx + 9, 16, 'f11 @shrine:id=xuong f8 @press:period=2.4 f5 @press:period=2.4,phase=0.8 f5 @press:period=2.4,phase=1.6 f6 @enemy:kind=vaybac f8 u2 f4 g4^ f4 @enemy:kind=maygac f7 @press:period=2 f5 g4^ f4 @press:period=2,phase=1 f6 @enemy:kind=ret f8 d2 f4 @enemy:kind=chim>1^5 f5 @vent:h=5 f4 @vent:h=5,phase=1 f5 @enemy:kind=vaybac f7 g5^ f6', { dir: -1, clear: 9 });
  // phòng 4: lồng giam Kiem
  const ax = x - 38; c.hole(ax, 16, 40, 16); c.win(ax + 12, 22, 16, 8); c.plat(ax + 5, 20, 7); c.plat(ax + 28, 20, 7); c.plat(ax + 16, 23, 8);
  c.e('zone', ax + 20, 16, { id: 'zone_kiem', w: 34, h: 14, waves: 'soi+bo|oc+doi+nam|cua', done: 'kiem_free' });
  c.e('npc', ax + 7, 16, { id: 'kiem' }); c.e('forge', ax + 12, 16, {}); c.e('shrine', ax + 19, 16, { id: 'loren' });
  [x, y] = c.run(ax - 1, 16, '@gate:kind=steel,key=Hoa,id=gate_xuong f8 @enemy:kind=vaybac f8 u2 f6 @enemy:kind=chim>1^5 f6 g4^ f5 d2 f6 @entry:id=from_thuvien f3 @exit:to=ThuVien,entry=start,w=4,h=10 f4', { dir: -1, clear: 9 });
  c.room('Đại sảnh bánh răng', -80, 40, 162, 56).room('Hành lang cưa', 82, 38, wx - 82, 30).room('Giếng máy', wx - 14, 28, 40, 40).room('Dây chuyền dập', ax + 40, 0, wx + 40 - ax - 40, 34).room('Lò của Kiem', ax - 1, 4, 41, 34).room('Lối thoát', -90, 4, ax - 1 + 90, 28);
  c.ledges({ seed: c.w }); c.lights(); c.deco([['barrel', 2], ['crate', 2], ['flask_broken', 3], ['robot_head', 5], ['flask_giant', 6]], { every: 7, seed: 31 }); c.bg = 'gear'; c.arches({ every: 16, w: 8, h: 8, lift: 6, seed: 3 }); return c;
}
export function ThuVien() {
  const c = new Canvas('ThuVien', 156, 150, { theme: 'ThuVien', backdrop: 'ThanhPho', title: 'Thư Viện Công Thức', music: 'music_library', tint: '#e2d8f6', ambient: 0.68 });
  // phòng 1: đại sảnh sách (vào từ phải, lên cửa trái)
  c.hole(64, 8, 90, 46); c.win(104, 26, 18, 22).win(80, 30, 14, 18);
  c.run(153, 8, 'f3 @entry:id=start f5 @sign:text=sign_thuvien f8 @enemy:kind=maygac f8 u2 f6 @enemy:kind=vaybac f8 g4^ f5 @enemy:kind=chim>1^6 f8 u2 f6 g5^ f6 @enemy:kind=ret f9 @ore:n=2 f5', { dir: -1, clear: 12 });
  c.sol(64, 8, 4, 4); c.plat(66, 13, 5); c.plat(73, 15, 6); c.plat(66, 17, 5); c.plat(73, 19, 7); c.sol(82, 21, 14, 1); c.e('enemy', 89, 22, { kind: 'vaybac' }); c.plat(98, 23, 5); c.plat(105, 25, 6); c.sol(112, 27, 14, 1); c.e('enemy', 120, 28, { kind: 'maygac' });
  c.plat(128, 29, 5); c.plat(134, 31, 6); c.plat(127, 33, 5); c.sol(108, 35, 17, 1); c.e('enemy', 114, 36, { kind: 'chim' }); c.e('ore', 122, 36, { n: 3 }); c.plat(101, 37, 5); c.plat(94, 39, 5); c.sol(64, 39, 27, 1); c.e('enemy', 82, 40, { kind: 'vaybac' }); c.e('enemy', 73, 40, { kind: 'vaybac' }); c.e('shrine', 67, 40, { id: 'thuvien' });
  c.plat(124, 25, 15); c.plat(98, 19, 18); // bệ hứng: trượt chân ở đoạn leo thì không rơi về tận sảnh
  // phòng 2: buồng khắc ấn từ tính
  c.hole(34, 40, 30, 8); c.sol(60, 48, 4, 1); c.hole(32, 40, 28, 14); c.e('ability', 41, 40, { kind: 'WallCling', id: 'ab_wall' }); c.e('zone', 47, 40, { id: 'zone_tv', w: 24, h: 12, waves: 'nam+doi|oc+doi+doi|cu' }); c.e('hint', 36, 40, { text: 'wall' });
  // phòng 3: giếng leo dọc
  c.hole(12, 40, 12, 100); c.hole(22, 40, 12, 7); c.win(15, 60, 6, 70);
  c.sol(12, 40, 2, 7); c.sol(18, 47, 6, 3); c.hole(12, 47, 6, 4); // bậc đầu
  c.sol(16, 54, 3, 14); c.spike(16, 68, 3); c.plat(19, 57, 5); c.plat(12, 62, 4); c.plat(19, 66, 5);
  c.sol(12, 72, 4, 8); c.sol(20, 76, 4, 10); c.e('enemy', 18, 73, { kind: 'chim' }); c.plat(16, 71, 4); c.plat(16, 81, 4); c.spike(12, 80, 2);
  c.sol(17, 86, 2, 16); c.e('saw', 14, 90, { dx: 0, dy: 9, time: 2.6 }); c.e('ore', 21, 86, { n: 3 }); c.plat(19, 90, 5); c.plat(12, 86, 5); c.plat(19, 96, 5); c.e('enemy', 21, 97, { kind: 'vaybac' });
  c.plat(12, 104, 5); c.e('enemy', 20, 106, { kind: 'chim' }); c.sol(18, 108, 6, 6); c.sol(12, 112, 3, 12); c.sol(21, 118, 3, 10); c.plat(15, 116, 3); c.e('enemy', 17, 122, { kind: 'chim' }); c.plat(15, 124, 6); c.plat(12, 129, 6);
  c.hole(24, 130, 4, 9); let [x] = c.run(24, 131, 'f6 @enemy:kind=maygac f9 u2 f6 g6^ f6 @enemy:kind=ret f8 @shrine:id=gacmai f8 g4^ f4 u2 f5 @enemy:kind=vaybac f7 @entry:id=from_kho f3 @exit:to=KhoVuKhi,entry=start,w=4,h=10 f4', { clear: 10 }); c.win(28, 136, 70, 8);
  c.room('Đại sảnh sách', 62, 0, 120, 58).room('Buồng khắc ấn', 26, 32, 36, 26).room('Giếng sách', -10, 32, 36, 118).room('Gác mái', 26, 122, 180, 28);
  c.ledges({ seed: c.w }); c.lights(); c.deco([['crate', 2], ['statue', 7], ['flask_giant', 6], ['flask_broken', 3]], { every: 8, seed: 41 }); c.arches({ every: 14, w: 6, h: 10, lift: 5, seed: 4 }); return c;
}
export function KhoVuKhi() {
  const c = new Canvas('KhoVuKhi', 226, 104, { theme: 'KhoVuKhi', backdrop: 'ThanhPho', title: 'Kho Vũ Khí', music: 'music_armory', tint: '#f0d0cc', ambient: 0.66 });
  let [x, y] = c.run(2, 74, 'f4 @entry:id=start f4 @sign:text=sign_kho f8 @enemy:kind=maygac f8 u2 f6 @magnet:dir=1,len=10 f6 g5^ f6 @enemy:kind=vaybac f8 @enemy:kind=chim>1^6 f6 u2 f5 g4^ f4 @magnet:dir=-1,len=10 f7 @enemy:kind=ret f8 d2 f5 @press:period=2 f5 @press:period=2,phase=1 f6 @enemy:kind=maygac f8 g6^ f6 @shrine:id=kho f6', { clear: 11 });
  c.win(20, 80, 16, 6).win(56, 82, 16, 4); // búa của Kiem ở gác trên, cần Bám Tường
  c.hole(40, 90, 26, 8); c.hole(50, 84, 4, 8); c.plat(48, 77, 4); c.plat(53, 79, 4); c.plat(48, 81, 4); c.plat(53, 83, 4); c.sol(40, 90, 10, 1).sol(54, 90, 12, 1); c.e('hammer', 44, 91, { id: 'hammer' }); c.e('enemy', 60, 91, { kind: 'maygac' }); c.e('ore', 63, 91, { n: 4 });
  // phòng 2: võ đài Tinh Anh
  const ax = x; c.hole(ax, y, 34, 16); c.win(ax + 6, y + 6, 22, 8); c.plat(ax + 4, y + 4, 6); c.plat(ax + 24, y + 4, 6); c.e('zone', ax + 17, y, { id: 'zone_elite', w: 30, h: 14, waves: 'kiemsi', done: 'elite_down' }); c.e('ability', ax + 17, y, { kind: 'Kim', id: 'ab_kim', need: 'elite_down' }); c.e('stele', ax + 30, y, { id: 'stele_3', text: 'stele3' });
  // phòng 3: kho dưới, cổng xích
  [x, y] = c.run(ax + 34, y, '@hint:text=kim f4 @gate:kind=chain,key=Kim,id=gate_kho1 f8 @enemy:kind=vaybac f8', { clear: 9 });
  const wx = x; c.hole(wx, 12, 30, y - 12 + 9); c.win(wx + 6, 20, 18, 46);
  let k = 0; for (let yy = y - 2; yy > 20; yy -= 6, k++) { const left = k % 2 === 0; c.sol(left ? wx : wx + 7, yy - 1, 23, 1); c.e('enemy', left ? wx + 12 : wx + 16, yy, { kind: ['maygac', 'vaybac', 'ret', 'maygac', 'khien', 'vaybac', 'ret', 'chim', 'vaybac'][k % 9] }); if (k % 3 === 1) c.spike(wx + 12, yy, 2); if (k % 3 === 2) c.e('saw', wx + 8, yy, { dx: 10, dy: 0, time: 2.4 }); if (k === 3) c.e('ore', wx + 27, yy, { n: 3 }); }
  [x, y] = c.run(wx + 4, 12, 'f8 @enemy:kind=maygac f8 @shrine:id=khoduoi f8 @enemy:kind=vaybac f6 @gate:kind=chain,key=Kim,id=gate_kho2 f8 @entry:id=from_tantich f3 @exit:to=DaiTanTich,entry=start,w=4,h=10 f4', { clear: 9 });
  c.room('Hành lang kiếm', -60, 64, ax + 60, 44).room('Võ đài', ax, 66, 34, 34).room('Kho dưới', ax + 34, 0, 160, 100);
  c.ledges({ seed: c.w }); c.lights(); c.deco([['sword_stuck', 5], ['crate', 2], ['barrel', 2], ['sword_stuck', 5], ['statue', 7]], { every: 6, seed: 51 }); c.arches({ every: 17, w: 5, h: 7, lift: 6, seed: 6 }); return c;
}
export function DaiTanTich() {
  const c = new Canvas('DaiTanTich', 216, 150, { theme: 'DaiTanTich', backdrop: 'ThanhPho', title: 'Đại Tàn Tích', music: 'music_ruins', tint: '#d2f0e8', ambient: 0.72 });
  let [x, y] = c.run(2, 20, 'f4 @entry:id=start f4 @sign:text=sign_tantich f10 @enemy:kind=vaybac f8 u2 f6 g5~ f6 @enemy:kind=maygac f8 u2 f4 u2 f4 g6~ f5 @enemy:kind=chim>2^6 f8 @enemy:kind=ret f8 d2 f6 @shrine:id=tantich f10', { clear: 16 });
  // giếng rượt đuổi (tùy chọn)
  const tx = x, ty = y; c.run(x, y, 'f20', { clear: 16 }); c.hole(tx + 4, ty, 14, 128 - ty); c.e('trial', tx + 11, ty + 8, { id: 'trial', w: 14, h: 128 - ty - 8, speed: 2.6 });
  c.plat(tx + 4, ty + 1, 4); c.plat(tx + 12, ty + 3, 5); c.plat(tx + 4, ty + 5, 6); c.plat(tx + 12, ty + 7, 5);
  let s = 0; for (let yy = ty + 9; yy < 116; yy += 2, s++) { const q = s % 9; if (q === 6) c.spike(tx + 10, yy + 1, 2); if (q === 7) { c.sol(tx + 9, yy, 4, 2); c.spike(tx + 9, yy + 2, 4); } c.plat(tx + (s % 2 ? 12 : 4) + (q === 3 ? (s % 2 ? 2 : 0) : 0), yy, q === 7 || q === 8 ? 5 : 6); }
  c.sol(tx + 4, 119, 10, 1); c.e('dew', tx + 7, 120, { id: 'dew_trial' }); c.win(tx + 6, ty + 20, 10, 80);
  [x, y] = c.run(tx + 20, ty, 'f4 @enemy:kind=vaybac f8 @enemy:kind=khien f8 g5~ f5 u2 f6 @magnet:dir=-1,len=10 f6 @enemy:kind=maygac f8 g4~ f4 g4~ f6 @enemy:kind=vaybac f7 @enemy:kind=chim>-3^6 f6 d2 f8 @zone:id=zone_ran,w=26,h=13,waves=coc+oc+doi|soi+soi+nam|ran>10 f22 @shrine:id=truocboss f10 @gate:kind=chain,key=Kim,id=gate_boss f9 @entry:id=from_boss f4 @exit:to=LoPhanUng,entry=start,w=4,h=12 f5', { clear: 16 });
  c.win(-20, 28, 330, 12);
  c.room('Đại tàn tích', -60, 8, 420, 38).room('Giếng rượt đuổi', tx - 4, 46, 30, 110);
  c.ledges({ seed: c.w }); c.lights(); c.deco([['statue', 7], ['statue', 7], ['flask_giant', 6], ['robot_head', 5], ['rock', 2]], { every: 8, seed: 61 }); c.ruin({ seed: 9, cell: 10, bias: 0.012 }); return c;
}
export function LoPhanUng() {
  const c = new Canvas('LoPhanUng', 116, 48, { theme: 'Xuong', backdrop: 'ThanhPho', title: 'Lò Phản Ứng', music: 'music_boss', tint: '#ffd0b0', ambient: 0.62 });
  c.run(2, 12, 'f4 @entry:id=start f8 @prop:name=robot_head,order=-30 f8 @prop:name=statue,order=-30 f8', { clear: 10 });
  c.hole(28, 12, 50, 28); c.win(36, 18, 34, 20); 
  // bệ hai cánh leo dần tới vai boss (+4 u mỗi bậc), bệ giữa để với tới sườn và trán lúc nó cúi
  for (const [x, y, n] of [[32, 13, 5], [37, 15, 5], [32, 17, 5], [37, 19, 5], [43, 21, 5], [46, 13, 3]]) { c.plat(x, y, n); c.plat(106 - x - n, y, n); } c.plat(50, 15, 6);
  c.e('boss', 52.5, 12, { id: 'goblin', x0: 28 * 2, x1: 78 * 2 }); 
  c.run(78, 12, '@gate:kind=arena,key=None,id=gate_after f8 @core:id=core_kim f12 @exit:to=DatHoang,entry=from_boss,w=4,h=10,kind=heal f8', { clear: 10 });
  c.room('Hành lang lò', 0, 4, 28, 34).room('Lò phản ứng', 28, 10.5, 50, 29.5).room('Buồng Lõi Kim', 78, 4, 38, 34); c.lights({ lamp: 14 }); return c;
}
/**
 * Mỗi khu có bầy riêng: chỗ nào trước đây đặt quái chung thì nay xoay vòng theo bầy của khu, cứ vài con lại có thêm bạn khác loài đi cùng.
 * g = quái đất thường · a = giáp dày · r = bắn xa · f = bay.
 */
const CAST = {
  LongThan: { g: ['soi'], a: ['soi'], r: ['soi'], f: ['doi'], more: 0 }, DatHoang: { g: ['soi', 'coc', 'soi'], a: ['bo'], r: ['nam'], f: ['doi'], more: 0 },
  NgoaiO: { g: ['coc', 'soi', 'nam', 'soi'], a: ['bo'], r: ['nam'], f: ['doi'], more: 3 }, XuongGiaKim: { g: ['soi', 'oc', 'bo'], a: ['bo', 'oc'], r: ['nam', 'oc'], f: ['doi'], more: 3 },
  ThuVien: { g: ['oc', 'nam', 'coc'], a: ['oc', 'bo'], r: ['nam'], f: ['doi'], more: 3 }, KhoVuKhi: { g: ['soi', 'bo', 'oc'], a: ['bo'], r: ['nam', 'oc'], f: ['doi'], more: 3 },
  DaiTanTich: { g: ['coc', 'soi', 'oc', 'nam'], a: ['bo', 'oc'], r: ['nam'], f: ['doi'], more: 2 }, LoPhanUng: { g: ['soi'], a: ['bo'], r: ['nam'], f: ['doi'], more: 0 },
  ...all('CAST'),
};
const ROLE = { vaybac: 'g', ret: 'a', maygac: 'r', chim: 'f', g: 'g', a: 'a', r: 'r', f: 'f' }, FLY = ['doi', ...REGIONS.flatMap((r) => r.FLY)], PAL = { ...all('PAL'), soi: 'doi', coc: 'soi', nam: 'coc', oc: 'nam', bo: 'soi', doi: 'doi' };
function cast(c) {
  const t = CAST[c.name], n = { g: 0, a: 0, r: 0, f: 0 }, zones = c.ents.filter((e) => e.t === 'zone'); let k = 0;
  for (const e of c.ents.filter((e) => e.t === 'enemy')) {
    if (e.kind === 'khien') { e.kind = 'kiemsi'; continue; } const r = ROLE[e.kind]; e.kind = t[r][n[r]++ % t[r].length]; if (!t.more || ++k % t.more) continue;
    const pal = PAL[e.kind], fly = FLY.includes(pal) && !FLY.includes(e.kind), X = Math.floor(e.x / 2), Y = Math.round(e.y / 2);
    for (const d of [3, -3, 2, -2]) { let ok = true; for (let i = Math.min(0, d); i <= Math.max(0, d) && ok; i++) ok = '. '.includes(c.at(X + i, Y)) && '. '.includes(c.at(X + i, Y + 1)) && (FLY.includes(e.kind) || '#-'.includes(c.at(X + i, Y - 1))); if (!ok) continue; c.e('enemy', X + d, Y + (fly ? 3 : 0), { kind: pal }); break; }
  }
  return c;
}
/**
 * Nguyên liệu mọc sẵn và thú lành của từng khu: số lượng cố định và ít. Mỗi thứ trải đều theo chiều ngang khu, đứng trên sàn trống,
 * tránh vật chơi khác. ca / tom sống trong hồ độc.
 */
const WILD = {
  LongThan: { co_tro: 2, da_den: 1, tho: 1 }, DatHoang: { co_tro: 3, da_den: 3, tho: 2, co: 1 },
  NgoaiO: { hoa_gi: 3, da_den: 3, dong_thau: 2, tho: 1, co: 1, ca: 3 }, XuongGiaKim: { hoa_gi: 2, dong_thau: 4, da_den: 2, tho: 1 },
  ThuVien: { dia_y_bac: 3, da_den: 2, dong_thau: 1, co: 1 }, KhoVuKhi: { thep_co: 3, dia_y_bac: 1, da_den: 2, dong_thau: 1 },
  DaiTanTich: { dia_y_bac: 2, thep_co: 2, da_den: 3, hoa_gi: 1, tho: 1, co: 1, tom: 3 }, LoPhanUng: {},
  ...all('WILD'),
};
const PLANTS = ['co_tro', 'hoa_gi', 'dia_y_bac', ...REGIONS.flatMap((r) => r.PLANTS)], WATER = ['ca', 'tom', ...REGIONS.flatMap((r) => r.WATER)], CRITTERS = ['tho', 'co', ...WATER];
function wild(c) {
  const hot = (x, y, r) => c.ents.some((e) => !['prop', 'lamp', 'hang', 'hint', 'vista', 'tree'].includes(e.t) && Math.abs(e.x / 2 - x) < r + (e.t === 'gearplat' || e.t === 'saw' ? Math.abs(e.dx || 0) / 2 : 0) && Math.abs(e.y / 2 - y) < 4);
  const zones = c.ents.filter((e) => e.t === 'zone' || e.t === 'trial' || e.t === 'press' || e.t === 'magnet');
  const inZone = (x, y) => zones.some((z) => Math.abs(z.x / 2 - x) < (z.w ?? 6) / 2 + 3 && y >= z.y / 2 - 2 && y < z.y / 2 + (z.h ?? 8));
  const floors = [], pools = [];
  for (const [x, y, n] of c.floorRuns()) for (let i = 2; i < n - 2; i++) if (c.headroom(x + i, y) >= 5 && c.headroom(x + i - 1, y) >= 3 && c.headroom(x + i + 1, y) >= 3) floors.push([x + i, y, n]);
  for (let y = -19; y < c.h - 20; y++) for (let x = -99; x < c.w - 100; x++) if (c.at(x, y) === '~' && c.at(x, y + 1) !== '~') { let n = 0; while (c.at(x + n, y) === '~') n++; if (n >= 3) pools.push([x + n / 2 - 0.5, y + 1]); x += n; }
  let k = 0;
  for (const [kind, n] of Object.entries(WILD[c.name] ?? {})) {
    k++; const water = WATER.includes(kind);
    const list = (water ? pools : floors.filter(([x, y, len]) => !hot(x, y, 3) && !inZone(x, y) && (kind !== 'tho' || len >= 14))).slice().sort((p, q) => p[0] - q[0] || p[1] - q[1]);
    if (list.length < n) throw new Error(`${c.name}: không đủ chỗ cho ${kind} (${list.length}/${n})`);
    for (let i = 0; i < n; i++) {
      // mỗi món một đoạn riêng của khu, trong đoạn thì chọn theo nhiễu
      const from = Math.floor(list.length * i / n), to = Math.floor(list.length * (i + 1) / n); let put = false;
      for (let t = 0; t < 40 && !put; t++) { const [x, y] = list[from + Math.floor(hash(i * 7 + t, k, c.w) * (to - from))]; if (hot(x, y, 2)) { if (!water) continue; } c.e(CRITTERS.includes(kind) ? 'critter' : PLANTS.includes(kind) ? 'plant' : 'mineral', x, y, { kind, id: `${kind}_${i + 1}` }); put = true; }
      if (!put) throw new Error(`${c.name}: không đặt được ${kind} ${i + 1}`);
    }
  }
  return c;
}
const chapter = (n, list) => list.map((f) => () => Object.assign(wild(cast(f())), { chapter: n }));
// đền thử thách đứng ngay trước khu boss của vùng (khu cuối bảng luôn là sân boss)
const withDen = (n, list) => chapter(n, DEN[n] ? [...list.slice(0, -1), DEN[n], list[list.length - 1]] : list);
export const AREAS = [...withDen(1, [LongThan, DatHoang, NgoaiO, XuongGiaKim, ThuVien, KhoVuKhi, DaiTanTich, LoPhanUng]), ...REGIONS.flatMap((r, i) => withDen(i + 2, r.AREAS))];
