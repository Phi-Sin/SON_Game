// Biểu tượng nguyên liệu (24x24), cây đá mọc ngoài bản đồ (48x48) và thú lành. Gốc (0,0) = giữa đáy.
import { Cel, ramp, add, pol, lerp } from '../lib/raster.mjs';
import { STEEL, DARK, BRASS, RUST, VERD, HOT, INK, gear, grime } from '../lib/metal.mjs';
import { regionNodes } from '../lib/regions.mjs';
const TAU = Math.PI * 2, S = Math.sin, C = Math.cos;
const cell = (w, h, ox = w / 2, oy = h - 4) => ({ w, h, ox: Math.round(ox), oy: Math.round(oy) });
const P = {}; const def = (n, q, frames, fps, draw, loop = true) => { P[n] = { cell: q, fps, loop, make: () => Array.from({ length: frames }, (_, i) => { const c = new Cel(q.w, q.h, q.ox, q.oy); draw(c, i / frames, i); c.outline(INK); return c; }) }; };
const BONE = ramp(0x3a2c26, 0x7c6650, 0xc4ae88, 0xefe2c0, 0xfffaea), COAL = ramp(0x1a1418, 0x3a2c30, 0x64484a, 0x9a6a58, 0xf0a060), STONE = ramp(0x24222e, 0x46445a, 0x706c84, 0xa29cac, 0xd8d2d2), MOSS = ramp(0x16281a, 0x2c4c2a, 0x4e7c3a, 0x82b050, 0xc4e488), SPORE = ramp(0x3a1c3c, 0x6c3466, 0xa85a92, 0xdc94bc, 0xffd8ec), LAMP = ramp(0x40240e, 0x84501a, 0xd08a28, 0xf8c850, 0xfff4b0), CRY = ramp(0x20405a, 0x3a7a96, 0x6cc0d0, 0xb4f0ee, 0xffffff), JADE = ramp(0x0e3230, 0x1c6456, 0x34a080, 0x78dcb0, 0xdcfff0), INKY = ramp(0x120f22, 0x2a2450, 0x4a4488, 0x7c78c0, 0xc0c0f4), ASH = ramp(0x2a262c, 0x524c52, 0x827a7c, 0xb4aca8, 0xe6e0d8), FUR = ramp(0x3a2a26, 0x6c5046, 0xa07c6a, 0xd0ae96, 0xf4e2d0), PINK = ramp(0x5c2240, 0x9a3c60, 0xd8628c, 0xf48cbf, 0xffd4e4), VIO = ramp(0x241640, 0x4c2e80, 0x8258c0, 0xb890ec, 0xeedcff), SAND = ramp(0x4a321c, 0x86602e, 0xc09a50, 0xe8cc88, 0xfff2c8), AMB = ramp(0x4a2208, 0x94500e, 0xe08c1c, 0xffc850, 0xfff2b0), SEA = ramp(0x0c2444, 0x184c80, 0x2a88bc, 0x64ccec, 0xd0f8ff), LAVA = ramp(0x2c0c0c, 0x74180e, 0xd04414, 0xff9430, 0xffe690), WOOD = ramp(0x1c1210, 0x3a2418, 0x5e3c22, 0x86592e, 0xb07e44), PEARL = ramp(0x4a4668, 0x8a86b0, 0xc4c0e0, 0xeeeaff, 0xffffff), CORE = ramp(0x301048, 0x8020a0, 0xf050b0, 0xffb060, 0xffffd0);
const T = {
  fang: (c, k) => { for (const [x, h, s] of [[-4, 12, -1], [4, 16, 1]]) c.poly([[x - 3, 16], [x + 3, 17], [x + 2, 9], [x + s * 2, 17 - h], [x - 1.5, 9]], k, { round: 3 }); c.limb([-7, 16], [7, 16.5], 2, 2, DARK); },
  horn: (c, k) => { c.poly([[-8, 1], [-1, 0], [5, 6], [8, 17], [1, 10], [-7, 8]], k, { round: 5 }); for (const x of [-5, -1, 3]) c.line([x, 1 + (x + 5) * 0.5], [x - 1, 7 + (x + 5) * 0.4], k[1]); },
  hide: (c, k) => { c.poly([[-8, 2], [-5, 5], [-9, 10], [-6, 16], [-2, 14], [3, 17], [8, 14], [6, 9], [9, 4], [4, 1], [0, 3]], k, { round: 6, tone: grime(0.16, 4) }); for (const [x, y] of [[-3, 6], [3, 11], [-2, 12]]) c.ball([x, y], 1.3, 1.1, k, { bias: 0.2 }); },
  sac: (c, k) => { c.ball([0, 7], 7, 7, k); c.limb([0, 13], [1, 17], 2.4, 1.6, WOOD); for (const [x, y] of [[-3, 8], [2, 5], [3, 10], [-1, 4]]) c.ball([x, y], 1.2, 1.2, k, { bias: 0.35, glow: 1 }); },
  wing: (c, k) => { c.poly([[-9, 3], [-6, 13], [1, 17], [9, 12], [6, 9], [5, 5], [1, 7], [-2, 2], [-5, 6]], k, { round: 5, glow: 1 }); for (const e of [[6, 5], [-1, 3], [-8, 4]]) c.line([0, 16], e, k[0]); },
  shell: (c, k) => { c.ball([0, 8], 8, 7.4, k, { glow: 1 }); for (let i = 0; i < 26; i++) { const a = i * 0.42, r = 7 - i * 0.25; c.dot(C(a) * r, 8 + S(a) * r * 0.9, k[1]); } },
  antler: (c, k) => { c.limb([-5, 0], [0, 9], 2.2, 1.7, k); c.limb([0, 9], [3, 17], 1.7, 0.8, k); c.limb([-3, 4], [-8, 11], 1.5, 0.7, k); c.limb([0, 9], [-3, 16], 1.4, 0.7, k); c.limb([1, 11], [8, 14], 1.4, 0.7, k); c.ball([-5, 1], 2.6, 2, MOSS); },
  claw: (c, k) => { c.limb([-7, 2], [-2, 6], 3, 4, k); c.poly([[-5, 6], [-4, 14], [4, 17], [9, 13], [4, 13], [1, 9], [2, 6]], k, { round: 4 }); c.poly([[0, 4], [6, 5], [9, 10], [4, 8], [-1, 8]], k, { round: 3, bias: -0.06 }); },
  feather: (c, k) => { c.poly([[-6, 1], [-7, 7], [-2, 14], [6, 18], [7, 11], [2, 4]], k, { round: 5 }); c.line([-7, 0], [5, 16], k[4]); for (const t of [0.35, 0.55, 0.75]) c.line([lerp(-7, 5, t), lerp(0, 16, t)], [lerp(-7, 5, t) + 4, lerp(0, 16, t) - 1], k[0]); },
  plate: (c, k) => { c.poly([[-7, 15], [0, 17], [7, 15], [6, 6], [0, 0], [-3, 5], [-7, 6]], k, { round: 5, tone: grime(0.18, 4) }); c.line([0, 16], [-1, 4], k[0]); c.dot(-4, 12, BRASS[4]); c.dot(4, 12, BRASS[4]); },
  scale: (c, k) => { for (const [x, y] of [[-4, 8], [4, 8], [0, 2]]) c.poly([[x - 4.4, y + 6], [x, y + 9], [x + 4.4, y + 6], [x, y - 2]], k, { round: 4, glow: 1 }); },
  heart: (c, k) => { c.poly([[0, 0], [-8, 8], [-7, 14], [-3, 16], [0, 13], [3, 16], [7, 14], [8, 8]], STEEL, { round: 5 }); gear(c, [0, 9], 5, 8, 0, BRASS, { hub: 0.5, hubCol: k }); c.ball([0, 9], 2.4, 2.4, k, { bias: 0.2, glow: 1 }); },
  grass: (c, k) => { for (const [a, l] of [[118, 13], [102, 17], [90, 14], [74, 18], [58, 12]]) c.limb([(90 - a) * 0.06, 0], add([(90 - a) * 0.06, 0], pol(a, l)), 1.6, 0.5, k); c.limb([-4, 3], [4, 3], 1.2, 1.2, WOOD); },
  flower: (c, k) => { c.limb([0, 0], [0, 10], 1, 1, MOSS); c.limb([0, 4], [5, 7], 1.5, 0.6, MOSS); for (let i = 0; i < 5; i++) { const a = 90 + i * 72; c.ball(add([0, 12], pol(a, 3.8)), 2.8, 2.8, k); } c.ball([0, 12], 2, 2, LAMP, { glow: 1 }); },
  lichen: (c, k) => { for (const [x, y, r] of [[-5, 4, 4], [4, 4, 4.4], [0, 9, 4.6], [-6, 11, 2.8], [6, 11, 3]]) { c.ball([x, y], r, r * 0.8, k); c.ball([x, y], r * 0.4, r * 0.3, k, { bias: 0.35 }); } },
  stone: (c, k) => { c.poly([[-8, 1], [-9, 9], [-4, 16], [5, 15], [9, 8], [7, 0]], k, { round: 6, tone: grime(0.2, 5) }); c.line([-3, 5], [0, 11], PINK[3]); c.line([0, 11], [3, 5], PINK[3]); c.line([-2, 7], [2, 7], PINK[3]); },
  ingot: (c, k) => { c.poly([[-9, 1], [-6, 8], [6, 8], [9, 1]], k, { round: 3 }); c.poly([[-6, 8], [-4, 14], [5, 14], [7, 8]], k, { round: 3, bias: 0.1 }); },
  ore: (c, k) => { c.poly([[-8, 1], [-9, 8], [-3, 15], [5, 13], [9, 6], [6, 0]], STONE, { round: 5, bias: -0.1 }); for (const [x, y, r] of [[-3, 9, 3], [3, 6, 3.4], [-4, 3, 2]]) c.poly([[x - r, y], [x, y + r], [x + r, y + 0.5], [x, y - r]], k, { round: 2, bias: 0.15, glow: 1 }); },
  crystal: (c, k) => { for (const [x, h, w, d] of [[-4, 11, 2.6, -2], [4, 13, 2.8, 2], [0, 18, 3.4, 0]]) c.poly([[x - w, 0], [x - w + d, h * 0.75], [x + d, h], [x + w + d, h * 0.7], [x + w, 0]], k, { round: 3, glow: 1 }); },
  drop: (c, k) => { c.poly([[0, 18], [-6, 9], [-6, 4], [0, 0], [6, 4], [6, 9]], k, { round: 6, glow: 1 }); c.limb([-1, 5], [2, 9], 0.8, 0.6, WOOD); },
  fish: (c, k) => { c.poly([[-4, 8], [-10, 13], [-9, 8], [-10, 3]], k, { round: 2 }); c.poly([[-5, 8], [0, 13], [6, 12], [10, 8], [6, 4], [0, 3]], k, { round: 5 }); c.poly([[-1, 12], [2, 16], [5, 12]], k, { round: 2 }); c.dot(6.5, 9, INK); },
  shrimp: (c, k) => { let a = [6, 12]; for (let i = 0; i < 7; i++) { const n = add(a, pol(180 + i * 30, 3.2)); c.limb(a, n, 3.2 - i * 0.3, 3 - i * 0.32, k, { glow: 1 }); a = n; } c.line([7, 13], [10, 17], k[4]); c.line([7, 12], [11, 13], k[4]); c.dot(6.5, 13, INK); },
  jelly: (c, k) => { for (const x of [-5, -2, 2, 5]) c.limb([x, 9], [x + S(x) * 2, 0], 0.9, 0.5, k); c.poly([[-8, 9], [-6, 15], [0, 18], [6, 15], [8, 9]], k, { round: 6, glow: 1 }); },
  coral: (c, k) => { for (const [a, l] of [[125, 13], [90, 17], [58, 14]]) { const e = add([0, 0], pol(a, l)); c.limb([0, 0], e, 2, 1.4, k); c.limb(pol(a, l * 0.55), add(pol(a, l * 0.55), pol(a + 40, 5)), 1.4, 1, k); } },
};
const I = {
  kim_ore: ['ore', STEEL], goblin_heart: ['heart', HOT], tim_vien: ['heart', MOSS], tim_ret: ['heart', AMB], tim_ca: ['heart', SEA], tim_phuong: ['heart', LAVA],
  nanh_than: ['fang', COAL], sung_da: ['horn', STONE], da_reu: ['hide', MOSS], tui_bao_tu: ['sac', SPORE], mang_den: ['wing', LAMP], vo_pha_le: ['shell', CRY],
  gac_re: ['antler', WOOD], cang_lo: ['claw', LAVA], long_muc: ['feather', INKY], manh_giap_rong: ['plate', STEEL], vay_ngoc: ['scale', JADE],
  gai_go: ['fang', WOOD], kim_ong: ['fang', AMB], to_re: ['sac', PEARL], canh_hoa_nuot: ['scale', PINK], nga_re: ['antler', MOSS], hai_la: ['claw', JADE], phan_nguyet: ['wing', SEA],
  co_tro: ['grass', ASH], hoa_gi: ['flower', RUST], dia_y_bac: ['lichen', PEARL], da_den: ['stone', STONE], dong_thau: ['ingot', BRASS], thep_co: ['ingot', STEEL],
  ca_mu_cong: ['fish', ASH], tom_kinh: ['shrimp', CRY], da_mem: ['hide', FUR], long_vu: ['feather', PEARL],
  lan_dem: ['flower', VIO], duong_xi_bac: ['grass', PEARL], nhua_hoa_thach: ['drop', AMB], sat_re: ['ingot', MOSS], ca_la: ['fish', MOSS],
  xuong_rong_hoa: ['flower', PINK], co_cat: ['grass', SAND], ho_phach: ['drop', LAMP], quang_sau: ['ore', AMB], ca_hang_trang: ['fish', PEARL],
  sen_mua: ['flower', SEA], rong_sang: ['grass', JADE], ngoc_bien_sau: ['shell', PEARL], san_ho_thep: ['coral', PINK], sua_kinh: ['jelly', SEA],
  nga_bocap: ['fang', RUST], vay_tete: ['scale', SAND], long_kenken: ['feather', RUST], gai_xuongrong: ['fang', MOSS], mai_rua: ['shell', SAND], rang_giun: ['claw', PEARL], loi_da: ['stone', AMB],
  duoi_sam: ['horn', SEA], vay_cachuon: ['wing', CRY], gai_cau: ['fang', VIO], cang_tomtit: ['claw', PINK], muc_bachtuoc: ['sac', INKY], den_vuc: ['drop', SEA], vay_giaolong: ['scale', SEA],
  da_kydong: ['hide', LAVA], duoi_caotro: ['feather', ASH], phan_ngai: ['wing', LAVA], tui_phao: ['sac', LAVA], sung_tegiac: ['horn', COAL], riu_daophu: ['plate', LAVA], nanh_rong: ['fang', LAVA],
  manh_tan_linh: ['crystal', VIO], giap_ve_binh: ['plate', CORE],
  hoa_tan_lua: ['flower', LAVA], reu_than: ['lichen', COAL], than_loi_do: ['ore', LAVA], thuy_tinh_dung_nham: ['crystal', LAVA], ca_dung_nham: ['fish', LAVA],
  loi_dia_cau: ['crystal', CORE], bui_sao_dat: ['lichen', CORE], thep_nguyen_sinh: ['ingot', CORE],
};
for (const [n, [t, k]] of Object.entries(I)) def('icon_' + n, cell(24, 24), 1, 1, (c) => T[t](c, k));
// ---- mọc ngoài bản đồ ----
const N = cell(56, 48), sway = (t, k) => S(t * TAU + k) * 1.3;
def('node_co_tro', N, 6, 6, (c, t) => { for (let i = 0; i < 11; i++) { const x = -13 + i * 2.6, l = 13 + (i * 7) % 11; c.limb([x, 0], [x + (i - 5) * 0.7 + sway(t, i * 0.5) * l * 0.08, l], 1.7, 0.5, i % 3 ? ASH : COAL); } for (const i of [2, 5, 8]) c.ball([-13 + i * 2.6 + (i - 5) * 0.8 + sway(t, i * 0.5), 17 + i % 3 * 3], 1.7, 2.4, COAL, { bias: 0.3, glow: 1 }); });
def('node_hoa_gi', N, 6, 6, (c, t) => { for (const [x, h, k] of [[-9, 16, 0], [0, 25, 1], [9, 19, 2]]) { const w = sway(t, k), p = [x + w, h]; c.limb([x * 0.5, 0], p, 1.4, 1.1, VERD); c.limb([x * 0.7, h * 0.4], [x * 0.7 + 6, h * 0.55], 2, 0.6, VERD); for (let i = 0; i < 6; i++) c.ball(add(p, pol(i * 60 + 30, 4.4)), 3.2, 3.2, RUST, { bias: 0.08 }); c.ball(p, 2.6, 2.6, LAMP, { glow: 1 }); } });
def('node_dia_y_bac', N, 1, 1, (c) => { c.poly([[-18, 0], [-17, 7], [-6, 13], [8, 11], [18, 5], [18, 0]], STONE, { round: 7, bias: -0.1 }); for (const [x, y, r] of [[-11, 7, 5], [-3, 11, 6], [6, 9, 5.4], [13, 5, 4], [1, 5, 4]]) { c.ball([x, y], r, r * 0.72, PEARL, { glow: 1 }); c.ball([x, y], r * 0.45, r * 0.3, STONE, { bias: 0.1 }); } });
def('node_da_den', N, 6, 6, (c, t) => { c.poly([[-19, 0], [-17, 18], [-8, 24], [-2, 14], [2, 15], [5, 30], [15, 27], [19, 0]], STONE, { round: 8, tone: grime(0.24, 6) }); const g = PINK[2 + Math.round(1 + S(t * TAU))]; for (const [a, b] of [[[-13, 6], [-10, 14]], [[-10, 14], [-7, 6]], [[8, 8], [12, 14]], [[12, 14], [8, 20]]]) c.line(a, b, g); });
def('node_dong_thau', N, 1, 1, (c) => { c.poly([[-18, 0], [-14, 9], [0, 12], [15, 8], [19, 0]], DARK, { round: 6 }); c.limb([-15, 5], [-3, 20], 4, 4, BRASS, { tone: grime(0.2, 4) }); c.ball([-3, 20], 2.4, 2.4, DARK); gear(c, [8, 11], 9, 9, 0.2, BRASS, { hole: 0.4 }); c.limb([-2, 4], [14, 3], 3, 3, VERD); });
def('node_thep_co', N, 1, 1, (c) => { c.poly([[-18, 0], [-12, 8], [4, 9], [18, 0]], RUST, { round: 5, tone: grime(0.24, 4) }); for (const [x, r, h] of [[-8, -12, 27], [2, 5, 33], [10, 16, 22]]) { const e = [x + S(r * TAU / 360) * h, C(r * TAU / 360) * h]; c.limb([x, 2], e, 3.6, 3, STEEL, { tone: grime(0.18, 5) }); } });
def('node_quang_bac', N, 6, 6, (c, t) => { c.poly([[-18, 0], [-19, 9], [-9, 18], [7, 17], [18, 8], [18, 0]], STONE, { round: 8, bias: -0.1, tone: grime(0.2, 5) }); for (const [x, y, h, d, k] of [[-10, 9, 12, -4, 0], [-1, 12, 18, 0, 2], [8, 10, 13, 4, 4]]) c.poly([[x - 3.4, y - 5], [x - 3 + d * 0.6, y + h * 0.6], [x + d, y + h], [x + 3 + d * 0.6, y + h * 0.5], [x + 3.4, y - 5]], STEEL, { round: 3, bias: 0.14 + S(t * TAU + k) * 0.06, glow: 1 }); });
// ---- thú lành ----
const R = cell(40, 32, 20, 28);
const tho = (c, o) => { const y = o.y || 0, B = [-1, 7 + y]; c.limb([-6, 5 + y], [-8 - (o.k || 0) * 5, 1.4 + y * 0.6], 2.6, 1.4, ASH); c.ball(B, 7.4, 5.4, ASH, { tone: grime(0.12, 3) }); c.ball([-8, 9 + y], 2.4, 2.2, PEARL); c.limb([4, 6 + y], [5 + (o.k || 0) * 5, 1 + y * 0.6], 1.7, 1.2, ASH); const h = [7, 11 + y + (o.h || 0)]; for (const s of [0, 1]) c.limb(add(h, [-1 - s * 1.6, 2]), add(h, pol(o.ear + s * 10, 9)), 1.7, 1, s ? ASH : FUR); c.ball(h, 4, 3.4, ASH, { bias: 0.05 }); c.dot(h[0] + 1.8, h[1] + 0.8, HOT[3], 1); c.dot(h[0] + 4, h[1] - 0.6, PINK[3]); };
def('tho_idle', R, 6, 5, (c, t, i) => tho(c, { ear: 100 + (i === 3 ? 18 : 0), h: S(t * TAU) * 0.6 }));
def('tho_run', R, 6, 14, (c, t) => tho(c, { ear: 158, y: Math.max(0, S(t * TAU)) * 5, k: C(t * TAU) }));
const W = cell(64, 56, 32, 50);
const co = (c, o) => { const y = 16 + (o.y || 0); if (!o.fly) for (const s of [0, 1]) { c.limb([s * 3 - 2, y - 2], [s * 3 - 1 + (o.st || 0) * (s ? 3 : -3), 0], 0.9, 0.8, RUST); } else c.limb([-8, y], [-19, y - 2], 1, 0.7, RUST); c.poly([[-13, y + 1], [-7, y + 6], [3, y + 6], [7, y + 2], [2, y - 4], [-6, y - 3]], PEARL, { round: 5 }); if (o.fly) { const w = o.w * 15; c.poly([[-6, y + 4], [-9, y + 5 + w], [-3, y + 9 + w * 0.9], [4, y + 4]], RUST, { round: 4 }); } else c.poly([[-12, y + 1], [-5, y + 5], [3, y + 3], [-3, y - 2]], RUST, { round: 4 }); const n = o.peck ? [13, y - 6] : o.fly ? [15, y + 6] : [8, y + 15]; c.limb([5, y + 3], [o.peck ? 11 : 10, y + (o.peck ? 2 : 8)], 1.9, 1.5, PEARL); c.limb([o.peck ? 11 : 10, y + (o.peck ? 2 : 8)], n, 1.5, 1.3, PEARL); c.ball(n, 2.6, 2.2, PEARL); c.limb(add(n, [2, 0]), add(n, o.peck ? [5, -7] : [9, -1]), 1.1, 0.5, BRASS); c.dot(n[0] + 1, n[1] + 0.6, INK); };
def('co_idle', W, 8, 4, (c, t, i) => co(c, { peck: i === 5 || i === 6, st: i < 3 ? 0.4 : 0 }));
def('co_fly', W, 6, 11, (c, t) => co(c, { fly: 1, w: S(t * TAU), y: 4 - S(t * TAU) * 1.5 }));
const F = cell(32, 28, 16, 14);
const ca = (c, t, k, eye) => { const w = S(t * TAU) * 2.4; c.poly([[-6, 0], [-12, 5 + w], [-10, w * 0.5], [-12, -5 + w]], k, { round: 2 }); c.poly([[-7, 0], [-1, 5], [6, 4], [10, 0], [6, -4], [-1, -5]], k, { round: 5 }); c.poly([[-2, 4], [1, 8], [4, 4]], k, { round: 2 }); if (eye) c.dot(6, 1, INK); else c.line([5, 1], [7, 1], k[1]); };
def('ca_jump', F, 4, 12, (c, t) => ca(c, t, ASH, false));
def('tom_jump', F, 4, 12, (c, t) => { let a = [7, 3]; for (let i = 0; i < 7; i++) { const n = add(a, pol(185 + i * (22 + S(t * TAU) * 7), 3)); c.limb(a, n, 3 - i * 0.28, 2.8 - i * 0.3, CRY, { glow: 1 }); a = n; } c.line([8, 4], [13, 8], CRY[4]); c.line([8, 3], [14, 4], CRY[4]); c.dot(8, 4, INK); });
regionNodes(def, N, F);
export const CELL = cell(24, 24); export const CLIPS = P; export const PREVIEW = 3;
