# SON — Lộ trình hoàn thiện game

> Nguồn: `docs/son_game_spec.md` (GDD & Tech Spec, mục 9 và 11).
> Cập nhật lần đầu: 17/12/2026. Sắp lại theo thứ tự **cơ chế trước, đồ họa sau** ngày 18/12/2026.
> Mỗi khi xong một hạng mục, đánh dấu `[x]` và commit kèm mã hạng mục (ví dụ `feat(P1-03): coyote time`).

## Nguyên tắc sắp xếp (Phi chốt 18/12/2026)

**Cơ chế → đồ họa nhân vật & vật phẩm → animation của chúng → world (đồ họa map & nội dung vùng).**

- Mọi cơ chế (di chuyển, chiến đấu, quái, kỹ năng, tiến trình, hệ thống) làm và test trước trên **greybox** với hình giữ chỗ: khối xám, capsule, ô bàn cờ 1 texel. Không vẽ đồ họa thật trong lúc làm cơ chế.
- Bộ tranh trên web (`manifest.json` v2, 7 lớp 960×540) **chỉ để tham khảo hướng mỹ thuật, không đưa vào game**. Nhận xét của Phi: nền nhiều chi tiết là đúng ý; lớp mid và near chưa đạt. Hướng đồ họa map chốt lại ở đầu GĐ7.
- Công cụ đồ họa đã làm ở GĐ1 (nhập `manifest.json`, Art Benchmark) giữ lại để dùng khi tới GĐ5–7.
- Spec §11 vẫn là nguồn cho nội dung từng giai đoạn; chỉ thứ tự là đổi. Thứ tự mới làm bản demo công khai đến muộn hơn so với mốc 6 tháng ở spec.

## 0. Hiện trạng (18/12/2026)

| Hạng mục | Hiện trạng |
| :--- | :--- |
| Repo `Phi-Sin/SON_Game` | Project Unity 6.7 LTS (6000.7.1f1) – URP 3D ở gốc repo; xong GĐ0 (17/12/2026) và GĐ1 (18/12/2026). |
| Đặc tả (GDD + Tech Spec) | Hoàn chỉnh, 641 dòng, ở `E:\Code\SON\Specification\son_game_spec.md` (bản sao `docs/son_game_spec.md`) |
| Tài sản | `E:\Code\SON\images\icon` (icon game), `sound\`, `Src tham khao\` (ảnh tham chiếu Ori, Dave the Diver) |
| Bộ tài sản web (`manifest.json` v2, 7 lớp parallax 960×540, 16 PPU) | Chỉ để tham khảo, **không nằm trong game**. Nguồn: repo web `public/game/world/` |
| Code gameplay | Di chuyển kiểu Ori + traversal cơ bản, camera 2.5D theo phòng, công cụ greybox (GĐ1). Đang làm: chiến đấu Ngũ Hành (GĐ2). |

### Mục tiêu theo thời gian

- **Bản cơ chế đầy đủ trên greybox:** hết GĐ4 — chơi được toàn bộ vòng lặp (khám phá → đánh → nhặt → rèn → lưu → mở đường mới) bằng hình giữ chỗ.
- **Bản Demo công khai** (Thung Lũng Lõi + Vùng Kim + Vùng Mộc + Đột Kích #1, 1.5–2 giờ chơi): hết GĐ7.
- **Bản phát hành đầy đủ 6 vùng:** hết GĐ8 (spec §11 ước 14–20 tháng cho solo dev).

---

## Giai đoạn 0 — Nền móng kỹ thuật (tuần 0, ~3–5 ngày) ✅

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

## Giai đoạn 1 — Khung xương & Prototype di chuyển (4 tuần) ✅

Spec: §4 (Game Feel), §8.2 (trục Z), §9.1, §9.4.

**Tuần 1 – Bộ điều khiển nhân vật**
- [x] P1-01 `PlayerStateMachine` (Idle, Run, Jump, Fall, WallCling, Dash, Bash) — `Scripts/Player/`
- [x] P1-02 `OriMovementController` trên `FixedUpdate` 60 Hz: chạy max 7.5 u/s, tăng tốc 0.08 s, dừng 0.06 s
- [x] P1-03 Nhảy biến thiên (2.2 → 4.5 u), coyote 110 ms, jump buffer 120 ms
- [x] P1-04 Apex hang (−40% trọng lực trong [−1.5, 1.5] u/s), fast fall ×1.45, ledge correction 4–6 px
- [x] P1-05 Mọi thông số nằm trong `MovementTuningSO` (ScriptableObject), không hardcode
- [x] P1-06 EditMode/PlayMode test cho coyote time, buffer, chiều cao nhảy

**Tuần 2 – Traversal nền tảng**
- [x] P1-07 Wall-cling + wall-jump (bản Kim cơ bản), Dash (hồi 0.5 s, reset khi chạm đất) — theo Phi: giữ Ctrl bám/leo, dash 9 u hồi 1 s, nhảy 3 lần
- [x] P1-08 Tidal Bash prototype (làm chậm thời gian 85%, chọn hướng 360°) — để thử cảm giác sớm, khóa lại ở bản build
- [x] P1-09 Hitstop service (35 ms / 85 ms)

**Tuần 3 – Camera & thế giới 2.5D**
- [x] P1-10 Camera perspective FOV 28–32°, khung tương đương 960×540 @ 16 PPU
- [x] P1-11 Cinemachine 3: `CinemachinePositionComposer` (look-ahead) + `CinemachineConfiner3D` theo phòng — `CameraDirector` + `CameraRoom` (đổi phòng mượt 0.6 s)
- [x] P1-12 `VistaZoneTrigger` (zoom lùi 25–35%)
- [x] P1-13 `Parallax3DAdapter` đặt các lớp backwall/midwall/nearwall theo bảng Z ở spec §8.2 (hệ số = tốc độ trôi trên màn hình so với mặt chơi)

**Tuần 4 – Công cụ & greybox**
- [x] P1-14 `WorldManifestImporter.cs` (Editor): đọc `manifest.json` v2 → prefab nền, `SpriteAnimator`, đèn, particle — menu `SON/World/Import World Manifest...`. Đã thử với bộ tranh tham khảo rồi gỡ ra khỏi game (18/12); công cụ để dành cho GĐ7
- [x] P1-15 Bộ khối greybox 3D bậc thang (5–8 khối) + scene test 3–4 phòng nối nhau — `GreyboxKit` (11 khối, 16 texel/u, có dốc pixel bậc 4 px) + `Greybox_Rooms.unity`
- [x] P1-16 Art Benchmark Scene: nhân vật 40×56 cạnh từng loại tài sản để kiểm tra 16 PPU (chống "mixels") — `ArtBenchmark.unity` + `ArtBenchmarkProbe`; đang dùng ảnh giữ chỗ, thay sprite thật ở GĐ5

**Xong khi:** chạy, nhảy, bám tường, dash, bash mượt trong phòng greybox 3D, camera theo phòng. (Nền parallax từ `manifest.json` đã kiểm bằng tranh tham khảo, chưa dùng trong game.)

---

## Giai đoạn 2 — Cơ chế: Chiến đấu Ngũ Hành (4 tuần)

Spec: §5, §9.3, §10 (đọc thuộc tính không cần chữ). Toàn bộ bằng hình giữ chỗ.

**Tuần 1 – Lõi Ngũ Hành**
- [x] P2-01 `ElementType`, `ElementRelation`, `ElementalMatrixSO` (đúng code mẫu spec §9.3) + unit test đủ 25 cặp hệ
- [x] P2-02 `DamageResolver`: hệ số giáp/máu theo bảng §5.2 (×2.5/×1.25, ×0.25/×0.40, hấp thụ, ×0/×0.15)
- [x] P2-03 `ElementalArmor` (thanh giáp + máu lõi), Kích Hệ Phá Giáp (choáng 2.5 s, AoE 15% MaxHP, lõi trần ×1.75)
- [x] P2-04 `SynergyTracker`: cửa sổ 4 s, 5 phản ứng Tương Sinh (§5.3)
- [x] P2-05 `ElementalStance`: đổi hệ phím 1–5, Q/E xoay vòng Tương Sinh, LB/RB, bánh xe LT (làm chậm 70%)
- [x] P2-06 Đòn đánh cơ bản theo hệ đang chọn + phòng thử chiến đấu với hình nộm 5 hệ (thanh giáp/máu, chỉ báo khắc hệ)

> Xong tuần 1 (18/12/2026): mở `SON/Scenes/Open Combat Arena`. Phím 1–5 theo vòng Tương Sinh (1 Mộc, 2 Hỏa, 3 Thổ, 4 Kim, 5 Thủy); Tương tác chuyển sang F để Q/E đổi hệ; LT dùng chung với Tidal Bash (có giọt sương trong tầm thì là Bash, không thì mở bánh xe; bàn phím: Tab). Giáp mọc lại 4 s sau khi hết choáng, 25%/s (spec chưa ghi, chỉnh trong `CombatTuning_Default`). Đổi hệ không độ trễ; SON đứng yên khi bánh xe mở.

**Tuần 2 – Đòn & kỹ năng**
- [x] P2-07 Combo thường 3 nhịp cho 5 hệ (hitbox, tích Spirit), gắn Hitstop
- [x] P2-08 Kỹ năng Nguyên Tố (tiêu Spirit) và Tuyệt kỹ Lõi (tiêu Nộ Hoa) — bản cơ chế cho 5 hệ
- [x] P2-09 Object pool cho đạn, số sát thương, hiệu ứng giữ chỗ (mục tiêu 0 GC alloc lúc chơi)

> Xong tuần 2 (18/12/2026): hiệu ứng chiêu lấy từ thư viện **pixelfx** (MIT, Patch & Hugo Duprez) theo yêu cầu của Phi: 44 hiệu ứng tô lại bằng bảng màu Ngũ Hành §8.3, xuất sprite sheet bằng `Tools/pixelfx/export.mjs` (danh sách trong `Tools/pixelfx/vfx.json`), nạp bằng `SON/VFX/Import Pixelfx Sheets` (16 PPU, Point, không nén). Số sát thương là chữ pixel 5×7 từ font của pixelfx. Phím: K / Y kỹ năng (tốn Spirit), U / RT tuyệt kỹ (đầy Nộ Hoa); Tương tác trên tay cầm chuyển từ Y sang D-pad lên; RT dùng chung với bám tường (sát tường thì RT là bám). Nộ Hoa tích theo đòn trúng / vỡ giáp / phản ứng Tương Sinh (spec chưa ghi, chỉnh trong `CombatTuning_Default`). Số liệu 5 bộ chiêu ở `Data/Elements/Movesets` (giá trị đề xuất). Phòng thử: F3 nạp đầy Spirit + Nộ Hoa. Liên Trảm Bạc dùng cú dash có sẵn của SON để lướt xuyên mục tiêu.

**Tuần 3 – Kẻ địch**
- [x] P2-10 Khung AI quái: state machine, telegraph 0.4–0.6 s, nhận đòn / choáng / đẩy lùi
- [x] P2-11 Bacterian Kim thử nghiệm + quy tắc chống ức chế (icon khóa hệ nhấp nháy)
- [x] P2-12 Máu của SON: trúng đòn, bất tử ngắn, chết và hồi sinh ở điểm lưu gần nhất, rơi tài nguyên

> Xong tuần 3 (19/12/2026): phòng thử `SON/Scenes/Open Enemy Arena` (dựng lại: `SON/Enemies/Build Enemy Arena`). Quái **Bacterian Vảy Bạc** (Kim, `Data/Enemies/Enemy_BacterianVayBac`): đi tuần → thấy SON thì đuổi → báo trước (dấu ! pixelfx + thân nháy đỏ) → ra đòn → hồi; 2 đòn: Chém Vảy Bạc (báo 0.5 s) và Lao Thiết Lân (báo 0.6 s, lao 4.5 u). Đang báo trước / ra đòn thì đòn thường không cắt được, chỉ Choáng (Phá Giáp, Địa Chấn) mới cắt; lúc đi / đuổi thì khựng 0.22 s. Không tự bước khỏi mép bục; chạm thân mất 5 máu. Luật chống ức chế: đánh quái mà chưa mở hệ khắc thì ổ khóa màu hệ đó nhấp nháy ở góc thanh giáp (F4 khóa / mở hệ Hỏa để thử). Máu SON: trúng đòn bị hất lùi, cắt chiêu đang vận, bất tử 1 s (nhấp nháy); rơi vực mất 15% máu; ngã xuống 1.4 s rồi hồi sinh ở **Đài Hoa Nhụy** đã chạm gần nhất (đầy máu + Spirit, quái về chỗ cũ, bất tử 1.5 s). Cách hiểu "rơi tài nguyên": quái bị hạ rơi số lượng cố định (2 Quặng Bạc Rèn, không RNG theo §6.1), tự bay về SON và vào túi; SON ngã xuống không mất gì (spec không có hình phạt). Đài Hoa Nhụy bản cơ chế: bước vào là kích hoạt (spec ghi "tương tác"); lưu game, Bình Nhựa Hoa, dịch chuyển nhanh làm ở GĐ4. Mọi số trên là giá trị đề xuất, chỉnh trong `CombatTuning_Default` và asset quái.

**Tuần 4 – Tinh anh & khung Boss**
- [x] P2-13 Quái Tinh Anh (giáp dày + cơ chế bảo vệ) và quái Đột Biến 2 hệ (đổi hệ theo chu kỳ, báo trước 1.0 s)
- [x] P2-14 `BossPhaseController` 3 phase (100→65→30→0%) + 1 boss thử nghiệm greybox

> Xong tuần 4 (19/12/2026): **Tinh Anh Khiên Thiết** (Kim, giáp 150, `Data/Enemies/Enemy_TinhAnhKhienThiet`) có vỏ chắn phía trước: lúc đi / đuổi thì đòn từ phía trước bị chặn (CHẶN!, SON bị dội lùi). Ba cách qua: đánh sau lưng, đánh lúc nó báo / ra / hồi đòn (vỏ hạ), hoặc làm Choáng (Địa Chấn Hổ Phách, Thổ tuyệt kỹ, phá giáp) để vỡ vỏ 5 s; sóng đất của Thổ đi dưới vỏ nên không bị chặn. Rơi 1 Tinh Chất Tinh Anh + 3 Quặng. **Đột Biến Kim–Mộc** giữ một hệ 8 s rồi đứng yên 1.0 s chuyển màu (hiệu ứng pixelfx) và đổi hệ, buộc đổi Hỏa ⇄ Kim; rơi 1 Lõi Quái Đột Biến. Cả hai đặt ở cuối `Enemy_Arena`. **Boss thử Ký Sinh Thiết Lân** (`SON/Scenes/Open Boss Arena`, dựng lại `SON/Enemies/Build Boss Arena`, thông số `Data/Enemies/Boss_KySinhThietLan`): máu không rơi qua ngưỡng 65% / 30% trong một đòn; chạm ngưỡng thì gầm, miễn nhiễm 1.6 s, giáp mọc đầy. Phase 1: Vuốt + Lao. Phase 2: 3 bục đá từ trần hạ xuống, gai sàn trồi theo đợt (dải sàn nháy đỏ 0.9 s rồi gai), mở đòn Đập Giáp Trời (nhảy tới chỗ SON). Phase 3: cuồng nộ (đi nhanh ×1.35, báo trước ×0.8 = 0.48 s, nghỉ ×0.6); mỗi cú Đập xong Boss kiệt sức 2.6 s, lõi xanh lộ trên lưng, Tidal Bash vào lõi = KẾT LIỄU (mất 12% máu tối đa). Rơi 1 Mảnh Giáp Thiết Lân + 6 Quặng. SON ngã thì Boss về phase 1, bục về trần. Thanh máu Boss ở đáy màn hình có vạch 65% / 30%. Mọi số là giá trị đề xuất.

**Xong khi:** đánh quái Kim bằng Tàn Hỏa thấy rõ phá giáp, đổi hệ nối chuỗi Tương Sinh, đánh hạ boss thử 3 phase — tất cả bằng hình giữ chỗ.

---

## Giai đoạn 3 — Cơ chế: Traversal 5 hệ & khóa–chìa (3 tuần)

Spec: §4.2, §3.3.

- [x] P3-01 Hệ mở khóa năng lực (`AbilitySet`) + cổng nguyên tố theo ma trận khóa–chìa §3.3
- [x] P3-02 Mộc: Vine Grapple (đu con lắc) + Bloom Double Jump
- [x] P3-03 Thổ: Seismic Slam (phá sàn nứt, phá vỏ quái Thủy) + Amber Pillar
- [x] P3-04 Thủy: lặn sâu / Hydro Dash + Tidal Bash chính thức (gỡ khóa prototype P1-08)
- [x] P3-05 Hỏa: Thermal Glide + luồng khí nóng, Solar Awakening
- [ ] P3-06 Kim: Magnetic Wall-Cling bản chính (bề mặt kim loại/đá, trượt chậm)
- [ ] P3-07 Mỗi kỹ năng một phòng thử greybox + test PlayMode

**Xong khi:** mỗi kỹ năng mở đúng loại cổng của nó trong phòng greybox, khóa lại được khi chưa có kỹ năng.

> **Xong GĐ3 tuần 1 (19/12/2026):** P3-01..03 + phòng thử `Traversal_Gallery` (một phần P3-07).
> - Code: `Scripts/Traversal/` (`Ability`/`AbilitySet`, `PlayerAbilities`, `ElementGate`, `AbilityPickup`, `AmberPillar`, `TraversalAbilities`, `SceneAbilityLoadout`), `Scripts/Player/VineGrapple.cs` + `GrappleAnchor.cs`; dữ liệu `Data/Player/AbilityLoadout_Start` (Lướt + hệ Hỏa) và `TraversalAbilities_Default`.
> - Phòng thử: menu `SON/Scenes/Open Traversal Gallery` (dựng lại `SON/Traversal/Build Traversal Gallery`). Đường đi: chốt thép (đánh Hỏa) → nhận Kim (Bám Tường) → leo vách → rào dây leo (đánh Kim) → nhận Mộc (Móc Dây Leo + Nhảy Kép) → đu 3 nụ hoa qua vực 48 u → tảng đá (đánh Mộc) → nhận Thổ (Đập Đất + Cột Hổ Phách) → Đập Đất phá sàn nứt → hang dưới có Tinh Anh (Đập Đất phá vỏ) và gờ cao để thử Cột Hổ Phách. F5 khóa lại + đóng cổng, F6 mở hết.
> - Phím: Móc Dây Leo dùng chung nút Bash (L / chuột phải / LT, Bash được ưu tiên khi có giọt sương); Đập Đất = trên không giữ Xuống + Dash; Cột Hổ Phách = trên đất giữ Xuống + Dash.
> - Quyết định: trước khi có Mộc, SON không có nhảy trên không (Nhảy Kép Nở Hoa mở `maxAirJumps` = 2); Bám tường / bật tường / leo mép thuộc kỹ năng Kim; scene cũ không có `SceneAbilityLoadout` nên vẫn mở hết như trước. Cổng mở bởi mọi đòn đúng hệ (đánh thường, kỹ năng, đạn). Sóng Đập Đất làm choáng → vỡ vỏ Tinh Anh. Cột Hổ Phách không gắn cổng cứng (§3.3 không giao).
> - Test: EditMode 106/106, PlayMode 46/46, console 0 lỗi.

> **Xong GĐ3 tuần 2 (21/12/2026):** P3-04..05 + mở rộng `Traversal_Gallery` (thêm một phần P3-07).
> - Code: `Scripts/Player/EnvironmentVolume.cs` (lấy mẫu nước/dòng chảy/khí nóng theo tâm SON), `Scripts/Traversal/WaterVolume.cs`, `ThermalUpdraft.cs`, `LavaPool.cs`; bơi/lặn/lướt nước, lướt khí nóng, Chân Hỏa nằm trong `PlayerMotor`; thông số trong `MovementTuning` (mục Nước, Thermal Glide) và `TraversalAbilities_Default` (hiệu ứng, bán kính Chân Hỏa). Hiệu ứng pixelfx mới: `water_splash`, `hydro_dash`, `glide_open`, `solar_burst`, `lava_cool`.
> - Phòng thử nối tiếp sau hang Thổ: nhận Thủy → hồ nước có vách ngăn, lặn qua hầm dưới có dòng chảy xiết → giếng giọt sương leo bằng Tidal Bash → hồ dung nham dưới trần thấp (đánh Thủy làm nguội thành đá) → nhận Hỏa → vực có luồng khí nóng (lướt để bay lên) → gờ xa → bậc Chân Hỏa.
> - Phím: trong nước A/D bơi, W/S lặn (cần Lặn Sâu), Shift = Lướt Nước theo hướng phím (360°), Space ở mặt nước nhảy lên bờ. Trên không giữ Ctrl/RT = Lướt Khí Nóng. Trên không W + Shift = Chân Hỏa (bùng nắng vọt lên 8 u, một lần mỗi lần bay, sóng lửa mở cổng Hỏa và đánh quái quanh SON).
> - Quyết định: bơi ở mặt nước không cần kỹ năng, chưa có Lặn Sâu thì chỉ nổi; Lặn Sâu và Lướt Nước cùng mở bằng `HydroDash`; lướt nước vọt khỏi mặt nước được đẩy thêm. Dòng chảy đẩy SON lùi, chỉ Lướt Nước thắng được. Tidal Bash bỏ khóa prototype, Bash được cả vào quái đang choáng (quái bị hất ngược hướng phóng 3.5 u). Luồng khí nóng chỉ nâng khi đang lướt. Chạm dung nham = mất máu như rơi vực và về bờ; đòn Thủy chạm mặt dung nham (tầm 2.6 u) tạo đá nguội rộng 4.5 u trong 6 s. Spec chưa định nghĩa Solar Awakening nên tạm hiểu là "Chân Hỏa bùng nắng" như trên; trong scene cũ W + Shift trên không giờ là Chân Hỏa thay cho lướt lên.
> - Test: EditMode 119/119, PlayMode 53/53, console 0 lỗi.

---

## Giai đoạn 4 — Cơ chế: Tiến trình & hệ thống (4 tuần)

Spec: §6, §7, §9.1, §9.3, §10, §8.4.

**Lưu & chế tạo**
- [x] P4-01 Lưu game JSON có phiên bản và chuyển đổi bản cũ (`Scripts/Chapter/WorldState`, `SaveData`)
- [ ] P4-02 Vật phẩm, 12 vũ khí, 6 món giáp, chế tạo tuyến tính 7 bậc, thuốc và bẫy, đền phép khôi phục, khảm nguyên tố (thay cho Vũ Khí Lõi / Lá Chắn Nhụy; thiết kế: `item_design.md`). Còn chờ Phi chơi thử
- [x] P4-03 Inventory tài nguyên + Lò Rèn tuyến tính (làm chung với P4-02)
- [x] P4-04 Giả Kim: Bình Nhựa Hoa + lọ thuốc (làm chung với P4-02)
- [x] P4-05 Đài Hoa Nhụy (đền phép dựng lại được): lưu game, hồi đầy, nạp bình, dịch chuyển nhanh

**Giao diện & thế giới (bản chức năng)**
- [x] P4-06 HUD Đóa Hoa 5 cánh (HP, Spirit, bình hồi, hệ đã có) — uGUI trong `Scripts/Chapter/ChapterUI*`
- [x] P4-07 Hệ thoại + nhiệm vụ chính/phụ, 16 NPC có hình thật, Lép đồng hành, phân cảnh và QTE (dữ liệu trong `story_design.md`)
- [x] P4-08 Bản đồ Đóa Hoa (phím M, nút Select, hoặc menu tạm dừng): 27 khu quanh đóa hoa, hình khu chỉ hiện phần đã đi qua, tự ghim đền, bia, cổng còn khóa theo màu hệ, quái hai màu (`ChapterUI.Map`, `MapFog`, dữ liệu `Data/World/WorldMap.asset` sinh từ `Data/Levels`)
- [ ] P4-09 Streaming phòng: Addressables + additive scene, preload phòng kề (`SceneStreamer`)
- [ ] P4-10 `RestorationController` + `_RestorationFactor` (phần dữ liệu; phần hình ở GĐ7)
- [x] P4-11 (xong 29/12/2026: hai trận Đột Kích và năm công trình căn cứ, mỗi cái dựng bằng nguyên liệu của vùng và cho một công dụng vĩnh viễn; Đài Hoa Lõi lớn dần theo số vùng hồi sinh) Nâng cấp căn cứ + cơ chế Đột Kích Căn Cứ (NPC hỗ trợ bị động): hai trận ở Vùng Đất Hoang sau chương 2 và chương 4, ba đợt mỗi trận, Đài Hoa Lõi bị hút khi quái còn sống; Kiem làm chậm, Mien hồi máu, Thạch cho khiên, Lưu đẩy lùi (`SiegeCore`, số liệu `Data/World/SiegeTuning.asset`)

**Hệ thống**
- [x] P4-12 (29/12/2026) Menu chính, cài đặt, đổi phím cho bàn phím và tay cầm (trùng phím thì đổi chỗ, lưu lại), tên và icon nút theo bàn phím / Xbox / PlayStation / Switch (`KeyMap`, `KeyBadge`), bản tiếng Anh đổi được ngay khi đang chơi (`Lang`, soạn ở `Tools/son-lang`). Chưa thử trên Steam Deck và tay cầm thật; lồng tiếng tạm vẫn chỉ có một bản
- [x] P4-13 Âm thanh động 3 lớp (nền / đánh nhau / đã khôi phục) trong `AudioDirector`; 208 file hiệu ứng, 60 lớp nhạc cho cả 6 vùng, tiếng tít riêng cho 37 người nói (31/12/2026, thay lồng tiếng theo ý Phi; bảng âm sắc ở `Tools/son-story/cast.mjs`), tất cả tổng hợp bằng `Tools/son-audio`. Phi thả file cùng tên vào `Audio/Source` là thay
- [x] P4-14 (31/12/2026, **chờ Phi xem**) Vẽ lại toàn bộ nhân vật, quái, boss, vũ khí, vật phẩm, đồ vật theo kiểu pixel của Calamity (một điểm ảnh = 1/16 đơn vị, ít màu, viền tối, bóng ngả tím; `Tools/son-art/lib/pixel.mjs`), nền và hiệu ứng giữ nguyên. Khung thoại mới (`TalkPlate`) với 36 chân dung nửa người đứng yên. Sáu loại cửa nguyên tố vẽ lại thành cột liền tới trần (`Tools/son-sprites/lib/gates.mjs`). Bỏ lồng tiếng

**Xong khi:** chơi trọn vòng lặp khám phá → đánh → nhặt → rèn → lưu → mở đường mới trên greybox, không cần đồ họa thật.

---

## Giai đoạn 5 — Đồ họa nhân vật & vật phẩm (4–6 tuần)

Spec: §8.1, §8.3, §10.

- [ ] P5-01 Chốt phong cách nhân vật với Phi: khung 40×56, 32-bit, bảng màu Ngũ Hành §8.3 → style guide
- [ ] P5-02 Pipeline sprite: shader `PixelLit3D` (URP), normal map pixel, Point filter, 16 PPU; kiểm bằng Art Benchmark
- [ ] P5-03 SON: sprite các tư thế chính, biến thể 5 hệ
- [ ] P5-04 Quái Bacterian (thường, tinh anh, đột biến) và 5 Boss
- [ ] P5-05 NPC căn cứ (Oru, Kiem, Mien, Thach, Luu, Nhat)
- [ ] P5-06 Vật phẩm: tài nguyên, Bình Nhựa Hoa, vũ khí/khiên các Tier, Ấn Ngũ Hành, giọt sương, Đài Hoa Nhụy
- [ ] P5-07 HUD Đóa Hoa bản đồ họa, icon hệ / khóa hệ, số sát thương

**Xong khi:** thay toàn bộ hình giữ chỗ của nhân vật và vật phẩm, Art Benchmark báo đủ 16 PPU.

---

## Giai đoạn 6 — Animation nhân vật & vật phẩm (4–6 tuần)

- [ ] P6-01 Khung animation: bộ chạy sprite-sheet nối với state machine, animation event cho hitbox và âm thanh
- [ ] P6-02 SON: đứng, chạy, nhảy, rơi, bám/leo, dash, bash, combo 3 nhịp × 5 hệ, kỹ năng, trúng đòn, chết
- [ ] P6-03 Quái & Boss: di chuyển, telegraph, đòn, choáng / Phá Giáp, chết; đổi màu 1.0 s của quái đột biến
- [ ] P6-04 NPC đứng/thoại; vật phẩm rơi/nhặt, Đài Hoa Nhụy sáng
- [ ] P6-05 VFX nguyên tố 5 hệ, 5 phản ứng Tương Sinh, Phá Giáp, Hấp thụ; tinh chỉnh hitstop / rung camera
- [ ] P6-06 SFX gắn theo animation

**Xong khi:** mọi hành động trong game có animation và hiệu ứng thật, đọc được hệ của quái không cần chữ.

---

## Giai đoạn 7 — World: đồ họa map & nội dung vùng → Demo (8–10 tuần)

Spec: §3.2, §2.4, §6.3, §7, §8.

> 21/12/2026: Phi yêu cầu bắt đầu đồ họa thế giới sớm (bỏ asset Gemini, làm lại theo §3.2 / §8.5). Đã có bản đầu của nền 5 vùng + Thung Lũng Lõi 6 giai đoạn, âm nền, hạt thời tiết và scene xem thử `SON/World/Build World Showcase`. Bộ vẽ ở `Tools/son-world`.
> 22/12/2026: theo góp ý của Phi, Thung Lũng Lõi vẽ lại thành đất hoang trống trải → nơi tươi tốt, lung linh (không còn làng); thêm bản **đã giải phóng** (sáng, tươi) cho cả 5 vùng + âm nền yên bình, chuyển dần bằng `WorldArtFade` (phím R trong scene xem thử).

- [ ] P7-01 (**đang làm**) Chốt hướng đồ họa map với Phi: quy mô hùng vĩ, SON nhỏ như Ori (§8.5); bản đầu 5 vùng + Hub đã có, chờ Phi xem và góp ý; Art Benchmark cho map
- [ ] P7-01b Vista phụ: Thủy dưới nước (Thành Phố Chìm, bóng Megalodon), Thổ trong lòng núi (hang tối, quặng phát sáng), Mộc trong lòng Cổ Thụ, Kim trong Đại Lò Luyện, Hỏa miệng núi lửa
- [ ] P7-02 Modular 3D Terrain Kit (15–20 khối dùng chung) + atlas từng vùng, thay khối greybox
- [ ] P7-03 (**đang làm**) Nền parallax từng vùng qua `WorldManifestImporter` (bản đầu 5 vùng + Hub 6 giai đoạn trong `Art/World`, prefab ở `Prefabs/World`; còn chỉnh theo góp ý)
- [ ] P7-04 Hồi Sinh Màu Sắc: đã có hai bộ nền u ám / đã giải phóng cho mỗi vùng + hiện dần (`WorldArtFade`); còn nối vào tiến trình (hạ boss → đổi bộ nền + âm nền, Hub đổi giai đoạn theo số vùng), RestorationLUT cho địa hình 3D, ánh sáng, nước phản chiếu
- [ ] P7-05 (**chờ Phi chơi thử**, 23/12/2026) Chương 1 chơi được từ menu tới hết chương trên nhánh `feat/P7-05-chapter1`: 8 khu, boss Goblin Thép, lưu game, menu chờ, cutscene. Thời lượng đo bằng máy (thuộc đường, không chết) 19 phút; người chơi lần đầu ước 55–70 phút, chưa đo trên người. Mục tiêu gốc: Thung Lũng Lõi + Vùng Kim 12–15 phòng, 3–4 Đài Hoa Nhụy; 4 loại quái Kim + Boss **Goblin Thép Khổng Lồ** (spec §2.3; bản thử Ký Sinh Thiết Lân chuyển sang làm khung cho Cự Rết Lòng Núi của Thổ); NPC Oru + Kiem; MQ-01, MQ-02 + 2 nhiệm vụ phụ
- [x] P7-06 Nhạc nền động 3 lớp cho Hub + Kim; SFX Phá Giáp / Trung tính / Hấp thụ (xem P4-13). Còn chờ Phi nghe thử
- [ ] P7-07 (đo 29/12/2026 trên RTX 4060 Laptop, 1080p: khoảng 1 ms CPU và 1,5 ms GPU mỗi khung; chưa đo trên GTX 1060, batches và VRAM) Hiệu năng: 60 FPS GTX 1060, < 150 batches, VRAM < 512 MB
- [ ] P7-08 (**chờ Phi chơi thử**, 27/12/2026) Vùng Mộc (Rừng Nguyên Sinh Cổ Thụ) + quái Mộc (cây ăn thịt, côn trùng, bò sát) + Boss **Cự Viên Cổ Thụ**; NPC Mien + Vườn Giả Kim; Đột Kích #1 (MQ-04). Đã có trên nhánh `feat/P7-08-moc`: 5 khu (Đồng Cỏ Lớn, Bìa Rừng, Rừng Già, Rễ Cổ Thụ, Lồng Cây), 4 loài quái nhỏ, 3 mini boss, boss Cự Viên Cổ Thụ, Móc Dây Leo, Nhảy Kép, thử thách leo mầm cây, 5 NPC, 5 nhiệm vụ; máy chơi thử đi hết từ Đồng Cỏ tới lúc rừng hồi sinh. Đột Kích #1 có từ 28/12/2026 (P4-11). **Chưa có**: Vườn Giả Kim nâng cấp được
- [ ] P7-09 (**đang làm**, 29/12/2026: menu `SON/Build/Windows Demo` xuất ra `Builds/SON_Windows`, bản chạy đi qua đủ 32 khu (27 khu và 5 đền) không lỗi. Đo lại bằng `SON.exe -sontour <thư mục> -vsync`) Demo: build Windows, playtest 5–10 người, sửa lỗi, trang Steam / itch.io (trailer, ảnh chụp)

**Xong khi:** demo 1.5–2 giờ được người ngoài chơi hết không cần hướng dẫn.

---

## Giai đoạn 8 — Sản xuất toàn bộ & phát hành

> 28/12/2026: bốn vùng cuối đã dựng xong trên nhánh `feat/P8-01-tho`: 14 khu, 4 boss khổng lồ, 23 loài quái, 8 NPC mới, 13 nhiệm vụ, 45 phân cảnh. Máy chơi thử (bỏ qua cutscene, máu luôn được hồi) đi hết từ Hẻm Núi tới lời cuối với Lép. Độ khó và thời lượng chưa đo trên người.

- [ ] P8-01 (**chờ Phi chơi thử**) Vùng Thổ — Dãy Núi Vạn Động (Boss **Cự Rết Lòng Núi**, NPC Thach): hang tối cần đèn, bão cát, quặng sâu
- [ ] P8-02 (**chờ Phi chơi thử**; khác spec: Megalodon đánh trong một vòm còn không khí, không phải dưới nước) Vùng Thủy — Lưu Vực Mưa & Thành Phố Chìm (Boss **Megalodon Thành Chìm**, NPC Luu): mưa bất chợt, lặn + dưỡng khí từ giữa chương + Đột Kích #2
- [ ] P8-03 (**chờ Phi chơi thử**) Vùng Hỏa — Đỉnh Hỏa Diệm (Boss **Hỏa Phượng** giữ Tinh Linh Hỏa, NPC Nhat): khói che tầm nhìn, tro, tia lửa
- [ ] P8-04 (**chờ Phi chơi thử**) Tầng Đáy + Trùm cuối Hỗn Mang Lõi (luân phiên 5 lớp giáp)
- [ ] P8-05 (**chờ Phi chơi thử**, 29/12/2026: đủ cả 5 lối tắt hai chiều, 5 Thử Thách Đền rượt đuổi bốn chặng, 5 Bacterian Đột Biến, 18 Mảnh Hồi Ức, True Ending) Lối tắt Tương Sinh (vòng ngoài), 5 Thử Thách Đền Nguyên Tố, 5 Bacterian Đột Biến, 15 Mảnh Hồi Ức, True Ending
- [ ] P8-06 (**chờ Phi chơi thử**, 29/12/2026) Ấn Ngũ Hành bậc 1–3 (`CraftingSO.seals`, `PlayerCombat.Seals`): bậc 1 khảm được, bậc 2 chiêu rẻ hơn 20% và rộng hơn 15%, bậc 3 có hiệu ứng riêng và cần hạ con hai màu của vùng. Vũ Khí Lõi và Lá Chắn Nhụy Tier III–V đã thay bằng 12 vũ khí và 6 món giáp bảy bậc (P4-02)
- [ ] P8-07 Cân bằng độ khó, thành tựu Steam, cloud save, phát hành

---

## Đối chiếu spec ↔ code (theo dõi tiến độ)

| Hệ thống (spec) | Lớp / thư mục dự kiến | Giai đoạn | Trạng thái |
| :--- | :--- | :---: | :---: |
| Di chuyển kiểu Ori (§4.1) | `Scripts/Player/OriMovementController`, `PlayerMotor` | 1 | Đã có (P1-01..06) |
| Traversal 5 hệ (§4.2) | `Scripts/Player/Abilities/*` | 1, 3 | Bản cơ bản: bám/leo tường, dash, nhảy 3 lần, Tidal Bash prototype (P1-07..09) |
| Camera 2.5D + Vista (§8.1, §9.1) | `Scripts/World/CameraDirector`, `CameraRoom`, `VistaZoneTrigger`, Cinemachine | 1 | Đã có (P1-10..13) |
| Import `manifest.json` (§9.4) | `Editor/World/WorldManifestImporter` | 1 (công cụ), 7 (dùng) | Công cụ đã có (P1-14) |
| Ma trận Ngũ Hành (§5.1, §9.3) | `Scripts/Core/Elements`, `Scripts/Combat/ElementalMatrixSO` | 2 | Đã có (P2-01) |
| Giáp & Kích Hệ (§5.2) | `Scripts/Combat/DamageResolver`, `ElementalArmor`, `CombatTarget` | 2 | Đã có (P2-02..03) |
| Chuỗi Tương Sinh (§5.3) | `Scripts/Combat/SynergyTracker`, `PlayerCombat` | 2 | Đã có (P2-04); đổi hệ + đòn thử (P2-05..06) |
| Combo, Kỹ năng, Tuyệt kỹ 5 hệ (§5.4) | `Scripts/Combat/PlayerCombat*`, `ElementMovesetSO`, `Data/Elements/Movesets` | 2 | Bản cơ chế (P2-07..08) |
| Hiệu ứng chiêu, số sát thương, pool (§8.2) | `Scripts/VFX/*`, `Art/VFX/Generated` (pixelfx), `Editor/VFX/PixelfxImporter` | 2 | Đã có (P2-09) |
| Quái & Boss (§5.5) | `Scripts/Enemies/*` (`EnemyController`, `EnemyShell`, `BossPhaseController`, `BossArenaHazard`, `BossTerrainShift`), `Data/Enemies` | 2 (cơ chế), 5–6 (hình), 7–8 (nội dung) | Bản cơ chế: quái thường, Tinh Anh, Đột Biến, Boss 3 phase (P2-10..14) |
| Máu SON, Đài Hoa Nhụy (§7.3), đồ rơi | `Scripts/Combat/PlayerHealth`, `Scripts/World/BloomShrine`, `Scripts/Progression/ResourcePickup`, `PlayerInventory` | 2 (cơ chế), 4 (lưu game) | Bản cơ chế (P2-12) |
| Save JSON (§9.3) | `Scripts/Core/SaveSystem` | 4 | Đã có trong `Scripts/Chapter/WorldState` (P4-01) |
| Chế tạo tuyến tính (§6) | `Scripts/Progression/CraftingSO`, `Scripts/Chapter/ChapterUI.Craft` | 4 | Đã có (P4-02) |
| HUD Đóa Hoa (§10) | `Scripts/Chapter/ChapterUI*` (uGUI) | 4 (chức năng), 5 (hình) | Đã có (P4-06) |
| Nhiệm vụ & NPC (§7, §2.4) | `Scripts/Chapter/Story*`, `NpcTalker`, `Data/Story` | 4 (hệ), 7–8 (nội dung) | Hệ đã có, nội dung chương 1 (P4-07) |
| Streaming phòng (§9.1) | `Scripts/Core/SceneStreamer` | 4 | Chưa có |
| Shader hồi sinh (§8.1.5) | `RestorationController`, `Art/Shaders/RestorationLUT` | 4 (dữ liệu), 7 (hình) | Chưa có |
| Âm thanh động (§8.4) | `Scripts/Chapter/AudioDirector`, `Tools/son-audio`, `Audio/Generated` | 4 (khung), 7 (nhạc) | Đã có (P4-13) |

## Các quyết định còn chờ Phi chốt (spec §12)

1. Thứ tự vùng: giữ `Tàn Hỏa → Kim → Mộc → Thổ → Thủy → Hỏa` (đề xuất) hay mở đầu bằng Mộc?
2. Thủ thành: giữ 2 trận Đột Kích theo cốt truyện (đề xuất) hay làm cơ chế xây trụ lặp lại?
3. Bản demo: 2 vùng chất lượng cao (đề xuất) hay cắt số phòng để đủ 6 vùng?
4. Hướng đồ họa map (chốt ở đầu GĐ7, tham khảo bộ tranh web).

Lộ trình trên đang đi theo các phương án đề xuất. Nếu đổi thứ tự vùng, chỉ cần đảo nội dung GĐ7–8.

## Quy ước git

- Nhánh `main` luôn mở được trong Unity, không lỗi console.
- Mỗi hạng mục làm trên nhánh `feat/P1-02-movement` → Pull Request → merge vào `main`.
- Commit theo dạng `feat(P1-03): ...`, `fix(...)`, `art(...)`, `docs(...)`, `chore(...)`.
- Tag mốc: `v0.1-prototype` (hết GĐ1), `v0.2-combat` (GĐ2), `v0.3-mechanics` (GĐ4), `v0.4-art` (GĐ6), `v0.5-demo` (GĐ7), `v1.0` (GĐ8).
