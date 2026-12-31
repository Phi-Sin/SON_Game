// node Tools/son-story/build.mjs → ghi NPC, nhiệm vụ, câu đố, lời Lép và phân cảnh vào Assets/_Project/Data/Story/chapter1.json.
// Phần gốc (intro, ending, texts, dialogs cũ) giữ nguyên; mục cùng id thì thay. Sửa lời thoại mới ở story.mjs rồi chạy lại.
import fs from 'node:fs'; import path from 'node:path'; import { fileURLToPath } from 'node:url';
import * as K from './story.mjs'; import { CAST, beat } from './cast.mjs'; import * as moc from './moc.mjs'; import * as tho from './tho.mjs'; import * as thuy from './thuy.mjs'; import * as hoa from './hoa.mjs'; import * as loi from './loi.mjs'; import * as vay from './vay.mjs'; import * as den from './den.mjs'; import * as cancu from './cancu.mjs';
// chương 1 giữ ở story.mjs, mỗi vùng sau một file cùng dạng; gộp theo đúng thứ tự chương
const R = [K, moc, tho, thuy, hoa, loi, vay, den, cancu], obj = (k) => Object.assign({}, ...R.map((r) => r[k] ?? {})), arr = (k) => R.flatMap((r) => r[k] ?? []);
const S = { texts: obj('texts'), dialogs: obj('dialogs'), scenes: obj('scenes'), npcs: K.npcs.map((n) => { const more = R.slice(1).reverse().flatMap((r) => r.moreTalks?.[n.id] ?? []); return { ...n, talks: [...more, ...n.talks] }; }).concat(R.slice(1).flatMap((r) => r.npcs ?? [])), quests: arr('quests'), tips: arr('tips'), quizzes: arr('quizzes') };
const file = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../Assets/_Project/Data/Story/chapter1.json');
const j = JSON.parse(fs.readFileSync(file, 'utf8'));
const merge = (old = [], add) => { const m = new Map(old.map((o) => [o.id, o])); for (const a of add) m.set(a.id, a); return [...m.values()]; };
j.texts = merge(j.texts, Object.entries(S.texts).map(([id, text]) => ({ id, text })));
j.dialogs = merge(j.dialogs, Object.entries(S.dialogs).map(([id, lines]) => ({ id, lines: lines.map((l) => { const [who, text, face] = l; return face ? { who, text, face } : { who, text }; }) })));
j.npcs = merge(j.npcs, S.npcs).map(({ voice, ...n }) => ({ id: n.id, name: n.name, beat: beat(n.id), talks: n.talks })); delete j.bosses; j.cast = Object.entries(CAST).map(([id, name]) => ({ id, name, beat: beat(id) })); j.quests = merge(j.quests, S.quests);
j.endings = R.slice(1).flatMap((r) => r.endings ?? []); j.tips = S.tips; j.quizzes = S.quizzes; j.scenes = Object.entries(S.scenes).map(([id, beats]) => ({ id, beats }));
fs.writeFileSync(file, JSON.stringify(j, null, 1) + '\n');
console.log(`${j.npcs.length} nhân vật, ${j.quests.length} nhiệm vụ, ${j.dialogs.length} đoạn thoại, ${j.tips.length} câu Lép, ${j.scenes.length} phân cảnh`);
