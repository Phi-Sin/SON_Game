#!/usr/bin/env node
// Xuất hiệu ứng pixelfx thành sprite sheet cho Unity (Assets/_Project/Art/VFX/Generated).
//
//   node Tools/pixelfx/export.mjs                 tất cả mục trong vfx.json
//   node Tools/pixelfx/export.mjs kim_slash crit   vài mục
//   node Tools/pixelfx/export.mjs --review DIR     chỉ vẽ contact sheet để xem (không ghi vào Assets)
//
// Cần một bản pixelfx (MIT) cạnh repo: E:\Code\pixelfx, hoặc đặt PIXELFX_DIR.
// Unity nhập bằng SON/VFX/Import Pixelfx Sheets (Editor/VFX/PixelfxImporter.cs).

import { readFileSync, mkdirSync } from "node:fs";
import { dirname, join, resolve } from "node:path";
import { fileURLToPath, pathToFileURL } from "node:url";

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, "..", "..");
const pfx = resolve(process.env.PIXELFX_DIR ?? join(repo, "..", "pixelfx"));
const { loadEffect, renderFrames, contactSheet, spriteSheet, save } = await import(pathToFileURL(join(pfx, "tools", "lib", "fxlib.mjs")).href);

const { encodePNG } = await import(pathToFileURL(join(pfx, "tools", "lib", "png.mjs")).href);
const { FONTS } = await import(pathToFileURL(join(pfx, "src", "core", "font.js")).href);

const cfg = JSON.parse(readFileSync(join(here, "vfx.json"), "utf8"));
const args = process.argv.slice(2);
let review = null;
const names = [];
for (let i = 0; i < args.length; i++) {
  if (args[i] === "--review") review = resolve(args[++i]);
  else names.push(args[i]);
}
const out = join(repo, "Assets", "_Project", "Art", "VFX", "Generated");
mkdirSync(out, { recursive: true });

// Chữ số pixel cho số sát thương (font "big" 5x7 của pixelfx): chữ trắng, đáy hơi xám, viền tối 1 px.
// Tô màu theo hệ ở Unity bằng SpriteRenderer.color.
function buildDigits() {
  const chars = "0123456789+-!", F = FONTS.big, H = F.h + 2, cells = [];
  let W = 0;
  for (const ch of chars) { const g = F.glyphs[ch]; cells.push({ ch, g, x: W, w: g.w + 2 }); W += g.w + 2 + 1; }
  const px = new Uint8Array(W * H * 4);
  const put = (x, y, c) => { const i = (y * W + x) * 4; px.set(c, i); };
  const INK = [20, 18, 56, 255], TOP = [255, 255, 255, 255], LOW = [200, 206, 222, 255];
  for (const c of cells) {
    const on = (gx, gy) => gx >= 0 && gy >= 0 && gx < c.g.w && gy < F.h && c.g.rows[gy][gx];
    for (let y = 0; y < H; y++) for (let x = 0; x < c.w; x++) {
      const gx = x - 1, gy = y - 1;
      if (on(gx, gy)) put(c.x + x, y, gy >= F.h - 2 ? LOW : TOP);
      else if (on(gx - 1, gy) || on(gx + 1, gy) || on(gx, gy - 1) || on(gx, gy + 1)) put(c.x + x, y, INK);
    }
  }
  const json = { frames: cells.map((c) => ({ filename: `digit ${c.ch}`, frame: { x: c.x, y: 0, w: c.w, h: H } })),
    meta: { image: "pixel_digits.png", size: { w: W, h: H }, pixelfx: { font: true, chars, pivot: [0, H], fps: 1, loop: false } } };
  save(join(out, "pixel_digits.png"), encodePNG(W, H, px));
  save(join(out, "pixel_digits.json"), JSON.stringify(json, null, 1));
  console.log(`pixel_digits     ${chars} ${W}x${H}`);
}
if (!review && (!names.length || names.includes("pixel_digits"))) buildDigits();

let failed = 0;
for (const e of cfg.effects) {
  if (names.length && !names.includes(e.name)) continue;
  try {
    const fx = await loadEffect(e.id);
    const options = { ...(e.pal ? { palette: cfg.palettes[e.pal], sparks: cfg.sparks[e.pal] } : {}), ...(e.opts ?? {}) };
    const r = renderFrames(fx, { fps: e.fps, options, bg: review ? "dark" : "none" });
    if (e.from) {
      // bỏ phần mở đầu (vd. khối băng trước khi vỡ): hiệu ứng bắt đầu đúng lúc đòn trúng
      r.frames = r.frames.filter((f) => f.t >= e.from - 1e-6);
      r.n = r.frames.length;
    }
    if (review) {
      save(join(review, `${e.name}.png`), contactSheet(fx, r, { max: 12 }));
    } else {
      const s = spriteSheet(fx, r, e.name);
      // speed: phát nhanh hơn lúc vẽ (vd. dấu ! báo đòn rút còn ~0.6 s cho khớp telegraph)
      if (e.speed) s.json.meta.pixelfx.fps = r.fps * e.speed;
      s.json.meta.pixelfx.son = { name: e.name, source: e.id, palette: e.pal ?? null };
      save(join(out, `${e.name}.png`), s.png);
      save(join(out, `${e.name}.json`), JSON.stringify(s.json, null, 1));
    }
    console.log(`${e.name.padEnd(16)} ${e.id.padEnd(28)} ${r.n} frames ${r.w}x${r.h} @${r.fps}`);
  } catch (err) {
    failed++;
    console.error(`${e.name} FAILED: ${err.stack ?? err}`);
  }
}
process.exit(failed ? 1 : 0);
