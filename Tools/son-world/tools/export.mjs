// node tools/export.mjs <biome> --out <dir> [--name Biome_Hoa] [--extra "stage=2"] [--preview shots/x.png]
// Exports one vista as Unity parallax layers (manifest.json v2, read by SON/World/Import World Manifest):
//   <layer>.png      each plane lit, hazed and palette-snapped as in the full frame, alpha = the plane's own px
//   anim_<name>.png  a horizontal strip of FRAMES phases of the px that move (lava pulses, flames, plumes …);
//                    those px are cleared from the still layer so nothing ghosts underneath
//   manifest.json    layers, animations, lights, emitters (Unity adds the live particles and glow lights)
// One page load: the page re-bakes each phase in place (__px.sonFrame) and shows the layers up to one (__px.sonUpto).
import fs from 'node:fs';
import path from 'node:path';
import { launch } from 'file:///C:/Users/Phi/.claude/skills/pixelcore/scripts/harness.mjs';
import { encodePNG, decodePNG } from 'file:///C:/Users/Phi/.claude/skills/pixelcore/scripts/lib/png.mjs';

const argv = process.argv.slice(2);
const biome = argv[0];
const opt = (k, d) => { const i = argv.indexOf('--' + k); return i >= 0 ? argv[i + 1] : d; };
const out = opt('out');
const name = opt('name', biome);
const extra = opt('extra', '');
const preview = opt('preview', '');
if (!biome || !out) { console.error('usage: export.mjs <biome> --out <dir> [--name N] [--extra q] [--preview f]'); process.exit(2); }
process.env.CHROME ||= 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe';

const W = 960, H = 540, N = W * H;
const t0 = Date.now();
const log = (...a) => console.log(`[${((Date.now() - t0) / 1000).toFixed(0)}s]`, ...a);
const page = await launch({ width: W, height: H, base: `http://localhost:${process.env.PX_PORT || 8126}`, args: ['--force_high_performance_gpu'], gpu: process.env.SON_GPU || 'vulkan', quiet: true, print: (l) => { if (/error|exception/i.test(l) && !/GL Driver/.test(l)) console.log(l); } });
try {
  await page.goto(`index.html?biome=${biome}&paused=1&nohud=1&mute=1&hero=0${extra ? '&' + extra : ''}`, { timeout: 180000 });
  await page.waitFor('window.__px && __px.ready', { timeout: 180000 });
  const info = await page.eval('__px.son()');
  const FR = info.frames || 8;
  if (preview) await page.capture('final', preview, 1);

  /** the lit px of one layer, alone: RGBA, alpha = its coverage */
  const grab = async (layer) => {
    await page.eval(`__px.sonUpto(${JSON.stringify(layer)})`);
    const img = decodePNG(await page.capture('final'));
    const b64 = await page.eval(`__px.sonMask(${JSON.stringify(layer)})`, { timeout: 60000 });
    const m = Buffer.from(b64, 'base64');
    const d = new Uint8Array(N * 4);
    for (let i = 0; i < N; i++) {
      if (layer !== 'sky' && !m[i]) continue;
      d[i * 4] = img.data[i * 4]; d[i * 4 + 1] = img.data[i * 4 + 1]; d[i * 4 + 2] = img.data[i * 4 + 2]; d[i * 4 + 3] = 255;
    }
    return d;
  };

  const layers = info.order.filter((l) => l !== 'surface');
  /** @type {Record<string, Uint8Array>} */ const still = {};
  for (const l of layers) { still[l] = await grab(l); log('layer', l); }

  // animation phases: frame k of FR for every layer an anim sits on
  const animLayers = [...new Set(info.anims.map((a) => a.layer))];
  /** @type {Record<string, Uint8Array[]>} */ const phases = {};
  for (const l of animLayers) phases[l] = [still[l]];
  for (let k = 1; k < FR && animLayers.length; k++) {
    await page.eval(`__px.sonFrame(${k})`, { timeout: 180000 });
    for (const l of animLayers) phases[l].push(await grab(l));
    log('frame', k);
  }

  fs.mkdirSync(out, { recursive: true });
  const animations = [];
  for (const a of info.anims) {
    const P = phases[a.layer], [bx, by, bw, bh] = a.box;
    let x0 = W, y0 = H, x1 = -1, y1 = -1;
    const moved = new Uint8Array(N);
    for (let y = Math.max(0, by); y < Math.min(H, by + bh); y++) for (let x = Math.max(0, bx); x < Math.min(W, bx + bw); x++) {
      const i = (y * W + x) * 4;
      for (let k = 1; k < FR; k++) {
        const f = P[k];
        if (f[i] !== P[0][i] || f[i + 1] !== P[0][i + 1] || f[i + 2] !== P[0][i + 2] || f[i + 3] !== P[0][i + 3]) {
          moved[y * W + x] = 1; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; break;
        }
      }
    }
    if (x1 < 0) { log('anim', a.name, 'has no moving px: skipped'); continue; }
    const w = x1 - x0 + 1, h = y1 - y0 + 1;
    if (w * FR > 8192) log('WARN anim', a.name, `strip ${w * FR}px wide (> 8192)`);
    const sheet = new Uint8Array(w * FR * h * 4);
    for (let k = 0; k < FR; k++) for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
      const s = ((y0 + y) * W + x0 + x) * 4, d = (y * w * FR + k * w + x) * 4;
      sheet.set(P[k].subarray(s, s + 4), d);
    }
    // the still layer loses the moving px (the strip draws them in every phase)
    for (let i = 0; i < N; i++) if (moved[i]) still[a.layer][i * 4 + 3] = 0;
    fs.writeFileSync(path.join(out, `anim_${a.name}.png`), encodePNG({ width: w * FR, height: h, data: sheet }));
    animations.push({ name: a.name, src: `anim_${a.name}.png`, x: x0, y: y0, w, h, frames: FR, fps: a.fps || 8, after: a.layer });
    log('anim', a.name, `${w}x${h} at ${x0},${y0}`);
  }

  const mlayers = [];
  for (const l of layers) {
    const d = still[l];
    let any = false; for (let i = 3; i < d.length; i += 4) if (d[i]) { any = true; break; }
    if (!any) continue;
    fs.writeFileSync(path.join(out, `${l}.png`), encodePNG({ width: W, height: H, data: d }));
    mlayers.push({ name: l, src: `${l}.png`, group: l, depth: info.parallax?.[l] ?? 0, drift: info.manifest.drift?.[l] ?? 0 });
  }
  const M = info.manifest;
  const manifest = { name, version: 2, size: [W, H], pixelsPerUnit: 16, sun: M.sun, hero: M.hero, focus: M.focus,
    layers: mlayers, animations, lights: M.lights || [], emitters: M.emitters || [], ...(M.rays ? { rays: M.rays } : {}) };
  fs.writeFileSync(path.join(out, 'manifest.json'), JSON.stringify(manifest, null, 2));
  log('wrote', out, mlayers.length, 'layers,', animations.length, 'animations');
} finally { await page.close(); }
