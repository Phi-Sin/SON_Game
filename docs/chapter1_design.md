# Chương 1 — Tiếng Vang Kim Loại (thiết kế thực thi)

> Mã hạng mục: P7-05. Nguồn: yêu cầu của Phi ngày 23/12/2026, spec §2, §3.2, §5–§7, §10.
> Chỗ nào khác spec thì theo yêu cầu mới nhất của Phi và được ghi ở mục "Khác spec".

## 1. Luồng chơi

Menu chờ → cutscene mở đầu → đoạn chơi ngắn "Lòng Than" → SON trồi lên vùng đất hoang (Thung Lũng Lõi, giai đoạn 0) → cổng thép → năm khu của thành phố hoang → boss → về vùng đất hoang (giai đoạn 1).

## 2. Ngân sách thời gian (mục tiêu 60 phút, người chơi lần đầu)

| # | Khu | Phòng | Mục tiêu | Nội dung chính |
| :- | :--- | :-: | :-: | :--- |
| 0 | Lòng Than (đoạn chơi ngắn) | 1 | 4 phút | Dạy chạy, nhảy, dash, đòn Hỏa đầu tiên |
| 1 | Vùng đất hoang | 1 | 5 phút | Gặp Oru, nhận MQ-01, nung chốt cổng thép |
| 2 | Ngoại ô đổ nát | 3 | 9 phút | Quái Kim đầu tiên, Quặng Bạc, vũng độc |
| 3 | Xưởng giả kim | 4 | 12 phút | Bánh răng, lưỡi cưa, cứu Kiem, mở lò rèn |
| 4 | Thư viện công thức | 3 | 9 phút | Nhận Bám Tường Từ Tính, phòng leo dọc |
| 5 | Kho vũ khí | 3 | 10 phút | Nhận hệ Kim, quái Tinh Anh, xung từ trường |
| 6 | Đại tàn tích | 2 | 7 phút | Màn rượt đuổi, Đài Hoa trước boss |
| 7 | Lò phản ứng: Goblin Thép | 1 | 5 phút | Boss 3 phase, lấy lại Lõi Kim |

**Đo được (23/12/2026):** người chơi máy đi hết đường chính một mạch trong 1149 giây game (19 phút): Lòng Than 54 s, Đất Hoang 44 s, Ngoại Ô 198 s, Xưởng 174 s, Thư Viện 331 s, Kho Vũ Khí 124 s, Đại Tàn Tích 96 s, Lò Phản Ứng 119 s. Máy biết sẵn đường, được hồi máu liên tục, không đọc chữ, bỏ cutscene. **Ước tính** cho người chơi lần đầu: 55–70 phút (di chuyển ×2–2,5, đánh ×3, thêm đọc, cutscene, thử lại boss và việc phụ). Con số thật xem ở màn "Hết Chương 1".

Tổng 61 phút là **ước tính lúc thiết kế**. Khi báo cáo phải nói rõ phần nào đo được (bot chạy hết đường chính) và phần nào ước tính.

## 3. Khóa và chìa

1. Tàn Hỏa (có sẵn) nung chốt thép: cổng vào thành phố, lối tắt trong xưởng.
2. Bám Tường Từ Tính (thư viện): giếng leo trong thư viện, đường về ngoại ô, kho vũ khí.
3. Hệ Kim (kho vũ khí): cắt dây xích mở đại tàn tích, và các phòng bí mật ở khu 2–4.

## 4. Quái

Bốn loại thường: Vảy Bạc (đi bộ), Rết Bánh Răng (lao), Chim Đồng (bay, bổ nhào), Máy Gác (robot bắn đạn).
Một Tinh Anh: Khiên Thiết. Boss: Goblin Thép Khổng Lồ, cao ít nhất 6 lần SON.
SON chưa có Tidal Bash ở chương 1, nên cửa sổ phản công của boss là **lõi lò trên ngực lộ ra sau cú nện**, đánh bằng Hỏa.

## 5. Nhiệm vụ

- MQ-01 Đóa Hoa Trong Tro Tàn: gặp Oru, mở cổng thép.
- MQ-02 Bạc Lạnh Tầng Mây: cứu Kiem, tìm Lõi Kim, hạ Goblin Thép.
- SQ-01 Búa Của Kiem: tìm cây búa trong kho vũ khí.
- SQ-02 Mảnh Hồi Ức: 3 bia tinh thể.
- Màn rượt đuổi ở Đại tàn tích, thưởng Hạt Sương Lõi (thêm 1 bình).

## 6. Hệ thống cần có

Menu chờ, tạm dừng, cài đặt, lưu game tại Đài Hoa Nhụy, HUD đóa hoa, hội thoại, nhiệm vụ, bình hồi máu (3 × 40 HP), lò rèn (Tier II), chuyển khu có màn mờ, thư viện âm thanh đọc folder của Phi.

## 7. Cách dựng phòng

- Bản đồ viết bằng ô 2 × 2 u trong `Tools/son-levels`, xuất JSON. Script kiểm tra đường đi được theo thông số nhảy và dash thật.
- Trước khi có Bám Tường: bậc cao tối đa 4 u, hố phẳng tối đa 6 u (nhảy) hoặc 14 u (nhảy + dash).
- Unity dựng scene từ JSON bằng menu, chạy lại được.

## 8. Nhân vật SON

Ảnh Phi gửi chỉ dùng tham khảo tướng tá, kiểu đồng phục và kiểu tóc. Sprite được vẽ mới hoàn toàn: thân vai rộng rắn chắc, áo bó ngắn tay sẫm màu, quần hakama rộng, đai lưng, tóc ngắn rối. Phần riêng của SON: ngọn tóc màu tàn lửa, khăn cánh hoa, đốm Tàn Hỏa ở ngực, vũ khí là than hồng. Không có sẹo, sâu quấn người hay katana.

## 9. Âm thanh

Folder `Assets/_Project/Audio/Source` chia sẵn theo loại, có hướng dẫn tên file. Thiếu file thì game vẫn chạy và im lặng ở chỗ đó.

## 10. Khác spec

- Ngoại hình SON theo yêu cầu 23/12, thay mô tả "nhỏ nhắn khoác cánh hoa" ở §2.2.
- Cửa sổ kết liễu của Goblin không cần Tidal Bash (spec §5.5).
