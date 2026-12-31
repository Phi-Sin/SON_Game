# SON — hướng dẫn cho Claude Code

Game Metroidvania 2.5D (pixel 32-bit + 3D), Unity 6 LTS, URP 3D. Solo dev: Phi. Trả lời bằng **tiếng Việt**.

## Tài liệu nguồn
- Đặc tả đầy đủ: `docs/son_game_spec.md` (GDD + Tech Spec). Đọc mục liên quan trước khi code một hệ thống.
- Lộ trình & tiến độ: `docs/ROADMAP.md`. Mỗi việc gắn mã `Px-yy`; xong thì đánh dấu `[x]` trong cùng commit.
- Cài môi trường: `docs/SETUP_WINDOWS.md`.

## Quy ước kỹ thuật
- Repo gốc = thư mục project Unity (`Assets/`, `Packages/`, `ProjectSettings/`).
- Code game trong `Assets/_Project/Scripts/<Core|Player|Combat|Enemies|Progression|World>/`, namespace `SON.<Module>`.
- Assembly Definition: `SON.Core` (`Scripts/Core`), `SON.Gameplay` (phần còn lại của `Scripts/`, gồm Player/Combat/Enemies/Progression/World), `SON.Editor` (`_Project/Editor`, namespace `SON.EditorTools` để không đè tên lớp `UnityEditor.Editor`), `SON.Tests.EditMode` / `SON.Tests.PlayMode` trong `Assets/_Project/Tests/{EditMode,PlayMode}`. Tách thêm asmdef cho một module khi nó lớn.
- Unity 6.7 LTS (`6000.7.1f1`). Scene làm việc: menu **SON → Scenes → Open Sandbox** (mở `PersistentCore` + `Sandbox_Greybox` additive).
- Phím thử (tạm, chốt lại ở GĐ3 khi có Bánh xe Ngũ Hành): di chuyển WASD/mũi tên/cần trái · nhảy Space/A (thêm 2 lần trên không) · Dash Left Shift/B · bám tường giữ Ctrl/RT, W/S leo lên/xuống · Tidal Bash giữ chuột phải hoặc L / LT gần giọt sương, ngắm bằng hướng di chuyển, thả để phóng · F1 ẩn/hiện bảng phím thử.
- Scene thử: menu `SON/Scenes/Open Traversal Gallery` (đường khóa–chìa Hỏa → Kim → Mộc → Thổ → Thủy → Hỏa; dựng lại `SON/Traversal/Build Traversal Gallery`; F5 khóa lại, F6 mở hết), `Open World Showcase` (Thung Lũng Lõi 6 giai đoạn + 5 vùng, phím [ ] đổi, R chuyển u ám ↔ đã giải phóng; dựng lại `SON/World/Build World Showcase`), `Open Boss Arena` (Boss 3 phase, bản thử dùng làm khung cho Cự Rết Lòng Núi; dựng lại `SON/Enemies/Build Boss Arena`), `Open Enemy Arena` (quái Kim, Tinh Anh, Đột Biến, Đài Hoa Nhụy, hố rơi; dựng lại `SON/Enemies/Build Enemy Arena`, dữ liệu quái `Data/Enemies`), `Open Combat Arena` (hình nộm 5 hệ), `Open Greybox Rooms` (4 phòng greybox), `Open Sandbox`, `Open Art Benchmark`. Dựng lại: `SON/Greybox/Build Test Rooms`, `SON/Combat/Build Combat Arena`. Thông số chiến đấu: `Data/Elements/CombatTuning_Default`, bộ chiêu 5 hệ: `Data/Elements/Movesets` (ghi đè số mặc định: `SON/Combat/Rebuild Movesets`). Hiệu ứng chiêu: pixelfx (MIT) — sửa `Tools/pixelfx/vfx.json`, chạy `node Tools/pixelfx/export.mjs` (cần bản clone pixelfx ở `../pixelfx` hoặc biến `PIXELFX_DIR`), rồi `SON/VFX/Import Pixelfx Sheets`. Nền thế giới: vẽ bằng `Tools/son-world` (xem README trong đó; cần engine pixelcore), xuất vào `Art/World/<Vùng>`, nhập tất cả bằng `SON/World/Build World Showcase`, nhập lẻ bằng `SON/World/Import World Manifest...`. Tranh tham khảo cũ và asset Gemini (đã gỡ 21/12) không đưa vào game.
- Chương 1 (P7-05): mở scene `PersistentCore` rồi bấm Play là vào menu chờ. Bản đồ viết bằng `Tools/son-levels/levels.mjs` → `node Tools/son-levels/build.mjs` → menu `SON/Chapter 1/4. Build All Areas` (dựng lại hết: `Build All (1-4)`). Lời thoại, nhiệm vụ, câu Lép, phân cảnh: `Tools/son-story/story.mjs` → `node Tools/son-story/build.mjs` ghi vào `Data/Story/chapter1.json`; NPC và điểm kích hoạt phân cảnh đặt ở `Tools/son-levels/story.mjs` (cách thêm NPC: `docs/story_design.md`). Thông số chung: `Resources/Chapter1.asset`. Âm thanh Phi cấp: `Audio/Source` (bảng tên file trong `HUONG_DAN.md`). Sau khi sửa bản đồ chạy `SON/Chapter 1/Check Reachability` (dò đường bằng `PlayerMotor` thật, tìm hố kẹt) hoặc test `ChapterLevelTests`; muốn máy chơi thật cả chương thì gọi `ChapterBot.Run()` lúc đang Play. Test hoặc script chạy game phải đặt `WorldState.PathOverride` để không ghi đè bản lưu của Phi.
- Vùng sau chương 1 (Mộc trở đi): cùng bộ công cụ, mỗi vùng một file `moc.mjs`, `tho.mjs`... trong `Tools/son-levels`, `Tools/son-story`, `Tools/son-art/{backdrops,beasts}`; bảng vùng ở `Scripts/Chapter/Realms.cs`; quái ở `Editor/Chapter/ChapterContentBuilder.Regions.cs`; dựng scene bằng menu `SON/Chapter 2/Build Areas (Mộc)`. Vào thẳng một khu để thử: danh sách `GameFlow.TestStarts`. `ChapterBot` chơi được từ mọi điểm đó, nhớ đặt `WorldState.PathOverride` trước.
- Bản đồ, đột kích, quái hai màu: `Tools/son-story/vay.mjs` (lời), `Tools/son-levels/story.mjs` (`siege`, `MUTANTS`), `Scripts/Chapter/{SiegeCore,MapFog,ChapterUI.Map}.cs`. Sửa bản đồ khu xong phải chạy lại `SON/Chapter 1/2. Build Content` để `WorldMap.asset` khớp (test `FlowerMapMatchesTheLevels` canh việc này). Sửa JSON ngoài Editor thì `AssetDatabase.Refresh()` trước khi dựng scene.
- Chữ và phím: mọi chữ hiện cho người chơi đi qua `LiveText` hoặc `Story.Keys` để tự đổi ngôn ngữ và tên phím. Viết phím mặc định trong ngoặc nhọn (`{F}`, `{SPACE}`), không viết cứng "[F]". Thêm hoặc sửa câu tiếng Việt thì thêm dòng `tiếng Việt ⇒ tiếng Anh` vào `Tools/son-lang/story.txt` (lời truyện) hoặc `ui.txt` (giao diện, tên), chạy `node Tools/son-lang/build.mjs`; `LangTests` báo câu còn thiếu.
- Đền thử thách: `Tools/son-levels/den.mjs`, `Scripts/Chapter/ChaseTrial.cs`. Căn cứ: `BaseSite.cs`, giá nguyên liệu trong `Editor/Chapter/ArsenalTable.cs`.
- Thứ tự làm (Phi chốt 18/12/2026): cơ chế → đồ họa nhân vật & vật phẩm → animation → world. Làm cơ chế trên greybox với hình giữ chỗ; bộ tranh web chỉ để tham khảo, không đưa vào game.
- Điều khiển Editor: `unity status`, `unity command test run --mode editor --filter SON --filter-type Assembly`, `unity command script eval --file <file.cs>`.
- **Không hardcode thông số**: dùng ScriptableObject trong `Assets/_Project/Data/`.
- Vật lý di chuyển chạy trong `FixedUpdate` 60 Hz. Thông số Game Feel theo spec §4.1.
- Pixel art chương 1: 32 PPU, Bilinear, shader `SON/Sprite` tự giữ pixel nét; Compression None. VFX pixelfx vẫn 16 PPU, Filter Point. UI vẽ sprite theo pixel phải chia theo `pixelsPerUnit`.
- Nền, đất, cây cỏ chương 1: `node Tools/son-art/build-backdrops.mjs|build-grounds.mjs|build-decor.mjs [chủ đề]`, rồi dựng lại khu. Màu và mật độ từng khu ở bảng `Styles` trong `Editor/Chapter/AreaArtBuilder.cs`.
- Nhân vật, quái, boss, vũ khí, vật phẩm là pixel thật: một điểm ảnh = 1/16 đơn vị, lưu thành ô 2×2 trong ảnh 32 px mỗi đơn vị (`Tools/son-art/lib/pixel.mjs`). Hiệu ứng (`fx`) và nền giữ nét mượt cũ. Hình không được chạm mép khung, nới ô (`w h ox oy`) nếu chạm.
- Thoại không lồng tiếng: mỗi người nói có tiếng tít riêng ở `Tools/son-story/cast.mjs`, dựng bằng `node Tools/son-audio/build.mjs talk`.
- Gameplay không cấp phát GC: dùng object pool cho đạn, VFX, số sát thương.
- Tên enum nguyên tố: `ElementType { None, Kim, Moc, Tho, Thuy, Hoa }` (không dấu).
- Luôn để `.meta` đi kèm file; không sửa tay file `.unity`/`.prefab` khi có Editor mở — điều khiển Editor qua Unity CLI (`unity command ...`, skill `using-unity` → `unity-cli`) hoặc MCP for Unity.

## Git
- Nhánh `feat/Px-yy-ten-ngan`, commit `feat(Px-yy): mô tả`. `main` phải luôn mở được, không lỗi console.
- Ảnh, âm thanh, model 3D đi qua Git LFS (đã cấu hình trong `.gitattributes`). Không commit `Library/`, `Temp/`, `Logs/`, `UserSettings/`.
- Trước khi commit: không lỗi compile, test EditMode liên quan chạy qua.
