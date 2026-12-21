// node tools/look.mjs <biome> [--views final,light,albedo] [--extra "hero=1&stage=3"] [--out shots/x.png] [--scale 1]
// Renders one vista on the discrete GPU (the integrated one cannot link the composite shader) and writes the views.
import fs from 'node:fs';
import path from 'node:path';
import { launch } from 'file:///C:/Users/Phi/.claude/skills/pixelcore/scripts/harness.mjs';

const argv = process.argv.slice(2);
const biome = argv[0];
const opt = (k, d) => { const i = argv.indexOf('--' + k); return i >= 0 ? argv[i + 1] : d; };
const views = opt('views', 'final').split(',');
const extra = opt('extra', 'hero=1');
const out = opt('out', `shots/${biome}.png`);
const scale = Number(opt('scale', '1'));
process.env.CHROME ||= 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe';
const page = await launch({ width: 960, height: 540, base: `http://localhost:${process.env.PX_PORT || 8126}`, args: ['--force_high_performance_gpu'], gpu: process.env.SON_GPU || 'vulkan', quiet: true, print: (l) => { if (/error|warn/i.test(l)) console.log(l); } });
try {
  await page.goto(`index.html?biome=${biome}&paused=1&nohud=1&mute=1&${extra}`, { timeout: 120000 });
  await page.waitFor('window.__px && __px.ready', { timeout: 120000 });
  fs.mkdirSync(path.dirname(out), { recursive: true });
  for (const v of views) {
    const f = v === 'final' ? out : out.replace(/\.png$/, `_${v}.png`);
    await page.capture(v, f, scale);
    console.log('wrote', f);
  }
  console.log(JSON.stringify(await page.eval('__px.state()')));
} finally { await page.close(); }
