// Đốm tròn mềm cho bụi, phấn hoa, tàn lửa, giọt nước → Art/Decor/Mote.png
import path from 'node:path'; import { fileURLToPath } from 'node:url';
import { Buf } from './lib/sky.mjs';
const N = 32, b = new Buf(N, N);
for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) { const d = Math.hypot(x - 15.5, y - 15.5) / 15.5; if (d < 1) b.px(x, y, 1, 1, 1, Math.min(1, Math.pow(1 - d, 1.4) * 1.9)); }
b.save(path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../Assets/_Project/Art/Decor/Mote.png'), false);
