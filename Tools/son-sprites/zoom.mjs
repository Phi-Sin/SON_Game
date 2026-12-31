// xem phóng to: node zoom.mjs actor out.png scale clip:frame clip:frame ...
import { contact } from './lib/sheet.mjs'; import { crisp } from '../son-art/lib/pixel.mjs';
const [a, out, sc, ...l] = process.argv.slice(2); const m = await import(`./actors/${a}.mjs`), cache = {};
const per = 6, cs = l.map((q) => { const [n, i] = q.split(':'); return (cache[n] ??= m.CLIPS[n].make().map((c) => crisp(c)))[+i]; }), rows = [];
for (let i = 0; i < cs.length; i += per) rows.push(cs.slice(i, i + per));
contact(out, rows, +sc);
