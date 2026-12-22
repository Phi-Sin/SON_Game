// @ts-check
// VÙNG KIM — Phế Đô Giả Kim. The dead city of the alchemists under a copper-green smog: the Great Athanor, a citadel of
// iron hundreds of px tall with a cracked dome, holds the Kim core — a cold white-teal star pulsing at its crown;
// chimneys and broken towers around it; a field of rust in the valley, a colossal gear half buried and still turning,
// swords of a lost army standing in the ground, steam leaking from pipes; riveted girders, chains and a glowing
// transmutation circle right behind the play plane.
// ?restored=1 — after the Goblin falls: the smog lifts to a clean bright sky, brass and steel gleam, the core shines,
// green takes the rust field back — grass and flowers among the swords, ivy up the girders — white steam, birds.
import {
  rampFrom, mixRamps, litRamp, hexToLinear, keyLight, Plate, skyGradient, cloudField, puffMass, frameRock, fogBank,
  patternOf, buildTruss, cable, hash2, shapeFn, bladeFan, crownMass, frameLeaves, strand,
} from '../engine/pixelcore.js';
import { vistaStack, fbm, ridged, profile, massFromTop, massShape, glowPath, wander, clamp, smooth } from './lib.js';

/** a toothed wheel turned by `angle` (teeth: one tooth pitch = 2π/teeth, so FR phases of pitch/FR loop) */
function gear(L, cx, cy, r, teeth, angle, o) {
  const tooth = o.tooth ?? Math.max(3, r * 0.12), hole = o.hole ?? r * 0.22, R = r + tooth;
  const shape = shapeFn(Math.floor(cx - R - 1), Math.floor(cy - R - 1), Math.ceil(R * 2 + 3), Math.ceil(R * 2 + 3), (x, y) => {
    const dx = x - cx, dy = y - cy, d = Math.hypot(dx, dy);
    if (d < hole) return 0;
    const a = Math.atan2(dy, dx) - angle, f = ((a / (Math.PI * 2)) * teeth % 1 + 1) % 1;
    const rr = f < 0.5 ? R : r;
    if (d > rr) return 0;
    // spokes: six windows between hub and rim
    if (o.spokes && d > hole + 6 && d < r * 0.74) { const s = ((Math.atan2(dy, dx) - angle) / (Math.PI * 2) * 6 % 1 + 1) % 1; if (s > 0.2 && s < 0.8) return 0; }
    return 1;
  });
  massShape(L, shape, { ramp: o.ramp, body: o.body ?? 3, seed: o.seed, round: Math.max(3, r * 0.12), z: o.z, bumps: [[0.08, 1.5]],
    pattern: patternOf('grain', { cell: [6, 2], small: 0.1, seed: o.seed + 1 }), wear: 0.5 });
  return shape;
}

export default function kim({ W, H, frame, restored }) {
  const FR = 8, ph = frame / FR, RES = !!restored;
  const SKY = rampFrom(RES ? [0x1e3a70, 0x2e5a98, 0x4c80bc, 0x80acd8, 0xbcd6ea, 0xf2e6c4, 0xfff8e4] : [0x0c1210, 0x16221e, 0x24342c, 0x3a4c3a, 0x5a6a48, 0x8a8a58, 0xc0b078], 11);
  const IRON = rampFrom(RES ? [0x14120e, 0x2a261e, 0x423a2c, 0x5e523c, 0x7e6e50, 0xa08c68, 0xc8b48a, 0xf0e2b8] : [0x0a0c0e, 0x161a1e, 0x24292e, 0x363c40, 0x4c5254, 0x666c6a, 0x868a82, 0xaaa898], 13);
  const GREEN = rampFrom([0x10260e, 0x1a4018, 0x2a5e22, 0x427e2c, 0x66a038, 0x9cc44c, 0xd4e46a], 10);
  const BLOOM = [0xff7aa0, 0xffd860, 0xffffff, 0x9ad8ff, 0xd09aff];
  const RUST = rampFrom([0x1e0e08, 0x3a1a0e, 0x5e2c14, 0x84441c, 0xa86428, 0xc88a40], 10);
  const COPPER = rampFrom([0x10261e, 0x1e4636, 0x2e6a50, 0x4a9070, 0x7ab896], 8);   // verdigris
  const CORE = [0x2a7a8a, 0x5ad0e0, 0xb0fcff, 0xffffff];
  const SIGIL = [0x6a3a8a, 0xb06ae0, 0xe8c0ff];
  const SMOG = rampFrom(RES ? [0x7088a8, 0x98b0c8, 0xc8d8e6, 0xeef4f8, 0xffffff] : [0x141c18, 0x26302a, 0x3c463a, 0x5a604a, 0x7e7c5c], 8);
  const HAZE = RES ? 0x9cb4c8 : 0x4a5a46;
  const stack = vistaStack({ color: HAZE, from: 0.12, to: RES ? 0.36 : 0.66 });

  const key = keyLight({ azimuth: RES ? 50 : 140, elevation: RES ? 30 : 34 });
  const SUN = [1.0, 0.86, 0.6], SUNI = RES ? 1.3 : 0.8;
  const env = {
    ...key,
    sun: { ...key.sun, color: SUN, intensity: SUNI, wrap: 0.6 },
    ambient: RES ? { near: [0.13, 0.14, 0.15], far: [0.3, 0.33, 0.36], form: 0.5 } : { near: [0.07, 0.08, 0.08], far: [0.18, 0.2, 0.16], form: 0.5 },
    gi: { sky: [0.06, 0.07, 0.05], emissiveGain: 1.8, bgGain: 0.6 },
    fog: { hue: 0.3, form: 0.6 },
    bloom: { threshold: 0.84, intensity: 1.3, halo: 0 },
    rim: { plane: true, width: 2, color: [0.8, 1, 0.95], gain: 0.7 },
    litClamp: 0.88,
  };
  const sunMax = SUN.map((c) => c * SUNI * 1.7), coreL = hexToLinear(0x8af0ff).map((c) => c * 2);
  const ramps = [SKY, IRON, RUST, COPPER, CORE, SIGIL, SMOG, ...(RES ? [GREEN, BLOOM] : []),
    ...mixRamps(RES ? [IRON.slice(1, 9), RUST.slice(1, 6), GREEN.slice(1, 7)] : [IRON.slice(1, 9), RUST.slice(1, 6)], [sunMax, coreL], { fill: env.ambient.near, steps: 7, from: 0, to: 1 }),
    litRamp(IRON.slice(2, 8), sunMax, { fill: env.ambient.far, fog: hexToLinear(HAZE), fogAmount: 0.5, steps: 6, from: 0, to: 1 }),
  ];

  const AX = 560;
  const stages = [
    { name: 'sky', paint(ctx) {
      const S = ctx.layers.sky;
      skyGradient(S, 0, 0, W, H, SKY.slice(1, 10), { seam: 6, warp: 9, curve: 0.8, glow: { x: 820, y: 230, r: 360, ry: 200, steps: 3 }, seed: 3 });
      const P = new Plate(W, H);
      cloudField(P, { top: 0, bottom: 140, cover: RES ? 0.25 : 0.5, cell: [220, 22], tones: { shade: 1, body: 2, lit: 3, rim: 4 }, light: [0.5, 1], seed: 4 });
      P.flush(S, [SMOG[1], SMOG[2], SMOG[3], SMOG[4]]);
    } },
    { name: 'clouds', paint(ctx) {   // smog bands
      const C = ctx.layers.clouds;
      const P = new Plate(W, H);
      cloudField(P, { top: 120, bottom: 300, cover: 0.38, cell: [240, 16], tones: { shade: 1, body: 2, lit: 3, rim: 4 }, light: [0.5, 1], seed: 9 });
      C.brush({ z: 0.92, occ: 0 });
      P.flush(C, [SMOG[1], SMOG[2], SMOG[3], SMOG[4]]);
    } },
    { name: 'far', paint(ctx) {   // THE GREAT ATHANOR and its chimneys
      const F = ctx.layers.far, det = stack.planes[3].detail;
      // the citadel: a stepped tower widening to a fortress base, a cracked dome, a spire with the core
      const body = (x) => {
        const d = Math.abs(x - AX);
        const tiers = d < 34 ? 110 : d < 70 ? 150 : d < 120 ? 200 : d < 190 ? 260 : d < 300 ? 320 : 999;
        const dome = d < 70 ? 110 - Math.sqrt(Math.max(0, 70 * 70 - d * d)) * 0.55 : 999;
        return Math.min(tiers, dome);
      };
      const top = profile(W, (x) => body(x) + (hash2(x >> 3, 1, 31) > 0.86 ? 6 : 0));
      massFromTop(F, top, { ramp: IRON, body: 4, seed: 32, detail: det, round: 4, z: 0.86, bottom: 460, bumps: [[0.05, 2]],
        ledges: { every: 20, lip: 1, shade: 2, gaps: 0.3, wobble: 1 }, pattern: patternOf('panels', { cell: [22, 30], seed: 33 }) });
      // the dome's crack: a jagged black split
      F.brush({ z: 0.855, occ: 0 });
      let cx = AX + 18;
      for (let y = 46; y < 120; y++) { cx += Math.round((hash2(y, 1, 34) - 0.5) * 3); F.rect(cx, y, 2 + (y % 5 === 0 ? 1 : 0), 1, IRON[0]); }
      // the spire and the core star
      F.brush({ z: 0.854 });
      for (let y = 40; y < 64; y++) { const w = 2 + Math.round((y - 40) / 8); F.rect(AX - w, y, w * 2, 1, IRON[5]); }
      const pulse = 0.5 + 0.5 * Math.cos(ph * Math.PI * 2);
      F.brush({ z: 0.85, emis: 200, occ: 0 });
      for (let y = 10; y < 44; y++) for (let x = AX - 16; x < AX + 16; x++) {
        const dx = Math.abs(x - AX), dy = Math.abs(y - 27), d = Math.hypot(dx, dy);
        const star = (dx < 2 && dy < 15 * (0.7 + 0.3 * pulse)) || (dy < 2 && dx < 12 * (0.7 + 0.3 * pulse)) || d < 5 + pulse * 1.5;
        if (star) F.put(x, y, CORE[d < 3 ? 3 : d < 6 ? 2 : 1]);
      }
      // glowing windows in the citadel, a few
      for (let k = 0; k < 14; k++) {
        const wx = AX - 180 + Math.round(hash2(k, 1, 35) * 360), wy = Math.max(top[wx] + 10, 150 + Math.round(hash2(k, 2, 35) * 250));
        F.brush({ z: 0.83, emis: 90 }); F.rect(wx, wy, 2, 4, CORE[1]);
      }
      F.brush({ emis: 0 });
      // chimneys: tall stacks to the sides
      for (const [x, h, w] of [[250, 330, 22], [310, 250, 14], [820, 360, 26], [890, 280, 16]]) {
        const t = profile(W, (xx) => (Math.abs(xx - x) < w / 2 ? 460 - h + (Math.abs(xx - x) > w / 2 - 3 ? -4 : 0) : 999));
        massFromTop(F, t, { ramp: IRON, body: 3, seed: 36 + x, detail: det, round: 3, z: 0.865, bottom: 470, x0: Math.max(0, x - w), x1: Math.min(W, x + w),
          pattern: patternOf('courses', { cell: [8, 4], seed: 37 }) });
      }
      // smoke from the chimneys (moves with the phase)
      const P = new Plate(W, H);
      for (const [x, h] of [[250, 330], [820, 360]]) for (let i = 0; i < 6; i++) {
        const t = i / 5;
        puffMass(P, x + t * t * 70 + Math.round(ph * 10 * t), 460 - h - 10 - t * 90 - Math.round(ph * 8), 10 + t * 30, 7 + t * 16, { under: 1, body: 2, cap: 3 }, 38 + i + x, { lightX: 0.6 });
      }
      F.brush({ z: 0.866, occ: 0 });
      P.flush(F, [SMOG[1], SMOG[2], SMOG[3], SMOG[4]]);
    } },
    { name: 'mid', paint(ctx) {   // the broken skyline of the city
      const M = ctx.layers.mid, det = stack.planes[2].detail;
      const top = profile(W, (x) => {
        const b = Math.floor(x / 34), h = 60 + hash2(b, 1, 41) * 120, broken = hash2(b, 2, 41) > 0.6 ? (x % 34) * (hash2(b, 3, 41) - 0.5) * 2 : 0;
        const gap = Math.abs(x - AX) < 150 ? 120 : 0;
        return 400 - h + broken + gap;
      });
      massFromTop(M, top, { ramp: IRON, body: 3, seed: 42, detail: det, round: 3, z: 0.8, bottom: 480, bumps: [[0.06, 2]],
        pattern: patternOf('panels', { cell: [12, 14], seed: 43 }), ledges: { every: 14, lip: 1, shade: 2, gaps: 0.5, wobble: 1 } });
      if (RES) for (let i = 0; i < 70; i++) {   // rooftop gardens
        const x = Math.round(hash2(i, 1, 46) * W);
        if (Math.abs(x - AX) < 150) continue;
        M.brush({ z: 0.79, occ: 0 });
        crownMass(M, { x, y: top[x] + 2, rx: 8 + hash2(i, 2, 46) * 10, ry: 5 + hash2(i, 3, 46) * 4, ramp: i % 5 === 0 ? BLOOM : GREEN, body: i % 5 === 0 ? 0 : 3, clumps: 3, droop: 0.5, seed: 47 + i });
      }
      // arches and the head of a fallen colossus-robot
      M.brush({ z: 0.795, occ: 0 });
      const head = shapeFn(700, 330, 120, 90, (x, y) => { const dx = (x - 760) / 56, dy = (y - 380) / 46; return dx * dx + dy * dy < 1 && !(Math.hypot(x - 745, y - 372) < 9) ? 1 : 0; });
      massShape(M, head, { ramp: IRON, body: 4, seed: 44, round: 12, z: 0.795, bumps: [[0.05, 3]], pattern: patternOf('panels', { cell: [16, 10], seed: 45 }) });
      M.brush({ z: 0.792, emis: 70 }); M.rect(742, 369, 6, 5, CORE[0]); M.brush({ emis: 0 });   // its dim eye
    } },
    { name: 'valley', paint(ctx) {   // the field of rust: the turning gear, swords, pipes
      const V = ctx.layers.valley, det = stack.planes[1].detail;
      const ground = profile(W, (x) => 430 + 10 * fbm(x * 0.02, 1, 51) + 6 * Math.sin(x * 0.05));
      massFromTop(V, ground, { ramp: RES ? GREEN : RUST, body: RES ? 3 : 2, seed: 52, detail: det, round: 8, z: 0.75, pattern: patternOf('clumps', { cell: 7, seed: 53 }) });
      // THE GEAR: 150 px across, half sunk, still turning
      gear(V, 230, ground[230] - 10, 78, 16, (ph * Math.PI * 2) / 16, { ramp: IRON, body: 4, seed: 54, z: 0.748, spokes: true });
      // swords and spears of a lost army
      for (let i = 0; i < 22; i++) {
        const x = 380 + Math.round(hash2(i, 1, 55) * 560), g = ground[Math.min(W - 1, x)];
        const h = 18 + Math.round(hash2(i, 2, 55) * 22), lean = (hash2(i, 3, 55) - 0.5) * 0.5;
        V.brush({ z: 0.746, occ: 0 });
        for (let t = 0; t < h; t++) { const xx = Math.round(x + lean * t); V.put(xx, g - t, IRON[t > h - 3 ? 6 : 4]); V.put(xx + 1, g - t, IRON[3]); }
        V.rect(Math.round(x + lean * (h * 0.3)) - 3, g - Math.round(h * 0.3), 8, 2, RUST[3]);   // the guard
      }
      if (RES) for (let i = 0; i < 230; i++) {
        const x = Math.round(hash2(i, 1, 59) * W), g = ground[x] + Math.round(hash2(i, 2, 59) * 100);
        if (g > H - 2 || Math.hypot(x - 230, g - ground[230] + 10) < 90) continue;
        const wave = Math.sin((x / W) * Math.PI * 4 - ph * Math.PI * 2);
        V.brush({ z: 0.73, occ: 0 });
        bladeFan(V, x, g, { n: 3 + (i % 3), len: [5, 13], width: 2, spread: 0.6, dir: -Math.PI / 2 + 0.2 * wave, droop: 0.1, ramp: GREEN, body: 3 + (i % 3), seed: 160 + i });
        if (i % 3 === 0) { V.brush({ z: 0.727, emis: 35 }); V.rect(Math.round(x + 3 * wave), g - 11 - (i % 4), 2, 2, BLOOM[i % BLOOM.length]); V.brush({ emis: 0 }); }
      }
      // a pipe run with a leaking valve
      V.brush({ z: 0.744, occ: 0 });
      for (let x = 520; x < 960; x++) { const y = ground[520] - 26 + Math.round((x - 520) * 0.02); V.put(x, y, COPPER[3]); V.put(x, y + 1, COPPER[2]); V.put(x, y + 2, COPPER[2]); V.put(x, y + 3, COPPER[1]); if (x % 60 === 0) V.rect(x - 1, y - 1, 4, 6, COPPER[4]); }
      const P = new Plate(W, H);
      for (let i = 0; i < 5; i++) { const t = i / 4; puffMass(P, 640 + t * 20 + Math.round(ph * 6), ground[640] - 34 - t * 50 - Math.round(ph * 10), 6 + t * 14, 5 + t * 9, { under: 1, body: 2, cap: 3 }, 56 + i, { lightX: 0.6 }); }
      if (!RES) fogBank(P, { top: 450, depth: 28, seed: 57, cell: 130, tones: { deep: 1, body: 2, lit: 3, glow: 4 }, light: [0.5, 1], wisps: 0.5 });
      V.brush({ z: 0.738, occ: 0 });
      P.flush(V, [SMOG[2], SMOG[3], SMOG[4], SKY[6]]);
    } },
    { name: 'midwall', paint(ctx) {   // riveted girders, chains, the transmutation circle
      const M = ctx.layers.midwall;
      M.brush({ z: 0.69, occ: 0 });
      buildTruss(M, 90, H + 20, 120, -40, 90, { ramp: IRON, body: 3, w1: 70, bay: 60, pattern: 'x', chord: 6, web: 3, nodes: 6 });
      buildTruss(M, 880, H + 20, 850, -40, 100, { ramp: IRON, body: 3, w1: 80, bay: 64, pattern: 'x', chord: 6, web: 3, nodes: 6 });
      // a broken girder across the top
      buildTruss(M, 120, 40, 600, 80, 34, { ramp: RUST, body: 3, bay: 34, pattern: 'n', chord: 4, web: 2 });
      // hanging chains swaying a px
      for (let k = 0; k < 7; k++) {
        const x = 170 + k * 62, sw = Math.round(Math.sin(ph * Math.PI * 2 + k) * 1.5), len = 60 + Math.round(hash2(k, 1, 61) * 150);
        M.brush({ z: 0.686 });
        for (let y = 60 + Math.round(k * 5.7); y < 60 + k * 5.7 + len; y++) { const sx = x + Math.round(sw * (y - 60) / len); M.put(sx, y, (y >> 1) % 2 ? IRON[5] : IRON[3]); M.put(sx + 1, y, IRON[2]); }
      }
      if (RES) {
        for (let k = 0; k < 8; k++) {
          const x = (k < 4 ? 60 : 830) + (k % 4) * 30, len = 140 + Math.round(hash2(k, 2, 62) * 260);
          M.brush({ z: 0.676, occ: 0 });
          strand(M, x, H - len, len, [GREEN[2], GREEN[3], GREEN[5]], { sway: 0.2, seed: 63 + k });
          for (let f = 20; f < len; f += 40 + Math.round(hash2(k, f, 64) * 40)) { M.brush({ z: 0.674, emis: 40 }); M.rect(x - 1, H - len + f, 4, 3, BLOOM[(k + f) % BLOOM.length]); }
        }
        M.brush({ z: 0.676, emis: 0 });
        for (let c = 0; c < 6; c++) crownMass(M, { x: 140 + c * 90, y: 66 + (c % 2) * 10, rx: 26, ry: 12, ramp: GREEN, body: 3, clumps: 4, droop: 0.6, seed: 65 + c });
      }
      // the transmutation circle on the right column, pulsing
      const CX = 866, CY = 250, R = 46, pulse = 0.5 + 0.5 * Math.cos(ph * Math.PI * 2);
      M.brush({ z: 0.68, emis: 60 + 70 * pulse, occ: 0 });
      for (let a = 0; a < 720; a++) {
        const t = (a / 720) * Math.PI * 2;
        M.put(Math.round(CX + Math.cos(t) * R), Math.round(CY + Math.sin(t) * R), SIGIL[1]);
        M.put(Math.round(CX + Math.cos(t) * (R - 8)), Math.round(CY + Math.sin(t) * (R - 8)), SIGIL[0]);
      }
      for (let k = 0; k < 3; k++) {   // a triangle and its points
        const a0 = -Math.PI / 2 + (k * Math.PI * 2) / 3, a1 = a0 + (Math.PI * 2) / 3;
        for (let t = 0; t <= 1; t += 0.01) M.put(Math.round(CX + Math.cos(a0) * (R - 8) * (1 - t) + Math.cos(a1) * (R - 8) * t), Math.round(CY + Math.sin(a0) * (R - 8) * (1 - t) + Math.sin(a1) * (R - 8) * t), SIGIL[2]);
      }
      M.brush({ emis: 0 });
    } },
    { name: 'nearwall', paint(ctx) {   // twisted beams and scrap
      const N = ctx.layers.nearwall;
      N.brush({ z: 0.2, occ: 0 });
      frameRock(N, { x: 60, y: H, w: 220, h: 100, from: 'bottom', n: 7, lean: 0.4, ramp: IRON, body: 1, seed: 71 });
      frameRock(N, { x: W - 60, y: H, w: 200, h: 120, from: 'bottom', n: 7, lean: -0.4, ramp: RUST, body: 1, seed: 72 });
      N.brush({ z: 0.198 });
      buildTruss(N, -20, 70, 260, -10, 26, { ramp: IRON, body: 1, bay: 26, pattern: 'z', chord: 4, web: 2 });
      cable(N, 260, 0, 420, 0, { sag: 60, color: IRON[1], thick: 2 });
      if (RES) {
        N.brush({ z: 0.194 });
        frameLeaves(N, { x: 0, y: H, dir: [1, -0.6], reach: 160, droop: -8, clusters: 6, leaf: [16, 6], leaves: 7, ramp: GREEN, body: 1, seed: 74 });
        frameLeaves(N, { x: W, y: H, dir: [-1, -0.7], reach: 150, droop: -6, clusters: 5, leaf: [16, 6], leaves: 7, ramp: GREEN, body: 1, seed: 75 });
      }
    } },
  ];

  return {
    seed: 41, stack, ramps, env, stages, hero: [470, 478], frames: FR,
    lights: [
      { name: 'core', x: AX, y: 27, color: [0.6, 0.95, 1], intensity: 1.6, radius: 360, important: true },
      { name: 'sigil', x: 866, y: 250, color: [0.75, 0.45, 1], intensity: 0.8, radius: 120 },
    ],
    manifest: {
      sun: { x: 820, y: 230 }, focus: { x: AX, y: 200 }, hero: { x: 470, y: 450 },
      drift: { clouds: 520 },
      lights: [
        { name: 'core', x: AX, y: 27, size: 0.3, color: '#9af4ff', alpha: 0.6, anim: 'pulse', after: 'far' },
        { name: 'sigil', x: 866, y: 250, size: 0.16, color: '#c08aff', alpha: 0.4, anim: 'pulse', after: 'midwall' },
      ],
      emitters: RES ? [
        { kind: 'sparkle', x: 300, y: 0, w: 500, h: 300, count: 20, after: 'far' },
        { kind: 'petals', x: 0, y: 150, w: 960, h: 350, count: 24, after: 'midwall' },
        { kind: 'birds', x: 150, y: 60, w: 600, h: 100, count: 6, after: 'clouds' },
        { kind: 'motes', x: 0, y: 100, w: 960, h: 440, count: 30, after: 'valley' },
      ] : [
        { kind: 'sparks', x: 600, y: 380, w: 80, h: 40, count: 24, after: 'valley' },
        { kind: 'dust', x: 0, y: 0, w: 960, h: 540, count: 60, after: 'midwall' },
        { kind: 'ash', x: 0, y: 0, w: 960, h: 540, count: 40, after: 'mid' },
      ],
    },
    anims: [
      { name: 'core', layer: 'far', box: [200, 0, 760, 160], fps: 6 },
      ...(RES ? [{ name: 'field', layer: 'valley', box: [0, 300, 960, 240], fps: 8 }] : [
        { name: 'gear', layer: 'valley', box: [130, 330, 200, 210], fps: 8 },
        { name: 'steam', layer: 'valley', box: [600, 300, 120, 120], fps: 8 }]),
      { name: 'chains', layer: 'midwall', box: [150, 50, 820, 280], fps: 6 },
    ],
  };
}
