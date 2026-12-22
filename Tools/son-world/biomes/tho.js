// @ts-check
// VÙNG THỔ — Dãy Núi Vạn Động. A wall of mountains under a dust-amber sky; the greatest peak, cut in strata, fills
// the far plane, a cave mouth at its foot breathing amber light (the way to the core); a sandstorm front rolls in from
// the left; mesas and a canyon; an old mine — scaffolds, rails, a lantern — on the desert floor; colossal sandstone
// walls veined with ore and crystal tower behind the play plane.
// ?restored=1 — after Cự Rết falls: the storm is gone, a high clear blue sky, the strata glowing gold in clean sun, an oasis
// of palms and a spring-fed pool beside the mine, flowers on the dunes, the ore and crystals shining.
import {
  rampFrom, mixRamps, litRamp, hexToLinear, keyLight, Plate, skyGradient, cloudField, puffMass, frameRock, fogBank,
  patternOf, cliffFace, buildTruss, cable, hash2, shapeFn, treeTrunk, bladeFan, crownMass,
} from '../engine/pixelcore.js';
import { vistaStack, fbm, ridged, profile, massFromTop, massShape, glowPath, wander, clamp, smooth } from './lib.js';

export default function tho({ W, H, frame, restored }) {
  const FR = 8, ph = frame / FR, R = !!restored;
  const SKY = rampFrom(R ? [0x1c3c84, 0x2c5eb0, 0x4a84d0, 0x78ace4, 0xb2d4f0, 0xf0e8d0, 0xfff8e8] : [0x2a1a14, 0x4a2e1e, 0x6e4628, 0x946434, 0xbc8a48, 0xdcb470, 0xf2dca4], 11);
  const GREEN = rampFrom([0x10260e, 0x1c4216, 0x2e621e, 0x488428, 0x6ea634, 0xa2c84c], 9);
  const WATER = [0x145a72, 0x2286a0, 0x48b4c4, 0x8ae0e0, 0xe0fff8];
  const BLOOM = [0xff7aa0, 0xffd860, 0xffffff, 0xd09aff];
  const STONE = rampFrom([0x140c0a, 0x281a14, 0x3e2a1e, 0x56402a, 0x705636, 0x8c7046, 0xaa8c5a, 0xc8ac78], 13);
  const SAND = rampFrom([0x4a3420, 0x6e5030, 0x947040, 0xb89458, 0xd8b878, 0xecd49c], 9);
  const ORE = [0x1c4a6a, 0x2e86b0, 0x6ad0f0, 0xd0f8ff];        // blue crystal
  const AMB = [0x7a3a10, 0xd07a20, 0xffc050, 0xfff0b0];         // amber light / gold ore
  const WOOD = rampFrom([0x1a100a, 0x2e1e12, 0x4a321c, 0x6a4a2a], 6);
  const HAZE = R ? 0xd4bc98 : 0xa07a4e;
  const stack = vistaStack({ color: HAZE, from: 0.12, to: R ? 0.5 : 0.68 });

  const key = keyLight({ azimuth: 35, elevation: 28 });
  const SUN = R ? [1.0, 0.92, 0.75] : [1.0, 0.82, 0.55], SUNI = R ? 1.3 : 1.0;
  const env = {
    ...key,
    sun: { ...key.sun, color: SUN, intensity: SUNI, wrap: 0.6 },
    ambient: R ? { near: [0.15, 0.12, 0.09], far: [0.34, 0.27, 0.2], form: 0.5 } : { near: [0.1, 0.07, 0.05], far: [0.26, 0.19, 0.12], form: 0.5 },
    gi: { sky: [0.1, 0.07, 0.04], emissiveGain: 1.8, bgGain: 0.6 },
    fog: { hue: 0.3, form: 0.6 },
    bloom: { threshold: 0.86, intensity: 1.1, halo: 0 },
    rim: { plane: true, width: 2, color: [1, 0.85, 0.6], gain: 0.8 },
    litClamp: 0.88,
  };
  const sunMax = SUN.map((c) => c * SUNI * 1.7), ambL = hexToLinear(0xffb040).map((c) => c * 2);
  const ramps = [SKY, STONE, SAND, ORE, AMB, WOOD, ...(R ? [GREEN, WATER, BLOOM] : []),
    ...mixRamps(R ? [STONE.slice(1, 10), GREEN.slice(1, 7)] : [STONE.slice(1, 10)], [sunMax, ambL], { fill: env.ambient.near, steps: 7, from: 0, to: 1 }),
    litRamp(STONE.slice(2, 9), sunMax, { fill: env.ambient.far, fog: hexToLinear(HAZE), fogAmount: 0.5, steps: 6, from: 0, to: 1 }),
  ];

  const PX = 600, CAVE = [612, 392];
  const peak = (x) => {
    const d = Math.abs(x - PX);
    return 26 + d * 0.95 + 60 * ridged(x * 0.008, 0.4, 11) - 30 * fbm(x * 0.04, 0.2, 12) + 40 * smooth(160, 260, d) * (1 - smooth(260, 420, d));
  };

  const stages = [
    { name: 'sky', paint(ctx) {
      const S = ctx.layers.sky;
      skyGradient(S, 0, 0, W, H, SKY.slice(1, 10), { seam: 6, warp: 9, curve: 0.75, glow: { x: 250, y: 150, r: 360, ry: 220, steps: 3 }, seed: 3 });
      // a pale sun drowned in dust
      S.brush({ emis: 60 });
      for (let y = 120; y < 180; y++) for (let x = 220; x < 280; x++) { const d = Math.hypot(x - 250, y - 150); if (d < 22) S.put(x, y, d < 17 ? SKY[10] : SKY[9]); }
      S.brush({ emis: 0 });
    } },
    { name: 'clouds', paint(ctx) {   // the storm front: a rolling wall of dust on the left
      const C = ctx.layers.clouds;
      const P = new Plate(W, H);
      if (!R) for (let i = 0; i < 16; i++) {
        const t = i / 15, x = -40 + t * 380, y = 380 - Math.sin(t * Math.PI) * 170 - hash2(i, 1, 21) * 60;
        puffMass(P, x, y, 70 + hash2(i, 2, 21) * 60, 50 + hash2(i, 3, 21) * 30, { under: 1, body: 2, cap: 3 }, 22 + i, { lightX: 0.6 });
      }
      cloudField(P, { top: 30, bottom: R ? 190 : 140, cover: R ? 0.25 : 0.3, cell: [200, R ? 26 : 14], tones: { shade: 1, body: 2, lit: 3, rim: 4 }, light: [0.4, 1], seed: 23 });
      C.brush({ z: 0.92, occ: 0 });
      P.flush(C, R ? [SKY[5], SKY[7], SKY[9], SKY[10]] : [SAND[1], SAND[2], SAND[3], SAND[4]]);
    } },
    { name: 'far', paint(ctx) {   // THE GREAT PEAK in strata, a range on each side, the cave mouth
      const F = ctx.layers.far, det = stack.planes[3].detail;
      const range = profile(W, (x) => 200 - 110 * ridged(x * 0.005, 1.4, 31) - 20 * fbm(x * 0.03, 0, 32));
      massFromTop(F, range, { ramp: STONE, body: 4, seed: 33, detail: det * 0.7, round: 10, z: 0.875, bumps: [[0.02, 8], [0.07, 3]] });
      const top = profile(W, peak);
      F.brush({ z: 0.86, occ: 0 });
      for (let x = 0; x < W; x++) for (let y = Math.max(0, top[x]); y < 440; y++) F.put(x, y, STONE[5]);
      cliffFace(F, 0, 0, W, 440, { ramp: STONE, body: 5, size: [12, 20], tilt: 0.85, ledge: 22, flank: 10, lightX: -1, zMin: 0.855, zMax: 0.865, seed: 34 });
      // strata: darker bands following the slope
      F.brush({ z: 0.858 });
      for (let x = 0; x < W; x++) for (let y = Math.max(0, top[x]); y < 440; y++) {
        const band = (y + 18 * fbm(x * 0.01, 0, 35) + (x - PX) * 0.12) % 34;
        if (band < 3 && hash2(x >> 3, y >> 2, 36) > 0.25) F.put(x, y, STONE[3]);
      }
      // the cave mouth breathing amber light
      const [cx, cy] = CAVE;
      const mouth = shapeFn(cx - 46, cy - 70, 92, 80, (x, y) => (((x - cx) / 40) ** 2 + ((y - cy) / 64) ** 2 < 1 && y < cy + 8 ? 1 : 0));
      massShape(F, mouth, { ramp: STONE, body: 0, seed: 37, round: 6, z: 0.832, bumps: [[0.1, 1]] });
      const pulse = 0.5 + 0.5 * Math.cos(ph * Math.PI * 2);
      F.brush({ z: 0.828, emis: 120, occ: 0 });
      for (let y = cy - 30; y < cy + 8; y++) for (let x = cx - 22; x < cx + 22; x++) {
        const d = Math.hypot((x - cx) / 20, (y - cy - 6) / 34);
        if (d < 1) F.put(x, y, AMB[d < 0.3 ? 3 : d < 0.55 + 0.2 * pulse ? 2 : 1]);
      }
      F.brush({ emis: 0 });
    } },
    { name: 'mid', paint(ctx) {   // mesas and buttes with lit strata faces
      const M = ctx.layers.mid, det = stack.planes[2].detail;
      const top = profile(W, (x) => {
        const m1 = Math.abs(x - 140) < 120 ? 250 + 6 * fbm(x * 0.1, 0, 41) : 999;
        const m2 = Math.abs(x - 880) < 110 ? 230 + 6 * fbm(x * 0.1, 1, 41) : 999;
        return Math.min(m1, m2, 380 + 16 * fbm(x * 0.02, 2, 42));
      });
      M.brush({ z: 0.8, occ: 0 });
      for (let x = 0; x < W; x++) for (let y = top[x]; y < 460; y++) M.put(x, y, STONE[4]);
      cliffFace(M, 0, 200, W, 260, { ramp: STONE, body: 4, size: [10, 16], tilt: 0.85, ledge: 16, flank: 8, lightX: -1, zMin: 0.795, zMax: 0.805, seed: 43 });
    } },
    { name: 'valley', paint(ctx) {   // desert floor, dunes, the old mine
      const V = ctx.layers.valley, det = stack.planes[1].detail;
      const ground = profile(W, (x) => 420 + 18 * Math.sin(x * 0.012 + 1) + 8 * fbm(x * 0.03, 0, 51));
      massFromTop(V, ground, { ramp: SAND, body: 3, seed: 52, detail: det, round: 14, z: 0.75, bumps: [[0.012, 10], [0.05, 2]],
        pattern: patternOf('streaks', { cell: [30, 3], along: 'u', amount: 0.3, seed: 53 }) });
      // mine scaffold: two lattice towers and a rope between, a lantern swinging on it
      V.brush({ z: 0.745, occ: 0 });
      buildTruss(V, 330, ground[330], 336, ground[330] - 120, 18, { ramp: WOOD, body: 2, w1: 12, bay: 18, pattern: 'x' });
      buildTruss(V, 470, ground[470], 472, ground[470] - 86, 14, { ramp: WOOD, body: 2, w1: 10, bay: 16, pattern: 'x' });
      cable(V, 336, ground[330] - 118, 472, ground[470] - 84, { sag: 18, color: WOOD[1] });
      const sw = Math.round(Math.sin(ph * Math.PI * 2) * 2), lx = 404 + sw, ly = ground[404] - 92;
      V.brush({ z: 0.743, emis: 0 });
      for (let y = ly - 6; y < ly; y++) V.put(lx, y, WOOD[1]);
      V.brush({ emis: 150 });
      V.rect(lx - 2, ly, 5, 6, AMB[2]); V.rect(lx - 1, ly + 1, 3, 4, AMB[3]);
      V.brush({ emis: 0 });
      // rails running into a tunnel cut in a dune
      for (let x = 500; x < 760; x++) { const y = ground[x] - 1; V.put(x, y, WOOD[2]); if (x % 7 === 0) V.rect(x, y - 1, 2, 3, WOOD[1]); }
      if (R) {   // the oasis: a spring-fed pool, palms, reeds, flowers on the dunes
        const OX = 690, OY = 470;
        V.brush({ z: 0.73, occ: 0 });
        for (let y = OY - 16; y < OY + 16; y++) for (let x = OX - 120; x < OX + 120; x++) {
          const e = ((x - OX) / 120) ** 2 + ((y - OY) / 16) ** 2; if (e > 1) continue;
          const cell = Math.floor(x / 6), on = (hash2(cell, y, 56) + ph) % 1 < 0.18 && hash2(cell, y, 57) > 0.55;
          V.put(x, y, e > 0.82 ? WATER[3] : on ? WATER[4] : WATER[y < OY - 6 ? 2 : 1]);
        }
        for (let i = 0; i < 5; i++) {
          const x = OX - 150 + i * 70 + Math.round(hash2(i, 1, 58) * 20), g = OY - 8 + Math.round(hash2(i, 2, 58) * 10);
          V.brush({ z: 0.728, occ: 0 });
          const r = treeTrunk(V, { x, y: g, h: 60 + hash2(i, 3, 58) * 40, w: 4, lean: (hash2(i, 4, 58) - 0.5) * 30, bend: 6, limbs: 0, ramp: WOOD, body: 3, seed: 59 + i });
          const wave = Math.sin(ph * Math.PI * 2 + i);
          V.brush({ z: 0.726 });
          bladeFan(V, r.top[0], r.top[1], { n: 8, len: [24, 36], width: 5, spread: 2.6, dir: -Math.PI / 2 + 0.08 * wave, droop: 0.7, ramp: GREEN, body: 3, seed: 64 + i });
        }
        for (let i = 0; i < 70; i++) {
          const x = Math.round(hash2(i, 1, 69) * W), g = ground[x] + Math.round(hash2(i, 2, 69) * 100);
          if (g > H - 2) continue;
          V.brush({ z: 0.727, occ: 0 });
          if (Math.abs(x - OX) < 170) bladeFan(V, x, g, { n: 4, len: [6, 14], width: 2, spread: 0.6, ramp: GREEN, body: 3, seed: 70 + i });
          else if (i % 2 === 0) { V.brush({ z: 0.727, emis: 30 }); V.rect(x, g - 3, 3, 2, BLOOM[i % BLOOM.length]); V.rect(x + 1, g - 1, 1, 2, GREEN[3]); }
        }
        V.brush({ emis: 0 });
        return;
      }
      const P = new Plate(W, H);
      fogBank(P, { top: 440, depth: 30, seed: 54, cell: 120, tones: { deep: 1, body: 2, lit: 3, glow: 4 }, light: [0.6, 1], wisps: 0.7 });
      V.brush({ z: 0.738, occ: 0 });
      P.flush(V, [SAND[2], SAND[3], SAND[4], SAND[5]]);
    } },
    { name: 'midwall', paint(ctx) {   // sandstone giants veined with ore, crystals jutting from them
      const M = ctx.layers.midwall;
      for (const [x0, x1, i] of [[0, 210, 0], [760, W, 1]]) {
        const top = profile(W, (x) => (x >= x0 && x < x1 ? -20 + 50 * fbm(x * 0.02, i, 61) + (i ? (x1 - x) : (x - x0)) * 0 : 999));
        M.brush({ z: 0.69, occ: 0 });
        for (let x = x0; x < x1; x++) {
          const edge = i ? x - x0 : x1 - x;           // the inner edge undercut by wind
          for (let y = Math.max(0, top[x]); y < H; y++) {
            const bite = 26 * Math.sin(y * 0.018 + i) * Math.sin(y * 0.05) + 20 * fbm(y * 0.03, i, 62);
            if (edge > bite) M.put(x, y, STONE[4]);
          }
        }
        cliffFace(M, x0, 0, x1 - x0, H, { ramp: STONE, body: 4, size: [12, 20], tilt: 0.9, ledge: 24, flank: 10, lightX: -1, zMin: 0.685, zMax: 0.695, seed: 63 + i });
        // ore veins: blue crystal on the left wall, gold on the right
        const C = i ? AMB : ORE;
        for (let k = 0; k < 5; k++) {
          const vx = x0 + 30 + hash2(k, i, 64) * (x1 - x0 - 60), vy = 80 + hash2(i, k, 64) * 380;
          glowPath(M, { pts: wander(vx, vy, vx + (hash2(k, 2, 64) - 0.5) * 70, vy + 40 + hash2(k, 3, 64) * 60, 5, 6, 65 + k), width: [2, 1], colors: C, emis: [30, 70, 110, 150], seed: 66 + k + i * 9, phase: ph, period: 26, wiggle: 1.4, z: 0.682 });
        }
        // crystal clusters
        for (let k = 0; k < 4; k++) {
          const cx = i ? x0 + 6 + hash2(k, 5, 67) * 30 : x1 - 6 - hash2(k, 5, 67) * 30, cy = 200 + hash2(k, 6, 67) * 300;
          M.brush({ z: 0.68, emis: R ? 90 : 40, occ: 0 });
          for (let s = 0; s < 4; s++) {
            const ang = (i ? -1 : 1) * (0.3 + s * 0.35) - Math.PI / 2 * 0, len = 10 + hash2(k, s, 68) * 18;
            const dx = Math.cos(ang) * (i ? -1 : 1), dy = -Math.sin(0.5 + s * 0.4);
            for (let t = 0; t < len; t++) { const w = Math.max(1, Math.round(3 * (1 - t / len))); for (let q = 0; q < w; q++) M.put(Math.round(cx + dx * t) + q, Math.round(cy + dy * t), C[q === 0 ? 2 : 1]); }
          }
          M.brush({ emis: 0 });
        }
      }
    } },
    { name: 'nearwall', paint(ctx) {
      const N = ctx.layers.nearwall;
      N.brush({ z: 0.2, occ: 0 });
      frameRock(N, { x: 40, y: H, w: 200, h: 130, from: 'bottom', n: 9, lean: 0.3, ramp: STONE, body: 1, seed: 71 });
      frameRock(N, { x: W - 60, y: H, w: 220, h: 110, from: 'bottom', n: 8, lean: -0.3, ramp: STONE, body: 1, seed: 72 });
      frameRock(N, { x: W, y: 0, w: 260, h: 120, from: 'right', n: 8, lean: 0.4, ramp: STONE, body: 1, seed: 73 });
    } },
  ];

  return {
    seed: 31, stack, ramps, env, stages, hero: [470, 478], frames: FR,
    lights: [
      { name: 'cave', x: CAVE[0], y: CAVE[1] - 10, color: [1, 0.6, 0.2], intensity: 1.2, radius: 200, important: true },
      { name: 'lantern', x: 404, y: 340, color: [1, 0.7, 0.3], intensity: 0.9, radius: 90 },
    ],
    manifest: {
      sun: { x: 250, y: 150 }, focus: { x: PX, y: 300 }, hero: { x: 470, y: 450 },
      drift: { clouds: 160 },
      lights: [
        { name: 'sun', x: 250, y: 150, size: R ? 0.6 : 0.35, color: R ? '#fff6d8' : '#ffe0a0', alpha: R ? 0.5 : 0.4, anim: 'pulse', after: 'sky' },
        { name: 'cave', x: CAVE[0], y: CAVE[1] - 10, size: 0.22, color: '#ffb040', alpha: 0.5, anim: 'pulse', after: 'far' },
        { name: 'lantern', x: 404, y: 344, size: 0.08, color: '#ffc060', alpha: 0.5, anim: 'flicker', after: 'valley' },
      ],
      emitters: R ? [
        { kind: 'birds', x: 150, y: 60, w: 600, h: 90, count: 6, after: 'clouds' },
        { kind: 'sparkle', x: 0, y: 80, w: 220, h: 440, count: 14, after: 'midwall' },
        { kind: 'sparkle', x: 760, y: 80, w: 200, h: 440, count: 14, after: 'midwall' },
        { kind: 'sparkle', x: 570, y: 440, w: 240, h: 60, count: 12, after: 'valley' },
        { kind: 'motes', x: 0, y: 100, w: 960, h: 440, count: 30, after: 'valley' },
      ] : [
        { kind: 'sand', x: -100, y: 120, w: 1100, h: 420, count: 160, after: 'midwall' },
        { kind: 'dust', x: 0, y: 0, w: 960, h: 540, count: 50, after: 'valley' },
      ],
    },
    anims: [
      { name: 'cave', layer: 'far', box: [560, 300, 110, 110], fps: 4 },
      { name: 'lantern', layer: 'valley', box: R ? [380, 300, 460, 240] : [380, 300, 50, 60], fps: 6 },
      { name: 'ore', layer: 'midwall', box: [0, 0, 960, 540], fps: 6 },
    ],
  };
}
