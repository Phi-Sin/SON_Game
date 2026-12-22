// @ts-check
// HUB — Thung Lũng Lõi (spec §3.2, vùng 0), drawn at its six stages (?stage=0..5). At first an EMPTY WASTELAND in a
// bowl of colossal mountains: cracked grey earth, a dead giant tree, dust on the wind, the Đài Hoa Lõi a closed stone bud
// with one faint ember. Each conquered region gives the land back one thing, until it is a luminous paradise:
//   0  nothing: grey dust, cracks, dead wood, a bruised sky            3  +Thổ: stepping stones, amber crystals aglow
//   1  +Kim: a ring of silver standing arches around the bud, glints   4  +Thủy: a waterfall, a stream, a lily pond
//   2  +Mộc: grass rolls in, flowers, young trees, the giant tree leafs 5  +Hỏa: the sky opens gold, the flower blooms,
//                                                                           the great tree in blossom, lanterns, fireflies
// On the horizon, through the bowl's dip, the five regions stand far away; each lights a beacon once it is freed.
import {
  rampFrom, mixRamps, litRamp, hexToLinear, keyLight, Plate, skyGradient, cloudField, puffMass, crownMass, treeTrunk,
  frameRock, frameLeaves, bladeFan, fogBank, patternOf, cliffFace, hash2, shapeFn, strand,
} from '../engine/pixelcore.js';
import { vistaStack, fbm, ridged, profile, massFromTop, massShape, glowPath, wander, clamp, lerp, smooth } from './lib.js';

/** blend two 0xRRGGBB colours */
const mixHex = (a, b, t) => {
  const c = (s) => [(s >> 16) & 255, (s >> 8) & 255, s & 255];
  const A = c(a), B = c(b);
  return (Math.round(lerp(A[0], B[0], t)) << 16) | (Math.round(lerp(A[1], B[1], t)) << 8) | Math.round(lerp(A[2], B[2], t));
};
const mixRamp = (a, b, t) => a.map((v, i) => mixHex(v, b[i], t));

/** a cluster of pointed crystal shards leaning apart (lit face left, tip bright) */
function crystals(L, x, y, size, R, seed, z, emis) {
  const n = 3 + Math.floor(hash2(seed, 1, 7) * 3);
  for (let k = 0; k < n; k++) {
    const h = Math.round(size * (0.45 + hash2(seed, k, 8) * 0.75)), w = Math.max(2, Math.round(h * 0.28)), lean = (k - (n - 1) / 2) * 0.35 + (hash2(seed, k, 9) - 0.5) * 0.3;
    const bx = x + Math.round((k - (n - 1) / 2) * w * 0.9);
    L.brush({ z, emis, occ: 0 });
    for (let t = 0; t < h; t++) {
      const u = t / h, half = Math.max(0, Math.round((w / 2) * (u < 0.75 ? 1 : (1 - u) / 0.25))), cx = Math.round(bx + lean * t);
      for (let d = -half; d <= half; d++) L.put(cx + d, y - t, R[u > 0.82 ? R.length - 1 : d <= 0 ? R.length - 2 : R.length - 3]);
    }
  }
  L.brush({ emis: 0 });
}

export default function hub({ W, H, frame, stage }) {
  const FR = 8, ph = frame / FR, s = clamp(stage | 0, 0, 5), has = (k) => s >= k;
  const life = s / 5, glow = s >= 5 ? 1 : life * 0.55;            // how much colour and light have come back
  // the sky: bruised grey-violet overcast → a clear azure dome warming to gold at the horizon
  const SKY = rampFrom(mixRamp(
    [0x141218, 0x201c26, 0x2e2a34, 0x3e3a42, 0x524c52, 0x686064, 0x80787a],
    [0x1c3e7a, 0x2c62a8, 0x4a8ed0, 0x7cbce6, 0xb8e0f0, 0xffe6b0, 0xfff6dc], glow), 11);
  const STONE = rampFrom(mixRamp([0x121114, 0x201e22, 0x302d32, 0x433f44, 0x58535a, 0x706a70, 0x8c8590],
    [0x1a1830, 0x2c2a48, 0x423e62, 0x5c5680, 0x7a72a0, 0x9e96c0, 0xc8c0e0], glow * 0.7), 12);
  const EARTH = rampFrom([0x16130f, 0x241f19, 0x342d24, 0x463d31, 0x5a4f40, 0x706452], 9);   // dry cracked dust
  const GRASS = rampFrom(mixRamp([0x0c2214, 0x143a1e, 0x1e5428, 0x2e7232, 0x4c923a, 0x7ab448, 0xb0d466],
    [0x0e2a1a, 0x18462a, 0x266a34, 0x3a8e3c, 0x62b246, 0x9ad456, 0xd6f07a], s >= 5 ? 1 : 0), 10);
  const DEAD = rampFrom([0x15120f, 0x241f1a, 0x352e27, 0x4a4137, 0x60564a], 8);       // dead wood, bleached
  const BARK = rampFrom([0x1a100c, 0x2e1e16, 0x4a3022, 0x684630, 0x8a6240, 0xb08458], 9);
  const BLOSSOM = [0x8a2e5a, 0xc8508a, 0xf08cb8, 0xffc4dc, 0xfff0f6];
  const FLOWER = [0xf4e07a, 0xa0d8ff, 0xffffff, 0xff9ac8, 0xc8a0ff];
  const SILVER = [0x3a4450, 0x66727e, 0x9aa8b4, 0xd4e0ea, 0xffffff];
  const AMBER = [0x6a3a10, 0xb86a1c, 0xf0a640, 0xffd88a, 0xfff4d0];
  const WATER = [0x18485a, 0x2a7084, 0x4aa2b0, 0x82d0d6, 0xc8f4ee, 0xffffff];
  const CORE = [0x7a3a10, 0xe0882a, 0xffd36a, 0xfff6d0];
  const HAZE = mixHex(0x4a4448, 0xa8c8e0, glow);
  const stack = vistaStack({ color: HAZE, from: 0.1, to: s >= 5 ? 0.5 : 0.62 });

  const key = keyLight({ azimuth: s >= 5 ? 60 : 125, elevation: s >= 5 ? 26 : 62 });
  const SUN = s >= 5 ? [1.0, 0.86, 0.6] : [lerp(0.74, 0.95, life), lerp(0.74, 0.9, life), lerp(0.8, 0.85, life)];
  const SUNI = s >= 5 ? 1.25 : 0.55 + life * 0.4;
  const amb = 1 + life * 0.7;
  const env = {
    ...key,
    sun: { ...key.sun, color: SUN, intensity: SUNI, wrap: 0.7 },
    ambient: { near: [0.08, 0.075, 0.09].map((c) => c * amb), far: [0.2, 0.19, 0.22].map((c) => c * amb), form: 0.5 },
    gi: { sky: [0.06, 0.06, 0.08].map((c) => c * amb), emissiveGain: 1.8, bgGain: 0.6 },
    fog: { hue: 0.3, form: 0.6 },
    bloom: { threshold: s >= 5 ? 0.8 : 0.86, intensity: s >= 5 ? 1.5 : 1.2, halo: 0 },
    rim: { plane: true, width: 2, color: [1, 0.9, 0.7], gain: 0.4 + life * 0.5 },
    litClamp: 0.9,
  };
  const sunMax = SUN.map((c) => c * SUNI * 1.7), coreL = hexToLinear(0xffc060).map((c) => c * 2);
  const ramps = [SKY, STONE, EARTH, GRASS, DEAD, BARK, BLOSSOM, FLOWER, SILVER, AMBER, WATER, CORE,
    ...mixRamps([STONE.slice(1, 9), has(2) ? GRASS.slice(1, 8) : EARTH.slice(1, 7), BARK.slice(1, 7)], [sunMax, coreL], { fill: env.ambient.near, steps: 7, from: 0, to: 1 }),
    litRamp(STONE.slice(2, 8), sunMax, { fill: env.ambient.far, fog: hexToLinear(HAZE), fogAmount: 0.5, steps: 6, from: 0, to: 1 }),
  ];

  const SHRINE = [600, 418];          // the Đài Hoa Lõi: foot of the bud on its dais (valley px)
  const GROUND_Y = (x) => 420 + 7 * fbm(x * 0.01, 1, 51);
  // the stream (Thủy): from the waterfall at the right wall, winding left across the valley to the pond by the shrine
  const streamX = (y) => 860 - (y - 380) * 1.6 + 30 * Math.sin(y * 0.05);
  const stages = [
    { name: 'sky', paint(ctx) {
      const S = ctx.layers.sky;
      skyGradient(S, 0, 0, W, H, SKY.slice(0, 10), { seam: 6, warp: 9, curve: s >= 5 ? 1.3 : 0.8, glow: { x: 600, y: 250, r: 420, ry: 230, steps: s >= 5 ? 4 : 2 }, seed: 3 });
      const P = new Plate(W, H);
      cloudField(P, { top: 0, bottom: 170, cover: lerp(0.78, 0.18, life), cell: [220, 26], tones: { shade: 1, body: 2, lit: 3, rim: 4 }, light: [0.3, 1], seed: 4 });
      P.flush(S, s >= 5 ? [SKY[4], SKY[6], SKY[8], SKY[10]] : [SKY[1], SKY[2], SKY[4], SKY[5 + (s >> 1)]]);
    } },
    { name: 'clouds', paint(ctx) {
      const C = ctx.layers.clouds;
      const P = new Plate(W, H);
      cloudField(P, { top: 50, bottom: 240, cover: lerp(0.55, 0.22, life), cell: [180, 28], tones: { shade: 1, body: 2, lit: 3, rim: 4 }, light: [0.4, 1], belly: 6, seed: 9 });
      C.brush({ z: 0.92, occ: 0 });
      P.flush(C, s >= 5 ? [SKY[5], SKY[7], SKY[9], SKY[10]] : [SKY[2], SKY[3], SKY[5], SKY[6 + (s >> 1)]]);
    } },
    { name: 'far', paint(ctx) {   // the bowl of colossal mountains; the five regions far away through its dip
      const F = ctx.layers.far, det = stack.planes[3].detail;
      const hz = 318;   // the horizon seen through the dip
      // the five regions, tiny with distance, each with its beacon once freed (order of conquest: Kim, Mộc, Thổ, Thủy, Hỏa)
      F.brush({ z: 0.905, occ: 0 });
      F.rect(250, hz - 4, 480, 40, STONE[3]);                                   // the far plain they stand on
      // Kim: a slim spire with a dome (x 300)
      F.rect(296, hz - 92, 8, 90, STONE[4]); F.rect(290, hz - 104, 20, 14, STONE[5]); F.rect(299, hz - 124, 2, 22, STONE[4]);
      for (const [x, h] of [[280, 40], [318, 55], [330, 30]]) F.rect(x, hz - h, 10, h, STONE[3]);
      // Mộc: the giant tree (x 400)
      F.rect(394, hz - 80, 14, 80, STONE[3]);
      crownMass(F, { x: 401, y: hz - 104, rx: 46, ry: 30, ramp: has(2) ? GRASS : STONE, body: has(2) ? 2 : 3, clumps: 4, seed: 21 });
      // Thổ: a sharp peak (x 492)
      for (let x = 430; x < 560; x++) { const t = hz - 150 + Math.abs(x - 492) * 2.3 + 8 * fbm(x * 0.1, 0, 22); for (let y = Math.round(t); y < hz; y++) F.put(x, y, x < 492 ? STONE[5] : STONE[3]); }
      // Thủy: a rain cloud over the sea (x 600) — a rainbow once freed
      if (!has(4)) {
        const P = new Plate(W, H);
        for (let i = 0; i < 5; i++) puffMass(P, 570 + i * 16, hz - 90 - (i % 2) * 8, 22, 14, { under: 1, body: 2, cap: 3 }, 23 + i, { lightX: 0.3 });
        P.flush(F, [STONE[2], STONE[3], STONE[4], STONE[5]]);
        for (let x = 556; x < 650; x += 3) for (let y = hz - 80; y < hz; y++) if ((x + y) % 5 === 0) F.put(x, y, STONE[4]);
      } else {
        const RB = [0xff8a8a, 0xffc070, 0xfff08a, 0x9ae890, 0x8ad0ff, 0xb0a0ff];
        F.brush({ z: 0.904, emis: 30 });
        for (let a = 0; a < 180; a += 0.25) for (let b = 0; b < 6; b++) {
          const r = 88 - b * 3, x = Math.round(610 + Math.cos((a * Math.PI) / 180) * r), y = Math.round(hz - Math.sin((a * Math.PI) / 180) * r * 0.9);
          if (y < hz) F.put(x, y, RB[b]);
        }
        F.brush({ emis: 0 });
      }
      // Hỏa: the volcano cone (x 690) with its plume
      F.brush({ z: 0.905, occ: 0 });
      for (let x = 640; x < 740; x++) { const t = hz - 70 + Math.abs(x - 690) * 1.3; for (let y = Math.round(Math.max(t, hz - 62)); y < hz; y++) F.put(x, y, x < 690 ? STONE[4] : STONE[2]); }
      {
        const P = new Plate(W, H);
        for (let i = 0; i < 6; i++) { const t = i / 5; puffMass(P, 690 + t * 30, hz - 70 - t * 90, 6 + t * 18, 5 + t * 10, { under: 1, body: 2, cap: 3 }, 26 + i, { lightX: 0.5 }); }
        P.flush(F, has(5) ? [SKY[6], SKY[7], SKY[8], SKY[9]] : [STONE[2], STONE[3], STONE[4], STONE[5]]);
      }
      // beacons: a thin column of light above each freed region
      const BEAM = [[300, SILVER], [401, GRASS], [492, AMBER], [610, WATER], [690, CORE]];
      BEAM.forEach(([x, R], k) => {
        if (s <= k) return;
        const col = /** @type {number[]} */ (R);
        F.brush({ z: 0.9, emis: 120, occ: 0 });
        const tops = [hz - 126, hz - 136, hz - 152, hz - 110, hz - 80], y1 = tops[k], y0 = y1 - 70;
        for (let y = y0; y < y1; y++) { const u = (y - y0) / 70; if (hash2(/** @type {number} */ (x), y, 28) < u * 1.2) F.put(/** @type {number} */ (x), y, col[col.length - (u > 0.6 ? 1 : 2)]); }
        F.brush({ z: 0.9, emis: 160 }); F.rect(/** @type {number} */ (x) - 1, y1 - 2, 3, 3, col[col.length - 1]);
        F.brush({ emis: 0 });
      });
      // the bowl itself: high walls at both sides, the dip in the middle
      const top = profile(W, (x) => { const d = Math.abs(x - 490) / 490; return hz + 4 - 300 * Math.pow(d, 1.3) - 70 * ridged(x * 0.005, 0.6, 31) * d - 20 * fbm(x * 0.03, 0, 32); });
      F.brush({ z: 0.86, occ: 0 });
      for (let x = 0; x < W; x++) for (let y = Math.max(0, top[x]); y < 420; y++) F.put(x, y, STONE[4]);
      cliffFace(F, 0, 0, W, 420, { ramp: STONE, body: 4, size: [12, 20], tilt: 0.8, ledge: 26, flank: 8, lightX: s >= 5 ? -1 : 1, zMin: 0.855, zMax: 0.865, seed: 33 });
      // green returns to the lower slopes from stage 2, snow-caps catch the gold at 5
      if (has(2)) {
        const belt = profile(W, (x) => Math.max(top[x] + 6, 300 - 30 * fbm(x * 0.012, 3, 34) - life * 50));
        F.brush({ z: 0.835, occ: 0 });
        for (let x = 0; x < W; x++) for (let y = belt[x]; y < 420; y++) F.put(x, y, GRASS[y - belt[x] < 4 ? 5 : 4]);
        for (let i = 0; i < 70; i++) {
          const x = Math.round(hash2(i, 1, 35) * W), y = belt[x];
          F.brush({ z: 0.833, occ: 0 });
          crownMass(F, { x, y: y + 2, rx: 12 + hash2(i, 2, 35) * 14, ry: 8 + hash2(i, 3, 35) * 6, ramp: has(5) && i % 4 === 0 ? BLOSSOM : GRASS, body: has(5) && i % 4 === 0 ? 1 : 3, clumps: 3, seed: 36 + i });
        }
      }
      if (has(5)) {
        F.brush({ z: 0.835, occ: 0 });
        for (let x = 0; x < W; x++) if (top[x] < 150) for (let y = top[x]; y < top[x] + 10 + 8 * fbm(x * 0.1, 0, 36); y++) F.put(x, y, x % 9 < 6 ? SKY[10] : SKY[9]);
      }
    } },
    { name: 'mid', paint(ctx) {   // rolling hills: dust and dead sticks → green, crystals, blossom
      const M = ctx.layers.mid, det = stack.planes[2].detail;
      const top = profile(W, (x) => 352 - 30 * fbm(x * 0.006, 1, 41) - 20 * Math.sin(x * 0.009 + 1));
      massFromTop(M, top, { ramp: has(2) ? GRASS : EARTH, body: has(2) ? 4 : 2, seed: 42, detail: det, round: 12, z: 0.8 });
      for (let i = 0; i < (has(2) ? 34 : 14); i++) {
        const x = Math.round(hash2(i, 1, 43) * W), t = top[x];
        M.brush({ z: 0.79, occ: 0 });
        if (!has(2)) treeTrunk(M, { x, y: t + 2, h: 14 + hash2(i, 2, 43) * 14, w: 2, limbs: 2, reach: 0.4, ramp: DEAD, body: 1, seed: 44 + i });
        else crownMass(M, { x, y: t - 8, rx: 10 + hash2(i, 2, 43) * 10, ry: 12 + hash2(i, 3, 43) * 9, ramp: has(5) && i % 3 === 0 ? BLOSSOM : GRASS, body: has(5) && i % 3 === 0 ? 2 : 3, clumps: 3, seed: 44 + i });
      }
      if (has(3)) for (let i = 0; i < 8; i++) {   // amber crystal outcrops on the hills
        const x = Math.round(60 + i * 120 + hash2(i, 5, 43) * 50), t = top[Math.min(W - 1, x)];
        crystals(M, x, t + 2, 14 + hash2(i, 6, 43) * 8, AMBER, 200 + i, 0.785, 90);
      }
    } },
    { name: 'valley', paint(ctx) {   // the floor of the valley and the Đài Hoa Lõi
      const V = ctx.layers.valley, det = stack.planes[1].detail;
      const ground = profile(W, GROUND_Y);
      massFromTop(V, ground, { ramp: has(2) ? GRASS : EARTH, body: 3, seed: 52, detail: det, round: 10, z: 0.75, pattern: has(2) ? patternOf('clumps', { cell: 8, seed: 53 }) : undefined });
      // the wasteland's cracks and stones (fading as the grass rolls in)
      const cracks = has(2) ? 4 : 26;
      for (let k = 0; k < cracks; k++) {
        const x = Math.round(hash2(k, 1, 54) * W), y = ground[x] + 8 + Math.round(hash2(k, 2, 54) * 100);
        V.brush({ z: 0.73, occ: 0 });
        for (const [px, py] of wander(x, y, x + (hash2(k, 3, 54) - 0.5) * 90, y + (hash2(k, 4, 54) - 0.3) * 20, 6, 6, 55 + k)) V.rect(Math.round(px), Math.round(py), 3, 1, EARTH[0]);
      }
      if (!has(2)) for (let i = 0; i < 22; i++) {   // dead stumps and fallen rocks
        const x = Math.round(hash2(i, 1, 56) * W), g = ground[x] + Math.round(hash2(i, 2, 56) * 60);
        V.brush({ z: 0.73, occ: 0 });
        if (i % 3 === 0) treeTrunk(V, { x, y: g + 2, h: 10 + hash2(i, 3, 56) * 26, w: 3, limbs: 2, reach: 0.35, ramp: DEAD, body: 2, seed: 57 + i });
        else { const r = 3 + Math.round(hash2(i, 4, 56) * 6); V.rect(x - r, g - r, r * 2, r, STONE[3]); V.rect(x - r + 1, g - r, r * 2 - 2, 2, STONE[5]); }
      }
      // Thổ: stepping stones winding up to the shrine
      if (has(3)) for (let i = 0; i < 12; i++) {
        const t = i / 11, x = Math.round(lerp(200, SHRINE[0] - 50, t) + 30 * Math.sin(t * 5)), y = Math.round(lerp(530, SHRINE[1] + 14, t));
        V.brush({ z: 0.728, occ: 0 });
        const w = Math.round(lerp(26, 12, t)), h = Math.max(2, Math.round(w * 0.35));
        V.rect(x - (w >> 1), y, w, h, STONE[5]); V.rect(x - (w >> 1) + 1, y, w - 2, 1, STONE[7]); V.rect(x - (w >> 1), y + h, w, 1, STONE[2]);
      }
      // Thủy: the stream and the pond (glints twinkle with the phase)
      if (has(4)) {
        V.brush({ z: 0.726, occ: 0 });
        for (let y = 380; y < H; y++) {
          const cx = streamX(y), half = 5 + (y - 380) * 0.05;
          for (let x = Math.round(cx - half); x < Math.round(cx + half); x++) {
            if (x < 0 || x >= W || y < ground[x] - 2) continue;
            const cell = Math.floor(x / 5), on = (hash2(cell, y, 58) + ph) % 1 < 0.2 && hash2(cell, y, 59) > 0.5;
            V.put(x, y, Math.abs(x - cx) > half - 1.5 ? WATER[4] : on ? WATER[5] : WATER[2 + ((y >> 2) % 2)]);
          }
        }
        const PX = 600, PY = 470;
        for (let y = PY - 22; y < PY + 22; y++) for (let x = PX - 130; x < PX + 130; x++) {
          const e = ((x - PX) / 130) ** 2 + ((y - PY) / 22) ** 2; if (e > 1) continue;
          const cell = Math.floor(x / 6), on = (hash2(cell, y, 60) + ph) % 1 < 0.16 && hash2(cell, y, 61) > 0.55;
          V.put(x, y, e > 0.86 ? WATER[4] : on ? WATER[5] : WATER[y < PY - 8 ? 3 : 2]);
        }
        for (let i = 0; i < 9; i++) {   // lily pads, a few in flower
          const x = PX - 110 + Math.round(hash2(i, 1, 62) * 220), y = PY - 14 + Math.round(hash2(i, 2, 62) * 28);
          V.brush({ z: 0.724 }); V.rect(x - 4, y, 9, 3, GRASS[4]); V.rect(x - 3, y, 7, 1, GRASS[5]);
          if (i % 3 === 0) { V.brush({ z: 0.722, emis: 40 }); V.rect(x - 1, y - 2, 3, 2, BLOSSOM[3]); V.brush({ emis: 0 }); }
        }
      }
      // Mộc: grass waving in a wind wave, wildflowers, young trees and bushes
      if (has(2)) {
        for (let i = 0; i < 9; i++) {
          const x = Math.round(80 + i * 105 + hash2(i, 1, 63) * 40), g = ground[Math.min(W - 1, x)];
          if (Math.abs(x - SHRINE[0]) < 90) continue;
          V.brush({ z: 0.73, occ: 0 });
          const r = treeTrunk(V, { x, y: g + 4, h: 40 + hash2(i, 2, 63) * 40, w: 4, limbs: 3, reach: 0.35, ramp: BARK, body: 2, seed: 64 + i });
          V.brush({ z: 0.728 });
          crownMass(V, { x: r.top[0], y: r.top[1] - 6, rx: 20 + hash2(i, 3, 63) * 10, ry: 16 + hash2(i, 4, 63) * 8, ramp: has(5) && i % 2 ? BLOSSOM : GRASS, body: has(5) && i % 2 ? 2 : 3, clumps: 4, seed: 65 + i });
        }
        for (let i = 0; i < 220; i++) {
          const x = Math.round(hash2(i, 1, 66) * W), g = ground[x] + Math.round(hash2(i, 2, 66) * 110);
          if (g > H - 2) continue;
          const wave = Math.sin((x / W) * Math.PI * 4 - ph * Math.PI * 2);
          V.brush({ z: 0.727, occ: 0 });
          bladeFan(V, x, g, { n: 3 + (i % 3), len: [6, 14 + (g - 420) * 0.08], width: 2, spread: 0.6, dir: -Math.PI / 2 + 0.2 * wave, droop: 0.1, ramp: GRASS, body: 3 + (i % 3), seed: 67 + i });
          if (i % 3 === 0) {   // a flower on the tallest blade; glowing at stage 5
            const fx = Math.round(x + 4 * wave), fy = g - 12 - (i % 5);
            V.brush({ z: 0.724, emis: has(5) ? 70 : 0 }); V.rect(fx, fy, 2, 2, FLOWER[i % FLOWER.length]); V.brush({ emis: 0 });
          }
        }
      }
      // the Đài Hoa Lõi: a stepped dais and the great bud, opening a little more with each stage
      const [sx, sy] = SHRINE;
      V.brush({ z: 0.73, occ: 0 });
      for (let k = 0; k < 3; k++) { const w = 120 - k * 30, h = 7; V.rect(sx - (w >> 1), sy - k * h, w, h, STONE[4 + k]); V.rect(sx - (w >> 1), sy - k * h, w, 1, STONE[6 + (k > 1 ? 1 : 0)]); V.rect(sx - (w >> 1), sy - k * h + h - 1, w, 1, STONE[2]); }
      const base = sy - 21;
      if (has(1)) {   // Kim: a ring of silver arches around the dais, glinting
        V.brush({ z: 0.732, occ: 0 });
        for (const [ax, ah] of [[-90, 70], [-58, 92], [58, 92], [90, 70]]) {
          const x = sx + ax;
          V.rect(x - 3, sy - ah, 6, ah, SILVER[2]); V.rect(x - 3, sy - ah, 2, ah, SILVER[3]); V.rect(x - 5, sy - ah - 4, 10, 4, SILVER[3]);
          V.brush({ z: 0.73, emis: 120 }); V.rect(x - 1, sy - ah - 3, 2, 2, SILVER[4]); V.brush({ z: 0.732, emis: 0 });
        }
        for (let a = 0; a <= 180; a += 0.5) { const x = Math.round(sx + Math.cos((a * Math.PI) / 180) * 58), y = Math.round(sy - 92 - Math.sin((a * Math.PI) / 180) * 30); V.rect(x, y, 2, 2, SILVER[3]); }
      }
      if (has(3)) for (let k = 0; k < 6; k++) {   // Thổ: amber crystal shards around the dais
        crystals(V, sx - 75 + k * 30, sy - 1 - (k === 0 || k === 5 ? 0 : 14), k === 0 || k === 5 ? 22 : 12, AMBER, 300 + k, 0.729, 110);
      }
      // the stem and leaves
      V.brush({ z: 0.728, occ: 0 });
      V.rect(sx - 2, base - 30, 5, 30, has(2) ? GRASS[3] : DEAD[2]);
      if (has(2)) for (const d of [-1, 1]) bladeFan(V, sx + d * 3, base - 6, { n: 2, len: [16, 24], width: 5, spread: 0.3, dir: -Math.PI / 2 + d * 0.9, droop: 0.4, ramp: GRASS, body: 4, seed: 70 + d });
      // the flower: petals fan out by stage (closed stone-grey bud at 0 → a wide glowing bloom at 5)
      const open = s / 5, PET = has(5) ? BLOSSOM : has(2) ? [BLOSSOM[0], BLOSSOM[1], BLOSSOM[2], BLOSSOM[3]] : [STONE[3], STONE[4], STONE[5], STONE[6]];
      const fy = base - 34, nPet = 9, pulse = 0.5 + 0.5 * Math.cos(ph * Math.PI * 2);
      for (let p = 0; p < nPet; p++) {
        const a = -Math.PI / 2 + (p - (nPet - 1) / 2) * lerp(0.16, 0.36, open), len = lerp(34, 46, open), wid = lerp(10, 13, open);
        V.brush({ z: 0.726 - (p % 2) * 0.002, emis: has(5) ? 50 : 0, occ: 0 });
        for (let t = 0; t < len; t++) {
          const u = t / len, half = wid * Math.sin(Math.PI * Math.min(1, u * 1.1)) * 0.5;
          for (let d = -half; d <= half; d++) {
            const x = Math.round(sx + Math.cos(a) * t + -Math.sin(a) * d), y = Math.round(fy + 18 + Math.sin(a) * t + Math.cos(a) * d * 0.6);
            V.put(x, y, PET[u > 0.8 ? 3 : d > half * 0.3 ? 2 : d < -half * 0.4 ? 0 : 1]);
          }
        }
      }
      // the heart: one faint ember at 0, a radiant core at 5
      const cr = 2 + s * 2;
      V.brush({ z: 0.72, emis: 80 + s * 25, occ: 0 });
      for (let y = -cr; y <= cr; y++) for (let x = -cr; x <= cr; x++) {
        const d = Math.hypot(x, y) / cr; if (d > 1) continue;
        V.put(sx + x, fy + 14 + y, CORE[d < 0.4 ? 3 : d < 0.7 + 0.15 * pulse ? 2 : 1]);
      }
      V.brush({ emis: 0 });
      // low mist over the dead land only: once grass returns it would read as a river
      if (has(1)) return;
      const P = new Plate(W, H);
      fogBank(P, { top: 330, depth: 18, seed: 76, cell: 140, tones: { deep: 1, body: 2, lit: 3, glow: 4 }, light: [0.4, 1], wisps: 0.5 });
      V.brush({ z: 0.718, occ: 0 });
      P.flush(V, [SKY[3], SKY[4], SKY[6], SKY[7]]);
    } },
    { name: 'midwall', paint(ctx) {   // the great tree on the left; the spring cliff on the right
      const M = ctx.layers.midwall;
      // the great tree: dead and broken at 0, leafing from 2, in full blossom with lanterns at 5
      M.brush({ z: 0.69, occ: 0 });
      treeTrunk(M, { x: 110, y: H + 20, h: H + 80, w: 170, top: 120, lean: -10, bend: 14, flare: 140, flareH: 150, knees: 5, limbs: has(2) ? 3 : 4, reach: 0.45, ramp: has(2) ? BARK : DEAD, body: 2, furrow: 0.5, seed: 81, surface: true, detail: 1 });
      if (has(2)) {
        M.brush({ z: 0.676, occ: 0 });
        const n = 4 + s * 2;
        for (let i = 0; i < n; i++) {
          const bloom = has(5) ? i % 2 === 0 : has(4) && i % 4 === 0;
          crownMass(M, { x: 20 + (i % 6) * 70 + Math.round(hash2(i, 1, 82) * 30), y: 10 + Math.floor(i / 6) * 50 + Math.round(hash2(i, 2, 82) * 30), rx: 48 + hash2(i, 3, 82) * 26, ry: 34 + hash2(i, 4, 82) * 14, ramp: bloom ? BLOSSOM : GRASS, body: bloom ? 2 : 3, clumps: 5, gaps: 0.2, droop: 0.3, seed: 83 + i });
        }
        for (let k = 0; k < 6; k++) {   // vines with flowers hanging from the canopy
          const x = 30 + k * 50 + Math.round(hash2(k, 1, 84) * 20), len = 80 + Math.round(hash2(k, 2, 84) * 140), sway = Math.round(Math.sin(ph * Math.PI * 2 + k) * 1.4);
          M.brush({ z: 0.672, occ: 0 });
          strand(M, x + sway, 40, len, [GRASS[2], GRASS[3], GRASS[5]], { sway: 0.15, seed: 85 + k });
          if (has(4)) for (let f = 20; f < len; f += 18) { M.brush({ z: 0.67, emis: has(5) ? 60 : 0 }); M.rect(x + sway - 1, 40 + f, 3, 3, BLOSSOM[3]); }
        }
        if (has(5)) for (let k = 0; k < 9; k++) {   // lanterns of light hanging in the crown
          const x = 40 + k * 38 + Math.round(hash2(k, 1, 86) * 20), y = 120 + Math.round(hash2(k, 2, 86) * 80), on = (k + frame) % 4 !== 0;
          M.brush({ z: 0.666, occ: 0 }); M.rect(x, y - 10, 1, 10, BARK[2]);
          M.brush({ emis: on ? 160 : 110 }); M.rect(x - 2, y, 5, 6, CORE[2]); M.rect(x - 1, y + 1, 3, 4, CORE[3]); M.brush({ emis: 0 });
        }
        M.brush({ emis: 0 });
      }
      // the right cliff: bare at 0, moss at 2, amber veins at 3, a spring pouring down it at 4
      const cliff = profile(W, (x) => (x >= 820 ? -10 + 50 * fbm(x * 0.03, 2, 87) : 999));
      massFromTop(M, cliff, { ramp: STONE, body: 3, seed: 88, round: 14, z: 0.69, x0: 800, x1: W, bumps: [[0.05, 6], [0.14, 2]], ledges: { every: 24, lip: 1, shade: 2, gaps: 0.4, wobble: 3 } });
      if (has(2)) for (let k = 0; k < 180; k++) {
        const x = 820 + Math.round(hash2(k, 1, 89) * 140), y = Math.round(hash2(k, 2, 89) * H);
        if (!M.has(x, y) || M.has(x - 3, y)) continue;
        M.brush({ z: 0.668 }); for (let d = 0; d < 6; d++) if (M.has(x + d, y)) M.put(x + d, y, GRASS[3 + (d < 2 ? 2 : 0)]);
      }
      if (has(3)) for (let k = 0; k < 3; k++) crystals(M, 900 + Math.round(hash2(k, 1, 90) * 40), 200 + k * 110, 26, AMBER, 400 + k, 0.666, Math.round(110 + 60 * Math.cos((ph + k / 3) * Math.PI * 2)));
      if (has(4)) {   // the spring: a ribbon of water down the cliff face
        const k = Math.round(ph * 16);
        for (let x = 846; x < 862; x++) for (let y = 60; y < 400; y++) {
          const v = (((y - k + Math.floor(hash2(x, 1, 92) * 16)) % 16) + 16) % 16;
          M.brush({ z: 0.664, emis: 20, occ: 0 });
          M.put(x, y, WATER[x < 849 || x > 858 ? 3 : v < 4 ? 5 : v < 8 ? 4 : 3]);
        }
        const P = new Plate(W, H);
        for (let i = 0; i < 7; i++) puffMass(P, 838 + i * 6 + Math.round(ph * 4) % 3, 396 + (i % 2) * 4, 10, 7, { under: 1, body: 2, cap: 3 }, 93 + i, { lightX: 0.3 });
        M.brush({ z: 0.662, occ: 0 }); P.flush(M, [WATER[3], WATER[4], WATER[4], WATER[5]]);
      }
      M.brush({ emis: 0 });
    } },
    { name: 'nearwall', paint(ctx) {
      const N = ctx.layers.nearwall;
      N.brush({ z: 0.2, occ: 0 });
      frameRock(N, { x: 70, y: H, w: 220, h: 80, from: 'bottom', n: 7, lean: 0.3, ramp: STONE, body: 1, seed: 95 });
      frameRock(N, { x: W - 60, y: H, w: 220, h: 100, from: 'bottom', n: 7, lean: -0.3, ramp: STONE, body: 1, seed: 96 });
      N.brush({ z: 0.198 });
      if (!has(2)) {   // thorny dead branches in the corners
        treeTrunk(N, { x: 20, y: H, h: 150, w: 4, lean: 30, limbs: 4, reach: 0.6, ramp: DEAD, body: 0, seed: 97 });
        treeTrunk(N, { x: W - 20, y: H, h: 130, w: 4, lean: -30, limbs: 4, reach: 0.6, ramp: DEAD, body: 0, seed: 98 });
      } else {
        frameLeaves(N, { x: 0, y: H, dir: [1, -0.6], reach: 160, droop: -8, clusters: 5 + s, leaf: [18, 6], leaves: 7, ramp: GRASS, body: 1, seed: 99 });
        frameLeaves(N, { x: W, y: H, dir: [-1, -0.7], reach: 150, droop: -6, clusters: 4 + s, leaf: [16, 6], leaves: 7, ramp: GRASS, body: 1, seed: 100 });
        if (has(5)) for (let i = 0; i < 14; i++) { N.brush({ z: 0.196, emis: 40 }); N.rect(Math.round(hash2(i, 1, 101) * 180), H - 20 - Math.round(hash2(i, 2, 101) * 70), 3, 3, i % 2 ? BLOSSOM[3] : FLOWER[0]); }
        N.brush({ emis: 0 });
      }
    } },
  ];

  const anims = [];
  if (has(2)) anims.push({ name: 'valley', layer: 'valley', box: [0, 300, 960, 240], fps: 8 });
  else anims.push({ name: 'shrine', layer: 'valley', box: [SHRINE[0] - 30, SHRINE[1] - 70, 60, 50], fps: 4 });
  if (has(2)) anims.push({ name: 'tree', layer: 'midwall', box: [0, 0, 420, 400], fps: 6 });
  if (has(3)) anims.push({ name: 'spring', layer: 'midwall', box: [820, 0, 140, 540], fps: 10 });
  const lights = [{ name: 'shrine', x: SHRINE[0], y: SHRINE[1] - 40, color: [1, 0.75, 0.35], intensity: 0.3 + s * 0.3, radius: 60 + s * 50, important: s >= 5 }];
  if (has(3)) lights.push({ name: 'amber', x: SHRINE[0], y: SHRINE[1] - 6, color: [1, 0.6, 0.2], intensity: 0.5, radius: 100 });
  if (has(5)) lights.push({ name: 'lanterns', x: 200, y: 170, color: [1, 0.8, 0.4], intensity: 0.8, radius: 220 });
  return {
    seed: 51 + s, stack, ramps, env, stages, hero: [470, 478], frames: FR, lights,
    manifest: {
      sun: { x: 600, y: 250 }, focus: { x: 520, y: 380 }, hero: { x: 470, y: 450 },
      drift: { clouds: s >= 5 ? 700 : 300 + s * 60 },
      lights: [
        ...(s >= 5 ? [{ name: 'sun', x: 600, y: 250, size: 0.6, color: '#fff0c0', alpha: 0.5, anim: 'pulse', after: 'clouds' }] : []),
        { name: 'shrine', x: SHRINE[0], y: SHRINE[1] - 40, size: 0.06 + s * 0.06, color: '#ffc870', alpha: 0.25 + s * 0.08, anim: 'pulse', after: 'valley' },
        ...(s >= 5 ? [{ name: 'lanterns', x: 200, y: 170, size: 0.35, color: '#ffd890', alpha: 0.35, anim: 'flicker', after: 'midwall' }] : []),
      ],
      ...(s >= 5 ? { rays: { x: 600, y: 230, after: 'clouds' } } : {}),
      emitters: [
        ...(s <= 1 ? [{ kind: 'dust', x: 0, y: 300, w: 960, h: 240, count: s === 0 ? 70 : 40, after: 'valley' }] : []),
        ...(s === 0 ? [{ kind: 'ash', x: 0, y: 0, w: 960, h: 540, count: 30, after: 'midwall' }] : []),
        ...(s >= 1 ? [{ kind: 'sparkle', x: SHRINE[0] - 100, y: SHRINE[1] - 130, w: 200, h: 130, count: 6 + s * 4, after: 'valley' }] : []),
        ...(s >= 2 ? [{ kind: 'petals', x: 0, y: 100, w: 700, h: 400, count: 8 + s * 6, after: 'midwall' }, { kind: 'birds', x: 200, y: 70, w: 500, h: 70, count: s, after: 'clouds' }] : []),
        ...(s >= 3 ? [{ kind: 'motes', x: 0, y: 150, w: 960, h: 390, count: 10 + s * 8, after: 'valley' }] : []),
        ...(s >= 4 ? [{ kind: 'spray', x: 830, y: 380, w: 50, h: 30, count: 20, after: 'midwall' }, { kind: 'fireflies', x: 0, y: 330, w: 960, h: 200, count: s >= 5 ? 70 : 25, after: 'valley' }] : []),
      ],
    },
    anims,
  };
}
