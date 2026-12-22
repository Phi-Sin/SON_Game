# son-world — bộ vẽ nền thế giới SON (P7-01, spec §3.2, §8.5)

Vẽ nền parallax từng vùng bằng code (pixel art có ánh sáng tính toán, không dùng tranh vẽ sẵn hay ảnh AI), rồi xuất
thành các lớp `manifest.json` v2 mà Unity nhập bằng `WorldManifestImporter`.

| Vùng | File | Thư mục xuất |
|---|---|---|
| Hỏa — Đỉnh Hỏa Diệm | `biomes/hoa.js` | `Art/World/Biome_Hoa` |
| Thủy — Lưu Vực Mưa | `biomes/thuy.js` | `Art/World/Biome_Thuy` |
| Mộc — Rừng Nguyên Sinh Cổ Thụ | `biomes/moc.js` | `Art/World/Biome_Moc` |
| Thổ — Dãy Núi Vạn Động | `biomes/tho.js` | `Art/World/Biome_Tho` |
| Kim — Phế Đô Giả Kim | `biomes/kim.js` | `Art/World/Biome_Kim` |
| Thung Lũng Lõi, giai đoạn 0–5 (đất hoang → lung linh) | `biomes/hub.js` (`?stage=k`) | `Art/World/Hub_Stage0..5` |

Mỗi vùng còn có bản **đã giải phóng** (`?restored=1`, sáng và tươi hơn) xuất vào `Art/World/Biome_<Vùng>_Restored`; âm nền tương ứng `Amb_<Vùng>_Restored`.

Mỗi vùng là một chồng 7 lớp: `sky · clouds · far · mid · valley · midwall · nearwall` (trùng tên tầng Z của
`ParallaxDepthTableSO`). Khung 960×540, 16 PPU; SON cao 56 px nên mọi khối lớn đều to hơn SON 7–10 lần.

## Cần có

- Node ≥ 22, Microsoft Edge hoặc Chrome (đặt biến `CHROME` nếu không ở chỗ mặc định).
- Engine **pixelcore** (skill pixelcore của Claude): chép thư mục `assets/engine` của nó vào `Tools/son-world/engine`
  (thư mục này không đưa lên git). Các công cụ `tools/*.mjs` gọi `scripts/harness.mjs` và `scripts/lib/png.mjs` của
  pixelcore theo đường dẫn ghi ở đầu file; sửa nếu skill nằm chỗ khác.
- Card đồ họa rời: chạy qua Vulkan (`SON_GPU=vulkan`, mặc định). Card Intel tích hợp không dựng được shader tổng hợp;
  `SON_GPU=swiftshader` chạy được bằng CPU nhưng chậm khoảng 20 lần.

## Chạy

```sh
cd Tools/son-world
export PX_PORT=8126
node <pixelcore>/scripts/serve.mjs --port $PX_PORT --detach      # máy chủ trang tĩnh
node tools/look.mjs hoa                                            # xem nhanh: shots/hoa.png (có hình SON giữ chỗ)
node tools/look.mjs hub --extra "hero=1&stage=3" --out shots/hub3.png
sh tools/export-all.sh hoa thuy moc tho kim hub hoaR thuyR mocR thoR kimR   # xuất ra out/<Vùng>
node tools/recompose.mjs out/Biome_Hoa                             # tự kiểm: ghép lại các lớp, so với preview.png
node tools/ambience.mjs out/audio [Tên ...]                        # âm nền lặp 24 s, 44.1 kHz stereo (để trống = tất cả)
```

Chép `out/<Vùng>/*` (trừ `preview.png`, `_recomposed*.png`) vào `Assets/_Project/Art/World/<Vùng>/`, các file
`out/audio/*.wav` vào `Assets/_Project/Audio/Ambience/`, rồi trong Unity chạy `SON/World/Build World Showcase`.

## Bộ xuất làm gì

- Mỗi lớp được chụp riêng (chỉ các lớp từ trời đến lớp đó) sau khi đã chiếu sáng, phủ sương theo độ sâu và ép bảng
  màu, nên khi Unity xếp chồng lại thì giống hệt khung gốc (kiểm bằng `recompose.mjs`, lệch < 0.5 % điểm ảnh).
- Chuyển động vẽ tay (dung nham chảy, lửa, thác, cỏ gợn sóng, mắt chớp, bánh răng quay, dây xích lắc…) là 8 pha
  của cùng một khung: bộ xuất tìm các điểm ảnh thay đổi, cắt thành dải sprite `anim_<tên>.png` và xoá chúng khỏi
  lớp tĩnh để không bị bóng ma.
- Hạt (tro, tia lửa, mưa, bão cát, đom đóm, lá rơi, bọt nước…) và quầng sáng do Unity sinh theo `emitters` /
  `lights` trong manifest (`Editor/World/ParticlePresets.cs`).
