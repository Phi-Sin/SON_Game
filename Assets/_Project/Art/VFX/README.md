# Hiệu ứng chiêu thức (VFX)

`Generated/` là sprite sheet sinh tự động từ thư viện **pixelfx** — đừng sửa tay, sửa nguồn rồi xuất lại.

- Nguồn: <https://github.com/patch-gg/pixelfx> (MIT License, Copyright (c) 2026 Patch and Hugo Duprez).
  Hiệu ứng được tô lại bằng bảng màu Ngũ Hành (spec §8.3); danh sách và tùy chọn ở `Tools/pixelfx/vfx.json`.
- Xuất: `node Tools/pixelfx/export.mjs [tên...]` (cần bản clone pixelfx ở `../pixelfx` hoặc biến `PIXELFX_DIR`).
  `--review <thư mục>` xuất contact sheet nền tối để duyệt bằng mắt.
- Nạp vào Unity: menu `SON/VFX/Import Pixelfx Sheets` → 16 PPU, lọc Point, không nén, pivot theo `meta.pixelfx.pivot`,
  mỗi hiệu ứng một `VfxClipSO` ở `Data/VFX/Clips`. `pixel_digits` là chữ số pixel (font 5×7 của pixelfx) cho số sát thương.

Ghi công pixelfx (MIT) giữ nguyên khi phát hành.
