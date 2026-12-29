// Ghép story.txt + ui.txt thành Data/Story/english.json và báo câu truyện nào chưa có tiếng Anh.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
const here = path.dirname(fileURLToPath(import.meta.url)), root = path.join(here, '../..');
const map = new Map(), bad = [];
for (const f of ['story.txt', 'ui.txt'])
  fs.readFileSync(path.join(here, f), 'utf8').split(/\r?\n/).forEach((l, i) => {
    if (!l || l[0] === '#') return;
    const [vi, en, more] = l.split(' ⇒ ');
    if (!en || more) { bad.push(`${f}:${i + 1} sai dạng`); return; }
    const a = vi.replaceAll('\\n', '\n'), b = en.replaceAll('\\n', '\n');
    if (map.has(a) && f === 'story.txt' && map.get(a) !== b) bad.push(`${f}:${i + 1} trùng, khác nghĩa: ${vi}`);
    if (!map.has(a)) map.set(a, b); // câu truyện có trước nên thắng
    const keys = s => (s.match(/\{[^{}]+\}/g) || []).sort().join();
    if (keys(a) !== keys(b)) bad.push(`${f}:${i + 1} lệch phím: ${vi}`);
    if (a.split('|').length !== b.split('|').length) bad.push(`${f}:${i + 1} lệch dấu |: ${vi}`);
  });
const story = JSON.parse(fs.readFileSync(path.join(root, 'Assets/_Project/Data/Story/chapter1.json'), 'utf8'));
const shown = new Set(['text', 'title', 'name', 'hint', 'label', 'who', 'question', 'options']);
(function walk(o, k) {
  if (typeof o === 'string') { if (shown.has(k) && /[À-ỹĐđ]/.test(o) && !map.has(o)) bad.push('chưa dịch: ' + o); return; }
  if (Array.isArray(o)) o.forEach(x => walk(x, k)); else if (o) for (const q in o) walk(o[q], q);
})(story, '');
fs.writeFileSync(path.join(root, 'Assets/_Project/Data/Story/english.json'), JSON.stringify({ vi: [...map.keys()], en: [...map.values()] }, null, 0).replaceAll('","', '",\n"') + '\n');
console.log(`${map.size} câu tiếng Anh, ${bad.length} chỗ cần xem`);
if (bad.length) { console.log(bad.slice(0, 40).join('\n')); process.exitCode = 1; }
