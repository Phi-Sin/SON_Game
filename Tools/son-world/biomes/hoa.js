// @ts-check
// VÙNG HỎA — Đỉnh Hỏa Diệm. Murky, smoky dusk: a colossal volcano fills the far plane, its lava rivers and crater the
// strongest light; ash cloud overhead lit from below; a burning dead forest in the valley; two giant charred trunks
// with ember veins tower right behind the play plane; dark basalt and burnt roots frame the front.
// ?restored=1 — after Hỏa Phượng falls: a golden evening, the volcano asleep under a thin white plume, its slopes and the
// valley grown green again with flame-blossom trees, the giant trunks alive with moss and flowers, fireflies instead of ash.
import {
  rampFrom, mixRamps, litRamp, hexToLinear, keyLight, Plate, skyGradient, cloudField, puffMass, treeTrunk, frameRock,
  bladeFan, embers, fogBank, patternOf, shapeFn, shapeOp, shapeEdge, formRelief, paintSurface, bakeOcclusion, hash2, valueNoise,
  rampAt, bakeRim, areasFromEmitters, crownMass, frameLeaves,
} from '../engine/pixelcore.js';
import { vistaStack, fbm, ridged, profile, massFromTop, massShape, glowPath, wander, clamp, lerp, smooth } from './lib.js';

export default function hoa({ W, H, frame, restored }) {
  const FR = 8, ph = frame / FR, R = !!restored;
  const SKY = rampFrom(R ? [0x1c2a5c, 0x2e4a88, 0x5272b0, 0x9a9cc4, 0xe8a88a, 0xffc890, 0xfff0c8] : [0x0e080b, 0x24121a, 0x46191c, 0x76281c, 0xa83c1e, 0xd8622a, 0xf2984a], 11);
  const GREEN = rampFrom([0x0e2216, 0x1a3c1e, 0x2a5a26, 0x447a2e, 0x6a9a38, 0x9cbc4a, 0xd0dc6a], 10);
  const FLAME = [0x8a2a10, 0xd05018, 0xff8a30, 0xffc060, 0xffe8a0];
  const ASH = rampFrom([0x0a0708, 0x1c1415, 0x33262a, 0x4e3c3c, 0x6e5650, 0x947466], 12);   // basalt, charcoal, ash
  const SMOKE = rampFrom(R ? [0x4a3a52, 0x7a6478, 0xb498a4, 0xe8c8c0, 0xfff0e6] : [0x150e10, 0x2c1e20, 0x4a3430, 0x6c4a3c, 0x9a6448], 8);
  const LAVA = [0x7a1808, 0xd03a10, 0xff7a24, 0xffc050, 0xfff0b0];
  const EMB = [0xb8401a, 0xff8a2a, 0xffd070];
  const HAZE = R ? 0xc89a94 : 0x7a3426;
  const stack = vistaStack({ color: HAZE, from: 0.1, to: R ? 0.5 : 0.62 });

  const key = keyLight({ azimuth: 55, elevation: R ? 22 : 30 });
  const SUN = R ? [1.0, 0.78, 0.5] : [1.0, 0.46, 0.24], SUNI = R ? 1.2 : 0.75;
  const env = {
    ...key,
    sun: { ...key.sun, color: SUN, intensity: SUNI, wrap: 0.9 },
    ambient: R ? { near: [0.14, 0.12, 0.14], far: [0.32, 0.24, 0.24], form: 0.5 } : { near: [0.09, 0.055, 0.06], far: [0.22, 0.11, 0.08], form: 0.5 },
    gi: { sky: [0.06, 0.03, 0.02], emissiveGain: 2.2, bgGain: 0.6 },
    fog: { hue: 0.35, form: 0.6 },
    bloom: { threshold: 0.82, intensity: 1.5, halo: 0 },
    rim: { plane: true, width: 2, color: R ? [1, 0.8, 0.5] : [1, 0.5, 0.25], gain: 0.9 },
    litClamp: 0.85,
  };
  const sunMax = SUN.map((c) => c * SUNI * 1.7), lavaL = hexToLinear(0xff7a2a).map((c) => c * 2.4);
  const ramps = [SKY, ASH, SMOKE, LAVA, EMB, ...(R ? [GREEN, FLAME] : []),
    ...mixRamps(R ? [ASH.slice(1, 9), GREEN.slice(1, 8)] : [ASH.slice(1, 9)], [sunMax, lavaL], { fill: env.ambient.near, steps: 7, from: 0, to: 1 }),
    litRamp(SMOKE.slice(1, 7), lavaL, { fill: env.ambient.far, steps: 6, from: 0, to: 1 }),
    litRamp(ASH.slice(2, 8), sunMax, { fill: env.ambient.far, fog: hexToLinear(HAZE), fogAmount: 0.45, steps: 6, from: 0, to: 1 }),
  ];

  // volcano geometry (far plane px)
  const VX = 590, VTOP = 84, CR = 40;
  const volcanoTop = (x) => {
    const d = Math.abs(x - VX);
    const crater = d < CR ? -9 * Math.cos((d / CR) * Math.PI * 0.5) + 6 : 0;
    const slope = VTOP + Math.pow(Math.max(0, d - CR * 0.6), 1.16) * 0.5 + crater;
    const shoulder = 90 * smooth(240, 420, d) * (1 - smooth(420, 640, d));
    return slope - shoulder * 0.25 + (fbm(x * 0.03, 0.2, 11) - 0.5) * 10;
  };

  const stages = [
    { name: 'sky', paint(ctx) {
      const S = ctx.layers.sky;
      skyGradient(S, 0, 0, W, H, SKY.slice(0, 9), { seam: 6, warp: 9, curve: 1.25, glow: { x: VX, y: 170, r: 420, ry: 230, steps: 3 }, seed: 3 });
      const P = new Plate(W, H);
      cloudField(P, { top: 10, bottom: 150, cover: 0.55, cell: [180, 26], tones: { shade: 1, body: 2, lit: 3, rim: 4 }, light: [0.1, 1], seed: 4 });
      P.flush(S, [SMOKE[1], SMOKE[2], SMOKE[3], SMOKE[4]]);
    } },
    { name: 'clouds', paint(ctx) {   // ash banks lit from below by the eruption
      const C = ctx.layers.clouds;
      const P = new Plate(W, H);
      cloudField(P, { top: 40, bottom: 210, cover: 0.42, cell: [150, 30], tones: { shade: 1, body: 2, lit: 3, rim: 4 }, light: [0.2, 1], belly: 6, seed: 9 });
      cloudField(P, { top: 150, bottom: 260, cover: 0.3, cell: [110, 16], tones: { shade: 1, body: 2, lit: 3, rim: 4 }, light: [0, 1], seed: 12 });
      C.brush({ z: 0.92, occ: 0 });
      P.flush(C, [SMOKE[1], SMOKE[2], SMOKE[4], SMOKE[5]]);
    } },
    { name: 'far', paint(ctx) {
      const F = ctx.layers.far, det = stack.planes[3].detail;
      // a lower distant range behind, left
      const back = profile(W, (x) => 300 - 120 * ridged(x * 0.004, 0.3, 21) - 30 * fbm(x * 0.02, 1, 22));
      massFromTop(F, back, { ramp: ASH, body: 5, seed: 23, detail: det * 0.8, round: 10, z: 0.875, bumps: [[0.02, 6], [0.08, 2]] });
      // THE VOLCANO
      const vt = profile(W, volcanoTop);
      massFromTop(F, vt, { ramp: ASH, body: 4, seed: 31, detail: det, round: 18, z: 0.86,
        bumps: [[0.018, 10], [0.06, 3.5], [0.16, 1.2]], ledges: { every: 18, lip: 1, shade: 2, gaps: 0.6, wobble: 5 },
        pattern: patternOf('streaks', { cell: [5, 40], along: 'v', amount: 0.35, seed: 33 }) });
      // lava rivers down the cone (they flow: a hot pulse travels down with the frame)
      const rivers = [[[VX - 14, VTOP + 6], [VX - 90, 170], [VX - 170, 290], [VX - 300, 430], [VX - 380, 540]],
        [[VX + 16, VTOP + 8], [VX + 70, 150], [VX + 170, 260], [VX + 210, 380], [VX + 330, 540]],
        [[VX - 2, VTOP + 10], [VX + 14, 200], [VX - 40, 330], [VX - 20, 460]]];
      if (R) {   // asleep: a green skirt climbs the lower cone, groves dot it
        const belt = profile(W, (x) => Math.max(vt[x] + 4, 230 + 50 * fbm(x * 0.01, 2, 45) - 60 * smooth(200, 0, Math.abs(x - VX) - 200)));
        F.brush({ z: 0.82, occ: 0 });
        for (let x = 0; x < W; x++) for (let y = belt[x]; y < H; y++) F.put(x, y, GREEN[y - belt[x] < 3 ? 5 : 4]);
        for (let i = 0; i < 90; i++) {
          const x = Math.round(hash2(i, 1, 46) * W);
          F.brush({ z: 0.818, occ: 0 });
          crownMass(F, { x, y: belt[x] + 3 + Math.round(hash2(i, 4, 46) * 60), rx: 10 + hash2(i, 2, 46) * 12, ry: 7 + hash2(i, 3, 46) * 5, ramp: i % 5 === 0 ? FLAME : GREEN, body: i % 5 === 0 ? 2 : 3, clumps: 3, seed: 47 + i });
        }
      }
      if (!R) rivers.forEach((r, i) => {
        const pts = r.flatMap((p, k) => (k ? wander(r[k - 1][0], r[k - 1][1], p[0], p[1], 6, 9, 40 + i * 7 + k).slice(1) : [p]));
        glowPath(F, { pts, width: [3, Math.max(3, 7 - i)], colors: LAVA.slice(1), emis: [70, 120, 170, 210], seed: 50 + i, phase: ph, period: 34, wiggle: 2, z: 0.83 });
      });
      // crater mouth glow
      F.brush({ z: 0.83, emis: R ? 120 : 200 });
      for (let x = VX - CR + 6; x < VX + CR - 6; x++) {
        const y0 = Math.round(volcanoTop(x));
        for (let y = y0; y < y0 + 3; y++) F.put(x, y, LAVA[3 + (hash2(x, y, frame) > 0.6 ? 1 : 0)]);
      }
      F.brush({ emis: 0 });
      // the eruption column: billows widening as they rise, lit orange from the crater below
      const P = new Plate(W, H);
      for (let i = 0; i < (R ? 10 : 20); i++) {
        const t = i / (R ? 9 : 19), y = VTOP - 8 - t * (R ? 150 : 230) + Math.round(ph * (R ? 8 : 12)) * (1 - t);
        const x = VX + Math.sin(i * 1.7) * (R ? 4 : 10) + t * t * (R ? 220 : 140);
        const r = R ? 8 + t * 34 : 20 + t * 120;
        puffMass(P, x, y, r, r * 0.62, { under: 1, body: 2, cap: t < 0.3 ? 4 : 3 }, 70 + i, { lightX: R ? -0.6 : 0 });
      }
      F.brush({ z: 0.848, occ: 0 });
      P.flush(F, R ? [SMOKE[3], SMOKE[4], SMOKE[6], SMOKE[7]] : [SMOKE[1], SMOKE[2], SMOKE[3], SMOKE[5]]);
    } },
    { name: 'mid', paint(ctx) {   // jagged basalt ranges with glowing fissures
      const M = ctx.layers.mid, det = stack.planes[2].detail;
      const top = profile(W, (x) => 330 - 140 * ridged(x * 0.0055, 2.1, 61) * (0.6 + 0.4 * smooth(0, 300, Math.abs(x - 150))) - 25 * fbm(x * 0.03, 0, 62) + 60 * smooth(380, 560, x) * (1 - smooth(700, 820, x)));
      massFromTop(M, top, { ramp: ASH, body: 3, seed: 63, detail: det, round: 12, z: 0.8,
        bumps: [[0.03, 7], [0.1, 2]], ledges: { every: 14, lip: 1, shade: 2, gaps: 0.6, wobble: 4 },
        pattern: patternOf('cells', { cell: 14, cracks: 0.4, seed: 64 }) });
      if (R) for (let i = 0; i < 60; i++) {   // grass and shrubs back on the basalt
        const x = Math.round(hash2(i, 1, 68) * W);
        M.brush({ z: 0.79, occ: 0 });
        crownMass(M, { x, y: top[x] + 4 + Math.round(hash2(i, 2, 68) * 40), rx: 9 + hash2(i, 3, 68) * 12, ry: 6 + hash2(i, 4, 68) * 5, ramp: i % 6 === 0 ? FLAME : GREEN, body: i % 6 === 0 ? 2 : 3, clumps: 3, seed: 69 + i });
      }
      if (!R) for (let i = 0; i < 6; i++) {
        const x = 40 + i * 160 + hash2(i, 1, 65) * 80, y = top[Math.min(W - 1, Math.round(x))] + 20;
        glowPath(M, { pts: wander(x, y, x + (hash2(i, 2, 65) - 0.5) * 60, y + 60 + hash2(i, 3, 65) * 60, 5, 6, 66 + i), width: 2, colors: [LAVA[0], LAVA[1], LAVA[2]], emis: [40, 80, 120], seed: 67 + i, phase: ph, period: 22, wiggle: 1.5 });
      }
    } },
    { name: 'valley', paint(ctx) {   // the burning dead forest on rolling ash
      const V = ctx.layers.valley, det = stack.planes[1].detail;
      const ground = profile(W, (x) => 410 - 26 * fbm(x * 0.008, 3, 71) - 14 * fbm(x * 0.04, 4, 72));
      for (let i = 0; i < 26; i++) {
        const x = Math.round(12 + i * 37 + (hash2(i, 1, 73) - 0.5) * 26);
        if (x < 0 || x >= W) continue;
        const giant = i === 4 || i === 19, h = giant ? 250 + hash2(i, 2, 73) * 90 : 70 + hash2(i, 2, 73) * 120, w = giant ? 11 + hash2(i, 3, 73) * 5 : 4 + hash2(i, 3, 73) * 5;
        V.brush({ z: 0.745 + hash2(i, 9, 73) * 0.01, occ: 0 });
        treeTrunk(V, { x, y: ground[x] + 4, h, w, lean: (hash2(i, 4, 73) - 0.5) * 24, bend: (hash2(i, 5, 73) - 0.5) * 10,
          flare: w * 0.8, limbs: (giant ? 4 : 2) + Math.floor(hash2(i, 6, 73) * 4), reach: giant ? 0.42 : 0.3, ramp: ASH, body: 2, seed: 80 + i });
        if (R) {   // alive again: flame-blossom crowns and green ones
          V.brush({ z: 0.74 + hash2(i, 9, 73) * 0.01, occ: 0 });
          const top = ground[x] - h * 0.92;
          crownMass(V, { x: x + (hash2(i, 4, 73) - 0.5) * 12, y: top, rx: giant ? 70 : 22 + hash2(i, 5, 73) * 14, ry: giant ? 50 : 18 + hash2(i, 6, 73) * 10, ramp: i % 3 === 0 ? FLAME : GREEN, body: i % 3 === 0 ? 2 : 3, clumps: giant ? 6 : 4, gaps: 0.2, seed: 86 + i });
        }
        // embers smouldering in a third of them
        if (!R && hash2(i, 7, 73) < 0.25) {
          const yv = ground[x] - h * (0.2 + 0.5 * hash2(i, 8, 73));
          glowPath(V, { pts: wander(x, ground[x] - 2, x + (hash2(i, 10, 73) - 0.5) * 8, yv, 4, 1.5, 90 + i), width: 1, colors: EMB, emis: [50, 100, 150], seed: 91 + i, phase: ph, period: 14, wiggle: 0.6, z: 0.742 });
        }
      }
      massFromTop(V, ground, { ramp: R ? GREEN : ASH, body: R ? 3 : 2, seed: 74, detail: det, round: 10, z: 0.75, bumps: [[0.03, 4], [0.1, 1.4]],
        pattern: patternOf('clumps', { cell: 10, seed: 75 }) });
      // fires along the ground: flames as blade fans, their tips flicker with the frame
      if (R) for (let i = 0; i < 200; i++) {   // a meadow waving in the evening wind, flame-lilies in it
        const x = Math.round(hash2(i, 1, 79) * W), g = ground[x] + Math.round(hash2(i, 2, 79) * 120);
        if (g > H - 2) continue;
        const wave = Math.sin((x / W) * Math.PI * 4 - ph * Math.PI * 2);
        V.brush({ z: 0.73, occ: 0 });
        bladeFan(V, x, g, { n: 3 + (i % 3), len: [6, 16], width: 2, spread: 0.6, dir: -Math.PI / 2 + 0.2 * wave, droop: 0.1, ramp: GREEN, body: 3 + (i % 3), seed: 110 + i });
        if (i % 3 === 0) { V.brush({ z: 0.727, emis: 40 }); V.rect(Math.round(x + 4 * wave), g - 13 - (i % 4), 2, 2, FLAME[2 + (i % 3)]); V.brush({ emis: 0 }); }
      }
      if (!R) for (let i = 0; i < 9; i++) {
        const x = Math.round(40 + i * 105 + hash2(i, 11, 76) * 60);
        if (x >= W) continue;
        const flick = 0.75 + 0.5 * hash2(i, frame, 77);
        V.brush({ z: 0.738, emis: 150, occ: 0 });
        bladeFan(V, x, ground[x] + 2, { n: 5 + (i % 3), len: [8 * flick, 22 * flick], width: 4, spread: 1.1, droop: -0.1, ramp: [LAVA[1], LAVA[2], LAVA[3], LAVA[4]], body: 1, seed: 100 + i * 13 + frame });
        V.brush({ emis: 0 });
      }
      // smoke banks drifting through the trunks
      if (R) return;
      const P = new Plate(W, H);
      fogBank(P, { top: 330, depth: 70, seed: 78, cell: 110, tones: { deep: 1, body: 2, lit: 3, glow: 4 }, light: [0.4, 1], wisps: 0.5 });
      V.brush({ z: 0.735, occ: 0 });
      P.flush(V, [SMOKE[2], SMOKE[3], SMOKE[4], SMOKE[5]]);
    } },
    { name: 'midwall', paint(ctx) {   // giant charred trunks and basalt columns right behind the play plane
      const M = ctx.layers.midwall;
      M.brush({ z: 0.69, occ: 0 });
      const giants = [[120, 150, -30], [870, 190, 26]];
      giants.forEach(([x, w, lean], i) => {
        treeTrunk(M, { x, y: H + 40, h: H + 160, w, top: w * 0.7, lean, bend: 14 * (i ? -1 : 1), flare: w * 0.45, flareH: 140, knees: 4, limbs: 2, reach: 0.22, ramp: ASH, body: 3, furrow: 0.45, seed: 120 + i, surface: true, detail: 1 });
        if (R) {   // moss on the lit side, leafy limbs at the top, flowering vines
          for (let k = 0; k < 160; k++) {
            const mx = Math.round(x - w + hash2(k, 1, 126 + i) * w * 2), my = Math.round(hash2(k, 2, 126 + i) * H);
            if (!M.has(mx, my) || M.has(mx - 3, my)) continue;
            M.brush({ z: 0.672 }); for (let d = 0; d < 6; d++) if (M.has(mx + d, my)) M.put(mx + d, my, GREEN[3 + (d < 2 ? 2 : 0)]);
          }
          M.brush({ z: 0.67, occ: 0 });
          for (let c = 0; c < 5; c++) crownMass(M, { x: x - 110 + c * 55 + (i ? -20 : 20), y: 10 + (c % 2) * 30, rx: 50, ry: 32, ramp: c % 2 ? FLAME : GREEN, body: c % 2 ? 2 : 3, clumps: 5, gaps: 0.2, droop: 0.3, seed: 127 + c + i * 9 });
        }
        // glowing ember cracks up the bark
        if (!R) for (let k = 0; k < 6; k++) {
          const cx = x + (hash2(i, k, 121) - 0.5) * w * 0.7, cy = H - 40 - hash2(k, i, 122) * 380;
          glowPath(M, { pts: wander(cx, cy, cx + (hash2(k, 3, 123) - 0.5) * 20, cy - 30 - hash2(k, 4, 123) * 60, 5, 3, 124 + k), width: [2, 1], colors: EMB, emis: [60, 110, 160], seed: 125 + k + i * 10, phase: ph, period: 18, wiggle: 1.2, z: 0.682 });
        }
      });
      // basalt columns between them, low
      const top = profile(W, (x) => (R ? 510 : 470) - (R ? 30 : 70) * Math.pow(ridged(x * 0.01, 5, 131), 2) - 18 * fbm(x * 0.05, 1, 132));
      massFromTop(M, top, { ramp: ASH, body: 3, seed: 133, round: 6, z: 0.69, bumps: [[0.05, 5], [0.15, 1.5]],
        pattern: patternOf('boards', { cell: [9, 60], along: 'v', seed: 134 }), x0: 230, x1: 760 });
      if (R) for (let x = 230; x < 760; x++) { M.brush({ z: 0.666, occ: 0 }); for (let y = top[x]; y < top[x] + 3 + Math.round(3 * fbm(x * 0.2, 0, 135)); y++) M.put(x, y, GREEN[y - top[x] < 1 ? 6 : 4]); }
    } },
    { name: 'nearwall', paint(ctx) {   // dark framing: basalt boulders and a burnt root
      const N = ctx.layers.nearwall;
      N.brush({ z: 0.2, occ: 0 });
      frameRock(N, { x: 70, y: H, w: 230, h: 120, from: 'bottom', n: 9, lean: 0.3, ramp: ASH, body: 1, seed: 141 });
      N.brush({ z: 0.196 });
      frameRock(N, { x: 190, y: H, w: 120, h: 60, from: 'bottom', n: 6, lean: -0.2, ramp: ASH, body: 2, seed: 142 });
      frameRock(N, { x: W - 40, y: H, w: 180, h: 150, from: 'bottom', n: 8, lean: -0.35, ramp: ASH, body: 1, seed: 143 });
      N.brush({ z: 0.2 });
      // a charred branch hanging into the top-left
      frameRock(N, { x: 0, y: 70, w: 120, h: 110, from: 'left', n: 7, lean: 0.4, ramp: ASH, body: 1, seed: 144 });
      if (R) {
        N.brush({ z: 0.194 });
        frameLeaves(N, { x: 0, y: H, dir: [1, -0.6], reach: 170, droop: -8, clusters: 7, leaf: [18, 6], leaves: 7, ramp: GREEN, body: 1, seed: 146 });
        frameLeaves(N, { x: W, y: H, dir: [-1, -0.7], reach: 150, droop: -6, clusters: 6, leaf: [16, 6], leaves: 7, ramp: GREEN, body: 1, seed: 147 });
      } else embers(N, 20, 470, 260, 60, { colors: EMB, count: 18, seed: 145, emis: [60, 160], mask: (x, y) => (N.has(x, y) ? 1 : 0) });
    } },
  ];

  return {
    seed: 7, stack, ramps, env, stages, hero: [470, 478], frames: FR,
    lights: R ? [
      { name: 'crater', x: VX, y: VTOP + 24, color: [1, 0.6, 0.3], intensity: 0.7, radius: 200 },
    ] : [
      { name: 'crater', x: VX, y: VTOP + 24, color: [1, 0.42, 0.14], intensity: 1.6, radius: 460, important: true },
      { name: 'fireL', x: 260, y: 400, color: [1, 0.5, 0.18], intensity: 0.9, radius: 200, soft: true },
      { name: 'fireR', x: 700, y: 410, color: [1, 0.5, 0.18], intensity: 0.9, radius: 200, soft: true },
    ],
    manifest: R ? {
      sun: { x: 300, y: 200 }, focus: { x: 480, y: 300 }, hero: { x: 470, y: 450 },
      drift: { clouds: 700 },
      lights: [
        { name: 'sun', x: 300, y: 220, size: 0.55, color: '#ffd8a0', alpha: 0.45, anim: 'pulse', after: 'clouds' },
        { name: 'crater', x: VX, y: VTOP + 10, size: 0.16, color: '#ff9a4a', alpha: 0.35, anim: 'pulse', after: 'far' },
      ],
      rays: { x: 300, y: 200, after: 'clouds' },
      emitters: [
        { kind: 'fireflies', x: 0, y: 300, w: 960, h: 240, count: 50, after: 'valley' },
        { kind: 'petals', x: 0, y: 100, w: 960, h: 400, count: 24, after: 'midwall' },
        { kind: 'birds', x: 200, y: 60, w: 600, h: 80, count: 4, after: 'clouds' },
        { kind: 'motes', x: 0, y: 100, w: 960, h: 440, count: 30, after: 'valley' },
      ],
    } : {
      sun: { x: VX, y: VTOP }, focus: { x: 480, y: 300 }, hero: { x: 470, y: 450 },
      drift: { clouds: 420 },
      lights: [
        { name: 'crater', x: VX, y: VTOP + 10, size: 0.42, color: '#ff6a2a', alpha: 0.55, anim: 'pulse', after: 'far' },
        { name: 'fires', x: 480, y: 400, size: 0.9, color: '#ff8a2a', alpha: 0.25, anim: 'flicker', after: 'valley' },
      ],
      emitters: [
        { kind: 'embers', x: 0, y: 260, w: 960, h: 280, count: 70, after: 'midwall' },
        { kind: 'ash', x: 0, y: 0, w: 960, h: 540, count: 90, after: 'valley' },
        { kind: 'embers', x: 380, y: 60, w: 520, h: 200, count: 30, after: 'far' },
      ],
    },
    anims: R ? [
      { name: 'plume', layer: 'far', box: [540, 0, 380, 130], fps: 5 },
      { name: 'meadow', layer: 'valley', box: [0, 300, 960, 240], fps: 8 },
    ] : [
      { name: 'lava', layer: 'far', box: [180, 60, 760, 480], fps: 6 },
      { name: 'eruption', layer: 'far', box: [440, 0, 420, 140], fps: 5 },
      { name: 'fissures', layer: 'mid', box: [0, 160, 960, 300], fps: 6 },
      { name: 'fires', layer: 'valley', box: [0, 200, 960, 260], fps: 10 },
      { name: 'embers', layer: 'midwall', box: [0, 0, 960, 540] },
    ],
  };
}
