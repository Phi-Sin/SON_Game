// Tiếng tít của từng nhân vật: một chỗ duy nhất định âm sắc, giai điệu và nhịp. Tools/son-audio/talk.mjs dựng ra file, build.mjs ghi beat và boss vào chapter1.json.
// [sóng, cao độ (1 = La 440), giai điệu (nửa cung, đi vòng), số chữ cho một tiếng, độ dài giây, thêm]
// sóng: v12 v25 v50 = xung vuông 12/25/50 %, tam = tam giác bậc thang, cua = răng cưa, chuong = chuông FM, giot = giọt nước, kim = tiếng kim loại nhiễu ngắn, coi = sáo, tram = xung đôi rè
export const VOICES = {
  son: ['v50', 0.92, [0, 0, 3, 0, -2, 0], 2, 0.055, { slide: -1 }],
  oru: ['tam', 0.56, [0, -3, 0, 2, 0, -5], 3, 0.095, { slide: -2 }],
  kiem: ['v25', 0.62, [0, 0, 7, 0, 5], 2, 0.05, { kim: 0.35 }],
  lep: ['v12', 2.1, [0, 4, 7, 4, 9, 7, 12, 7], 2, 0.045, { slide: 2 }],
  vui: ['tram', 0.42, [0, -1, -3, -1], 4, 0.13, { slide: -3 }],
  mien: ['coi', 1.32, [0, 2, 4, 7, 4, 2], 2, 0.07, { vib: 0.3 }],
  badong: ['v50', 0.7, [0, 5, 0, 3], 2, 0.06, { slide: 1 }],
  rii: ['kim', 1.5, [0, 0, 12, 0, 7, 0, 0, 12], 2, 0.04, {}],
  tictac: ['chuong', 1.68, [0, -5], 2, 0.035, {}],
  muc: ['tam', 1.05, [0, 3, 2, -2, 0], 3, 0.085, { slide: -1 }],
  hac: ['coi', 1.9, [0, 7, 5, 9, 7], 3, 0.06, { slide: 3 }],
  khien: ['cua', 0.36, [0, 0, -2, 0, 3], 3, 0.1, { slide: -1 }],
  vodanh: ['tam', 0.79, [0, 0, 0, -5], 3, 0.11, { vib: 0.5 }],
  dongcon: ['chuong', 1.4, [0, 4, 7, 12, 7, 4], 2, 0.06, {}],
  thach: ['tram', 0.32, [0, 0, 2, 0], 4, 0.14, { slide: -2 }],
  vong: ['chuong', 0.6, [0, 7, 3, 10], 3, 0.12, { vib: 0.4 }],
  thepcon: ['v12', 2.4, [0, 0, 5, 0, 0, 7], 2, 0.035, { slide: -2, kim: 0.25 }],
  sao: ['coi', 1.05, [0, 3, 5, 7, 10, 7, 5, 3], 2, 0.075, { vib: 0.35 }],
  hat: ['v25', 1.78, [0, 2, 5, 2], 2, 0.045, { slide: 4 }],
  domdom: ['v12', 1.7, [0, 12, 0, 7, 0, 10], 2, 0.04, { vib: 1.2 }],
  cureu: ['cua', 0.47, [0, -2, 0, -4, 0, 1], 4, 0.12, { slide: -4 }],
  bala: ['tam', 0.89, [0, 4, 2, 5, 0], 3, 0.075, { slide: 1 }],
  chuot: ['v25', 1.41, [0, 1, 3, 1, 0, 6], 2, 0.04, { slide: 5 }],
  bagom: ['giot', 0.75, [0, 5, 3, 0, 7], 2, 0.07, {}],
  luu: ['giot', 1.06, [0, 2, 7, 5], 2, 0.065, {}],
  ngoctrai: ['chuong', 2, [0, 7, 12, 16, 12, 7], 3, 0.07, {}],
  gacden: ['v50', 0.5, [0, 0, 5, 3], 3, 0.09, { vib: 0.3 }],
  nhat: ['v50', 1.19, [0, 5, 7, 5, 10, 7], 2, 0.045, { slide: 2 }],
  trobay: ['cua', 0.67, [0, -1, 2, -3], 3, 0.08, { vib: 0.6 }],
  thophao: ['tram', 1, [0, 0, 7, 12], 2, 0.045, { slide: 6 }],
  // boss: to, trầm, chậm
  goblin: ['tram', 0.22, [0, 0, -2, 0], 2, 0.13, { kim: 0.4, slide: -2 }],
  vien: ['cua', 0.27, [0, -3, 0, 2], 2, 0.13, { slide: -4 }],
  ret: ['kim', 0.4, [0, 1, 0, 6], 2, 0.08, { slide: -3 }],
  megalo: ['giot', 0.24, [0, -4, 0, -7], 2, 0.15, {}],
  phuong: ['cua', 0.84, [0, 7, 12, 15], 2, 0.09, { slide: 5, vib: 0.5 }],
  than: ['chuong', 0.3, [0, 6, 1, 7, 13], 2, 0.14, { kim: 0.3 }],
  ke: ['tam', 0.67, [0, 3, 7, 3], 3, 0.09, {}], // người kể ở phim mở đầu và phim kết
};
/** Người nói không phải NPC: SON, người kể và các boss. */
export const CAST = { son: 'SON', ke: '', goblin: 'Goblin Thép', vien: 'Cự Viên', ret: 'Cự Rết', megalo: 'Megalodon', phuong: 'Hỏa Phượng', than: 'Hỗn Mang Lõi' };
export const beat = (id) => { if (!VOICES[id]) throw new Error('chưa có tiếng tít cho ' + id); return VOICES[id][3]; };
const seen = new Map(); for (const [id, v] of Object.entries(VOICES)) { const k = JSON.stringify(v); if (seen.has(k)) throw new Error(`${id} trùng tiếng với ${seen.get(k)}`); seen.set(k, id); }
