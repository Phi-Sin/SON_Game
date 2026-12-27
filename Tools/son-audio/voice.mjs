// Giọng nói tạm cho hội thoại: máy đọc tiếng Việt tự viết (tổng hợp formant). Mỗi âm tiết được tách phụ âm đầu, âm đệm, nguyên âm, âm cuối, thanh điệu
// rồi vẽ đường cộng hưởng của khoang miệng. Mỗi nhân vật có cao độ, cỡ khoang miệng, hơi thở và tốc độ riêng. Muốn thay giọng thật: thả file cùng tên vào Audio/Source/Voice.
import fs from 'node:fs'; import path from 'node:path'; import { fileURLToPath } from 'node:url';
import { TAU, rng, hash, clamp, reverb, hp, master, svf } from './dsp.mjs';
export const SR = 22050;
const DATA = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../Assets/_Project/Data/Story');

// ---------- nhân vật: f0 Hz, tract = cỡ khoang miệng (nhỏ = trẻ con), breath, rate, fx ----------
const C = (f0, tract, breath, rate, fx = '') => ({ f0, tract, breath, rate, fx });
export const CAST = {
  SON: C(172, 0.97, 0.16, 1.0), 'Lão Oru': C(104, 0.9, 0.3, 0.84), Kiem: C(128, 0.92, 0.12, 1.02), 'Lép': C(330, 1.3, 0.18, 1.2, 'spark'), 'Ông Vùi': C(92, 0.88, 0.42, 0.8, 'ghost'), Mien: C(224, 1.12, 0.16, 1.08),
  'Bà Đong': C(178, 1.04, 0.36, 0.84), 'Rỉ': C(286, 1.22, 0.1, 1.14, 'metal'), 'Tích Tắc': C(196, 1.06, 0.06, 1.06, 'metal'), 'Cô Mực': C(212, 1.1, 0.24, 0.92), 'Hạc Giấy': C(300, 1.24, 0.34, 1.02, 'ghost'), 'Khiên Già': C(98, 0.87, 0.2, 0.86, 'metal'),
  'Cụ Rêu': C(88, 0.86, 0.34, 0.72, 'stone'), 'Đom Đóm Út': C(342, 1.32, 0.2, 1.16, 'spark'), 'Bé Hạt': C(312, 1.28, 0.14, 1.06), 'Sáo Tre': C(166, 1.02, 0.3, 0.96), 'Bà Lá': C(206, 1.08, 0.46, 0.84, 'ghost'), 'Cự Viên': C(58, 0.74, 0.3, 0.7, 'giant'),
  'Vô Danh': C(134, 0.94, 0.46, 0.88, 'ghost'), 'Đồng': C(296, 1.24, 0.12, 1.12, 'metal'), 'Thạch': C(84, 0.84, 0.16, 0.76, 'stone'), 'Tiếng Vọng': C(110, 0.92, 0.5, 0.8, 'ghost'), 'Thép Con': C(350, 1.32, 0.1, 1.1, 'metal'), 'Goblin Thép': C(62, 0.76, 0.2, 0.74, 'giant'), kể: C(158, 0.98, 0.26, 0.86, 'far'),
};
Object.assign(CAST, {
  'Chuột Đào Hầm': C(262, 1.2, 0.14, 1.18), 'Bà Gốm': C(184, 1.04, 0.38, 0.82), 'Cự Rết': C(62, 0.78, 0.3, 0.7, 'stone'), 'Lưu': C(146, 0.98, 0.18, 0.94), 'Ngọc Trai': C(306, 1.26, 0.2, 0.96), 'Người Gác Đèn': C(98, 0.9, 0.4, 0.82), Megalodon: C(56, 0.76, 0.36, 0.66, 'ghost'),
  'Nhật': C(188, 1.06, 0.2, 1.06), 'Tro Bay': C(118, 0.94, 0.5, 0.86, 'ghost'), 'Thợ Pháo': C(154, 1, 0.14, 1.12), 'Hỏa Phượng': C(204, 0.9, 0.44, 0.74, 'ghost'), 'Hỗn Mang Lõi': C(50, 0.74, 0.34, 0.62, 'metal'),
});
const say = { son: 'son', bacterian: 'bác tê ri an', kiem: 'kiêm', oru: 'ô ru', mien: 'miên', lep: 'lép', ok: 'ô kê', t: 'tê', r: 'rờ', q: 'quy', f: 'ép', j: 'chây', k: 'ca' };
const SO = ['không', 'một', 'hai', 'ba', 'bốn', 'năm', 'sáu', 'bảy', 'tám', 'chín', 'mười'];

// ---------- ngữ âm ----------
const VOW = { i: [300, 2300, 3000], ê: [430, 2050, 2700], e: [610, 1850, 2600], a: [850, 1420, 2600], ă: [800, 1420, 2600], ơ: [500, 1300, 2500], â: [580, 1320, 2500], ư: [340, 1450, 2450], u: [330, 780, 2350], ô: [450, 840, 2450], o: [630, 1000, 2550], ə: [480, 1500, 2550] };
const RIME = {}; // chữ viết → [có âm đệm, các nguyên âm, bán nguyên âm cuối]
for (const v of 'iêeaăơâưuôo') RIME[v] = [0, [v], ''];
Object.assign(RIME, { y: [0, ['i'], ''], ia: [0, ['i', 'ə'], ''], iê: [0, ['i', 'ê'], ''], yê: [0, ['i', 'ê'], ''], ya: [0, ['i', 'ə'], ''], ua: [0, ['u', 'ə'], ''], uô: [0, ['u', 'ô'], ''], ưa: [0, ['ư', 'ə'], ''], ươ: [0, ['ư', 'ơ'], ''], oa: [1, ['a'], ''], oă: [1, ['ă'], ''], oe: [1, ['e'], ''], uy: [1, ['i'], ''], uê: [1, ['ê'], ''], uâ: [1, ['â'], ''], uơ: [1, ['ơ'], ''], uya: [1, ['i', 'ə'], ''], uyê: [1, ['i', 'ê'], ''], ai: [0, ['a'], 'j'], ay: [0, ['ă'], 'j'], ây: [0, ['â'], 'j'], ao: [0, ['a'], 'w'], au: [0, ['ă'], 'w'], âu: [0, ['â'], 'w'], eo: [0, ['e'], 'w'], êu: [0, ['ê'], 'w'], iu: [0, ['i'], 'w'], oi: [0, ['o'], 'j'], ôi: [0, ['ô'], 'j'], ơi: [0, ['ơ'], 'j'], ui: [0, ['u'], 'j'], ưi: [0, ['ư'], 'j'], ưu: [0, ['ư'], 'w'], ươi: [0, ['ư', 'ơ'], 'j'], uôi: [0, ['u', 'ô'], 'j'], iêu: [0, ['i', 'ê'], 'w'], yêu: [0, ['i', 'ê'], 'w'], ươu: [0, ['ư', 'ơ'], 'w'], oai: [1, ['a'], 'j'], oay: [1, ['ă'], 'j'], uây: [1, ['â'], 'j'], oeo: [1, ['e'], 'w'], oao: [1, ['a'], 'w'], uyu: [1, ['i'], 'w'], oo: [0, ['o'], ''] });
const ON = { // clo: giây ngậm hơi, av: tiếng thanh lúc ngậm, burst/fric: [tần số, độ to, giây], asp: giây bật hơi, loc: đích formant
  b: { clo: 0.06, av: 0.3, loc: [250, 900, 2300] }, đ: { clo: 0.055, av: 0.3, loc: [250, 1700, 2700], burst: [3400, 0.2, 0.006] }, p: { clo: 0.07, av: 0, loc: [300, 900, 2300], burst: [1200, 0.35, 0.01] },
  t: { clo: 0.06, av: 0, loc: [300, 1750, 2700], burst: [4200, 0.55, 0.012] }, th: { clo: 0.05, av: 0, loc: [320, 1750, 2700], burst: [4300, 0.5, 0.014], asp: 0.06 }, k: { clo: 0.06, av: 0, loc: null, burst: [0, 0.6, 0.02] },
  ch: { clo: 0.045, av: 0, loc: [280, 2100, 2900], fric: [3300, 0.5, 0.045] }, kh: { clo: 0, loc: null, fric: [1700, 0.42, 0.085] }, f: { clo: 0, loc: [300, 1000, 2300], fric: [6200, 0.26, 0.085] }, v: { clo: 0, loc: [280, 1000, 2300], fric: [5200, 0.12, 0.06], voiced: 0.5 },
  s: { clo: 0, loc: [300, 1750, 2700], fric: [6600, 0.5, 0.095] }, z: { clo: 0, loc: [280, 1750, 2700], fric: [6000, 0.24, 0.065], voiced: 0.45 }, g: { clo: 0, loc: null, fric: [1500, 0.08, 0.055], voiced: 0.5 }, h: { clo: 0, loc: null, asp: 0.065 },
  l: { son: 0.06, loc: [330, 1250, 2700], av: 0.6 }, m: { son: 0.07, loc: [260, 1000, 2200], av: 0.5, nas: 1 }, n: { son: 0.065, loc: [260, 1600, 2600], av: 0.5, nas: 1 }, nh: { son: 0.07, loc: [260, 2100, 2900], av: 0.5, nas: 1 }, ng: { son: 0.07, loc: [280, 1300, 2300], av: 0.5, nas: 1 }, '': { clo: 0.012, av: 0, loc: null },
};
const ONSET = [['ngh', 'ng'], ['ng', 'ng'], ['nh', 'nh'], ['ch', 'ch'], ['tr', 'ch'], ['th', 'th'], ['ph', 'f'], ['kh', 'kh'], ['gh', 'g'], ['gi', 'z'], ['qu', 'kw'], ['b', 'b'], ['c', 'k'], ['k', 'k'], ['d', 'z'], ['đ', 'đ'], ['g', 'g'], ['h', 'h'], ['l', 'l'], ['m', 'm'], ['n', 'n'], ['p', 'p'], ['r', 'z'], ['s', 's'], ['t', 't'], ['v', 'v'], ['x', 's']];
const CODA = { p: [300, 900, 2300], t: [320, 1700, 2650], c: [320, 1350, 2300], ch: [300, 2150, 2850], m: [270, 950, 2200], n: [270, 1650, 2600], ng: [290, 1250, 2300], nh: [280, 2150, 2850], j: [330, 2150, 2850], w: [360, 850, 2350] };
// đường cao độ theo phần của vần: [vị trí, nửa cung so với giọng nền]
const TONE = { ngang: [[0, 1], [1, 0.6]], huyền: [[0, -1.5], [1, -4.5]], sắc: [[0, 0.5], [0.4, 1], [1, 6]], hỏi: [[0, -1], [0.55, -5], [1, -1.5]], ngã: [[0, 1], [0.42, -1], [0.55, 2], [1, 6.5]], nặng: [[0, -1.5], [0.6, -5.5], [1, -7]] };
const MARK = { '\u0300': 'huyền', '\u0301': 'sắc', '\u0303': 'ngã', '\u0309': 'hỏi', '\u0323': 'nặng' };

export function syllable(w) {
  let tone = 'ngang'; const s = w.normalize('NFD').replace(/[\u0300\u0301\u0303\u0309\u0323]/g, (m) => { tone = MARK[m]; return ''; }).normalize('NFC');
  let on = '', rest = s;
  for (const [t, p] of ONSET) if (s.startsWith(t)) { on = p; rest = s.slice(t.length); if (t === 'gi' && (rest === '' || !/^[aăâeêioôơuưy]/.test(rest))) rest = 'i' + rest; break; }
  const m = rest.match(/^(.*?)(ng|nh|ch|m|n|p|t|c)?$/); let v = RIME[m[1]], glide = 0; if (on === 'kw') { on = 'k'; glide = 1; }
  if (!v) { const k = [...m[1]].reverse().find((c) => VOW[c]); if (!k) return null; v = [0, [k], '']; }
  return { on, w: glide || v[0], v: v[1], coda: v[2] || m[2] || '', tone };
}
/** Văn bản → danh sách âm tiết và quãng nghỉ. */
export function parse(text) {
  const t = text.replace(/<[^>]+>/g, '').replace(/\{(\w+)\}/g, (_, k) => ' ' + k.toLowerCase() + ' ').toLowerCase().normalize('NFC').replace(/\d+/g, (d) => (+d <= 10 ? SO[+d] : [...d].map((c) => SO[+c]).join(' '))), out = [];
  for (const tok of t.match(/[\p{L}]+|\.\.\.|[.,!?:;…]/gu) || []) {
    if (/^[.…!?]/.test(tok)) { const l = out[out.length - 1]; if (l && l.on !== undefined) { l.end = tok[0]; } out.push({ rest: tok.length > 1 || tok === '…' ? 0.42 : 0.3 }); }
    else if (/^[,:;]/.test(tok)) out.push({ rest: 0.16 });
    else for (const w of (say[tok] || tok).split(' ')) { const s = syllable(w); if (s) { s.text = w; out.push(s); } }
  }
  while (out.length && out[out.length - 1].rest) out.pop();
  while (out.length && out[0].rest) out.shift();
  return out;
}

/** Vẽ các đường điều khiển (5 ms một điểm) cho cả câu. */
function score(units, cast, seed) {
  const pts = [], f0 = []; let t = 0.02; const r = rng(seed), q = 0.72 / cast.rate;
  const at = (dt, F, o = {}) => { t += dt * q; pts.push({ t, F, av: 0, ah: 0, af: 0, ff: 3000, nas: 0, ...o }); };
  const N = units.filter((u) => !u.rest).length; let i = 0, phrase = 0;
  units.forEach((u, idx) => {
    if (u.rest) { const F = pts.length ? pts[pts.length - 1].F : VOW.ə; at(0.03, F); at(u.rest, F); phrase = 0; return; }
    const o = ON[u.on], next = units[idx + 1], last = !next || next.rest, V = u.v.map((v) => VOW[v]), Q = u.w ? [330, 780, 2300] : V[0], loc = o.loc || [280, Q[1], Q[2]], nas = o.nas || 0;
    // phụ âm đầu
    if (o.son) { at(0.012, loc, { av: o.av * 0.8, nas }); at(o.son, loc, { av: o.av, nas }); }
    else {
      if (o.clo) { at(0.008, loc, { av: o.av }); at(o.clo, loc, { av: o.av * 1.1 }); }
      if (o.burst) { const ff = o.burst[0] || clamp(Q[1] * 1.15, 900, 2600); at(0.002, loc, { af: o.burst[1], ff }); at(o.burst[2], loc, { af: o.burst[1] * 0.5, ff }); }
      if (o.fric) { const v = o.voiced || 0; at(0.018, loc, { af: o.fric[1] * 0.7, ff: o.fric[0], av: v }); at(o.fric[2], loc, { af: o.fric[1], ff: o.fric[0], av: v }); }
      if (o.asp) { at(0.01, Q, { ah: 0.5 }); at(o.asp, Q, { ah: 0.4 }); }
    }
    // vần
    const t0 = t, stop = /^(p|t|c|ch)$/.test(u.coda), short = 'ăâ'.includes(u.v[0]) && u.coda, st = (last ? 1.45 : 1) * (0.93 + 0.14 * r()) * (u.tone === 'nặng' ? 0.86 : 1), A = 0.95;
    if (u.w) { at(0.022, Q, { av: A * 0.8 }); at(0.03, Q, { av: A * 0.85 }); }
    at(0.035, V[0], { av: A });
    const body = (stop ? 0.075 : u.coda ? (short ? 0.05 : 0.085) : 0.13) * st;
    if (V[1]) { at(body * 0.35, V[0], { av: A }); at(0.05, V[1], { av: A * 0.95 }); at(body * 0.6, V[1], { av: A * 0.9 }); } else at(body, V[0], { av: A * 0.95 });
    let tEnd;
    if (u.coda) {
      let K = CODA[u.coda]; if (u.coda === 'ng' && 'uôo'.includes(u.v[u.v.length - 1])) K = [290, 820, 2250]; if (u.coda === 'c' && 'uôo'.includes(u.v[u.v.length - 1])) K = [310, 850, 2300];
      const na = /^(m|n|ng|nh)$/.test(u.coda) ? 1 : 0, gl = u.coda === 'j' || u.coda === 'w';
      at(gl ? 0.07 : 0.035, K, { av: stop ? 0.5 : gl ? A * 0.85 : 0.6, nas: na }); tEnd = t;
      if (stop) at(0.012, K); else { at((na ? 0.06 : 0.04) * st, K, { av: na ? 0.5 : 0.6, nas: na }); tEnd = t; }
      if (stop) at(0.045, K); else at(0.022, K, { av: last ? 0 : 0.35, nas: na });
    } else { tEnd = t; at(last ? 0.06 : 0.02, V[V.length - 1], { av: last ? 0 : 0.4 }); }
    // thanh điệu trên nền câu đi xuống dần, đầu câu nhấn hơn; câu hỏi nhấc cuối câu
    const decl = 1.2 - 2.6 * (i / Math.max(4, N)) - 0.12 * Math.min(8, phrase) + (r() - 0.5) * 0.9, up = u.end === '?' ? 2.5 : u.end === '!' ? 1 : 0, shape = stop && u.tone === 'sắc' ? [[0, 3], [1, 6]] : TONE[u.tone];
    for (const [k, v] of shape) f0.push([t0 + (tEnd - t0) * k, v * 0.85 + decl + up * k, u.tone === 'ngã' && k > 0.35 && k < 0.6 ? 1 : u.tone === 'nặng' && k > 0.55 ? 0.8 : 0]);
    i++; phrase++;
  });
  at(0.08, pts[pts.length - 1].F); return { pts, f0, len: t + 0.02 };
}

export function speak(text, cast, seed) {
  const units = parse(text); if (!units.some((u) => !u.rest)) return null;
  const { pts, f0, len } = score(units, cast, seed), n = Math.ceil(len * SR), out = new Float32Array(n), r = rng(seed + 9), sc = cast.tract;
  const R = Array.from({ length: 5 }, () => ({ y1: 0, y2: 0, a: 0, b: 0, c: 0 })), fr = { y1: 0, y2: 0, a: 0, b: 0, c: 0 };
  const set = (o, f, bw) => { const e = Math.exp(-Math.PI * bw / SR); o.c = -e * e; o.b = 2 * e * Math.cos(TAU * Math.min(f, SR * 0.47) / SR); o.a = 1 - o.b - o.c; };
  let pi = 0, fi = 0, ph = 0, jit = 1, shim = 1, tilt = 0, g0 = 0, dc = 0; const cur = { F: [...pts[0].F], av: 0, ah: 0, af: 0, nas: 0 };
  for (let s = 0; s < n; s++) {
    const t = s / SR;
    if (s % 32 === 0) {
      while (pi < pts.length - 1 && pts[pi + 1].t < t) pi++;
      const a = pts[pi], b = pts[Math.min(pts.length - 1, pi + 1)], k = clamp((t - a.t) / Math.max(1e-4, b.t - a.t), 0, 1), e = k * k * (3 - 2 * k), m = (x, y, z) => x + (y - x) * z;
      for (let j = 0; j < 3; j++) cur.F[j] = m(a.F[j], b.F[j], e);
      cur.av = m(a.av, b.av, k); cur.ah = m(a.ah, b.ah, k); cur.af = m(a.af, b.af, k); cur.nas = m(a.nas, b.nas, k); cur.ff = k < 0.5 ? a.ff : b.ff; if (!b.af && a.af) cur.ff = a.ff; if (!a.af && b.af) cur.ff = b.ff;
      while (fi < f0.length - 2 && f0[fi + 1][0] < t) fi++;
      const p = f0[fi], q = f0[Math.min(f0.length - 1, fi + 1)], z = clamp((t - p[0]) / Math.max(1e-4, q[0] - p[0]), 0, 1); cur.f0 = cast.f0 * 2 ** ((p[1] + (q[1] - p[1]) * z + 0.25 * Math.sin(t * 31)) / 12); cur.cr = p[2] + (q[2] - p[2]) * z;
      const w = 1 + cur.nas * 1.6; set(R[0], cur.F[0] * sc, 70 * w); set(R[1], cur.F[1] * sc, 95 * w); set(R[2], cur.F[2] * sc, 140 * w); set(R[3], 3500 * sc, 230); set(R[4], 4400 * sc, 300); set(fr, cur.ff, cur.ff * 0.28 + 250);
    }
    // nguồn thanh môn kiểu Rosenberg, đạo hàm; thanh ngã và nặng có đoạn nghẹn giọng
    ph += cur.f0 * jit / SR; if (ph >= 1) { ph -= 1; jit = 1 + (r() - 0.5) * (0.012 + 0.16 * cur.cr); shim = 1 - 0.5 * cur.cr * r(); }
    const oq = 0.62, g = ph < oq * 0.66 ? 0.5 * (1 - Math.cos(Math.PI * ph / (oq * 0.66))) : ph < oq ? Math.cos(Math.PI / 2 * (ph - oq * 0.66) / (oq * 0.34)) : 0, dg = (g - g0) * SR / cur.f0 * 0.16; g0 = g;
    const nz = r() * 2 - 1; tilt += (nz - tilt) * 0.45;
    let x = (dg * shim * (1 - 0.35 * cur.cr) + tilt * cast.breath * 0.5 * (0.4 + g)) * cur.av + tilt * cur.ah * 0.9;
    for (const o of R) { const y = o.a * x + o.b * o.y1 + o.c * o.y2; o.y2 = o.y1; o.y1 = y; x = y; }
    const fy = fr.a * nz + fr.b * fr.y1 + fr.c * fr.y2; fr.y2 = fr.y1; fr.y1 = fy;
    const v = x * (1 - 0.35 * cur.nas) + fy * cur.af * 1.5; out[s] = v - dc; dc += (v - dc) * 0.004;
  }
  return out;
}
const FX = {
  ghost: (x) => { const l = Float32Array.from(x), r = Float32Array.from(x); reverb(l, r, SR, { room: 0.82, wet: 0.42 }); for (let i = 0; i < x.length; i++) x[i] = l[i]; },
  far: (x) => { const l = Float32Array.from(x), r = Float32Array.from(x); reverb(l, r, SR, { room: 0.75, wet: 0.24 }); for (let i = 0; i < x.length; i++) x[i] = l[i]; },
  spark: (x) => { const d = Math.floor(0.011 * SR); for (let i = x.length - 1; i >= d; i--) x[i] += 0.3 * x[i - d] * Math.sin(i / SR * 40); },
  metal: (x) => { for (const [ms, g] of [[3.1, 0.42], [4.7, 0.3]]) { const d = Math.floor(ms / 1000 * SR); for (let i = d; i < x.length; i++) x[i] += g * x[i - d]; } },
  stone: (x) => { const b = svf(Float32Array.from(x), 180, 1.2, SR, 'lp'); for (let i = 0; i < x.length; i++) x[i] = x[i] * 0.8 + b[i] * 1.2; FX.far(x); },
  giant: (x) => { FX.metal(x); for (let i = 0; i < x.length; i++) x[i] = Math.tanh(x[i] * 2.2); const l = Float32Array.from(x), r = Float32Array.from(x); reverb(l, r, SR, { room: 0.88, wet: 0.4 }); for (let i = 0; i < x.length; i++) x[i] = l[i]; },
};
export const castOf = (who, face) => { const p = JSON.stringify(who); if (CAST[who]) return CAST[who]; const h = hash(p + (face || '')); return C(120 + (h % 160), 0.92 + ((h >> 8) % 30) / 100, 0.15 + ((h >> 13) % 20) / 100, 0.9 + ((h >> 18) % 22) / 100, ''); };

/** Mọi câu cần đọc: thoại "<đoạn>_<câu>", lời Lép "tip_<id>", phân cảnh "intro_<cảnh>". */
export function lines() {
  const out = [], names = {};
  for (const f of fs.readdirSync(DATA).filter((f) => f.endsWith('.json')).sort()) {
    const j = JSON.parse(fs.readFileSync(path.join(DATA, f), 'utf8')); for (const n of j.npcs || []) names[n.id] = n.name;
    for (const d of j.dialogs || []) d.lines.forEach((l, i) => out.push({ key: `${d.id}_l${i}`.toLowerCase(), text: l.text, who: names[l.face] || l.who }));
    for (const t of j.tips || []) out.push({ key: `tip_${t.id}`.toLowerCase(), text: t.text, who: 'Lép' });
    for (const s of [...(j.intro || []), ...(j.ending || []), ...(j.endings || []).flatMap((e) => e.shots)]) out.push({ key: `intro_${s.shot}`.toLowerCase(), text: s.text, who: 'kể' });
  }
  return out.filter((l) => parse(l.text).some((u) => !u.rest));
}
export function render(l) {
  const c = castOf(l.who), raw = speak(l.text, c, hash(l.key) % 100000), x = new Float32Array(raw.length + (c.fx && c.fx !== 'metal' && c.fx !== 'spark' ? Math.floor(0.5 * SR) : 0)); x.set(raw);
  hp(x, 70, SR); if (FX[c.fx]) FX[c.fx](x); master([x], -20); const f = Math.floor(0.03 * SR); for (let i = 0; i < f; i++) x[x.length - 1 - i] *= i / f; return x;
}
