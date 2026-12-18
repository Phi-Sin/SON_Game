# SON — Lộ trình hoàn thiện game

> Nguồn: `docs/son_game_spec.md` (GDD & Tech Spec, mục 9 và 11).
> Cập nhật lần đầu: 17/12/2026. Mỗi khi xong một hạng mục, đánh dấu `[x]` và commit kèm mã hạng mục (ví dụ `feat(P1-03): coyote time`).

## 0. Hiện trạng (17/12/2026)

| Hạng mục | Hiện trạng |
| :--- | :--- |
| Repo `Phi-Sin/SON_Game` | Project Unity 6.7 LTS (6000.7.1f1) – URP 3D ở gốc repo; xong Giai đoạn 0 (17/12/2026). |
| Đặc tả (GDD + Tech Spec) | Hoàn chỉnh, 641 dòng, ở `E:\Code\SON\Specification\son_game_spec.md` |
| Tài sản | `E:\Code\SON\images\icon` (icon game), `sound\`, `Src tham khao\` (ảnh tham chiếu Ori, Dave the Diver) |
| Bộ tài sản web (`manifest.json` v2, 7 lớp parallax 960×540, 16 PPU) | Đã đưa vào `Assets/_Project/Art/World/Vista_NguHanh` (18/12/2026) |
| Code gameplay | Chưa có |

**Kết luận:** dự án đang ở điểm xuất phát. Mọi thứ trong spec (di chuyển, chiến đấu Ngũ Hành, chế tạo, 6 vùng...) đều cần làm từ đầu. Lộ trình dưới đây đi theo 5 giai đoạn của spec, thêm **Giai đoạn 0** để dựng nền móng kỹ thuật.

### Mục tiêu theo thời gian (theo cảnh báo phạm vi ở spec §11)

- **Mốc 6 tháng:** bản **Demo công khai** (Thung Lũng Lõi + Vùng Kim + Vùng Mộc + Đột Kích #1), 1.5–2 giờ chơi, đủ để mở trang Steam và tham gia Next Fest.
- **Mốc 14–20 tháng:** bản phát hành đầy đủ 6 vùng.

---

## Giai đoạn 0 — Nền móng kỹ thuật (tuần 0, ~3–5 ngày)

Mục tiêu: một project Unity 6 URP chạy được, quản lý bằng git, Claude Code điều khiển được Editor.

- [x] P0-01 `.gitignore` chuẩn Unity + `.gitattributes` (Git LFS cho ảnh/âm thanh/3D, UnityYAMLMerge cho scene/prefab)
- [x] P0-02 `docs/ROADMAP.md`, `docs/SETUP_WINDOWS.md`, `CLAUDE.md` (quy ước cho Claude Code)
- [x] P0-03 `.claude/settings.json` gợi ý plugin Unity chính thức + Superpowers khi mở repo bằng Claude Code
- [x] P0-04 Cài công cụ trên Windows theo `docs/SETUP_WINDOWS.md` (Git LFS, Unity Hub, Unity 6 LTS, Unity CLI, plugin Claude Code)
- [x] P0-05 Tạo project **Unity 6 LTS – Universal 3D (URP)** ngay tại thư mục gốc repo (cùng cấp `Assets/`, `Packages/`, `ProjectSettings/`) — Unity 6.7.1f1 LTS
- [x] P0-06 Project Settings: *Asset Serialization = Force Text*, *Version Control = Visible Meta Files*, Fixed Timestep `0.016667` (60 Hz), Input System (New) only
- [x] P0-07 Cài package: Input System, Cinemachine 3, Addressables, 2D Aseprite Importer, 2D Sprite, Test Framework (VFX Graph để sau, khi cần)
- [x] P0-08 Cài cầu nối AI ↔ Editor: `com.unity.pipeline` (qua Unity CLI) **hoặc** MCP for Unity (mã nguồn mở, MIT) — đã chọn Unity CLI + Pipeline
- [x] P0-09 Dựng cây thư mục `Assets/_Project/...` theo spec §9.2 + Assembly Definitions (`SON.Core`, `SON.Gameplay`, `SON.Editor`, `SON.Tests.EditMode`, `SON.Tests.PlayMode`)
- [x] P0-10 Scene `PersistentCore` + scene `Sandbox_Greybox`; commit đầu tiên của project Unity

**Xong khi:** mở repo trên máy khác, `git lfs pull` + mở bằng Unity Hub là chạy được scene greybox, không lỗi console.

---

## Giai đoạn 1 — Khung xương & Prototype di chuyển (tháng 1, 4 tuần)

Spec: §4 (Game Feel), §8.2 (trục Z), §9.1, §9.4.

**Tuần 1 – Bộ điều khiển nhân vật**
- [x] P1-01 `PlayerStateMachine` (Idle, Run, Jump, Fall, WallCling, Dash, Bash) — `Scripts/Player/`
- [x] P1-02 `OriMovementController` trên `FixedUpdate` 60 Hz: chạy max 7.5 u/s, tăng tốc 0.08 s, dừng 0.06 s
- [x] P1-03 Nhảy biến thiên (2.2 → 4.5 u), coyote 110 ms, jump buffer 120 ms
- [x] P1-04 Apex hang (−40% trọng lực trong [−1.5, 1.5] u/s), fast fall ×1.45, ledge correction 4–6 px
- [x] P1-05 Mọi thông số nằm trong `MovementTuningSO` (ScriptableObject), không hardcode
- [x] P1-06 EditMode/PlayMode test cho coyote time, buffer, chiều cao nhảy

**Tuần 2 – Traversal nền tảng**
- [x] P1-07 Wall-cling + wall-jump (bản Kim cơ bản), Dash (hồi 0.5 s, reset khi chạm đất)
- [x] P1-08 Tidal Bash prototype (làm chậm thời gian 85%, chọn hướng 360°) — để thử cảm giác sớm, khóa lại ở bản build
- [x] P1-09 Hitstop service (35 ms / 85 ms)

**Tuần 3 – Camera & thế giới 2.5D**
- [x] P1-10 Camera perspective FOV 28–32°, khung tương đương 960×540 @ 16 PPU
- [x] P1-11 Cinemachine 3: `CinemachinePositionComposer` (look-ahead) + `CinemachineConfiner3D` theo phòng — `CameraDirector` + `CameraRoom` (đổi phòng mượt 0.6 s)
- [x] P1-12 `VistaZoneTrigger` (zoom lùi 25–35%)
- [x] P1-13 `Parallax3DAdapter` đặt các lớp backwall/midwall/nearwall theo bảng Z ở spec §8.2 — nền tạm sinh bằng code, thay khi có art + manifest.json (P1-14)

**Tuần 4 – Công cụ & greybox**
- [x] P1-14 `WorldManifestImporter.cs` (Editor): đọc `manifest.json` v2 → prefab nền, `SpriteAnimator`, đèn, particle — menu `SON/World/Import World Manifest`, tranh "Toàn cảnh Ngũ Hành" ở `Art/World/Vista_NguHanh` → `Prefabs/World/Vista_NguHanh.prefab`
- [x] P1-15 Bộ khối greybox 3D bậc thang (5–8 khối) + scene test 3–4 phòng nối nhau — `GreyboxKit` (9 khối, 16 texel/u) + `Greybox_Rooms.unity`: phòng 1 là khung tranh, SON đứng trên mỏm đá
- [x] P1-16 Art Benchmark Scene: nhân vật 40×56 cạnh từng loại tài sản để kiểm tra 16 PPU (chống "mixels") — `ArtBenchmark.unity` + `ArtBenchmarkProbe` đo PPU và px/texel trên màn hình

**Xong khi:** chạy, nhảy, bám tường, dash, bash mượt trong phòng greybox 3D, camera theo phòng, nền parallax từ `manifest.json`.

---

## Giai đoạn 2 — Lõi chiến đấu Ngũ Hành & Chế tạo tuyến tính (tháng 2, 4 tuần)

Spec: §5, §6, §9.3, §10.

**Chiến đấu**
- [ ] P2-01 `ElementType`, `ElementRelation`, `ElementalMatrixSO` (đúng code mẫu spec §9.3) + unit test đủ 25 cặp hệ
- [ ] P2-02 `DamageResolver`: hệ số giáp/máu theo bảng §5.2 (×2.5/×1.25, ×0.25/×0.40, hấp thụ, ×0/×0.15)
- [ ] P2-03 `ElementalArmor` (thanh giáp + máu lõi), Kích Hệ Phá Giáp (choáng 2.5 s, AoE 15% MaxHP, lõi trần ×1.75)
- [ ] P2-04 `SynergyTracker`: cửa sổ 4 s, 5 phản ứng Tương Sinh (§5.3)
- [ ] P2-05 `ElementalStance`: đổi hệ phím 1–5, Q/E xoay vòng Tương Sinh, LB/RB, bánh xe LT (làm chậm 70%)
- [ ] P2-06 Combo 3 nhịp + kỹ năng nguyên tố (Spirit) cho **Tàn Hỏa** và **Kim**
- [ ] P2-07 Object pool cho đạn, số sát thương, VFX (mục tiêu 0 GC alloc lúc chơi)
- [ ] P2-08 1 quái thử nghiệm (Bacterian Kim) với AI đơn giản + telegraph 0.4–0.6 s; quy tắc chống ức chế (icon khóa nhấp nháy)

**Tiến trình**
- [ ] P2-09 `SaveSystem` JSON theo schema §9.3 (có `saveVersion`, migrate)
- [ ] P2-10 `LinearUpgradeTreeSO` + `LinearCraftingService` (Vũ Khí Lõi Tier I–II, Lá Chắn Nhụy Tier I–II)
- [ ] P2-11 Inventory tài nguyên + Lò Rèn tuyến tính (UI tối thiểu)
- [ ] P2-12 HUD Đóa Hoa 5 cánh (HP, Spirit, bình hồi, hệ đang chọn, mũi tên Tương Sinh) — UI Toolkit
- [ ] P2-13 Đài Hoa Nhụy: lưu game, hồi đầy, nạp bình

**Xong khi:** đánh quái Kim bằng Tàn Hỏa thấy rõ phá giáp, đổi hệ nối chuỗi Tương Sinh, lưu/tải được, rèn được Vũ Khí Tier II.

---

## Giai đoạn 3 — Vertical Slice: Thung Lũng Lõi + Vùng Kim (tháng 3–4, 8 tuần)

Spec: §3.2 (Vùng 0, Vùng 1), §2.4, §6.3, §7, §8.

- [ ] P3-01 Pipeline đồ họa: shader `PixelLit3D` (URP), texture 16 texel/unit, Point filter; sprite có normal map
- [ ] P3-02 Modular 3D Terrain Kit (15–20 khối dùng chung) + atlas Kim
- [ ] P3-03 `RestorationController` + `_RestorationFactor` (LUT/Color grading, mật độ cánh hoa, độ ấm nắng)
- [ ] P3-04 Streaming phòng: Addressables + additive scene, preload phòng kề (`SceneStreamer`)
- [ ] P3-05 Thung Lũng Lõi (tầng mặt đất) + Vùng Kim 12–15 phòng, 3–4 Đài Hoa Nhụy
- [ ] P3-06 4 loại quái Kim + Boss **Ký Sinh Thiết Lân** (3 phase, `BossPhaseController`)
- [ ] P3-07 NPC Oru + Kiem, hệ thoại, `QuestManager` (MQ-01, MQ-02 + 2 nhiệm vụ phụ)
- [ ] P3-08 Bản đồ Đóa Hoa (zoom tổng quan/cận cảnh, auto-pin cửa nguyên tố)
- [ ] P3-09 Âm thanh động 3 lớp (Explore/Combat/Restored) cho Hub + Kim; SFX Phá Giáp/Trung tính/Hấp thụ
- [ ] P3-10 Hồi Sinh Màu Sắc Vùng Kim sau khi hạ Boss
- [ ] P3-11 Kiểm tra hiệu năng: 60 FPS GTX 1060, < 150 batches, VRAM < 512 MB

**Xong khi:** chơi liền mạch 30–45 phút từ tỉnh dậy đến thanh tẩy Vùng Kim.

---

## Giai đoạn 4 — Demo công khai: Vùng Mộc + Đột Kích #1 (tháng 5–6, 8 tuần)

- [ ] P4-01 Vùng Mộc (Núi Đá Vôi Rừng Hoa): Vine Grapple + Bloom Double Jump + hệ Mộc
- [ ] P4-02 Quái Mộc + Boss **Bào Tử Cổ Thụ**; NPC Mien + Vườn Giả Kim (Bình Nhựa Hoa, 5 lọ thuốc)
- [ ] P4-03 Sự kiện Đột Kích Căn Cứ #1 (MQ-04), NPC hỗ trợ bị động
- [ ] P4-04 Menu chính, cài đặt (đồ họa, âm thanh, đổi phím), hỗ trợ tay cầm + Steam Deck, icon nút theo thiết bị
- [ ] P4-05 Localization Việt/Anh
- [ ] P4-06 Tối ưu 60 FPS, build Windows, playtest 5–10 người, sửa lỗi
- [ ] P4-07 Phát hành demo 1.5–2 giờ lên itch.io / Steam (trang Steam, trailer, ảnh chụp)

**Xong khi:** demo được người ngoài chơi hết không cần hướng dẫn.

---

## Giai đoạn 5 — Sản xuất toàn bộ & phát hành (tháng 7–16+)

- [ ] P5-01 Vùng Thổ (Seismic Slam, Amber Pillar, Boss Cự Thạch Hổ Phách, NPC Thach)
- [ ] P5-02 Vùng Thủy (Hydro Swim/Dash, Tidal Bash chính thức, Boss Xoáy Đáy, NPC Luu) + Đột Kích #2
- [ ] P5-03 Vùng Hỏa (Thermal Glide, Solar Awakening, Boss Hỏa Tâm Hấp Thụ, NPC Nhat)
- [ ] P5-04 Tầng Đáy + Trùm cuối Hỗn Mang Lõi (luân phiên 5 lớp giáp)
- [ ] P5-05 Lối tắt Tương Sinh (vòng ngoài), 5 Thử Thách Đền Nguyên Tố, 5 Bacterian Đột Biến, 15 Mảnh Hồi Ức, True Ending
- [ ] P5-06 Ấn Ngũ Hành Bậc 1–3, Vũ Khí Lõi Tier III–V, Lá Chắn Nhụy Tier III–V
- [ ] P5-07 Cân bằng độ khó, thành tựu Steam, cloud save, phát hành

---

## Đối chiếu spec ↔ code (theo dõi tiến độ)

| Hệ thống (spec) | Lớp / thư mục dự kiến | Giai đoạn | Trạng thái |
| :--- | :--- | :---: | :---: |
| Di chuyển kiểu Ori (§4.1) | `Scripts/Player/OriMovementController`, `PlayerMotor` | 1 | Đã có (P1-01..06) |
| Traversal 5 hệ (§4.2) | `Scripts/Player/Abilities/*` | 1, 4, 5 | Bản cơ bản: bám/leo tường, dash, nhảy 3 lần, Tidal Bash prototype (P1-07..09) |
| Camera 2.5D + Vista (§8.1, §9.1) | `Scripts/World/CameraDirector`, `CameraRoom`, `VistaZoneTrigger`, Cinemachine | 1 | Đã có (P1-10..13) |
| Import `manifest.json` (§9.4) | `Editor/World/WorldManifestImporter` | 1 | Đã có (P1-14) |
| Ma trận Ngũ Hành (§5.1, §9.3) | `Scripts/Combat/ElementalMatrixSO` | 2 | Chưa có |
| Giáp & Kích Hệ (§5.2) | `Scripts/Combat/DamageResolver`, `ElementalArmor` | 2 | Chưa có |
| Chuỗi Tương Sinh (§5.3) | `Scripts/Combat/SynergyTracker` | 2 | Chưa có |
| Save JSON (§9.3) | `Scripts/Core/SaveSystem` | 2 | Chưa có |
| Chế tạo tuyến tính (§6) | `Scripts/Progression/LinearCraftingService` | 2–5 | Chưa có |
| HUD Đóa Hoa (§10) | `UI/` (UI Toolkit) | 2 | Chưa có |
| Shader hồi sinh (§8.1.5) | `Art/Shaders/RestorationLUT`, `RestorationController` | 3 | Chưa có |
| Streaming phòng (§9.1) | `Scripts/Core/SceneStreamer` | 3 | Chưa có |
| Quái & Boss (§5.5) | `Scripts/Enemies/*` | 2–5 | Chưa có |
| Nhiệm vụ & NPC (§7, §2.4) | `Scripts/Progression/QuestManager` | 3–5 | Chưa có |
| Âm thanh động (§8.4) | AudioMixer + `Audio/` | 3 | Chưa có |

## Các quyết định còn chờ Phi chốt (spec §12)

1. Thứ tự vùng: giữ `Tàn Hỏa → Kim → Mộc → Thổ → Thủy → Hỏa` (đề xuất) hay mở đầu bằng Mộc?
2. Thủ thành: giữ 2 trận Đột Kích theo cốt truyện (đề xuất) hay làm cơ chế xây trụ lặp lại?
3. Mốc 6 tháng: Demo 2 vùng chất lượng cao (đề xuất) hay cắt số phòng để đủ 6 vùng?

Lộ trình trên đang đi theo các phương án đề xuất. Nếu đổi, chỉ cần đảo thứ tự Giai đoạn 3–5.

## Quy ước git

- Nhánh `main` luôn mở được trong Unity, không lỗi console.
- Mỗi hạng mục làm trên nhánh `feat/P1-02-movement` → Pull Request → merge vào `main`.
- Commit theo dạng `feat(P1-03): ...`, `fix(...)`, `art(...)`, `docs(...)`, `chore(...)`.
- Tag mốc: `v0.1-prototype` (hết GĐ1), `v0.2-combat` (GĐ2), `v0.3-vslice` (GĐ3), `v0.5-demo` (GĐ4), `v1.0` (GĐ5).
