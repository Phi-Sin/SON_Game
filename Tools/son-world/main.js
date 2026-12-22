// @ts-check
// SON — world vistas. One page draws one region of the world as a stack of planes that become the Unity parallax
// layers (manifest.json v2): sky · clouds · far · mid · valley · midwall · nearwall.
//   ?biome=hoa|thuy|thuy_deep|moc|tho|kim|hub   which region            ?stage=0..5   hub growth stage
//   ?upto=<layer>   draw only the layers from the sky up to this one (the exporter reads each layer alone)
//   ?frame=k        animation phase k of FRAMES (painted motion: lava, falls, fire, eyes …)
//   ?hero=1         a SON-sized stand-in (40×56) on the play plane, for judging scale only (never exported)
import { createApp, setFrame, withUrlEnv, mergeEnv, bakeScene, buildPalette, registerPalette, paletteBudget, Z } from './engine/pixelcore.js';

const W = 960, H = 540;
const S = setFrame(W, H);
const q = new URLSearchParams(globalThis.location?.search ?? '');
const BIOME = q.get('biome') || 'hoa';
const UPTO = q.get('upto') || '';
const FRAME = Number(q.get('frame') || 0) | 0;
const STAGE = Number(q.get('stage') || 0) | 0;
const RESTORED = q.get('restored') === '1';   // the region after it is freed (Hồi Sinh Màu Sắc, spec §8.5)
const HERO = q.get('hero') === '1';

const mod = await import(`./biomes/${BIOME}.js`);
let B = mod.default({ W, H, S, frame: FRAME, stage: STAGE, restored: RESTORED });

const budget = paletteBudget({ ramps: B.ramps });
if (budget.count > 250) console.warn('[son] palette', budget.message || budget.count);
registerPalette('son', buildPalette({ ramps: B.ramps }));

const ENV = withUrlEnv(B.stack.apply(mergeEnv({
  palette: 'son',
  bloom: { threshold: 0.9, intensity: 1.2, radius: S.len(8), halo: 0, quant: 0.05 },
  lights: { wobble: 0.2, dither: 0.02 },
  grade: { dither: 0.04, ditherFar: 0 },
  litClamp: 0.8, emissiveGain: 0.6,
}, B.env)));

const ORDER = B.stack.layers.map((/** @type {any} */ l) => l.name);
let cut = UPTO ? ORDER.indexOf(UPTO) : ORDER.length - 1;
if (UPTO && cut < 0) throw new Error(`unknown layer ${UPTO}: ${ORDER.join(', ')}`);

const heroStage = ({ name: 'hero', paint(/** @type {any} */ ctx) {
  const P = ctx.layers.surface, [hx, hy] = B.hero || [W / 2, H - 70];
  P.brush({ z: Z.HERO, occ: 0, emis: 40 });
  P.rect(hx - 8, hy - 56, 16, 18, 0xf0e6d0); P.rect(hx - 12, hy - 38, 24, 26, 0xf0e6d0); P.rect(hx - 9, hy - 12, 7, 12, 0xd8cdb8); P.rect(hx + 2, hy - 12, 7, 12, 0xd8cdb8);
  P.brush({ emis: 0 });
} });
/** @type {any} */ let baked = null;
const bake = () => { baked = bakeScene({ layers: B.stack.layers, stages: HERO ? [...B.stages, heroStage] : B.stages, view: [W, H], size: [W, H], seed: B.seed ?? 7 }); };
const shownLayers = () => { const keep = new Set(ORDER.slice(0, cut + 1)); if (HERO) keep.add('surface'); return { ...baked, layers: baked.layers.filter((/** @type {any} */ l) => keep.has(l.name)) }; };

/** @param {any} app */
const scene = (app) => ({
  camera: { x: 0, y: 0 },
  enter() {
    bake();
    app.renderer.setEnvironment(ENV);
    app.renderer.preloadPalette('son');
    app.setLayers(shownLayers());
  },
  /** @param {any} r */
  render(r) { for (const l of B.lights || []) r.addLight(l); },
  inspect: () => ({ biome: BIOME, layers: ORDER, palette: budget.count }),
  boxes: () => (HERO ? [{ name: 'son', x: (B.hero?.[0] ?? W / 2) - 12, y: (B.hero?.[1] ?? H - 70) - 56, w: 24, h: 56 }] : []),
});

const app = await createApp({ canvas: /** @type {HTMLCanvasElement} */ (document.getElementById('view')), width: W, height: H,
  seed: B.seed ?? 7, rendererOptions: { depth: B.stack.depth }, scenes: { main: scene }, initial: 'main' });
const px = /** @type {any} */ (globalThis).__px;
if (px) {
  px.son = () => ({ order: ORDER, parallax: Object.fromEntries(B.stack.layers.map((/** @type {any} */ l) => [l.name, Array.isArray(l.parallax) ? l.parallax[0] : l.parallax])), manifest: B.manifest || {}, anims: B.anims || [], frames: B.frames || 8 });
  // exporter hooks: re-bake at another animation phase, show the layers up to one, read one layer's coverage
  px.sonFrame = (/** @type {number} */ k) => { B = mod.default({ W, H, S, frame: k, stage: STAGE, restored: RESTORED }); bake(); app.setLayers(shownLayers()); return true; };
  px.sonUpto = (/** @type {string} */ name) => { cut = ORDER.indexOf(name); app.setLayers(shownLayers()); return cut; };
  px.sonMask = (/** @type {string} */ name) => { const pb = baked.buffers[name]; if (!pb) return ''; const n = W * H, m = new Uint8Array(n); for (let i = 0; i < n; i++) m[i] = pb.aux[i * 4] ? 255 : 0; let s = ''; for (let i = 0; i < n; i += 8192) s += String.fromCharCode.apply(null, Array.from(m.subarray(i, i + 8192))); return btoa(s); };
}
app.start();
