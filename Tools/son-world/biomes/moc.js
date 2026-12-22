// @ts-check
// VÙNG MỘC — Rừng Nguyên Sinh Cổ Thụ. Green gloom of a primeval jungle seen across a sea of tall grass: through the
// mist the Cổ Thụ rises like a mountain, its trunk wider than a hill, its crown beyond the top of the frame, a gold-green
// core glowing in a hollow between its roots. Canopy behind canopy in haze; giant buttress trunks hung with lianas
// tower behind the play plane; a carnivorous pitcher sways among ferns; pairs of eyes blink in the undergrowth.
// ?restored=1 — after Cự Viên falls: sunlight pours through the crown, the greens turn bright, the watching eyes are gone,
// flowers open on every bush and liana, butterflies and petals drift, the core glows gold and kind.
import {
  rampFrom, mixRamps, litRamp, hexToLinear, keyLight, Plate, skyGradient, cloudField, crownMass, treeTrunk, frameLeaves,
  bladeFan, fogBank, patternOf, strand, hash2,
} from '../engine/pixelcore.js';
import { vistaStack, fbm, profile, massFromTop, massShape, glowPath, wander, clamp, smooth } from './lib.js';
import { shapeFn } from '../engine/pixelcore.js';

export default function moc({ W, H, frame, restored }) {
  const FR = 8, ph = frame / FR, R = !!restored;
  const SKY = rampFrom(R ? [0x1e4a3a, 0x2e6a48, 0x4a8e58, 0x7ab468, 0xb8d882, 0xeef0b0, 0xfffbe0] : [0x0a1410, 0x132a1e, 0x1e4230, 0x356046, 0x5a8460, 0x9cbc84, 0xdce8b0], 11);
  const LEAF = rampFrom(R ? [0x0a1c0e, 0x123018, 0x1c4a20, 0x2a6a28, 0x3e8c30, 0x62ac3a, 0x96cc48, 0xd2ea6a] : [0x060e0a, 0x0c1c12, 0x14301a, 0x1e4822, 0x2e642a, 0x4a8434, 0x76a840, 0xa8c858], 13);
  const BARK = rampFrom(R ? [0x140e0a, 0x261c14, 0x3c2e1e, 0x58442a, 0x7a603a, 0x9c8050] : [0x0a0c0a, 0x181a14, 0x2a2a1e, 0x3e3c2a, 0x585236, 0x766c48], 11);
  const CORE = R ? [0x8a6a10, 0xe0b830, 0xfff07a, 0xffffe0] : [0x3a6a18, 0x7ab42a, 0xc6e85a, 0xf4ffb0];
  const FLOWER = [0xff6a8a, 0xffd050, 0xffffff, 0xff9ad8, 0x9ad0ff];
  const EYE = [0xc8ff60, 0xfff4a0];
  const PIT = rampFrom([0x2a0a14, 0x4a1424, 0x702838, 0x9a4a40, 0xc47a48], 8);   // the pitcher plant: wine red
  const HAZE = R ? 0x9cc490 : 0x3e6a4e;
  const stack = vistaStack({ color: HAZE, from: 0.08, to: R ? 0.42 : 0.5 });

  const key = keyLight({ azimuth: 110, elevation: 64 });
  const SUN = [1.0, 0.95, 0.7], SUNI = R ? 1.3 : 0.85;
  const env = {
    ...key,
    sun: { ...key.sun, color: SUN, intensity: SUNI, wrap: 0.8 },
    ambient: R ? { near: [0.12, 0.16, 0.11], far: [0.28, 0.36, 0.26], form: 0.5 } : { near: [0.05, 0.09, 0.07], far: [0.14, 0.22, 0.16], form: 0.5 },
    gi: { sky: [0.05, 0.09, 0.06], emissiveGain: 1.8, bgGain: 0.6 },
    fog: { hue: 0.3, form: 0.6 },
    bloom: { threshold: 0.84, intensity: 1.3, halo: 0 },
    rim: { plane: true, width: 2, color: [0.9, 1, 0.6], gain: 0.7 },
    litClamp: 0.85,
  };
  const sunMax = SUN.map((c) => c * SUNI * 1.7), coreL = hexToLinear(0xc6e85a).map((c) => c * 2);
  const ramps = [SKY, LEAF, BARK, CORE, EYE, PIT, ...(R ? [FLOWER] : []),
    ...mixRamps([LEAF.slice(1, 9), BARK.slice(1, 7)], [sunMax, coreL], { fill: env.ambient.near, steps: 7, from: 0, to: 1 }),
    litRamp(LEAF.slice(2, 8), sunMax, { fill: env.ambient.far, fog: hexToLinear(HAZE), fogAmount: 0.5, steps: 6, from: 0, to: 1 }),
  ];

  const TX = 600;   // the great tree's axis on the far plane
  const stages = [
    { name: 'sky', paint(ctx) {
      const S = ctx.layers.sky;
      skyGradient(S, 0, 0, W, H, SKY.slice(1, 10), { seam: 6, warp: 8, curve: 0.8, glow: { x: 420, y: 60, r: 360, ry: 220, steps: 3 }, seed: 3 });
    } },
    { name: 'clouds', paint(ctx) {   // mist banks and the hazy outer crown of the Cổ Thụ
      const C = ctx.layers.clouds;
      C.brush({ z: 0.92, occ: 0 });
      crownMass(C, { x: TX, y: 40, rx: 520, ry: 150, ramp: LEAF, body: 3, clumps: 9, gaps: 0.3, droop: 0.3, seed: 8 });
      const P = new Plate(W, H);
      cloudField(P, { top: 170, bottom: 330, cover: 0.4, cell: [160, 20], tones: { shade: 1, body: 2, lit: 3, rim: 4 }, light: [0, 1], seed: 9 });
      C.brush({ z: 0.915 });
      P.flush(C, [SKY[3], SKY[4], SKY[5], SKY[6]]);
    } },
    { name: 'far', paint(ctx) {   // THE CỔ THỤ: trunk like a mountain, roots like ridges, the core in its hollow
      const F = ctx.layers.far, det = stack.planes[3].detail;
      F.brush({ z: 0.86, occ: 0 });
      treeTrunk(F, { x: TX, y: 470, h: 520, w: 230, top: 200, lean: -20, bend: 18, flare: 210, flareH: 220, knees: 6, limbs: 3, reach: 0.4, ramp: BARK, body: 3, furrow: 0.45, seed: 31, surface: true, detail: det });
      // the lower crown wrapping the trunk top
      F.brush({ z: 0.856 });
      for (let i = 0; i < 7; i++) crownMass(F, { x: TX - 330 + i * 110, y: 60 + (i % 2) * 30, rx: 120, ry: 60, ramp: LEAF, body: 3, clumps: 5, gaps: 0.25, droop: 0.35, seed: 32 + i });
      // the hollow and the core
      const HX = TX - 10, HY = 216;
      const hollow = shapeFn(HX - 34, HY - 60, 68, 70, (x, y) => (((x - HX) / 30) ** 2 + ((y - HY) / 52) ** 2 < 1 ? 1 : 0));
      massShape(F, hollow, { ramp: BARK, body: 0, seed: 33, round: 4, z: 0.832, bumps: [[0.1, 1]] });
      F.brush({ z: 0.828, emis: 150, occ: 0 });
      const pulse = 0.5 + 0.5 * Math.cos(ph * Math.PI * 2);
      for (let y = HY - 14; y < HY + 14; y++) for (let x = HX - 12; x < HX + 12; x++) {
        const d = Math.hypot((x - HX) / 10, (y - HY) / 13);
        if (d < 1) F.put(x, y, CORE[d < 0.35 ? 3 : d < 0.6 + 0.15 * pulse ? 2 : 1]);
      }
      // veins of light climbing from the core up the bark
      for (let k = 0; k < 5; k++) glowPath(F, { pts: wander(HX + (k - 2) * 14, HY - 10, HX + (k - 2) * 50 + (hash2(k, 1, 34) - 0.5) * 60, HY - 120 - hash2(k, 2, 34) * 140, 7, 10, 35 + k), width: [2, 1], colors: CORE, emis: [40, 80, 130, 170], seed: 36 + k, phase: ph, period: 30, wiggle: 2, z: 0.827 });
      F.brush({ emis: 0 });
    } },
    { name: 'mid', paint(ctx) {   // canopy behind canopy
      const M = ctx.layers.mid, det = stack.planes[2].detail;
      for (let i = 0; i < 18; i++) {
        const x = Math.round(i * 58 + hash2(i, 1, 41) * 30), y = 270 + Math.round(hash2(i, 2, 41) * 40);
        M.brush({ z: 0.8 - hash2(i, 3, 41) * 0.01, occ: 0 });
        crownMass(M, { x, y, rx: 44 + hash2(i, 4, 41) * 30, ry: 40 + hash2(i, 5, 41) * 24, ramp: LEAF, body: 3, clumps: 5, gaps: 0.2, seed: 42 + i });
      }
      massFromTop(M, profile(W, (x) => 320 + 12 * fbm(x * 0.03, 0, 43)), { ramp: LEAF, body: 2, seed: 44, detail: det, round: 8, z: 0.8 });
    } },
    { name: 'valley', paint(ctx) {   // the sea of tall grass and the dark undergrowth with eyes
      const V = ctx.layers.valley, det = stack.planes[1].detail;
      const ground = profile(W, (x) => 392 + 14 * fbm(x * 0.01, 1, 51));
      massFromTop(V, ground, { ramp: LEAF, body: 3, seed: 52, detail: det, round: 8, z: 0.75, pattern: patternOf('clumps', { cell: 8, seed: 53 }) });
      // bushes: dark heaped crowns low along the field
      for (let i = 0; i < 14; i++) {
        const x = Math.round(i * 72 + hash2(i, 1, 54) * 40);
        V.brush({ z: 0.748, occ: 0 });
        crownMass(V, { x, y: ground[Math.min(W - 1, x)] - 10, rx: 30 + hash2(i, 2, 54) * 26, ry: 22 + hash2(i, 3, 54) * 14, ramp: LEAF, body: 1, clumps: 4, gaps: 0.1, droop: 0.4, seed: 55 + i });
      }
      // the grass: thousands of blades swaying with the phase (a wind wave crossing the field)
      for (let i = 0; i < 260; i++) {
        const x = Math.round(hash2(i, 1, 56) * W), g = ground[x];
        const wave = Math.sin((x / W) * Math.PI * 4 - ph * Math.PI * 2);
        V.brush({ z: 0.744, occ: 0 });
        bladeFan(V, x, g + 4, { n: 4 + (i % 3), len: [16, 34], width: 2, spread: 0.5, dir: -Math.PI / 2 + 0.18 * wave + 0.1, droop: 0.15, ramp: LEAF, body: 3 + (i % 2), seed: 57 + i });
      }
      // eyes in the dark of the bushes: pairs that blink at their own phase
      for (let i = 0; i < 7; i++) {
        const x = Math.round(60 + i * 140 + hash2(i, 1, 58) * 60), y = ground[Math.min(W - 1, x)] - 14 - Math.round(hash2(i, 2, 58) * 10);
        if (R) continue;
        const shut = (frame + Math.floor(hash2(i, 3, 58) * FR)) % FR === 0;
        if (shut) continue;
        V.brush({ z: 0.741, emis: 160, occ: 0 });
        V.put(x, y, EYE[0]); V.put(x + 1, y, EYE[1]); V.put(x + 5, y, EYE[1]); V.put(x + 6, y, EYE[0]);
        V.brush({ emis: 0 });
      }
      if (R) for (let i = 0; i < 160; i++) {   // flowers open on the bushes and in the grass
        const x = Math.round(hash2(i, 1, 59) * W), y = ground[x] - 20 + Math.round(hash2(i, 2, 59) * 150);
        if (y > H - 2) continue;
        V.brush({ z: 0.738, emis: 40, occ: 0 }); V.rect(x - 1, y, 4, 2, FLOWER[i % FLOWER.length]); V.rect(x, y - 1, 2, 4, FLOWER[i % FLOWER.length]); V.put(x, y, FLOWER[1]);
      }
      V.brush({ emis: 0 });
      const P = new Plate(W, H);
      fogBank(P, { top: R ? 370 : 330, depth: R ? 30 : 60, seed: 59, cell: 130, tones: { deep: 1, body: 2, lit: 3, glow: 4 }, light: [0.2, 1], wisps: 0.6 });
      V.brush({ z: 0.738, occ: 0 });
      P.flush(V, [SKY[2], SKY[3], SKY[4], SKY[5]]);
    } },
    { name: 'midwall', paint(ctx) {   // buttress giants, lianas, a pitcher plant, a mutant flytrap
      const M = ctx.layers.midwall;
      M.brush({ z: 0.69, occ: 0 });
      const giants = [[110, 170, -20], [850, 210, 24]];
      giants.forEach(([x, w, lean], i) => treeTrunk(M, { x, y: H + 30, h: H + 120, w, top: w * 0.8, lean, bend: 10, flare: w * 0.7, flareH: 160, knees: 6, limbs: 2, reach: 0.2, ramp: BARK, body: 2, furrow: 0.5, seed: 61 + i, surface: true, detail: 1 }));
      // moss on the trunks' lit side
      for (let k = 0; k < 220; k++) {
        const x = Math.round(hash2(k, 1, 62) * W), y = Math.round(hash2(k, 2, 62) * H);
        if (!M.has(x, y) || M.has(x - 3, y)) continue;
        M.brush({ z: 0.682 }); for (let d = 0; d < 6; d++) if (M.has(x + d, y)) M.put(x + d, y, LEAF[4 + (d < 2 ? 1 : 0)]);
      }
      // lianas: hanging from above the frame, swaying a px with the phase
      for (let k = 0; k < 12; k++) {
        const x = Math.round(hash2(k, 3, 63) * W), len = 120 + Math.round(hash2(k, 4, 63) * 280);
        const sway = Math.round(Math.sin(ph * Math.PI * 2 + k) * 1.4);
        M.brush({ z: 0.684, occ: 0 });
        strand(M, x + sway, 0, len, [LEAF[2], LEAF[3], LEAF[5]], { sway: 0.15, seed: 64 + k });
        strand(M, x + sway + 1, 0, len - 6, [LEAF[1], LEAF[2], LEAF[4]], { sway: 0.15, seed: 64 + k });
        if (R && k % 2 === 0) for (let f = 60 + Math.round(hash2(k, 5, 63) * 40); f < len; f += 70 + Math.round(hash2(k, f, 63) * 60)) { const c = FLOWER[(k + f) % FLOWER.length], fx = x + sway; M.brush({ z: 0.678, emis: 50 }); M.rect(fx - 2, f, 6, 3, c); M.rect(fx - 1, f - 1, 4, 5, c); M.put(fx, f + 1, FLOWER[1]); M.brush({ emis: 0 }); }
      }
      // a giant pitcher plant on the left root and a flytrap mouth on the right
      M.brush({ z: 0.68, occ: 0 });
      const pit = shapeFn(200, 380, 70, 110, (x, y) => { const v = (y - 380) / 110, half = 14 + 22 * Math.sin(Math.PI * clamp(v * 1.1, 0, 1)); return Math.abs(x - 235) < half && v > 0.02 ? 1 : 0; });
      massShape(M, pit, { ramp: PIT, body: 2, seed: 65, round: 10, z: 0.68, bumps: [[0.06, 3]], pattern: patternOf('streaks', { cell: [4, 20], along: 'v', amount: 0.4, seed: 66 }) });
      for (let x = 214; x < 258; x++) { M.brush({ z: 0.678 }); M.put(x, 384, PIT[4]); M.put(x, 385, PIT[3]); }
      bladeFan(M, 760, 470, { n: 9, len: [30, 60], width: 7, spread: 1.4, dir: -Math.PI / 2 - 0.4, droop: 0.2, ramp: PIT, body: 2, seed: 67 });
    } },
    { name: 'nearwall', paint(ctx) {   // leaves crowding every edge
      const N = ctx.layers.nearwall;
      N.brush({ z: 0.2, occ: 0 });
      frameLeaves(N, { x: 0, y: 0, dir: [1, 0.6], reach: 260, droop: 20, clusters: 8, leaf: [22, 8], leaves: 8, ramp: LEAF, body: 1, seed: 71 });
      frameLeaves(N, { x: W, y: 0, dir: [-1, 0.4], reach: 240, droop: 24, clusters: 8, leaf: [22, 8], leaves: 8, ramp: LEAF, body: 1, seed: 72 });
      frameLeaves(N, { x: 0, y: H, dir: [1, -0.4], reach: 220, droop: -8, clusters: 7, leaf: [24, 8], leaves: 8, ramp: LEAF, body: 1, seed: 73 });
      frameLeaves(N, { x: W, y: H, dir: [-1, -0.5], reach: 200, droop: -8, clusters: 6, leaf: [24, 8], leaves: 8, ramp: LEAF, body: 1, seed: 74 });
      frameLeaves(N, { x: 330, y: 0, dir: [0.1, 1], reach: 90, droop: 6, clusters: 4, leaf: [16, 6], leaves: 7, ramp: LEAF, body: 1, seed: 75 });
    } },
  ];

  return {
    seed: 21, stack, ramps, env, stages, hero: [470, 478], frames: FR,
    lights: [
      { name: 'core', x: TX - 10, y: 216, color: [0.75, 1, 0.35], intensity: 1.4, radius: 260, important: true },
      { name: 'gap', x: 420, y: 40, color: [1, 0.96, 0.7], intensity: R ? 1.1 : 0.6, radius: R ? 520 : 400, soft: true },
    ],
    manifest: {
      sun: { x: 420, y: 40 }, focus: { x: TX, y: 216 }, hero: { x: 470, y: 450 },
      drift: {},
      lights: R ? [
        { name: 'core', x: TX - 10, y: 216, size: 0.35, color: '#fff07a', alpha: 0.6, anim: 'pulse', after: 'far' },
        { name: 'sun', x: 420, y: 30, size: 0.6, color: '#fff6c8', alpha: 0.45, anim: 'pulse', after: 'clouds' },
      ] : [{ name: 'core', x: TX - 10, y: 216, size: 0.3, color: '#c6ff5a', alpha: 0.55, anim: 'pulse', after: 'far' }],
      rays: { x: 420, y: 20, after: 'mid' },
      emitters: R ? [
        { kind: 'petals', x: 0, y: 0, w: 960, h: 500, count: 40, after: 'midwall' },
        { kind: 'motes', x: 0, y: 0, w: 960, h: 540, count: 70, after: 'midwall' },
        { kind: 'birds', x: 200, y: 60, w: 500, h: 80, count: 5, after: 'clouds' },
        { kind: 'fireflies', x: 0, y: 300, w: 960, h: 220, count: 20, after: 'valley' },
      ] : [
        { kind: 'fireflies', x: 0, y: 260, w: 960, h: 260, count: 50, after: 'valley' },
        { kind: 'motes', x: 0, y: 0, w: 960, h: 540, count: 60, after: 'midwall' },
        { kind: 'leaves', x: 0, y: -20, w: 960, h: 300, count: 14, after: 'midwall' },
      ],
    },
    anims: [
      { name: 'core', layer: 'far', box: [440, 0, 320, 260], fps: 6 },
      { name: 'grass', layer: 'valley', box: [0, 330, 960, 210], fps: 8 },
      { name: 'lianas', layer: 'midwall', box: [0, 0, 960, 540], fps: 6 },
    ],
  };
}
