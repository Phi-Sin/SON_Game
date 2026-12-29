# Vật phẩm, vũ khí, chế tạo và thứ tự chương (P4-02)

Yêu cầu của Phi ngày 24/12/2026. Chỗ ghi *(đề xuất)* là lựa chọn của Claude, đổi được. Số liệu gốc nằm ở `Editor/Chapter/ItemTable.cs` và `ArsenalTable.cs`; chạy menu **SON > Chapter 1 > Rebuild Weapons and Crafting** để ghi lại asset.

## 1. Nguyên tắc

- Vật phẩm khan hiếm. Mỗi quái có 10% rơi đúng một món riêng của nó.
- Chế tạo tuyến tính: mỗi món chỉ mạnh dần, không có hai nhánh chỉ số.
- Cây, đá, kim loại, thú đã lấy thì mất tới khi người chơi thoát ra menu rồi vào lại.
- Bảy bậc, bảy màu khung: không màu, xanh lá, xanh dương, tím, vàng, đỏ, bảy màu xoay vòng.
- Mỗi vùng cho nguyên liệu của một bậc: Kim bậc 2, Mộc 3, Thổ 4, Thủy 5, Hỏa 6, Tâm Địa Cầu 7.

## 2. Vũ khí

SON mang một món gần và một món xa. Mỗi món có combo ba nhịp, một động tác thu thế cũng là đòn đánh, một đòn tráo khi đổi vũ khí giữa combo và hai kỹ năng riêng (K tốn Spirit, U tốn Nộ Hoa).

- Gần (8): kiếm, khiên, giáo, găng, côn nhị khúc, dao găm, đao, song kiếm.
- Xa (4): cung, nỏ, súng, đại bác.
- Rèn món mới và lên bậc 2 cần thêm một món quái riêng của vũ khí đó.
- Lên bậc 2 cần Tim Goblin Thép (chỉ cần có, không mất).

## 3. Sáu món giáp

| Món | Tác dụng | Bậc 2 đến bậc 7 |
|---|---|---|
| Giáp Đầu | Spirit tối đa | +10 đến +80 |
| Giáp Người | Máu tối đa | +20 đến +200 |
| Giáp Tay | Giảm sát thương nhận | 5% đến 34% |
| Găng Tay | Sát thương | +6% đến +46% |
| Quần | Giảm lực hất | 12% đến 65% |
| Giày | Hồi Dash nhanh hơn | 8% đến 48% |

## 4. Thuốc và bẫy

Mang tối đa 3 mỗi loại, gán vào phím 1 đến 4. Tay cầm: D-pad trái chọn, phải dùng.

| Món | Tác dụng |
|---|---|
| Cao Hồi Máu | Hồi ngay 45% máu |
| Thuốc Cuồng Lực | +35% sát thương, 25 giây |
| Thuốc Da Đá | Giảm 35% sát thương nhận, 25 giây |
| Thuốc Sương | Hồi 6 Spirit mỗi giây, 15 giây |
| Bẫy Gai | Đâm và làm choáng 1,2 giây |
| Bẫy Nhựa | Trói chân 4 giây |
| Lọ Bào Tử | Ném, vỡ thành vùng độc 5 giây |

## 5. Đền phép

Đền đổ nát: chạm vào thì hoa bén lửa, lưu game, hồi đầy, làm điểm hồi sinh. Muốn dịch chuyển, chế tạo, đổi trang bị và khảm nguyên tố thì phải góp Đá Đền (và một ít kim loại) để dựng lại. Bài kiểm tra `ChapterOneHoldsEnoughStoneToRebuildEveryShrine` giữ cho một lượt chơi luôn đủ đá.

Khảm nguyên tố mở sau khi hạ boss đầu tiên. Mỗi vũ khí mang một nguyên tố đã chinh phục.

## 6. Thứ tự chương theo tương khắc

Vào mỗi vùng, người chơi luôn cầm sẵn nguyên tố khắc được vùng đó:

| Chương | Vùng | Nguyên tố mở đường | Nhận được |
|---|---|---|---|
| Mở đầu | Lòng Than | | Tàn Hỏa |
| 1 | Kim | Hỏa khắc Kim | Kim |
| 2 | Mộc | Kim khắc Mộc | Mộc |
| 3 | Thổ | Mộc khắc Thổ | Thổ |
| 4 | Thủy | Thổ khắc Thủy | Thủy |
| 5 | Hỏa | Thủy khắc Hỏa | Chân Hỏa (Tàn Hỏa trưởng thành) |
| 6 | Tâm Địa Cầu | đủ năm | |

Tương sinh dùng cho hai vũ khí: đánh bằng nguyên tố này rồi đổi sang nguyên tố nó sinh ra thì có phản ứng. Mỗi chương mở thêm cặp *(đề xuất)*:

- Hết chương 2 (Hỏa, Kim, Mộc): Mộc sinh Hỏa.
- Hết chương 3: Hỏa sinh Thổ, Thổ sinh Kim.
- Hết chương 4: Kim sinh Thủy, Thủy sinh Mộc. Đủ vòng.

Lối tắt giữa các vùng kề nhau trên bản đồ cũng theo vòng tương sinh (`son_game_spec.md` mục 3.1).

## 7. Mỗi nguyên tố một cách chinh phục *(đề xuất)*

Không nguyên tố nào nhận bằng cách chạm vào. Mỗi thử thách dùng đúng tính cách của nguyên tố và không giống thử thách khác. Trong code: lớp con của `ElementTrial`.

| Nguyên tố | Tính cách | Thử thách | Tình trạng |
|---|---|---|---|
| Kim | Rèn | Tàn Hỏa nung Lõi Kim, nện búa đúng nhịp năm nhát, nhịp nhanh dần. Hụt thì nguội một nhát. | Đã làm (`KimForgeTrial`) |
| Mộc | Gieo trồng | Gieo một hạt ở đầu vùng, dẫn nước và ánh sáng cho nó qua ba nơi, rồi leo chính cái cây đó lên gặp Tinh Linh Mộc. | Chương 2 |
| Thổ | Trụ vững | Đứng giữa trận động đất, không được rời bệ: đỡ và dậm trả từng đợt sóng đất. | Chương 3 |
| Thủy | Thuận dòng | Không đánh. Thả mình theo dòng xoáy, bơi ngược thì bị đẩy ra, đọc dòng nước mà tới tâm. | Chương 4 |
| Hỏa | Chịu lửa | Mang ngọn lửa lên đỉnh núi. Máu cháy dần, càng gần đỉnh sức càng mạnh. Dập lửa thì an toàn nhưng phải châm lại. | Chương 5 |

## Ấn Ngũ Hành (29/12/2026)

Trang "Ấn" trong màn chế tạo, rèn ở lò của Kiem hoặc đền phép. Ấn tác động lên mọi vũ khí đang khảm nguyên tố đó.

- **Bậc 1:** có ngay khi chinh phục nguyên tố, khảm được vào vũ khí.
- **Bậc 2** (nguyên liệu của vùng): chiêu tốn ít Linh Lực hơn 20%, tầm chiêu rộng thêm 15%.
- **Bậc 3** (nguyên liệu của vùng, và đã hạ con hai màu của vùng đó): Kim chém vỡ đạn của quái; Mộc hồi 5% máu mỗi chiêu trúng; Thổ làm choáng 0,6 giây; Thủy hoàn lại 10 Linh Lực mỗi chiêu trúng, và phản ứng Ngưng Sương tạo hai giọt Bash cùng lúc; Hỏa thiêu cháy mục tiêu.

Số liệu ở `ArsenalTable.cs`.
