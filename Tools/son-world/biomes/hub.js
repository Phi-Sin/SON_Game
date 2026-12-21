// @ts-check
// HUB — Làng Tro (the home village), drawn at its six stages (?stage=0..5, spec §3.2): a small village in a bowl of
// colossal mountains, overlooked by the cold Lò Chân Hỏa, the great hearth-tower of the elements.
//   0  ash: grey sky, ruins, dead trees, the hearth cold          3  +Thổ: paved road, stone houses, amber lamps
//   1  +Kim: forge and smoke, metal roofs, the first lamps        4  +Thủy: a stream, a pond, a waterwheel turning
//   2  +Mộc: grass, young trees, pink blossom                     5  +Hỏa: the sky breaks open, sun, the hearth ablaze
import {
  rampFrom, mixRamps, litRamp, hexToLinear, keyLight, Plate, skyGradient, cloudField, puffMass, crownMass, treeTrunk,
  frameRock, frameLeaves, bladeFan, fogBank, patternOf, cliffFace, buildWall, buildRoof, hash2, shapeFn,
} from '../engine/pixelcore.js';
import { vistaStack, fbm, ridged, profile, massFromTop, massShape, glowPath, wander, clamp, lerp, smooth } from './lib.js';

/** blend two 0xRRGGBB colours */
const mixHex = (a, b, t) => {
  const c = (s) => [(s >> 16) & 255, (s >> 8) & 255, s & 255];
  const A = c(a), B = c(b);
  return (Math.round(lerp(A[0], B[0], t)) << 16) | (Math.round(lerp(A[1], B[1], t)) << 8) | Math.round(lerp(A[2], B[2], t));
};
const mixRamp = (a, b, t) => a.map((v, i) => mixHex(v, b[i], t));

export default function hub({ W, H, frame, stage }) {
  const FR = 8, ph = frame / FR, s = clamp(stage | 0, 0, 5), has = (k) => s >= k;
  const life = s / 5;                                      // 0 → 1: colour returns to the world
  const SKY = rampFrom(mixRamp([0x16181a, 0x24282a, 0x363a3a, 0x4c504c, 0x666a62, 0x8a8c80, 0xb0b0a0], [0x1a2a4a, 0x2a4a78, 0x4a74a6, 0x7aa4c8, 0xb4cce0, 0xf0d8a8, 0xfff0c8], s >= 5 ? 1 : life * 0.35), 11);
  const STONE = rampFrom(mixRamp([0x121212, 0x222220, 0x343430, 0x4a4842, 0x625e56, 0x7e786c, 0x9c9486], [0x141018, 0x262230, 0x3a3444, 0x544a58, 0x726270, 0x948090, 0xb8a4ac], life * 0.6), 12);
  const ASHG = rampFrom([0x1a1816, 0x2a2724, 0x3c3834, 0x524c46, 0x6a645c], 8);
  const GRASS = rampFrom([0x0e1e12, 0x183420, 0x24502a, 0x387036, 0x5a9040, 0x8ab454], 10);
  const GROUND = has(2) ? GRASS : ASHG;
  const WOOD = rampFrom([0x1a100a, 0x2e1e12, 0x4a321c, 0x6a4a2a, 0x8a6638], 8);
  const METAL = rampFrom([0x161a1e, 0x2a3036, 0x40484e, 0x5c666a, 0x82908e], 8);
  const ROOF = has(1) ? METAL : WOOD;
  const BLOSSOM = [0x8a3a5a, 0xd46a90, 0xf4a6c0, 0xffe0ec];
  const LAMP = [0xa8501a, 0xff9a3a, 0xffd27a, 0xfff4c8];
  const WATER = [0x1e3e4a, 0x3a6a76, 0x5e9aa2, 0x8cc4c4, 0xd0f0ea];
  const FIRE = [0x7a1808, 0xd03a10, 0xff7a24, 0xffc050, 0xfff0b0];
  const HAZE = mixHex(0x4a4c4a, 0x8aa6c0, s >= 5 ? 1 : life * 0.4);
  const stack = vistaStack({ color: HAZE, from: 0.1, to: 0.62 });

  const key = keyLight({ azimuth: s >= 5 ? 50 : 120, elevation: s >= 5 ? 24 : 60 });
  const SUN = s >= 5 ? [1.0, 0.82, 0.55] : [0.78, 0.8, 0.82], SUNI = s >= 5 ? 1.15 : 0.6 + life * 0.25;
  const env = {
    ...key,
    sun: { ...key.sun, color: SUN, intensity: SUNI, wrap: 0.7 },
    ambient: { near: [0.08, 0.08, 0.09].map((c) => c * (1 + life * 0.4)), far: [0.2, 0.21, 0.22].map((c) => c * (1 + life * 0.4)), form: 0.5 },
    gi: { sky: [0.06, 0.06, 0.07], emissiveGain: 1.8, bgGain: 0.6 },
    fog: { hue: 0.3, form: 0.6 },
    bloom: { threshold: 0.86, intensity: 1.2, halo: 0 },
    rim: { plane: true, width: 2, color: [1, 0.9, 0.7], gain: 0.6 },
    litClamp: 0.88,
  };
  const sunMax = SUN.map((c) => c * SUNI * 1.7), lampL = hexToLinear(0xffa040).map((c) => c * 2);
  const ramps = [SKY, STONE, GROUND, WOOD, ROOF, BLOSSOM, LAMP, WATER, FIRE,
    ...mixRamps([STONE.slice(1, 9), GROUND.slice(1, 7), WOOD.slice(1, 6)], [sunMax, lampL], { fill: env.ambient.near, steps: 7, from: 0, to: 1 }),
    litRamp(STONE.slice(2, 8), sunMax, { fill: env.ambient.far, fog: hexToLinear(HAZE), fogAmount: 0.5, steps: 6, from: 0, to: 1 }),
  ];

  const HEARTH = [180, 140];   // the hearth-tower's brazier (midwall px)
  const stages = [
    { name: 'sky', paint(ctx) {
      const S = ctx.layers.sky;
      skyGradient(S, 0, 0, W, H, SKY.slice(0, 10), { seam: 6, warp: 9, curve: s >= 5 ? 1.2 : 0.8, glow: { x: 640, y: 220, r: 400, ry: 220, steps: 3 }, seed: 3 });
      const P = new Plate(W, H);
      cloudField(P, { top: 0, bottom: 150, cover: s >= 5 ? 0.25 : 0.65 - life * 0.2, cell: [200, 26], tones: { shade: 1, body: 2, lit: 3, rim: 4 }, light: [0.3, 1], seed: 4 });
      P.flush(S, [SKY[2], SKY[3], SKY[5], SKY[7]]);
    } },
    { name: 'clouds', paint(ctx) {
      const C = ctx.layers.clouds;
      const P = new Plate(W, H);
      cloudField(P, { top: 60, bottom: 230, cover: s >= 5 ? 0.22 : 0.45 - life * 0.12, cell: [170, 26], tones: { shade: 1, body: 2, lit: 3, rim: 4 }, light: [0.4, 1], belly: 6, seed: 9 });
      C.brush({ z: 0.92, occ: 0 });
      P.flush(C, [SKY[2], SKY[4], SKY[6], SKY[8]]);
    } },
    { name: 'far', paint(ctx) {   // the bowl of colossal mountains (a waterfall once Thủy returns)
      const F = ctx.layers.far, det = stack.planes[3].detail;
      const top = profile(W, (x) => 40 + 150 * Math.pow(Math.abs(x - 480) / 480, 0.7) * -1 + 190 - 120 * ridged(x * 0.004, 0.6, 31) - 30 * fbm(x * 0.03, 0, 32));
      F.brush({ z: 0.86, occ: 0 });
      for (let x = 0; x < W; x++) for (let y = Math.max(0, top[x]); y < 400; y++) F.put(x, y, STONE[4]);
      cliffFace(F, 0, 0, W, 400, { ramp: STONE, body: 4, size: [12, 20], tilt: 0.8, ledge: 26, flank: 8, lightX: s >= 5 ? -1 : 1, zMin: 0.855, zMax: 0.865, seed: 33 });
      if (has(4)) {   // a ribbon waterfall down the far wall
        const k = Math.round(ph * 16);
        for (let x = 742; x < 752; x++) for (let y = top[x] + 4; y < 380; y++) { const v = (((y - k + Math.floor(hash2(x, 1, 34) * 16)) % 16) + 16) % 16; F.brush({ z: 0.852, emis: 12 }); F.put(x, y, WATER[v < 4 ? 4 : v < 8 ? 3 : 2]); }
        F.brush({ emis: 0 });
      }
    } },
    { name: 'mid', paint(ctx) {   // terraced hills; green from stage 2
      const M = ctx.layers.mid, det = stack.planes[2].detail;
      const top = profile(W, (x) => 330 - 50 * fbm(x * 0.006, 1, 41) - 30 * Math.sin(x * 0.008));
      massFromTop(M, top, { ramp: has(2) ? GRASS : STONE, body: 3, seed: 42, detail: det, round: 12, z: 0.8, ledges: { every: 16, lip: 1, shade: 2, gaps: 0.6, wobble: 3 } });
      for (let i = 0; i < (has(2) ? 30 : 12); i++) {
        const x = Math.round(hash2(i, 1, 43) * W), t = top[x];
        M.brush({ z: 0.795, occ: 0 });
        if (has(2)) crownMass(M, { x, y: t - 8, rx: 10 + hash2(i, 2, 43) * 8, ry: 12 + hash2(i, 3, 43) * 8, ramp: GRASS, body: 3, clumps: 3, seed: 44 + i });
        else treeTrunk(M, { x, y: t + 2, h: 20 + hash2(i, 2, 43) * 16, w: 2, limbs: 2, reach: 0.4, ramp: ASHG, body: 1, seed: 44 + i });
      }
    } },
    { name: 'valley', paint(ctx) {   // the village
      const V = ctx.layers.valley, det = stack.planes[1].detail;
      const ground = profile(W, (x) => 420 + 8 * fbm(x * 0.01, 1, 51));
      massFromTop(V, ground, { ramp: GROUND, body: 2, seed: 52, detail: det, round: 10, z: 0.75, pattern: patternOf('clumps', { cell: 8, seed: 53 }) });
      // the road: paved from stage 3
      V.brush({ z: 0.748, occ: 0 });
      for (let x = 0; x < W; x++) for (let y = ground[x] + 6; y < ground[x] + 14; y++) {
        const paved = has(3);
        const c = paved ? ((x >> 3) + (y >> 2)) % 2 ? STONE[5] : STONE[4] : ((hash2(x >> 1, y, 54) > 0.5) ? ASHG[3] : ASHG[2]);
        if (paved && (x % 8 === 0 || y % 4 === 0)) V.put(x, y, STONE[3]); else V.put(x, y, c);
      }
      // houses: ruins at 0, rebuilt with each stage; stone from 3
      const houses = [[300, 70, 46], [390, 56, 40], [560, 80, 52], [660, 60, 42], [760, 54, 38]];
      houses.forEach(([x, w, h], i) => {
        const g = ground[x + (w >> 1)], built = s >= 1 + (i % 3 === 2 ? 1 : 0) || i === 0;
        const hh = built ? h : Math.round(h * 0.45);
        const lit = s >= 1 && i <= s;
        V.brush({ z: 0.746, occ: 0 });
        buildWall(V, x, g - hh, w, hh, { ramp: has(3) ? STONE : WOOD, body: 3, courses: has(3) ? 'block' : 'plank', pitch: 4, side: 8, plinth: 3, seed: 55 + i,
          openings: built ? [{ x: 8, y: 10, w: 7, h: 9, emis: lit ? 120 : 0, ramp: LAMP, step: lit ? 2 : 0 }, { x: w - 18, y: hh - 18, w: 9, h: 18, kind: 'door', sill: false }] : [] });
        if (built) { V.brush({ z: 0.744 }); buildRoof(V, { x: x - 4, y: g - hh - 22, w: w + 16, h: 24, ramp: ROOF, body: 3, kind: 'pitched', rows: has(1) ? 'plank' : 'shingle', worn: s === 0 ? 0.4 : 0.05, seed: 60 + i }); }
      });
      // the forge (stage 1+): a squat stone shed with a chimney and a glowing mouth
      if (has(1)) {
        const x = 470, g = ground[x];
        V.brush({ z: 0.746, occ: 0 });
        buildWall(V, x, g - 36, 60, 36, { ramp: STONE, body: 3, courses: 'block', pitch: 4, side: 6, seed: 66, openings: [{ x: 20, y: 14, w: 20, h: 22, kind: 'door', sill: false, emis: 160, ramp: FIRE, step: 3 }] });
        V.brush({ z: 0.744 }); V.rect(x + 44, g - 70, 10, 34, STONE[3]); V.rect(x + 43, g - 72, 12, 3, STONE[5]);
        const P = new Plate(W, H);
        for (let i = 0; i < 6; i++) { const t = i / 5; puffMass(P, x + 49 + t * t * 40 + Math.round(ph * 6 * t), g - 80 - t * 70 - Math.round(ph * 9), 5 + t * 16, 4 + t * 10, { under: 1, body: 2, cap: 3 }, 67 + i, { lightX: 0.5 }); }
        V.brush({ z: 0.742, occ: 0 }); P.flush(V, [STONE[3], STONE[4], STONE[5], STONE[6]]);
      }
      // lamps along the road (amber from stage 3, a few at 1–2)
      const lamps = s >= 3 ? 7 : s >= 1 ? 3 : 0;
      for (let i = 0; i < lamps; i++) {
        const x = 280 + i * 80, g = ground[x];
        V.brush({ z: 0.743, occ: 0 }); V.rect(x, g - 26, 2, 26, METAL[2]);
        V.brush({ emis: 140 }); V.rect(x - 2, g - 32, 6, 6, LAMP[2]); V.rect(x - 1, g - 31, 4, 4, LAMP[3]); V.brush({ emis: 0 });
      }
      // trees: dead at 0–1; blossom and leaf from 2
      for (let i = 0; i < 6; i++) {
        const x = Math.round(240 + i * 130 + hash2(i, 1, 70) * 40), g = ground[Math.min(W - 1, x)];
        V.brush({ z: 0.747, occ: 0 });
        const r = treeTrunk(V, { x, y: g + 2, h: 54 + hash2(i, 2, 70) * 30, w: 5, limbs: 3, reach: 0.35, ramp: has(2) ? WOOD : ASHG, body: 2, seed: 71 + i });
        if (has(2)) { V.brush({ z: 0.745 }); crownMass(V, { x: r.top[0], y: r.top[1] - 6, rx: 22, ry: 18, ramp: i % 2 ? BLOSSOM : GRASS, body: i % 2 ? 1 : 3, clumps: 4, seed: 72 + i }); }
      }
      // grass tufts and flowers (2+)
      if (has(2)) for (let i = 0; i < 90; i++) {
        const x = Math.round(hash2(i, 1, 73) * W), g = ground[x];
        V.brush({ z: 0.742, occ: 0 });
        bladeFan(V, x, g + 3, { n: 4, len: [5, 12], width: 2, spread: 1, ramp: GRASS, body: 3, seed: 74 + i });
        if (i % 4 === 0) { V.brush({ z: 0.741 }); V.rect(x, g - 6, 2, 2, BLOSSOM[2 + (i % 2)]); }
      }
      // the stream, pond and waterwheel (4+)
      if (has(4)) {
        V.brush({ z: 0.73, occ: 0 });
        for (let y = 468; y < 520; y++) for (let x = 600; x < 900; x++) {
          const e = ((x - 750) / 150) ** 2 + ((y - 494) / 26) ** 2; if (e > 1) continue;
          const f = (((x + Math.round(hash2(y, 1, 75) * 30) - frame * 4) % 32) + 32) % 32;
          V.put(x, y, WATER[f < 3 ? 4 : f < 9 ? 3 : 2]);
        }
        // the wheel: 12 paddles turning a pitch over the loop
        const WX = 612, WY = 458, R = 30, ang = (ph * Math.PI * 2) / 12;
        V.brush({ z: 0.726, occ: 0 });
        for (let k = 0; k < 12; k++) {
          const a = ang + (k * Math.PI * 2) / 12;
          for (let t = 0; t <= R; t++) V.put(Math.round(WX + Math.cos(a) * t), Math.round(WY + Math.sin(a) * t), WOOD[2]);
          V.rect(Math.round(WX + Math.cos(a) * R) - 2, Math.round(WY + Math.sin(a) * R) - 2, 5, 5, WOOD[3]);
        }
        for (let a = 0; a < 360; a++) V.put(Math.round(WX + Math.cos(a / 57.3) * (R - 3)), Math.round(WY + Math.sin(a / 57.3) * (R - 3)), WOOD[1]);
        V.rect(WX - 3, WY - 3, 6, 6, METAL[3]);
      }
      const P = new Plate(W, H);
      fogBank(P, { top: 440, depth: 28, seed: 76, cell: 140, tones: { deep: 1, body: 2, lit: 3, glow: 4 }, light: [0.4, 1], wisps: 0.5 });
      V.brush({ z: 0.738, occ: 0 });
      P.flush(V, [SKY[3], SKY[4], SKY[5], SKY[6]]);
    } },
    { name: 'midwall', paint(ctx) {   // the Lò Chân Hỏa on the left; an old stump (sprouting from 2) on the right
      const M = ctx.layers.midwall;
      const [hx, hy] = HEARTH;
      // the tower: a tapering stone shaft with a bowl on top
      const tower = shapeFn(hx - 120, hy - 10, 240, H - hy + 10, (x, y) => { const v = (y - hy) / (H - hy), half = 34 + 56 * v * v + (y < hy + 22 ? 40 - (y - hy) : 0); return Math.abs(x - hx) < half ? 1 : 0; });
      massShape(M, tower, { ramp: STONE, body: 3, seed: 81, round: 14, z: 0.69, bumps: [[0.04, 4], [0.12, 1.2]], ledges: { every: 22, lip: 1, shade: 2, gaps: 0.4, wobble: 2 },
        pattern: patternOf('courses', { cell: [16, 8], seed: 82 }) });
      // runes up the shaft, one lit per conquered region
      for (let k = 0; k < 5; k++) {
        const ry = hy + 60 + k * 62, lit = s > k;
        M.brush({ z: 0.684, emis: lit ? 130 : 0, occ: 0 });
        const C = [[0x9aa4a8, 0xe0f0ff], [0x4a9a3a, 0xb0f070], [0xb08040, 0xffd080], [0x3a8ab0, 0x9ae8ff], [0xc04010, 0xffb050]][k];
        for (let t = 0; t < 12; t++) { M.put(hx - 6 + t, ry, lit ? C[1] : STONE[2]); M.put(hx, ry - 6 + t, lit ? C[0] : STONE[2]); }
      }
      // the brazier: cold ash at 0–4 (embers growing), a great fire at 5
      M.brush({ z: 0.682, occ: 0 });
      if (s >= 5) {
        for (let i = 0; i < 9; i++) {
          const flick = 0.75 + 0.5 * hash2(i, frame, 83);
          M.brush({ z: 0.682, emis: 170 });
          bladeFan(M, hx - 40 + i * 10, hy + 6, { n: 5, len: [20 * flick, 60 * flick], width: 7, spread: 0.9, droop: -0.1, ramp: [FIRE[1], FIRE[2], FIRE[3], FIRE[4]], body: 1, seed: 84 + i * 7 + frame });
        }
      } else if (s > 0) {
        for (let i = 0; i < s * 6; i++) { const x = hx - 40 + Math.round(hash2(i, 1, 85) * 80), y = hy + 2 + Math.round(hash2(i, 2, 85) * 6); M.brush({ emis: 90 + ((i + frame) % 3) * 30 }); M.rect(x, y, 2, 2, FIRE[2 + ((i + frame) % 2)]); }
      }
      M.brush({ emis: 0 });
      // the old stump on the right, sprouting from stage 2
      M.brush({ z: 0.69, occ: 0 });
      treeTrunk(M, { x: 860, y: H + 10, h: 210, w: 150, top: 130, flare: 70, flareH: 80, knees: 4, limbs: 0, ramp: has(2) ? WOOD : ASHG, body: 2, furrow: 0.5, seed: 86, surface: true, detail: 1 });
      if (has(2)) {
        M.brush({ z: 0.684 });
        for (let i = 0; i < 3 + s; i++) crownMass(M, { x: 800 + i * 26, y: H - 230 - (i % 2) * 14, rx: 18 + i * 2, ry: 16, ramp: GRASS, body: 3, clumps: 3, seed: 87 + i });
      }
    } },
    { name: 'nearwall', paint(ctx) {
      const N = ctx.layers.nearwall;
      N.brush({ z: 0.2, occ: 0 });
      frameRock(N, { x: 60, y: H, w: 200, h: 90, from: 'bottom', n: 7, lean: 0.3, ramp: STONE, body: 1, seed: 91 });
      frameRock(N, { x: W - 50, y: H, w: 200, h: 110, from: 'bottom', n: 7, lean: -0.3, ramp: STONE, body: 1, seed: 92 });
      if (has(2)) {
        N.brush({ z: 0.198 });
        frameLeaves(N, { x: 0, y: H, dir: [1, -0.6], reach: 150, droop: -8, clusters: 5, leaf: [18, 6], leaves: 7, ramp: GRASS, body: 1, seed: 93 });
        frameLeaves(N, { x: W, y: 0, dir: [-1, 0.5], reach: 160, droop: 20, clusters: 5, leaf: [16, 6], leaves: 7, ramp: has(5) ? GRASS : GRASS, body: 1, seed: 94 });
      }
    } },
  ];

  const anims = [];
  if (has(1)) anims.push({ name: 'village', layer: 'valley', box: [260, 300, 700, 240], fps: 8 });
  if (s > 0) anims.push({ name: 'hearth', layer: 'midwall', box: [40, 40, 280, 160], fps: s >= 5 ? 10 : 4 });
  if (has(4)) anims.push({ name: 'fall', layer: 'far', box: [730, 0, 40, 400], fps: 10 });
  const lights = [];
  if (s >= 5) lights.push({ name: 'hearth', x: HEARTH[0], y: HEARTH[1] - 20, color: [1, 0.55, 0.2], intensity: 1.8, radius: 420, important: true });
  else if (s > 0) lights.push({ name: 'hearth', x: HEARTH[0], y: HEARTH[1], color: [1, 0.5, 0.2], intensity: 0.3 + s * 0.15, radius: 90 + s * 20 });
  if (s >= 1) lights.push({ name: 'forge', x: 500, y: 400, color: [1, 0.55, 0.2], intensity: 0.8, radius: 110 });
  return {
    seed: 51 + s, stack, ramps, env, stages, hero: [470, 478], frames: FR, lights,
    manifest: {
      sun: { x: 640, y: 220 }, focus: { x: 480, y: 360 }, hero: { x: 470, y: 450 },
      drift: { clouds: s >= 5 ? 600 : 360 },
      lights: [
        ...(s >= 5 ? [{ name: 'sun', x: 640, y: 220, size: 0.5, color: '#ffe0a0', alpha: 0.45, anim: 'pulse', after: 'clouds' }] : []),
        ...(s > 0 ? [{ name: 'hearth', x: HEARTH[0], y: HEARTH[1], size: s >= 5 ? 0.5 : 0.1 + s * 0.04, color: '#ff8a2a', alpha: s >= 5 ? 0.6 : 0.3, anim: 'flicker', after: 'midwall' }] : []),
      ],
      ...(s >= 5 ? { rays: { x: 640, y: 200, after: 'clouds' } } : {}),
      emitters: [
        ...(s === 0 ? [{ kind: 'ash', x: 0, y: 0, w: 960, h: 540, count: 60, after: 'valley' }] : []),
        ...(s >= 2 ? [{ kind: 'petals', x: 200, y: 200, w: 700, h: 300, count: 14 + s * 4, after: 'valley' }] : []),
        ...(s >= 2 ? [{ kind: 'birds', x: 300, y: 80, w: 400, h: 60, count: s, after: 'clouds' }] : []),
        ...(s >= 5 ? [{ kind: 'embers', x: 80, y: 60, w: 200, h: 120, count: 40, after: 'midwall' }, { kind: 'motes', x: 0, y: 0, w: 960, h: 540, count: 50, after: 'midwall' }] : []),
      ],
    },
    anims,
  };
}
