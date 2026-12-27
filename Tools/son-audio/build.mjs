// node Tools/son-audio/build.mjs [sfx|music|voice] [tên khóa chứa chữ này]  → Assets/_Project/Audio/Generated
// Chia việc cho vài tiến trình con nên cả bộ xong trong khoảng một phút. File của Phi trong Audio/Source luôn được ưu tiên hơn file ở đây.
import path from 'node:path'; import fs from 'node:fs'; import { fileURLToPath } from 'node:url'; import { Worker, isMainThread, parentPort, workerData } from 'node:worker_threads';
import { rms, peak } from './dsp.mjs';
import { writeFlac } from './flac.mjs';
import * as sfx from './sfx.mjs'; import * as music from './music.mjs';
const here = path.dirname(fileURLToPath(import.meta.url)), OUT = path.resolve(here, '../../Assets/_Project/Audio/Generated');
const voice = fs.existsSync(path.join(here, 'voice.mjs')) ? await import('./voice.mjs') : null;

function run([kind, key, arg]) {
  let file, ch, sr;
  if (kind === 'sfx') { ch = [sfx.render(key, arg)]; sr = sfx.SR; const a = sfx.SFX[key]; file = `SFX/${a.dir}/${key}${a.n > 1 ? '_' + (arg + 1) : ''}.flac`; }
  else if (kind === 'music') { ch = music.renderLayer(key, arg); sr = music.SR; file = `Music/${music.layerKey(key, arg)}.flac`; }
  else { ch = [voice.render(arg)]; sr = voice.SR; file = `Voice/${key}.flac`; }
  const wrote = writeFlac(path.join(OUT, file), ch, sr);
  return { file, sec: ch[0].length / sr, rms: 20 * Math.log10(rms(ch) + 1e-9), peak: peak(ch), wrote, bad: ch.some((c) => c.some((v) => !Number.isFinite(v))) };
}
if (!isMainThread) { parentPort.on('message', (j) => { if (!j) process.exit(0); try { parentPort.postMessage(run(j)); } catch (e) { parentPort.postMessage({ file: j.join('.'), error: e.stack }); } }); parentPort.postMessage(null); }
else {
  const [kind, filter = ''] = process.argv.slice(2).filter((a) => a !== '-v'), jobs = [];
  if (!kind || kind === 'music') for (const k in music.MUSIC) for (const l in music.MUSIC[k].layers) jobs.push(['music', k, l]);
  if (!kind || kind === 'sfx') for (const k in sfx.SFX) for (let v = 0; v < sfx.SFX[k].n; v++) jobs.push(['sfx', k, v]);
  if (voice && (!kind || kind === 'voice')) for (const l of voice.lines()) jobs.push(['voice', l.key, l]);
  const todo = jobs.filter((j) => j[1].includes(filter)), total = todo.length, res = [], t0 = Date.now(), n = Math.min(8, total);
  await Promise.all(Array.from({ length: n }, () => new Promise((ok) => { const w = new Worker(fileURLToPath(import.meta.url)); w.on('message', (m) => { if (m) { res.push(m); if (m.error) console.error('LỖI', m.file, m.error); } w.postMessage(todo.shift() || null); }); w.on('exit', ok); })));
  for (const r of res) if (r.bad || r.rms < -45 || r.peak > 1) console.log('KIỂM TRA', r);
  if (process.argv.includes('-v')) for (const r of res.sort((a, b) => a.file.localeCompare(b.file))) console.log(r.file.padEnd(46), (r.sec ?? 0).toFixed(1) + 's', (r.rms ?? 0).toFixed(1) + 'dB', (r.peak ?? 0).toFixed(2));
  // dọn file sinh ra từ công thức đã bỏ
  if (!filter) { const keep = new Set(res.map((r) => path.join(OUT, r.file))); const dirs = kind ? [{ sfx: 'SFX', music: 'Music', voice: 'Voice' }[kind]] : ['SFX', 'Music', ...(voice ? ['Voice'] : [])]; for (const d of dirs) for (const f of fs.readdirSync(path.join(OUT, d), { recursive: true })) { const p = path.join(OUT, d, f); if (p.endsWith('.flac') && !keep.has(p)) { fs.rmSync(p); fs.rmSync(p + '.meta', { force: true }); console.log('bỏ', f); } } }
  console.log(`${res.length}/${total} file, ${res.filter((r) => r.wrote).length} file mới, ${(res.reduce((s, r) => s + (r.sec || 0), 0) / 60).toFixed(1)} phút âm thanh, ${((Date.now() - t0) / 1000).toFixed(0)} giây`);
}
