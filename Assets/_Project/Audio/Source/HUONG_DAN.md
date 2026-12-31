# Folder nguồn âm thanh của SON

Thả file `.wav`, `.ogg` hoặc `.mp3` vào đúng folder, **đặt tên đúng như cột "Tên file"** rồi quay lại Unity là game dùng ngay. Không cần kéo thả gì trong Inspector.

- Muốn một tiếng có nhiều biến thể (đỡ lặp): đặt `son_attack_1.wav`, `son_attack_2.wav`, `son_attack_3.wav`. Game chọn ngẫu nhiên.
- Mọi khóa đều đã có sẵn tiếng do máy tổng hợp trong `Audio/Generated` (tạo bằng `node Tools/son-audio/build.mjs`). File thả vào folder này cùng tên thì được dùng thay, nên có thể thay dần.
- Nhạc có thể có thêm hai lớp chạy cùng nhịp: `ten_combat` (to lên khi quái đuổi) và `ten_restored` (khi vùng đã khôi phục). Độ dài lớp phụ phải chia hết độ dài bản nền. Thay nhạc nền thì thay cả các lớp của nó, hoặc xóa lớp cũ.
- Nhạc và tiếng nền tự chạy lặp, nên cắt sao cho đầu cuối nối liền. Tiếng động thì cắt sát, không để khoảng lặng ở đầu.
- Kiểm tra game đã nhận những khóa nào: menu `SON > Chapter 1 > Refresh Audio Library`, xem dòng log.
- Tên folder con chỉ để dễ tìm. Khóa lấy từ tên file, không phân biệt hoa thường.

## Music (nhạc nền, chạy lặp)

| Tên file | Dùng ở | Gợi ý không khí |
|---|---|---|
| `music_title` | Menu chờ | Buồn, xa xăm, có hy vọng |
| `music_intro` | Cutscene mở đầu | Rơi từ trên cao xuống, u tối dần |
| `music_prologue` | Lòng Than (đoạn chơi ngắn đầu game) | Âm ỉ, cô độc |
| `music_wasteland` | Vùng đất hoang lúc còn chết | Trống trải, gió |
| `music_wasteland_alive` | Vùng đất hoang sau khi khôi phục | Ấm, lung linh |
| `music_suburb` | Ngoại ô Phế Đô | Khám phá, hơi căng |
| `music_factory` | Xưởng Giả Kim | Nhịp máy móc, đều |
| `music_library` | Đại Thư Viện | Bí ẩn, vang |
| `music_armory` | Kho Vũ Khí Cổ | Nặng, kim loại, nguy hiểm |
| `music_ruins` | Đại Tàn Tích | Hùng vĩ, linh thiêng |
| `music_boss` | Lò Phản Ứng, trước khi boss thức | Nén, chờ đợi |
| `music_boss_fight` | Đánh Goblin Thép Khổng Lồ | Dồn dập, hoành tráng |
| `music_ending` | Cutscene khôi phục và kết chương | Vỡ òa, sáng |

## Ambience (tiếng nền, chạy lặp)

| Tên file | Dùng ở |
|---|---|
| `amb_cave` | Lòng Than |
| `amb_wasteland` / `amb_wasteland_alive` | Vùng đất hoang trước / sau khôi phục |
| `amb_city` / `amb_city_alive` | Các khu thành phố hoang trước / sau khôi phục |

Năm khóa này đang dùng tạm tiếng nền cũ trong project. Có file của bạn thì file của bạn được ưu tiên.

## SFX/Player

`son_step` bước chân · `son_jump` nhảy · `son_land` chạm đất · `son_dash` lướt · `son_wall` bám tường · `son_bash` bật từ vật thể · `son_hurt` trúng đòn · `son_death` gục · `son_fall` rơi vực · `flask_drink` uống bình · `flask_heal` máu hồi

## SFX/Combat

`son_attack` chém thường · `son_attack_kim` chém hệ Kim · `son_skill` kỹ năng · `son_ultimate` tuyệt kỹ · `son_reaction` phản ứng nguyên tố
`son_swap` đổi vũ khí · `son_guard` đỡ đòn bằng khiên · `son_shot_cung`, `son_shot_no`, `son_shot_sung`, `son_shot_phao` tiếng bắn từng vũ khí xa · `forge_upgrade` nâng cấp, dựng lại đền

## SFX/Enemies

`enemy_spot` quái vừa phát hiện SON · `enemy_warn` quái báo trước đòn · `enemy_attack` quái vung đòn · `enemy_shoot` Máy Gác bắn · `enemy_hit_armor` chém trúng giáp · `enemy_hit` chém trúng thịt · `enemy_block` bị khiên chặn · `enemy_shatter` vỡ giáp · `enemy_death` quái chết

Boss: `boss_weak_grow` điểm yếu mọc ra · `boss_weak_hit` chém trúng điểm yếu · `boss_weak_break` điểm yếu vỡ · `boss_collapse` gục xuống · `boss_rise` đứng dậy · `boss_sweep_wind` hạ tay lấy đà quét · `boss_breath` phun lửa · `boss_roar` gầm · `boss_step` bước · `boss_slam` nện đất · `boss_sweep` quét tay · `boss_shoot` phun lửa · `boss_clang` chém vào giáp thép · `boss_core_open` lộ lõi · `boss_core_hit` chém trúng lõi · `boss_death` gục

## SFX/World

- Vật phẩm: `pickup_ore` nhặt quặng · `item_key` nhặt vật quan trọng · `ability_get` nhận năng lực · `stele_read` đọc bia
- Đài hoa: `shrine_bloom` nở và nghỉ · `shrine_warp` dịch chuyển
- Cổng: `gate_melt` thép chảy · `gate_chain` đứt xích · `arena_gate` cửa sập phòng đánh quái · `cage_break` phá lồng
- Phòng đánh quái: `encounter_start` · `encounter_clear`
- Bẫy: `hazard_spikes` gai · `hazard_toxic` dịch độc · `hazard_saw` cưa · `hazard_press` búa máy · `hazard_vent` xả hơi · `hazard_magnet` nam châm
- Vật dọc đường: `prop_chain` xích đung đưa · `prop_bell` chuông · `prop_glow` hoa, nấm sáng lên · `prop_chime` tinh thể ngân · `prop_pot_break` bình vỡ · `prop_rattle` đồ kim loại rung · `prop_gear` bánh răng quay · `prop_birds` đàn chim bay lên
- Khác: `platform_crumble` bệ sập · `trial_start` thử thách dịch dâng · `crate_hit` · `crate_break` · `forge_upgrade` rèn xong · `area_exit` sang khu khác · `area_rise` bay lên khỏi hang · `chapter_end` hết chương

## SFX/UI

`ui_open` · `ui_close` · `ui_move` · `ui_confirm`

Phân cảnh: `lep_chirp` Lép gọi · `qte_show` nút bấm nhanh hiện ra · `qte_hit` bấm trúng · `qte_miss` bấm hụt · `scene_wonder` hiện tượng đẹp · `puzzle_chime` chuông câu đố (cao độ tự đổi theo từng chuông). Bảy khóa này đang có tiếng tạm tự tổng hợp trong `Audio/UI`, thả file cùng tên vào đây là thay.

## Talk (tiếng tít lời thoại)

Game không lồng tiếng. Mỗi nhân vật có một bộ tiếng tít riêng `talk_<tên>_1`, `talk_<tên>_2`…: mỗi file là một nốt, game phát lần lượt theo chữ hiện ra. Tên là id nhân vật (`son`, `oru`, `kiem`, `lep`, `mien`…; boss: `goblin`, `vien`, `ret`, `megalo`, `phuong`, `than`; người kể: `ke`).

Âm sắc, giai điệu, nhịp sửa ở `Tools/son-story/cast.mjs`, rồi chạy `node Tools/son-story/build.mjs` và `node Tools/son-audio/build.mjs talk`. Âm lượng riêng ở Cài đặt, mục Tiếng tít lời thoại.
