// @ts-check
// VÙNG THỦY (mặt nước) — Lưu Vực Mưa. A storm breaking over a colossal plateau: a waterfall hundreds of px tall pours
// off its lip into a gorge of mist; the open sea glitters to the left under a rift of light; forested shoulders, a
// river of white water and boulders in the valley; mossy rock pillars streaming with water right behind the play plane;
// wet dark rock and ferns frame the front. Rain is added by Unity (emitter 'rain').
// ?restored=1 — after the Megalodon falls: the storm is gone, a clear blue sky and white clouds, a rainbow over the
// great fall, turquoise water, bright moss and flowers on the banks; spray and birds instead of rain.
import {
  rampFrom, mixRamps, litRamp, hexToLinear, keyLight, Plate, skyGradient, cloudField, puffMass, crownMass, frameRock,
  frameLeaves, fogBank, patternOf, streakField, cliffFace, hash2,
} from '../engine/pixelcore.js';
import { vistaStack, fbm, ridged, profile, massFromTop, clamp, smooth } from './lib.js';

/**
 * A sheet of falling water, painted per column: streaks move down by `shift` px a phase (one period = FR phases, so
 * the strip loops), brighter at the lip and in the core, darker at the torn edges.
 * @param {any} L @param {{ x0: number, x1: number, top: (x: number) => number, bottom: (x: number) => number,
 *   ramp: number[], phase: number, z: number, emis?: number, seed: number, period?: number }} o
 */
function fallSheet(L, o) {
  const P = o.period ?? 32, k = Math.round(o.phase * P);
  const w = o.x1 - o.x0;
  for (let x = o.x0; x < o.x1; x++) {
    const u = (x - o.x0) / w, edge = Math.min(u, 1 - u) * w;
    const col = hash2(x, 1, o.seed), off = Math.floor(col * P);
    const t0 = Math.round(o.top(x)), t1 = Math.round(o.bottom(x));
    for (let y = t0; y < t1; y++) {
      // torn edge: the sheet frays into gaps at its sides and low down
      const fray = edge < 3 + 6 * smooth(t0, t1, y) && hash2(x, Math.floor((y - k) / 6), o.seed + 1) > 0.55;
      if (fray) continue;
      const s = (((y - k + off) % P) + P) % P / P;
      const s2 = (((y - (k >> 1) + off * 3) % (P >> 1)) + (P >> 1)) % (P >> 1) / (P >> 1);
      let i = 2 + (s < 0.22 ? 2 : s < 0.4 ? 1 : 0) + (s2 < 0.12 ? 1 : 0);
      if (edge < 4) i -= 1;
      if (y - t0 < 8) i += 1;                      // the lip catches the light
      i = clamp(i + Math.round((fbm(x * 0.2, y * 0.02, o.seed) - 0.5) * 2), 1, o.ramp.length - 1);
      L.brush({ z: o.z, emis: o.emis ?? 18, occ: 0 });
      L.put(x, y, o.ramp[i]);
    }
  }
  L.brush({ emis: 0 });
}

export default function thuy({ W, H, frame, restored }) {
  const FR = 8, ph = frame / FR, R = !!restored;
  const SKY = rampFrom(R ? [0x1a3e86, 0x2a5eae, 0x3e80cc, 0x62a6e0, 0x96cceb, 0xcce8f2, 0xf4fbff] : [0x101a22, 0x1c2c38, 0x2c4450, 0x466670, 0x6e9096, 0xa6c4c2, 0xdcecdc], 11);
  const ROCK = rampFrom(R ? [0x121a22, 0x222e38, 0x34444e, 0x4a5c64, 0x627a7c, 0x80989a, 0xa6bcb8] : [0x0c1216, 0x18242a, 0x26363c, 0x38494c, 0x4e6260, 0x6a7e78, 0x8c9e92], 12);   // wet slate
  const MOSS = rampFrom(R ? [0x0e2414, 0x184020, 0x245e2a, 0x387e34, 0x5aa040, 0x8cc456, 0xc4e470] : [0x0c1a12, 0x14301c, 0x1e4626, 0x2e6030, 0x4a7c3a, 0x76a04c], 10);
  const WATER = R ? [0x12586a, 0x1e8090, 0x3aaab4, 0x74d4d4, 0xbaf2ea, 0xffffff] : [0x1e3e4a, 0x3a6a76, 0x5e9aa2, 0x8cc4c4, 0xc4e6de, 0xf0fff4];
  const CLOUD = rampFrom(R ? [0x6a88aa, 0x94b0cc, 0xc4d8ea, 0xe8f2fa, 0xffffff] : [0x18242c, 0x2a3a44, 0x40545c, 0x5c7276, 0x8aa0a0], 8);
  const FLOWER = [0xffe070, 0xff9ac8, 0xffffff, 0xb8a0ff];
  const HAZE = R ? 0x9ac4dc : 0x5a7a80;
  const stack = vistaStack({ color: HAZE, from: 0.1, to: R ? 0.55 : 0.66 });

  const key = keyLight({ azimuth: 130, elevation: 52 });
  const SUN = R ? [1.0, 0.96, 0.86] : [0.82, 0.92, 1.0], SUNI = R ? 1.3 : 0.95;
  const env = {
    ...key,
    sun: { ...key.sun, color: SUN, intensity: SUNI, wrap: 0.7 },
    ambient: R ? { near: [0.14, 0.17, 0.2], far: [0.3, 0.36, 0.4], form: 0.5 } : { near: [0.1, 0.13, 0.15], far: [0.2, 0.26, 0.28], form: 0.5 },
    gi: { sky: [0.08, 0.11, 0.12], emissiveGain: 1.2, bgGain: 0.6 },
    fog: { hue: 0.25, form: 0.5 },
    bloom: { threshold: 0.86, intensity: 1.0, halo: 0 },
    rim: { plane: true, width: 2, color: [0.8, 0.95, 1], gain: 0.6 },
    litClamp: 0.85,
  };
  const sunMax = SUN.map((c) => c * SUNI * 1.7);
  const ramps = [SKY, ROCK, MOSS, WATER, CLOUD, ...(R ? [FLOWER] : []),
    ...mixRamps([ROCK.slice(1, 9), MOSS.slice(0, 6)], [sunMax], { fill: env.ambient.near, steps: 7, from: 0, to: 1 }),
    litRamp(ROCK.slice(2, 8), sunMax, { fill: env.ambient.far, fog: hexToLinear(HAZE), fogAmount: 0.5, steps: 6, from: 0, to: 1 }),
  ];

  // the plateau (far): its lip, and the great fall's columns
  const PL = 360, FX0 = 548, FX1 = 660;
  const plateauTop = (x) => 74 + 26 * fbm(x * 0.012, 0.3, 11) + 50 * (1 - smooth(PL - 40, PL + 80, x)) * 4 + (x > FX0 - 10 && x < FX1 + 10 ? 6 : 0);

  const stages = [
    { name: 'sky', paint(ctx) {
      const S = ctx.layers.sky;
      skyGradient(S, 0, 0, W, H, SKY.slice(0, 10), { seam: 6, warp: 10, curve: 0.9, glow: { x: 200, y: 120, r: 380, ry: 200, steps: 3 }, seed: 3 });
      const P = new Plate(W, H);
      cloudField(P, { top: 0, bottom: 170, cover: R ? 0.22 : 0.62, cell: [200, 30], tones: { shade: 1, body: 2, lit: 3, rim: 4 }, light: [-0.4, 1], seed: 4 });
      P.flush(S, [CLOUD[1], CLOUD[2], CLOUD[3], CLOUD[5]]);
    } },
    { name: 'clouds', paint(ctx) {   // rain clouds with dark bellies and hanging curtains of far rain
      const C = ctx.layers.clouds;
      const P = new Plate(W, H);
      cloudField(P, { top: 10, bottom: 200, cover: R ? 0.3 : 0.5, cell: [170, 34], tones: { shade: 1, body: 2, lit: 3, rim: 4 }, light: [-0.3, 1], belly: 8, seed: 9 });
      C.brush({ z: 0.92, occ: 0 });
      P.flush(C, [CLOUD[0], CLOUD[1], CLOUD[3], CLOUD[4]]);
      // rain curtains: slanted streaks below two cloud masses
      if (!R) for (const [cx, cw] of [[150, 220], [760, 180]]) {
        for (let x = cx; x < cx + cw; x++) for (let y = 150; y < 330; y++) {
          const sx = x + Math.round((y - 150) * 0.18);
          if (hash2(x, Math.floor(y / 9), 21) > 0.82 && fbm(x * 0.03, y * 0.01, 22) > 0.42 - (y - 150) / 900) {
            C.brush({ z: 0.92, occ: 0 }); C.put(sx, y, CLOUD[2]);
          }
        }
      }
    } },
    { name: 'far', paint(ctx) {
      const F = ctx.layers.far, det = stack.planes[3].detail;
      // the open sea to the left, glittering under the rift
      F.brush({ z: 0.88, occ: 0 });
      for (let y = 300; y < 360; y++) for (let x = 0; x < PL + 40; x++) F.put(x, y, WATER[y < 312 ? 2 : 1]);
      streakField(F, 0, 300, PL + 40, 60, [WATER[2], WATER[3], WATER[4]], { gap: [2, 5], len: [6, 22], density: 0.35, focus: { x: 200, w: 90, boost: 3 }, seed: 23 });
      // sea stacks
      for (const [x, w, h] of [[60, 26, 70], [120, 14, 40], [250, 34, 96]]) {
        const top = profile(W, (xx) => (Math.abs(xx - x) < w ? 304 - h * (1 - Math.pow(Math.abs(xx - x) / w, 3)) + 4 * fbm(xx * 0.2, 0, 24) : 999));
        massFromTop(F, top, { ramp: ROCK, body: 3, seed: 25 + x, detail: det, round: 6, z: 0.875, bottom: 312, x0: Math.max(0, x - w), x1: x + w });
      }
      // THE PLATEAU: a wall of slate from the middle to the right edge
      const top = profile(W, plateauTop);
      F.brush({ z: 0.86, occ: 0 });
      for (let x = PL - 40; x < W; x++) for (let y = top[x]; y < 420; y++) F.put(x, y, ROCK[4]);
      cliffFace(F, PL - 40, 0, W - PL + 40, 420, { ramp: ROCK, body: 4, size: [12, 20], tilt: 0.8, ledge: 30, flank: 0, lightX: 1, zMin: 0.855, zMax: 0.865, seed: 26 });
      // moss along the lip
      for (let x = PL - 40; x < W; x++) { const t = top[x], d = 2 + Math.round(4 * fbm(x * 0.1, 0, 27)); F.brush({ z: 0.857 }); for (let y = t; y < t + d; y++) F.put(x, y, MOSS[y === t ? 4 : 3]); }
      // THE GREAT FALL and two lesser ones
      fallSheet(F, { x0: FX0, x1: FX1, top: (x) => top[x] - 2, bottom: (x) => 400 + 14 * fbm(x * 0.05, 1, 28), ramp: WATER, phase: ph, z: 0.83, seed: 29, period: 32 });
      fallSheet(F, { x0: 800, x1: 826, top: (x) => top[x] - 1, bottom: () => 380, ramp: WATER, phase: ph, z: 0.83, seed: 31, period: 32, emis: 10 });
      fallSheet(F, { x0: 452, x1: 466, top: (x) => top[x] - 1, bottom: () => 360, ramp: WATER, phase: ph, z: 0.83, seed: 33, period: 16, emis: 8 });
      // the mist cloud boiling up from the plunge pool
      const P = new Plate(W, H);
      for (let i = 0; i < 22; i++) {
        const a = hash2(i, 2, 34), x = FX0 - 70 + hash2(i, 3, 34) * (FX1 - FX0 + 140) + Math.round(Math.sin(i * 2.3 + ph * Math.PI * 2) * 2);
        const y = 410 - a * a * 90 - Math.round(ph * 6 * a), r = 12 + (1 - a) * 30 * hash2(i, 1, 34) + 8;
        puffMass(P, x, y, r, r * (0.55 + 0.3 * hash2(i, 4, 34)), { under: 1, body: 2, cap: 3 }, 35 + i, { lightX: 0.5 });
      }
      F.brush({ z: 0.826, occ: 0 });
      P.flush(F, [WATER[2], WATER[3], WATER[4], WATER[5]]);
      if (R) {   // the rainbow standing in the spray
        const RB = [0xff7a7a, 0xffb060, 0xfff080, 0x90e890, 0x80c8ff, 0xa890ff];
        for (let a = 8; a < 172; a += 0.2) for (let b = 0; b < 6; b++) {
          const r = 170 - b * 3, x = Math.round(604 + Math.cos((a * Math.PI) / 180) * r), y = Math.round(420 - Math.sin((a * Math.PI) / 180) * r * 0.95);
          if (hash2(x, y, 37) < 0.55 + 0.45 * Math.sin((a * Math.PI) / 180)) { F.brush({ z: 0.82, emis: 70, occ: 0 }); F.put(x, y, RB[b]); }
        }
        F.brush({ emis: 0 });
      }
    } },
    { name: 'mid', paint(ctx) {   // forested shoulders of the gorge
      const M = ctx.layers.mid, det = stack.planes[2].detail;
      const left = profile(W, (x) => 300 - 70 * (1 - smooth(0, 380, x)) - 30 * ridged(x * 0.01, 1, 41) + 200 * smooth(380, 470, x));
      massFromTop(M, left, { ramp: ROCK, body: 3, seed: 42, detail: det, round: 10, z: 0.8, x0: 0, x1: 470 });
      const right = profile(W, (x) => 330 - 60 * smooth(700, 960, x) - 24 * ridged(x * 0.012, 2, 43) + 200 * (1 - smooth(700, 780, x)));
      massFromTop(M, right, { ramp: ROCK, body: 3, seed: 44, detail: det, round: 10, z: 0.8, x0: 700, x1: W });
      // conifer crowns on both shoulders
      for (let i = 0; i < (R ? 110 : 40); i++) {
        const x = Math.round(hash2(i, 1, 45) * W);
        if (x > 470 && x < 720) continue;
        const t = x < 470 ? left[x] : right[x];
        if (t > 500) continue;
        M.brush({ z: 0.795 - hash2(i, 2, 45) * 0.01, occ: 0 });
        crownMass(M, { x, y: t - 6, rx: 10 + hash2(i, 3, 45) * 10, ry: 22 + hash2(i, 4, 45) * 16, ramp: MOSS, body: 2, clumps: 3, flat: 0.55, gaps: 0.2, seed: 46 + i });
      }
    } },
    { name: 'valley', paint(ctx) {   // the white-water river and its boulders
      const V = ctx.layers.valley, det = stack.planes[1].detail;
      const bank = profile(W, (x) => 418 + 10 * fbm(x * 0.01, 3, 51));
      massFromTop(V, profile(W, (x) => bank[x] - 22 * smooth(0, 1, Math.abs(x - 585) / 400) - 8 * fbm(x * 0.05, 1, 52)), { ramp: MOSS, body: 2, seed: 53, detail: det, round: 8, z: 0.75 });
      // the river widens toward us; glints shimmer on it (each its own phase, so the strip loops)
      V.brush({ z: 0.728, occ: 0 });
      for (let y = 404; y < H; y++) {
        const half = 34 + (y - 404) * 1.5 + 6 * fbm(y * 0.05, 0, 54), cx = 585 + 20 * Math.sin(y * 0.02);
        for (let x = Math.max(0, Math.round(cx - half)); x < Math.min(W, Math.round(cx + half)); x++) {
          const edge = Math.min(x - (cx - half), cx + half - x);
          const cell = Math.floor(x / 7), on = (hash2(cell, y, 54) + frame / FR) % 1 < 0.22 && hash2(cell, y, 55) > 0.55;
          V.put(x, y, edge < 3 ? WATER[3] : on ? WATER[(y + cell) % 3 ? 3 : 4] : WATER[y < 430 ? 2 : 1]);
        }
      }
      // boulders in the stream
      for (let i = 0; i < 14; i++) {
        const x = Math.round(hash2(i, 1, 55) * W), y = 440 + Math.round(hash2(i, 2, 55) * 90), r = 8 + hash2(i, 3, 55) * 18;
        const top = profile(W, (xx) => (Math.abs(xx - x) < r ? y - r * 0.7 * Math.sqrt(1 - Math.pow((xx - x) / r, 2)) : 999));
        massFromTop(V, top, { ramp: ROCK, body: 3, seed: 56 + i, detail: det, round: 4, z: 0.724, bottom: y + 3, x0: Math.max(0, Math.floor(x - r)), x1: Math.min(W, Math.ceil(x + r)) });
      }
      if (R) for (let i = 0; i < 120; i++) {
        const x = Math.round(hash2(i, 1, 58) * W), y = bank[x] + Math.round(hash2(i, 2, 58) * 120);
        if (y > H - 2) continue;
        const cx = 585 + 20 * Math.sin(y * 0.02), half = 34 + (y - 404) * 1.5;
        if (Math.abs(x - cx) < half + 4) continue;
        V.brush({ z: 0.722, emis: 30, occ: 0 }); V.rect(x, y, 2, 2, FLOWER[i % FLOWER.length]); V.rect(x - 1, y + 2, 1, 2, MOSS[5]);
      }
      V.brush({ emis: 0 });
      if (R) return;
      const P = new Plate(W, H);
      fogBank(P, { top: R ? 380 : 360, depth: R ? 30 : 70, seed: 57, cell: 120, tones: { deep: 1, body: 2, lit: 3, glow: 4 }, light: [0.5, 1], wisps: 0.6 });
      V.brush({ z: 0.72, occ: 0 });
      P.flush(V, [ROCK[4], ROCK[5], WATER[3], WATER[4]]);
    } },
    { name: 'midwall', paint(ctx) {   // colossal mossy pillars streaming with water
      const M = ctx.layers.midwall;
      const pillars = [[-20, 170, 0], [830, 190, 1]];
      for (const [x, w, i] of pillars) {
        const top = profile(W, (xx) => (xx >= x && xx < x + w ? -10 + 40 * fbm(xx * 0.03, i, 61) : 999));
        massFromTop(M, top, { ramp: ROCK, body: 3, seed: 62 + i, round: 16, z: 0.69, x0: Math.max(0, x), x1: Math.min(W, x + w),
          bumps: [[0.02, 14], [0.07, 4]], ledges: { every: 24, lip: 1, shade: 2, gaps: 0.5, wobble: 6 },
          pattern: patternOf('cells', { cell: 18, cracks: 0.5, seed: 63 + i }) });
        // moss beards on the ledges
        for (let k = 0; k < 40; k++) {
          const mx = x + Math.round(hash2(k, i, 64) * w), my = Math.round(hash2(i, k, 65) * 460);
          if (mx < 0 || mx >= W || !M.has(mx, my)) continue;
          const len = 4 + Math.round(hash2(k, 7, 66) * 14);
          M.brush({ z: 0.682, occ: 0 });
          for (let d = 0; d < len; d++) for (let q = 0; q < 3; q++) if (M.has(mx + q, my + d)) M.put(mx + q, my + d, MOSS[d < 2 ? 4 : 3 - (d > len * 0.6 ? 1 : 0)]);
        }
        // a stream down each pillar
        const sx = i ? x + 40 : x + w - 50;
        fallSheet(M, { x0: sx, x1: sx + 10, top: () => 60, bottom: () => H, ramp: WATER, phase: ph, z: 0.68, seed: 67 + i, period: 16, emis: 6 });
      }
    } },
    { name: 'nearwall', paint(ctx) {   // wet black rock and fern fronds
      const N = ctx.layers.nearwall;
      N.brush({ z: 0.2, occ: 0 });
      frameRock(N, { x: 60, y: H, w: 220, h: 110, from: 'bottom', n: 8, lean: 0.3, ramp: ROCK, body: 1, seed: 71 });
      frameRock(N, { x: W - 70, y: H, w: 240, h: 130, from: 'bottom', n: 8, lean: -0.3, ramp: ROCK, body: 1, seed: 72 });
      N.brush({ z: 0.198 });
      frameLeaves(N, { x: 0, y: 10, dir: [1, 0.35], reach: 200, droop: 24, clusters: 6, leaf: [16, 5], leaves: 7, ramp: MOSS, body: 1, seed: 73 });
      frameLeaves(N, { x: W, y: 30, dir: [-1, 0.5], reach: 150, droop: 20, clusters: 5, leaf: [14, 5], leaves: 7, ramp: MOSS, body: 1, seed: 74 });
      frameLeaves(N, { x: 150, y: H, dir: [0.3, -1], reach: 110, droop: -10, clusters: 4, leaf: [14, 4], leaves: 6, ramp: MOSS, body: 1, seed: 75 });
    } },
  ];

  return {
    seed: 11, stack, ramps, env, stages, hero: [470, 478], frames: FR,
    lights: [{ name: 'rift', x: 200, y: 60, color: R ? [1, 0.96, 0.85] : [0.85, 0.95, 1], intensity: R ? 1.0 : 0.7, radius: 420, soft: true }],
    manifest: {
      sun: { x: 200, y: 90 }, focus: { x: 600, y: 260 }, hero: { x: 470, y: 450 },
      drift: { clouds: 300 },
      lights: [{ name: 'sun', x: 200, y: 90, size: R ? 0.6 : 0.5, color: R ? '#fff6d8' : '#cfe8ff', alpha: R ? 0.5 : 0.35, anim: 'pulse', after: 'clouds' }],
      rays: { x: 200, y: 110, after: 'clouds' },
      emitters: R ? [
        { kind: 'spray', x: 520, y: 340, w: 180, h: 80, count: 60, after: 'far' },
        { kind: 'sparkle', x: 420, y: 420, w: 330, h: 120, count: 24, after: 'valley' },
        { kind: 'birds', x: 80, y: 90, w: 500, h: 100, count: 8, after: 'clouds' },
        { kind: 'petals', x: 0, y: 200, w: 960, h: 300, count: 16, after: 'midwall' },
      ] : [
        { kind: 'spray', x: 520, y: 340, w: 180, h: 80, count: 60, after: 'far' },
        { kind: 'rain', x: 0, y: -40, w: 960, h: 580, count: 260, after: 'midwall' },
        { kind: 'birds', x: 80, y: 120, w: 300, h: 80, count: 5, after: 'clouds' },
      ],
    },
    anims: [
      { name: 'falls', layer: 'far', box: [440, 60, 400, 380], fps: 10 },
      { name: 'river', layer: 'valley', box: [0, 400, 960, 140], fps: 8 },
      { name: 'streams', layer: 'midwall', box: [0, 40, 960, 500], fps: 10 },
    ],
  };
}
