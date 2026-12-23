// Bản đồ ô 2x2 u. y hướng LÊN. '#': đất · '.': trống có tường nền · ' ': trống nhìn ra nền xa · '-': bệ mỏng một chiều
// '^': gai sàn · 'v': gai trần · '~': dịch độc
export const TILE = 2;
const hash = (x, y = 0, s = 0) => { let n = (Math.imul(x | 0, 374761393) + Math.imul(y | 0, 668265263) + Math.imul(s | 0, 1274126177)) | 0; n = Math.imul(n ^ (n >>> 13), 1274126177); return ((n ^ (n >>> 16)) >>> 0) / 4294967296; };
export { hash };
const PAD = 100, PADY = 20; // vẽ thoải mái ngoài khung, lúc xuất thì cắt sát phần dùng
export class Canvas {
  constructor(name, w, h, o) { Object.assign(this, { name, w, h, air: '.', ...o }); this.w = w += 260; this.h = h += 60; this.g = Array.from({ length: h }, () => Array(w).fill('#')); this.ents = []; this.rooms = []; this.n = 0; }
  at(x, y) { x += PAD; y += PADY; return y < 0 || x < 0 || x >= this.w || y >= this.h ? '#' : this.g[y][x]; }
  set(x, y, c) { x += PAD; y += PADY; if (x >= 0 && y >= 0 && x < this.w && y < this.h) this.g[y][x] = c; }
  fill(x, y, w, h, c) { for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) this.set(x + i, y + j, c); return this; }
  hole(x, y, w, h, c = this.air) { return this.fill(x, y, w, h, c); }
  sol(x, y, w, h) { return this.fill(x, y, w, h, '#'); }
  /** Cửa sổ: chỗ trống có tường nền thành chỗ nhìn ra ngoài. */
  win(x, y, w, h) {
    if (h < 6 || w > 90) { for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) if (this.at(x + i, y + j) === '.') this.set(x + i, y + j, ' '); return this; }
    const n = Math.max(1, Math.round((w + 1) / 9)), bw = Math.floor((w - (n - 1)) / n); // chia thành các ô vòm, trụ dày 1 ô
    for (let k = 0; k < n; k++) for (let v = 0; v < h; v += 15) { const hh = h - v < 20 ? h - v : 14; this.arch(x + k * (bw + 1), y + v, k === n - 1 ? w - k * (bw + 1) : bw, hh); if (hh === h - v) break; }
    return this;
  }
  /** Tường nền đổ nát: khoét mảng lớn nham nhở theo nhiễu, càng cao càng thủng nhiều, chân tường còn lại lởm chởm. */
  ruin({ seed = 1, cell = 8, bias = 0.02 } = {}) {
    const n2 = (x, y) => { const X = x / cell, Y = y / (cell * 0.8), i = Math.floor(X), j = Math.floor(Y), f = (t) => t * t * (3 - 2 * t), a = f(X - i), b = f(Y - j), h = (p, q) => hash(p, q, seed); return (h(i, j) * (1 - a) + h(i + 1, j) * a) * (1 - b) + (h(i, j + 1) * (1 - a) + h(i + 1, j + 1) * a) * b; };
    const cut = [];
    for (let x = -PAD; x < this.w - PAD; x++) for (let y = -PADY + 1, up = 0; y < this.h - PADY; y++) {
      const ch = this.at(x, y); if (ch === '#') { up = 0; continue; } up++;
      if (ch === '.' && n2(x, y) + bias * Math.min(up, 14) + (hash(x, y, seed + 7) - 0.5) * 0.06 > 0.56 && up > 1 + Math.floor(hash(Math.floor(x / 2), 0, seed + 3) * 3)) cut.push([x, y]);
    }
    for (const [x, y] of cut) this.set(x, y, ' '); return this;
  }
  /** Hàng cửa sổ vòm trên các mảng tường rộng. */
  arches({ every = 15, w = 7, h = 9, lift = 4, seed = 1 } = {}) {
    for (const [x0, y, n] of this.floorRuns()) for (let x = Math.ceil(x0 / every) * every + 2; x + w < x0 + n; x += every) {
      const H = h + Math.floor(hash(x, y, seed) * 3); let ok = true;
      for (let j = -1; j <= H && ok; j++) for (let i = -1; i <= w; i++) if (!'.-'.includes(this.at(x + i, y + lift + j))) { ok = false; break; }
      if (ok) this.arch(x, y + lift, w, H);
    }
    return this;
  }
  arch(x, y, w, h) { for (let j = 0; j < h; j++) { const t = h - 1 - j, cut = t === 0 ? Math.min(2, (w - 1) >> 1) : t === 1 ? 1 : 0; for (let i = cut; i < w - cut; i++) if (this.at(x + i, y + j) === '.') this.set(x + i, y + j, ' '); } return this; }
  wall(x, y, w, h) { for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) if (this.at(x + i, y + j) === ' ') this.set(x + i, y + j, '.'); return this; }
  plat(x, y, w) { for (let i = 0; i < w; i++) if (this.at(x + i, y) !== '#') this.set(x + i, y, '-'); return this; }
  spike(x, y, w) { for (let i = 0; i < w; i++) if ('. '.includes(this.at(x + i, y))) this.set(x + i, y, '^'); return this; }
  cspike(x, y, w) { for (let i = 0; i < w; i++) if ('. '.includes(this.at(x + i, y))) this.set(x + i, y, 'v'); return this; }
  tox(x, y, w, h) { for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) if ('. '.includes(this.at(x + i, y + j))) this.set(x + i, y + j, '~'); return this; }
  /** Vật thể: x là ô (tâm ô), y là ô mà chân đứng trong đó. */
  e(t, x, y, o = {}) { const e = { t, id: o.id ?? `${t}_${++this.n}`, x: +((x + 0.5) * TILE).toFixed(3), y: +(y * TILE).toFixed(3), ...o }; this.ents.push(e); return e; }
  room(name, x, y, w, h) { this.rooms.push({ name, x: x * TILE, y: y * TILE, w: w * TILE, h: h * TILE }); return this; }
  /**
   * Chạy dọc: vẽ nền theo chuỗi lệnh. x,y = ô đầu và cao độ sàn (ô trống đầu tiên trên sàn).
   * fN phẳng · uN/dN lên/xuống bậc · gN^ gN~ gN. hố N ô (gai, độc, sâu; thêm /k = sâu k) · cN đổi chiều cao thông thủy
   * pN+H bệ mỏng dài N cao H trên sàn, bắt đầu ở con trỏ · bN+H khối đặc dày 1 · tN khối đặc cao N tại chỗ (1 ô)
   * @kind[:k=v,k=v] vật thể tại con trỏ (cộng dx bằng @kind>3, cao h bằng @kind^2; >3 và ^2 cũng đặt được ở cuối lệnh)
   */
  run(x, y, s, { dir = 1, clear = 8, deep = 4 } = {}) {
    let c = clear; const y0 = y;
    const X = (i, n = 1) => (dir > 0 ? x + i : x - i - n + 1);
    for (const tk of s.trim().split(/\s+/)) {
      const k = tk[0], m = tk.slice(1);
      if (k === 'f') { const n = +m; this.hole(X(0, n), y, n, c); const b = Math.max(0, Math.min(y, y0) - 5); this.sol(X(0, n), b, n, y - b); x += n * dir; }
      else if (k === 'u') y += +m; else if (k === 'd') { this.hole(X(0), y - +m, 1, +m); y -= +m; }
      else if (k === 'c') c = +m;
      else if (k === 'g') { const [, n, ch, dp] = m.match(/^(\d+)([\^~.])(?:\/(\d+))?$/), N = +n, D = +(dp ?? deep); this.hole(X(0, N), y - D, N, c + D); { const b = Math.max(0, y - D - 3); this.sol(X(0, N), b, N, y - D - b); } if (ch === '^') this.spike(X(0, N), y - D, N); if (ch === '~') this.tox(X(0, N), y - D, N, Math.max(1, D - 1)); x += N * dir; }
      else if (k === 'p' || k === 'b') { const [n, h] = m.split('+').map(Number); this.later ??= []; this.later.push([k, X(0, n), y + h - 1, n]); }
      else if (k === 't') this.later = [...(this.later ?? []), ['t', X(0), y, +m]];
      else if (k === '@') { const [head, args] = m.split(':'), mm = head.match(/^([a-z_0-9]+)(?:>(-?[\d.]+))?(?:\^(-?[\d.]+))?$/i), o = {}; if (!mm) throw new Error('lệnh sai ' + tk); for (const kv of (args ?? '').split(',').filter(Boolean)) { let [a, b] = kv.split('='); const q = b?.match(/^(.*?)(?:>(-?[\d.]+))?(?:\^(-?[\d.]+))?$/); if (q) { b = q[1]; if (q[2]) mm[2] = q[2]; if (q[3]) mm[3] = q[3]; } o[a] = b === undefined ? true : isNaN(+b) ? b : +b; } this.e(mm[1], x + dir * +(mm[2] ?? 0), y + +(mm[3] ?? 0), o); }
      else throw new Error('lệnh lạ ' + tk);
    }
    for (const [k, a, b, n] of this.later ?? []) { if (k === 'p') this.plat(a, b, n); else if (k === 'b') this.sol(a, b, n, 1); else this.sol(a, b, 1, n); }
    this.later = null;
    return [x, y];
  }
  /** Giếng leo bằng bệ so le: mỗi bệ cao thêm `rise` ô. Trả về cao độ bệ cuối. */
  zig(x, y, w, h, { rise = 2, len = Math.ceil(w * 0.5), side = 0, solid = false } = {}) {
    this.hole(x, y, w, h); let s = side, yy = y + rise - 1;
    for (; yy < y + h - 3; yy += rise) { const px = s ? x + w - len : x; if (solid) this.sol(px, yy, len, 1); else this.plat(px, yy, len); s ^= 1; }
    return yy - rise + 1;
  }
  /** Ban công: bệ mỏng hai bậc trên các dải sàn dài, vài chỗ có quặng, để phòng có tầng trên. */
  ledges({ seed = 1, chance = 0.6, ore = 0.35 } = {}) {
    const bad = ['saw', 'press', 'magnet', 'vent', 'gate', 'zone', 'exit', 'boss', 'trial', 'forge', 'npc'];
    for (const [x, y, n] of this.floorRuns()) { if (n < 10) continue; for (let i = 2; i + 9 < n; i += 11) {
      if (hash(x + i, y, seed) > chance) continue; let ok = true;
      for (let a = -1; a < 11 && ok; a++) for (let b = 0; b < 8; b++) if (!'. '.includes(this.at(x + i + a, y + b))) { ok = false; break; }
      if (!ok || this.ents.some((e) => bad.includes(e.t) && Math.abs(e.x / 2 - x - i - 4) < 8 + (e.w ? e.w / 2 : 0) && Math.abs(e.y / 2 - y) < 9)) continue;
      const f = hash(x + i, y, seed + 1) > 0.5; this.plat(x + i + (f ? 5 : 0), y + 1, 4); this.plat(x + i + (f ? 0 : 5), y + 3, 4);
      if (hash(x + i, y, seed + 2) < ore) this.e('ore', x + i + (f ? 1 : 6), y + 4, { n: 1 + Math.round(hash(x, y, seed + 3)) });
    } } return this;
  }
  floorRuns() { const r = []; for (let y = -PADY + 1; y < this.h - PADY; y++) for (let x = -PAD; x < this.w - PAD; x++) { if ('. '.includes(this.at(x, y)) && this.at(x, y - 1) === '#') { let n = 0; while ('. '.includes(this.at(x + n, y)) && this.at(x + n, y - 1) === '#') n++; r.push([x, y, n]); x += n; } } return r; }
  headroom(x, y) { let n = 0; while (n < 20 && '. -'.includes(this.at(x, y + n))) n++; return n; }
  /** Rải đạo cụ trang trí (không va chạm) trên các dải sàn, tránh vật thể chơi. */
  deco(list, { every = 5, seed = 1, front = 0.12 } = {}) {
    for (const [x, y, n] of this.floorRuns()) for (let i = 1; i < n - 1; i++) {
      if (hash(x + i, y, seed) > 1 / every) continue; const wx = (x + i + 0.5) * TILE, wy = y * TILE;
      if (this.ents.some((e) => Math.abs(e.x - wx) < (e.t === 'prop' ? 5 : 3.4) && Math.abs(e.y - wy) < 3)) continue;
      const room = this.headroom(x + i, y), ok = list.filter((p) => p[1] <= room); if (!ok.length) continue;
      const p = ok[Math.floor(hash(x + i, y, seed + 1) * ok.length)];
      this.e('prop', x + i, y, { name: p[0], flip: hash(x + i, y, seed + 2) > 0.5, order: -30, z: +(0.6 + hash(x + i, y, seed + 3) * 1.6).toFixed(2) });
    }
    return this;
  }
  /** Đèn theo trần và sàn, cách đều. */
  lights({ lamp = 13, hang = 11, seed = 5 } = {}) {
    for (const [x, y, n] of this.floorRuns()) for (let i = 2; i < n - 1; i++) if ((x + i + lamp * 20) % lamp === 3 && this.headroom(x + i, y) >= 4 && !this.ents.some((e) => e.t !== 'prop' && Math.abs(e.x - (x + i + 0.5) * TILE) < 3 && Math.abs(e.y - y * TILE) < 3)) this.e('lamp', x + i, y);
    for (let y = -PADY + 4; y < this.h - PADY - 1; y++) for (let x = -PAD + 1; x < this.w - PAD - 1; x++) if ((x + y + hang * 40) % hang === 5 && this.at(x, y) === '.' && this.at(x, y + 1) === '#' && this.at(x, y - 2) === '.' && this.at(x, y - 3) === '.' && hash(x, y, seed) > 0.4) this.e('hang', x, y + 1);
    return this;
  }
  crop() {
    let a = 1e9, b = -1, c = 1e9, d = -1; this.g.forEach((r, y) => r.forEach((v, x) => { if (v !== '#') { a = Math.min(a, x); b = Math.max(b, x); c = Math.min(c, y); d = Math.max(d, y); } }));
    a = Math.max(0, a - 6); b = Math.min(this.w - 1, b + 6); c = Math.max(0, c - 7); d = Math.min(this.h - 1, d + 5);
    this.g = this.g.slice(c, d + 1).map((r) => r.slice(a, b + 1)); this.w = b - a + 1; this.h = d - c + 1; const dx = (PAD - a) * TILE, dy = (PADY - c) * TILE, W = this.w * TILE, H = this.h * TILE;
    for (const e of this.ents) { e.x += dx; e.y += dy; if (e.x0 !== undefined) { e.x0 += dx; e.x1 += dx; } }
    this.rooms = this.rooms.map((r) => { const x0 = Math.max(0, r.x + dx), y0 = Math.max(0, r.y + dy), x1 = Math.min(W, r.x + r.w + dx), y1 = Math.min(H, r.y + r.h + dy); return { name: r.name, x: x0, y: y0, w: x1 - x0, h: y1 - y0 }; });
    return this;
  }
  json() { return { name: this.name, theme: this.theme, backdrop: this.backdrop, title: this.title, music: this.music, tint: this.tint ?? '#ffffff', ambient: this.ambient ?? 0.75, w: this.w, h: this.h, rows: this.g.map((r) => r.join('')), rooms: this.rooms, ents: this.ents }; }
}
