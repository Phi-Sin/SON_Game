# SON — Đặc Tả Thiết Kế Game & Kiến Trúc Kỹ Thuật (GDD & Tech Spec)

> [!NOTE]
> Tài liệu này tổng hợp và mở rộng trực tiếp từ nguyên mẫu ý tưởng hiện có trên [dothephi.com/projects](https://dothephi-com-website-git-claude-project-thread-97zrr8-phi-ec18.vercel.app/projects) (`lore.txt`, bảng màu Ngũ Hành, bộ tài sản `960×540` / `manifest.json` v2) kết hợp với định hướng lối chơi **Metroidvania (Ori)**, mỹ thuật **Pixel 32-bit pha 3D (Dave the Diver)**, cơ chế **Ngũ Hành Kích Hệ** và **Chế tạo tuyến tính**.

---

## 1. Tổng Quan & Tầm Nhìn Dự Án (Executive Summary)

### 1.1. Định danh sản phẩm

| Hạng mục | Đặc tả |
| :--- | :--- |
| **Tên dự án** | **SON** |
| **Khẩu hiệu (Tagline)** | *"Trái đất chỉ còn là một khối than đang tàn lụi. Trong lòng nó, một đóa hoa bất chấp nở rộ."* |
| **Thể loại** | 2.5D Action Platformer · Metroidvania · Elemental Combat · Linear Crafting |
| **Định hướng mỹ thuật** | 32-bit Modern Pixel Art trong không gian 3D (Hybrid 2D Pixel Sprites + 3D Terraced Geometry & Dynamic Lighting) |
| **Tham chiếu chính** | **Ori** (cảm giác di chuyển bay bổng, cấu trúc Metroidvania, khung cảnh nhiều lớp hùng vĩ) + **Dave the Diver** (đồ họa pixel 32-bit kết hợp địa hình/ánh sáng 3D có chiều sâu) |
| **Engine mục tiêu** | **Unity 6 (LTS)** — Universal Render Pipeline (**URP 3D**) |
| **Độ phân giải gốc (Art Grid)** | `960×540` px · `16 Pixels Per Unit (PPU)` · `Filter Mode: Point` · `Compression: None` |
| **Thời lượng chơi mục tiêu** | 12–16 giờ (tuyến chính) · 20–25 giờ (hoàn thành 100%, nhiệm vụ phụ & thử thách ẩn) |
| **Nền tảng ưu tiên** | PC (Steam, hỗ trợ tối ưu Steam Deck & Tay cầm) → Mở rộng Console sau phát hành |
| **Đội ngũ** | Solo Developer (Đỗ Thế Phi) — kiến trúc mô-đun hóa tối ưu cho quy mô 1 người |

### 1.2. Bốn trụ cột thiết kế (Core Design Pillars)

1. **Vũ Đạo Không Gian Hùng Vĩ (Acrobatic Scale — tinh thần Ori):** Nhân vật có kích thước nhỏ so với cảnh quan đa tầng, di chuyển mượt mà, phản hồi tức thì, sử dụng kỹ năng nguyên tố để biến mỗi màn chơi thành một bài toán di chuyển (platforming) đầy cảm xúc.
2. **Chiều Sâu Pixel 32-bit Pha 3D (HD-2.5D Hybrid — tinh thần Dave the Diver):** Địa hình là khối 3D bậc thang phủ texture pixel sắc nét, nhân vật và sinh vật là sprite pixel 2D sống trong camera phối cảnh 3D với ánh sáng động, tia nắng (god rays), phản chiếu mặt nước và sương khí quyển.
3. **Chiến Thuật Ngũ Hành Kích Hệ (Elemental Mastery):** Chiến đấu không chỉ dựa vào phản xạ mà buộc người chơi đọc thuộc tính **Bacterian**, xoay hệ **Tương Khắc** để phá giáp nguyên tố (Kích Hệ) và nối chuỗi **Tương Sinh** để tối đa hóa sát thương và hiệu ứng phản ứng.
4. **Chế Tạo Tuyến Tính & Hồi Sinh Thế Giới (Purposeful Progression):** Tài nguyên thu thập từ từng vùng gắn chặt với cây nâng cấp tuyến tính rõ ràng (không crafting tự do kiểu sandbox). Mỗi vùng được thanh tẩy sẽ trực tiếp thay đổi màu sắc, ánh sáng và sự sống của toàn bộ thế giới.

### 1.3. Đồng bộ với bản nháp hiện tại trên `dothephi.com/projects`

| Yếu tố ở bản nháp web | Điều chỉnh trong Spec Metroidvania chính thức | Lý do thiết kế |
| :--- | :--- | :--- |
| Thể loại Action RPG · Chế tạo · Xây căn cứ (Terraria) | Tập trung **Action Platformer Metroidvania** + **Chế tạo tuyến tính** | Tránh loãng trải nghiệm và tránh phình khối lượng phát triển (scope creep) của sandbox tự do. |
| Căn cứ & Thủ thành như một đế chế nhỏ | **Thung Lũng Lõi (Sanctuary Hub)** nâng cấp theo mốc tuyến tính + **Sự kiện Đột Kích Căn Cứ (Story Siege)** theo tiến trình cốt truyện | Giữ trọn tinh thần "căn cứ giữa thung lũng" và "chiêu mộ NPC" như trong tranh toàn cảnh, đồng thời hòa hợp nhịp chơi kiểu *Ori / Hollow Knight*. |
| Bộ tài sản 7 lớp parallax (`960×540`, `16 PPU`, `manifest.json`) | Kế thừa 100% quy ước `backwall → midwall → nearwall` và nâng cấp tầng `midwall` thành khối 3D bậc thang | Tận dụng toàn bộ pipeline nghệ thuật đã xây dựng, không phải làm lại từ đầu. |

---

## 2. Cốt Truyện, Thế Giới Quan & Tuyến Nhân Vật (Narrative & Lore)

### 2.1. Tiền sử & Tiền đề (Premise)

Bối cảnh diễn ra ở kỷ nguyên **trước khi Trái Đất thực sự được khai sinh**. Hành tinh sơ khai khi ấy là một khối đất đá cằn cỗi, mục nát, nơi sự sống chưa từng kịp hình thành. Thế nhưng giữa sự khắc nghiệt đó, một chủng sinh vật ký sinh mang tên **Bacterian** đã tiến hóa để tồn tại bằng cách **hấp thụ trực tiếp năm nguyên tố nền tảng: Kim, Mộc, Thủy, Hỏa, Thổ**.

Thứ đáng lẽ phải kiến tạo nên bầu khí quyển, đại dương, rừng núi và muôn loài, nay bị Bacterian hút cạn chỉ để nuôi dưỡng bản năng sinh tồn mù quáng. Theo hàng thiên niên kỷ, lớp vỏ địa cầu khô héo, nứt vỡ và lụi tàn thành **một khối than âm ỉ**, chỉ còn là vấn đề thời gian trước khi tất cả hóa thành tro bụi lạnh lẽo.

Ngay tại khoảnh khắc hấp hối ấy — **như một phản ứng kháng thể của chính hành tinh** — một đóa hoa năm cánh bất chấp nở rộ từ tàn lửa cuối cùng trong lòng địa cầu. Không tên, không tuổi, không nguồn gốc. Chỉ có một thể xác mong manh và một trái tim rực cháy: **SON**.

### 2.2. Nhân vật chính — SON (Đóa Hoa Kháng Thể)

- **Bản chất:** Sinh thể nhân hình nhỏ nhắn sinh ra từ nhụy của Đóa Hoa Kháng Thể, khoác lớp cánh hoa có khả năng đồng điệu và chuyển hóa 5 luồng nguyên tố.
- **Tiến hóa thị giác theo tiến trình (Visual Progression):**
  - *Mở đầu (Chương 0):* Thân thể mảnh khảnh mang sắc trắng ngà và một đốm **Tàn Hỏa** nhỏ ở ngực (`#ffe08a`).
  - *Sau mỗi vùng thanh tẩy:* Lớp cánh hoa trên vai/áo choàng của SON mọc thêm một đường vân màu tương ứng với nguyên tố vừa thu phục (`Kim #dde3ea → Mộc #5db536 → Thổ #d6a35c → Thủy #38aee6 → Hỏa #f48a22`).
  - *Hoàn thiện 5 hệ:* SON tỏa hào quang Ngũ Sắc cân bằng, các bước chạy để lại hạt phấn phát sáng thay vì bụi tro.

### 2.3. Chủng phản diện — Bacterian & Ngũ Thái Cổ Ký Sinh

Bacterian không phải đội quân có trí tuệ chính trị, mà là **hệ sinh thái ký sinh tham lam đã biến dị theo từng nguyên tố chúng nuốt chửng**. Mỗi vùng đất giữ một **Lõi Nguyên Tố** (trái tim của cánh hoa đó), được canh giữ từ thuở sơ khai bởi một **Thủ Hộ Thú** khổng lồ. Mỗi Thái Cổ Bacterian đã chui vào cơ thể Thủ Hộ Thú, chiếm xác và bám vào Lõi để hút nguyên tố. Hạ boss là giải phóng Thủ Hộ Thú khỏi ký sinh và lấy lại Lõi *(cập nhật theo Phi, 21/12/2026)*:

1. **Vùng Kim — Goblin Thép Khổng Lồ (ký sinh: Ferrum-Bacterian):** Gã goblin kim loại cao như tòa tháp, thân ghép từ giáp, bánh răng và vũ khí của thành phố giả kim, canh giữ **Lõi Kim** trong tàn tích giả kim lớn nhất.
2. **Vùng Mộc — Cự Viên Cổ Thụ (ký sinh: Myco-Bacterian):** Con vượn khổng lồ kiểu King Kong, lông phủ rêu, dây leo và nấm ký sinh, ngự trong lòng cây cổ thụ siêu lớn, giữ **Lõi Mộc**.
3. **Vùng Thổ — Cự Rết Lòng Núi (ký sinh: Litho-Bacterian):** Con rết khổng lồ vỏ đá và quặng, cuộn quanh lòng ngọn núi lớn nhất, giữ **Lõi Thổ**. *(Boss thử "Ký Sinh Thiết Lân" hình rết ở `Boss_Arena` dùng lại làm khung cho boss này.)*
4. **Vùng Thủy — Megalodon Thành Chìm (ký sinh: Abyss-Bacterian):** Cá mập cổ đại khổng lồ tuần tra thành phố chìm kiểu Atlantis dưới đáy biển, giữ **Lõi Thủy**.
5. **Vùng Hỏa — Hỏa Phượng (ký sinh: Pyro-Bacterian):** Phượng hoàng lửa làm tổ trong miệng núi lửa, nắm giữ **Tinh Linh Hỏa** (Lõi Hỏa); mỗi lần sải cánh là một cơn mưa tàn lửa.
6. **Trùm Cuối (Tâm Địa Cầu) — Hỗn Mang Lõi (Ather-Bacterian):** Khối ký sinh nguyên thủy đầu tiên bám thẳng vào Trái Tim Trái Đất, có khả năng luân phiên cả 5 lớp giáp Ngũ Hành.

### 2.4. Dàn NPC tại Căn Cứ Thung Lũng Lõi (Sanctuary NPCs)

Các NPC không phải "con người hiện đại" (vì bối cảnh là trước khai sinh nhân loại), mà là **những Tàn Linh Nguyên Tố / Kháng Thể Sơ Khai (Proto-Spirits)** bị Bacterian đánh vỡ và mắc kẹt ở 5 vùng. Giải cứu họ qua nhiệm vụ chính/phụ sẽ đưa họ về **Thung Lũng Lõi**, mở khóa các trạm chế tạo tuyến tính:

| NPC | Nguồn gốc / Khu vực giải cứu | Vai trò tại Căn Cứ |
| :--- | :--- | :--- |
| **Lão Nhụy (Oru)** | Có sẵn tại Thung Lũng Lõi | Người dẫn chuyện, giữ lửa Đài Hoa Lõi, giao tuyến Nhiệm vụ Chính và nâng cấp **Lá Chắn Nhụy**. |
| **Thợ Rèn Bạc (Kiem)** | Giải cứu ở **Vùng Kim** | Mở **Lò Rèn Tuyến Tính** — rèn & nâng cấp **Vũ Khí Lõi** (`Tier I → V`) và **Ấn Kim**. |
| **Học Giả Dược Thảo (Mien)** | Giải cứu ở **Vùng Mộc** | Mở **Vườn Giả Kim** — nâng cấp **Bình Nhựa Hoa**, điều chế thuốc bổ trợ cố định và **Ấn Mộc**. |
| **Khắc Tinh Gia (Thach)** | Giải cứu ở **Vùng Thổ** | Mở **Bàn Khảm Tinh Thể** — nâng cấp khe ngọc bị động, mở rộng túi tài nguyên và **Ấn Thổ**. |
| **Người Vẽ Hải Đồ (Luu)** | Giải cứu ở **Vùng Thủy** | Mở **Đài Bản Đồ** — đánh dấu kho báu, lối tắt Tương Sinh, điểm ẩn trên bản đồ 6 vùng và **Ấn Thủy**. |
| **Kẻ Giữ Tàn Tro (Nhat)** | Giải cứu ở **Vùng Hỏa** | Mở **Lò Dung Hợp Tối Thượng** — mở khóa **Ấn Hỏa Bậc 3**, rèn trang bị cuối chuẩn bị xuống Tâm Địa Cầu. |

### 2.5. Cấu trúc Cốt truyện 6 Chương (6-Act Narrative Arc)

- **Chương 0 — Khối Than & Hạt Mầm (Trung Tâm):** SON tỉnh giấc giữa Thung Lũng Lõi phủ tro tàn, đánh thức **Tàn Hỏa Sơ Khai** trong tim. Quan sát bức toàn cảnh 5 vùng đất đang héo úa từ đỉnh núi.
- **Chương 1 — Tiếng Vang Kim Loại (Vùng Kim):** Dùng Tàn Hỏa nung chảy lớp giáp bạc đầu tiên, giải cứu Kiem, thanh tẩy Phế Đô Giả Kim. Cánh hoa Kim phát sáng; ánh kim chiếu rọi xuống thung lũng.
- **Chương 2 — Hơi Thở Rừng Đá Vôi (Vùng Mộc):** Dùng Kim chặt phá rễ ký sinh tại Rừng Nguyên Sinh Cổ Thụ, cứu Mien, giải phóng Cự Viên và cây cổ thụ. Sắc xanh và những cánh hoa hồng đầu tiên bay về căn cứ. *(Kích hoạt Sự kiện Đột Kích Căn Cứ #1).*
- **Chương 3 — Mạch Đá Hổ Phách (Vùng Thổ):** Dùng Mộc đâm rễ phá vỡ kết cấu đá cứng của Dãy Núi Vạn Động, đánh thức mạch khoáng, mở đường xuống tầng nước ngầm.
- **Chương 4 — Dòng Chảy Tái Sinh (Vùng Thủy):** Dùng Thổ trấn áp Megalodon tại Thành Phố Chìm, khôi phục chu trình mưa và sông suối cho hành tinh. *(Kích hoạt Sự kiện Đột Kích Căn Cứ #2 — Bacterian phản công tổng lực).*
- **Chương 5 — Đỉnh Của Đóa Hoa (Vùng Hỏa):** Dùng Thủy vượt biển dung nham, dập tắt ngọn lửa hủy diệt trên đỉnh núi lửa, chuyển hóa nó thành **Chân Hỏa** nuôi dưỡng sự sống. Bầu trời tro tàn tách mây, lộ ánh mặt trời vàng ấm.
- **Chương 6 — Nhịp Tim Địa Cầu (Tầng Đáy Trung Tâm):** Cả 5 cánh hoa đồng loạt nở rộ, truyền dòng năng lượng hội tụ mở phong ấn xuống **Tâm Địa Cầu**. SON đối đầu **Hỗn Mang Lõi**, hợp nhất Ngũ Hành để khai sinh Trái Đất muôn màu.

---

## 3. Cấu Trúc Thế Giới 6 Vùng & Thiết Kế Bản Đồ Metroidvania

### 3.1. Kiến trúc Bản đồ Đóa Hoa 6 Vùng (Radial + Outer-Ring Topology)

Thế giới của SON được tổ chức theo cấu trúc **1 Trung Tâm + 5 Cánh Nguyên Tố** liên thông liền mạch (không màn hình loading).
- **Trục Tiến Trình Chính (Vòng Sao Tương Khắc — Đường liền):** Bảo đảm người chơi luôn có đúng nguyên tố khắc chế để mở khóa vùng kế tiếp mà không bao giờ bị kẹt (soft-lock).
- **Lối Tắt & Khám Phá Metroidvania (Vòng Ngoài Tương Sinh — Đường đứt nét):** Các vùng liền kề có cửa biên giới bị khóa bằng chướng ngại kỹ năng. Người chơi có thể đi lạc sớm vào rìa vùng mạnh hơn, thấy quái giáp bất khả xâm phạm hoặc cổng nguyên tố, ghi chú lại rồi quay lại sau khi đủ kỹ năng.

```mermaid
flowchart TD
    HUB["Vùng 0: Thung Lũng Lõi (Trung Tâm - Tàn Hỏa Sơ Khai)"]
    KIM["Vùng 1: Phế Đô Giả Kim (Hệ Kim)"]
    MOC["Vùng 2: Rừng Nguyên Sinh Cổ Thụ (Hệ Mộc)"]
    THO["Vùng 3: Dãy Núi Vạn Động (Hệ Thổ)"]
    THUY["Vùng 4: Lưu Vực Mưa & Thành Phố Chìm (Hệ Thủy)"]
    HOA["Vùng 5: Đỉnh Hỏa Diệm - Đỉnh Đóa Hoa (Hệ Hỏa)"]
    CORE["Tầng Đáy Trung Tâm: Tâm Địa Cầu (Boss Hỗn Mang Ngũ Hành)"]

    HUB -->|"Hỏa sơ khai khắc Kim"| KIM
    KIM -->|"Kim khắc Mộc"| MOC
    MOC -->|"Mộc khắc Thổ"| THO
    THO -->|"Thổ khắc Thủy"| THUY
    THUY -->|"Thủy khắc Hỏa"| HOA
    HOA -->|"Hội tụ 5 Cánh Hoa"| CORE

    KIM -.->|"Lối tắt Tương Sinh: Kim sinh Thủy (Cần Lặn Thủy)"| THUY
    THUY -.->|"Lối tắt Tương Sinh: Thủy sinh Mộc (Cần Móc Dây Mộc)"| MOC
    MOC -.->|"Lối tắt Tương Sinh: Mộc sinh Hỏa (Cần Lướt Nhiệt Hỏa)"| HOA
    HOA -.->|"Lối tắt Tương Sinh: Hỏa sinh Thổ (Cần Đập Đá Thổ)"| THO
    THO -.->|"Lối tắt Tương Sinh: Thổ sinh Kim (Cần Bám Tường Kim)"| KIM

    HUB <-->|"Đài Hoa Dịch Chuyển"| KIM
    HUB <-->|"Đài Hoa Dịch Chuyển"| MOC
    HUB <-->|"Đài Hoa Dịch Chuyển"| THO
    HUB <-->|"Đài Hoa Dịch Chuyển"| THUY
    HUB <-->|"Đài Hoa Dịch Chuyển"| HOA
```

### 3.2. Hồ sơ chi tiết 6 vùng chính

> **Cập nhật theo Phi (21/12/2026).** Bối cảnh lấy **thiên nhiên làm chính**. Mỗi vùng nguyên tố đi theo một chuỗi tiểu vùng từ ngoài vào trong, càng vào sâu càng hùng vĩ và nguy hiểm, và kết thúc ở **Lõi Nguyên Tố** do một **Thủ Hộ Thú** khổng lồ (đã bị Bacterian ký sinh) canh giữ. Mọi thứ trong vùng được dựng với **quy mô khổng lồ** để SON trông thật nhỏ bé như Ori (xem §8.5).

| Vùng | Chuỗi tiểu vùng (ngoài → trong) | Nơi đặt Lõi | Thủ Hộ Thú (Boss) |
| :--- | :--- | :--- | :--- |
| **0 · Thung Lũng Lõi** | Đất hoang trống trải, u ám → khôi phục dần thành thung lũng tươi tốt, lung linh | Đài Hoa Lõi | — (hub, an toàn) |
| **1 · Kim — Phế Đô Giả Kim** | Ngoại ô đổ nát → xưởng giả kim → thư viện công thức → kho vũ khí → đại tàn tích | Lò phản ứng giả kim trong đại tàn tích lớn nhất | Goblin Thép Khổng Lồ |
| **2 · Mộc — Rừng Nguyên Sinh Cổ Thụ** | Đồng cỏ lớn → bìa rừng → rừng nguyên sinh rậm → rễ cổ thụ → lòng cây cổ thụ | Trong thân cây cổ thụ siêu lớn | Cự Viên Cổ Thụ (King Kong) |
| **3 · Thổ — Dãy Núi Vạn Động** | Chân núi & hẻm núi → sa mạc đá có bão cát → hang tối → mỏ quặng sâu → lòng núi lớn nhất | Lòng ngọn núi lớn nhất | Cự Rết Lòng Núi |
| **4 · Thủy — Lưu Vực Mưa & Thành Phố Chìm** | Vùng mưa bất chợt → suối sâu vào trong → sông & thác nước mênh mông → biển cả (lặn, sinh tồn dưới nước) → thành phố chìm | Đền giữa thành phố chìm kiểu Atlantis | Megalodon Thành Chìm |
| **5 · Hỏa — Đỉnh Hỏa Diệm** | Rừng cháy → đồng tro bụi & khói → sườn núi lửa → miệng núi lửa | Tổ phượng trong miệng núi lửa | Hỏa Phượng (giữ Tinh Linh Hỏa) |

#### Vùng 0: Thung Lũng Lõi (Trung Tâm — Hub & Hầm Ngục Cuối)
- **Tông màu chủ đạo:** lúc đầu `#2e2a34` (xám tím u ám) · `#463d31` (đất khô nứt) · `#ffd36a` (đốm lửa lõi); khi hồi sinh `#4a8ed0` (trời xanh) · `#62b246` (cỏ) · `#f08cb8` (hoa) · `#fff6dc` (nắng vàng).
- **Cảnh quan & Tầm nhìn (cập nhật theo Phi 22/12/2026):** **Không phải một ngôi làng.** Lúc đầu là một **vùng đất hoang trống trải, không có gì và u ám** nằm giữa vòng cung núi khổng lồ: đất xám nứt nẻ, gốc cây chết, đá vụn, bụi bay, trời xám tím nặng nề, một **cây cổ thụ chết** khổng lồ bên trái, vách đá trơ trụi bên phải. Giữa thung lũng là **Đài Hoa Lõi**: bệ đá bậc thang và một nụ hoa đá khép kín chỉ còn một đốm lửa nhỏ. Qua chỗ trũng của vòng núi nhìn thấy cả 5 vùng ở chân trời (tháp giả kim, cây cổ thụ, đỉnh núi, mây mưa trên biển, núi lửa).
- **Hồi sinh dần:** Mỗi vùng được giải phóng trả lại cho thung lũng một thứ, đến cuối thành **một nơi tuyệt vời: tươi tốt, trong sáng, đẹp đẽ, lung linh**. Ở chân trời, vùng nào đã giải phóng thì có một **cột sáng** màu nguyên tố của nó. Nhà cửa, trạm chế tạo, NPC (§6.3) là vật thể trong phòng chơi, không vẽ vào nền.

  | Giai đoạn | Mốc mở | Thay đổi nhìn thấy |
  | :---: | :--- | :--- |
  | 0 | Chương 0 | Đất hoang: đất nứt, cây chết, bụi gió, trời xám tím, nụ hoa đá khép với một đốm lửa. |
  | 1 | Hạ boss Kim | Vòng **vòm bạc** dựng lại quanh Đài Hoa, ánh kim lấp lánh; trời bớt nặng. |
  | 2 | Hạ boss Mộc | **Cỏ xanh phủ kín**, hoa dại, cây non, cây cổ thụ đâm lá, dây leo, cánh hoa bay; nụ hoa xanh lại và hé mở. |
  | 3 | Hạ boss Thổ | **Đường đá bậc** dẫn tới Đài Hoa, **pha lê hổ phách** phát sáng trên đồi và quanh bệ. |
  | 4 | Hạ boss Thủy | **Thác nước** đổ xuống vách phải, **suối** chảy qua thung lũng vào **hồ sen** cạnh Đài Hoa, đom đóm. |
  | 5 | Hạ boss Hỏa | **Trời mở vàng xanh**, nắng ấm, cây cổ thụ nở hoa hồng kín tán với đèn sáng, **hoa lõi nở lớn tỏa sáng**, đom đóm, hạt sáng — nơi đẹp nhất game. |

  Giữa các mốc, các chi tiết nhỏ (hoa, chim, đom đóm, hạt sáng) tăng theo tỉ lệ khám phá (`_RestorationFactor` của Hub). Trong game, chuyển giữa hai giai đoạn là hiệu ứng Hồi Sinh Màu Sắc (§8.5): giai đoạn mới hiện dần đè lên giai đoạn cũ.
- **Cấu trúc gồm 2 tầng:**
  - *Tầng Mặt Đất (Căn Cứ Khởi Nguyên):* An toàn, chứa Đài Hoa Lõi, nơi cư trú của 6 NPC, trạm chế tạo tuyến tính, và chiến trường khi xảy ra **Sự kiện Đột Kích Căn Cứ**.
  - *Tầng Sâu (Huyết Mạch Địa Cầu — mở ở Chương 6):* Hành lang thẳng đứng lao sâu xuống lòng khối than, hội tụ cả 5 thử thách di chuyển trước phòng Trùm Cuối.

#### Vùng 1: Phế Đô Giả Kim (Cánh Kim)
- **Tông màu chủ đạo:** `#dde3ea` (bạc sáng) · `#ffd36a` (đồng thau, hoa văn vàng) · `#3b4359` (thép xám) · `#6fe0c2` (ánh lục của dung dịch giả kim).
- **Cảnh quan & Tầm nhìn:** **Tàn tích của một thành phố giả kim** cổ đại: tháp chưng cất, ống dẫn, bình cầu vỡ, vòng tròn giả kim khắc trên sàn, cầu treo dây xích. Vùng đất của **kim loại và sắt thép**: gỉ sét, đồng thau, bánh răng to như tòa nhà. Đây là nơi chứa nhiều **công thức chế tạo, vũ khí và bản vẽ** (nhặt được để mở công thức ở Lò Rèn / Vườn Giả Kim). Đi sâu vào trong là **đại tàn tích giả kim lớn nhất**, nơi đặt Lõi Kim.
- **Quái đặc trưng:** Quái của **4 vùng kia bị nhiễm kim loại** mà dị dạng (thú rừng mọc giáp thép, cá có vây sắt, rết đá cài bánh răng, chim lửa thân đồng) và **quái máy kiểu robot** do thành phố giả kim bỏ lại.
- **Nguy hiểm môi trường:** Xung từ trường hút/đẩy, bánh răng xoay, lưỡi cưa, hơi giả kim độc (vũng dung dịch phát sáng).
- **Lối vào & Khắc chế:** Dùng **Tàn Hỏa Sơ Khai** nung đỏ chốt khóa thép và phá giáp Kim của Bacterian.
- **Kỹ năng mở khóa:** **Bám & Bật Tường Từ Tính (Magnetic Wall-Jump)** + **Nguyên Tố Kim**.
- **Lõi & Boss:** **Lõi Kim** trong lò phản ứng của đại tàn tích, canh giữ bởi **Goblin Thép Khổng Lồ**.
- **Tài nguyên tuyến tính:** Quặng Bạc Rèn (`Silver Ore`), Lõi Hợp Kim (`Alloy Core`), Bản Vẽ Giả Kim (`Alchemy Blueprint`), Tim Goblin Thép (Boss).

#### Vùng 2: Rừng Nguyên Sinh Cổ Thụ (Cánh Mộc)
- **Tông màu chủ đạo:** `#5db536` (lá xanh rực) · `#1c3b2e` (bóng rừng sâu) · `#c8e86a` (cỏ đồng nắng) · `#f48cbf` (hoa nở khi hồi sinh).
- **Cảnh quan & Tầm nhìn:** Thuần **rừng nguyên sinh**. Người chơi đi qua **một cánh đồng cỏ lớn** (cỏ cao quá đầu SON, gió thổi thành sóng) để vào rừng. Trong rừng cây cỏ, bụi rậm, **dây leo tùm lum**, rễ to như cầu, ánh sáng chỉ lọt qua kẽ lá thành từng tia. Vẻ đẹp **bí ẩn và đáng sợ như rừng Amazon**: trong bóng tối luôn có **những đôi mắt sinh vật lạ nhìn về phía người chơi** (chớp, nhắm, dõi theo khi SON đi qua). Điểm đến cuối cùng là **một cây cổ thụ siêu lớn** (thân rộng như ngọn núi, tán che cả bầu trời); bên trong thân cây là Lõi Mộc.
- **Quái đặc trưng:** **Cây đột biến** (cây ăn thịt, hoa bẫy), **côn trùng** khổng lồ, **bò sát** (thằn lằn, rắn).
- **Nguy hiểm môi trường:** Gai dây leo ký sinh, hoa phun bào tử độc, cành cây gãy sập, đầm lầy.
- **Lối vào & Khắc chế:** Dùng **Nguyên Tố Kim** cắt đứt rào dây leo bất hoại và chém vỡ lớp vỏ gỗ của Bacterian Mộc.
- **Kỹ năng mở khóa:** **Móc Dây Leo (Vine Grapple)** + **Nhảy Kép Nở Hoa (Bloom Double Jump)** + **Nguyên Tố Mộc**.
- **Lõi & Boss:** **Lõi Mộc** trong lòng cây cổ thụ, canh giữ bởi **Cự Viên Cổ Thụ** (King Kong).
- **Tài nguyên tuyến tính:** Nhựa Cổ Thụ (`Ancient Sap`), Sợi Leo Bền (`Living Vine`), Lông Cự Viên (Boss).

#### Vùng 3: Dãy Núi Vạn Động (Cánh Thổ)
- **Tông màu chủ đạo:** `#d6a35c` (đá nâu vàng) · `#4a3222` (hang trầm tích) · `#ffc451` (hổ phách / ánh đèn) · `#7fd4ff`, `#c66bff` (quặng phát sáng ở tầng sâu).
- **Cảnh quan & Tầm nhìn:** Tập hợp **các vùng núi non hùng vĩ** và **hang động**: có hang đi sâu xuống lòng đất, có hang khoét vào lòng núi. Ngoài trời là hẻm núi phân tầng và **những trận bão cát khó chịu** (che tầm nhìn, đẩy lùi). Trong hang **tối đen**, người chơi **bắt buộc phải có ánh đèn** để khám phá (vùng sáng quanh SON từ Tàn Hỏa / đèn mang theo, đèn treo thắp được). Càng vào sâu càng nhiều **quặng và khoáng sản** phát sáng. **Bên trong ngọn núi lớn nhất** là Lõi Thổ.
- **Nguy hiểm môi trường:** Bão cát theo đợt, bóng tối (quái chỉ lộ trong vùng sáng), nhũ đá rơi khi động đất, cát lún, trụ đá sụp theo nhịp.
- **Lối vào & Khắc chế:** Dùng **Nguyên Tố Mộc** phóng rễ len vào kẽ nứt làm vỡ tảng đá chắn và hút cạn giáp địa chất của Bacterian Thổ.
- **Kỹ năng mở khóa:** **Đập Đất Địa Chấn (Seismic Slam)** + **Dựng Cột Hổ Phách (Amber Pillar)** + **Nguyên Tố Thổ**.
- **Lõi & Boss:** **Lõi Thổ** trong lòng núi lớn nhất, canh giữ bởi **Cự Rết Lòng Núi**.
- **Tài nguyên tuyến tính:** Tinh Thể Hổ Phách (`Amber Shard`), Đá Lõi Nặng (`Core Basalt`), quặng tầng sâu (`Deep Ore`), Giáp Cự Rết (Boss).

#### Vùng 4: Lưu Vực Mưa & Thành Phố Chìm (Cánh Thủy)
- **Tông màu chủ đạo:** `#38aee6` (nước xanh) · `#8fe6ff` (bọt thác sáng) · `#6d8aa8` (trời mưa xám xanh) · `#0c243d` (đáy biển thẳm).
- **Cảnh quan & Tầm nhìn:** Ở vòng ngoài có **những cơn mưa bất chợt** trên bản đồ (mưa đến rồi tạnh theo đợt, có sấm chớp). **Những dòng suối** dẫn người chơi đi sâu vào trong, đổ ra **những dòng sông và thác nước mênh mông**, cuối cùng là **biển cả**. **Từ giữa tới cuối chương**, người chơi **buộc phải lặn và sinh tồn dưới nước** (dưỡng khí, áp suất, bóng tối dưới sâu, sinh vật phát quang). Dưới đáy biển là **thành phố chìm kiểu Atlantis**: đền đài, cột đá, mái vòm phủ san hô; Lõi Thủy ở đền trung tâm.
- **Nguy hiểm môi trường:** Mưa làm trơn và dâng nước, dòng chảy xiết đẩy lùi, **hết dưỡng khí khi lặn lâu** (bong bóng khí dưới nước để nạp lại), áp suất đáy sâu (cần **Lá Chắn Nhụy Tier 3+**), bẫy bong bóng nổ.
- **Lối vào & Khắc chế:** Dùng **Nguyên Tố Thổ** kết tinh dòng nước, tạo vách chắn ngược dòng và phá vỡ khiên nước đàn hồi của Bacterian Thủy.
- **Kỹ năng mở khóa:** **Lặn Sâu & Lướt Nước (Hydro Swim/Dash)** + **Bật Bóng Nước 360° (Tidal Bash — tinh thần Ori Bash)** + **Nguyên Tố Thủy**.
- **Lõi & Boss:** **Lõi Thủy** trong đền thành phố chìm, canh giữ bởi **Megalodon Thành Chìm** (đánh hoàn toàn dưới nước).
- **Tài nguyên tuyến tính:** Ngọc Biển Sâu (`Abyss Pearl`), Thủy Tinh Lỏng (`Liquid Quartz`), Răng Megalodon (Boss).

#### Vùng 5: Đỉnh Hỏa Diệm — Đỉnh Của Đóa Hoa (Cánh Hỏa)
- **Tông màu chủ đạo:** `#f48a22` (lửa bập bùng) · `#ff6a2a` (dung nham) · `#241118` (đá bazan đen) · `#5a4a4e` (khói tro).
- **Cảnh quan & Tầm nhìn:** **U ám, mù mịt.** Bắt đầu ở **rừng cháy** (thân cây đen còn đỏ lửa), qua **đồng tro tàn và bụi, khói** dày, rồi lên **sườn núi lửa** và **miệng núi lửa**. Khắp nơi có **tia lửa cháy bay lung linh** trong không khí. Đây là điểm cao nhất bản đồ: lúc khói tan có thể nhìn bao quát cả thế giới bên dưới.
- **Nguy hiểm môi trường:** Sóng nhiệt thiêu đốt (cần **Lá Chắn Nhụy Tier 4+**), khói che tầm nhìn, cây cháy đổ, hồ dung nham dâng theo chu kỳ, mưa tàn lửa, dòng khí nóng thổi mạnh theo chiều dọc.
- **Lối vào & Khắc chế:** Dùng **Nguyên Tố Thủy** làm nguội dung nham thành đá tạm để nhảy qua và dập tắt giáp lửa cực đại của Bacterian Hỏa.
- **Kỹ năng mở khóa:** **Cánh Hoa Lướt Khí Nóng (Thermal Glide — kiểu Kuro's Feather)** + **Chân Hỏa Hoàn Mỹ (Solar Awakening)**.
- **Lõi & Boss:** **Tinh Linh Hỏa** (Lõi Hỏa) trong tổ phượng ở miệng núi lửa, canh giữ bởi **Hỏa Phượng**.
- **Tài nguyên tuyến tính:** Than Lõi Đỏ (`Cinder Core`), Thủy Tinh Dung Nham (`Obsidian Glass`), Lông Hỏa Phượng (Boss).
### 3.3. Ma trận Khóa – Chìa Metroidvania (Ability-Gating Matrix)

| Kỹ năng mở khóa | Nguồn mở khóa | Cổng tuyến chính mở được | Bí mật / Backtracking ở vùng cũ |
| :--- | :--- | :--- | :--- |
| **Tàn Hỏa Sơ Khai** | Chương 0 (Trung Tâm) | Nung chốt thép mở cửa vào **Vùng Kim** | Đốt rêu khô mở rương ẩn quanh Thung Lũng Lõi |
| **Bám Tường + Nguyên Tố Kim** | Vùng 1 (Kim) | Leo vách đứng & cắt dây leo vào **Vùng Mộc** | Lên đỉnh tháp phụ ở Vùng Kim lấy Mảnh Hồi Ức |
| **Móc Dây Leo + Nhảy Kép + Mộc** | Vùng 2 (Mộc) | Đu qua vực rộng & đâm rễ phá đá vào **Vùng Thổ** | Vượt hố rộng ở Vùng Kim mở Lối tắt Tương Sinh sang Thổ |
| **Đập Đất Địa Chấn + Thổ** | Vùng 3 (Thổ) | Phá sàn đá nứt rơi xuống **Vùng Thủy** | Phá sàn hang ẩn tại Rừng Nguyên Sinh (Vùng Mộc) gặp Boss phụ |
| **Lặn Sâu + Tidal Bash + Thủy** | Vùng 4 (Thủy) | Dùng Tidal Bash phóng lên vách cao **Vùng Hỏa** & dập dung nham | Lặn xuống hồ ngầm ở Trung Tâm & Vùng Kim mở kho tài nguyên Tier 4 |
| **Lướt Khí Nóng + Chân Hỏa** | Vùng 5 (Hỏa) | Bay vượt luồng gió nhiệt xuống **Tâm Địa Cầu** | Chạm tới đỉnh mây cao nhất mọi vùng để mở Thử Thách Đền Nguyên Tố |

---

## 4. Hệ Thống Di Chuyển & Platforming Kiểu Ori (Core Movement)

Cảm giác điều khiển (Game Feel) là linh hồn của một game Action Platformer Metroidvania. Toàn bộ thông số vật lý được chuẩn hóa ở tần số `60Hz FixedUpdate` để nhất quán tuyệt đối.

### 4.1. Tiêu chuẩn Game Feel cốt lõi

| Cơ chế | Thông số khuyến nghị | Tác dụng trải nghiệm |
| :--- | :--- | :--- |
| **Tốc độ chạy & gia tốc** | Max `7.5 u/s` · Tăng tốc `0.08s` · Dừng `0.06s` | Nhạy, gọn, không bị trượt băng (floaty) khi đáp nền hẹp. |
| **Variable Jump Height** | Nhấn ngắn: `2.2 units` · Giữ tối đa: `4.5 units` | Kiểm soát chính xác độ cao khi nhảy qua gai và nền di động. |
| **Coyote Time** | `110 ms` sau khi rời mép nền | Tha thứ độ trễ phản xạ của người chơi, tạo cảm giác "công bằng". |
| **Jump & Action Buffering** | `120 ms` trước khi chạm đất/kết thúc animation | Cho phép nhấn nhảy/dash liên hoàn cực mượt mà không nuốt phím. |
| **Apex Gravity Hang** | Giảm 40% trọng lực khi vận tốc dọc trong khoảng `[-1.5, +1.5] u/s` | Tăng khả năng căn chỉnh vị trí trên không giống hệt *Ori* và *Celeste*. |
| **Fast Fall** | Tăng 1.45× trọng lực khi đang rơi xuống | Tạo nhịp nhảy chắc chắn, dứt khoát. |
| **Ledge Corner Correction** | Tự đẩy nhẹ `4–6 px` nếu đầu nhân vật chạm mép trần khi nhảy | Loại bỏ cảm giác bực bội khi nhảy suýt qua góc tường. |
| **Hitstop (Khựng đòn)** | `35ms` (đòn thường) · `85ms` (Kích Hệ Phá Giáp) | Tạo lực đánh cực đã tay và nhấn mạnh khoảnh khắc phá giáp. |

### 4.2. Chuỗi kỹ năng Traversal mở rộng theo Ngũ Hành

1. **Tidal Bash (Hệ Thủy — kỹ năng "đinh" lấy cảm hứng từ Ori Bash):** Khi ở gần đạn năng lượng, giọt sương lơ lửng, hoặc quái vừa bị choáng, giữ nút Bash sẽ **làm chậm thời gian 85% trong tối đa 1.2 giây**, hiện mũi tên định hướng 360° để SON **phóng vọt theo hướng chọn** đồng thời hất mục tiêu ngược lại. Đây là cầu nối liên kết giữa platforming và combat!
2. **Vine Grapple (Hệ Mộc):** Bắn dây leo bám vào nụ hoa neo trên trần hoặc vách đá vôi, tạo lực văng con lắc kết hợp Nhảy Kép để vượt các vực thẳm rộng lớn.
3. **Thermal Glide (Hệ Hỏa):** Xòe 5 cánh hoa sau lưng như chiếc dù khí động học để lướt chậm trên không và bay vút lên khi gặp luồng khí nóng bốc từ dung nham hoặc thác hơi.
4. **Seismic Slam (Hệ Thổ):** Lao thẳng từ trên không xuống đất tạo sóng chấn động — vừa phá các phiến sàn nứt để mở hầm ẩn, vừa phá vỡ lớp vỏ bảo vệ mặt đất của quái Thủy.
5. **Magnetic Wall-Cling & Dash (Hệ Kim):** Bám chặt vào bề mặt vách kim loại/đá, trượt chậm không tốn stamina, lướt ngang (`Dash` hồi `0.5s`, reset ngay khi chạm đất hoặc dùng Bash/Grapple).

---

## 5. Hệ Thống Chiến Đấu Ngũ Hành & Cơ Chế Kích Hệ

Đây là điểm khác biệt lớn nhất của **SON** so với các Metroidvania thông thường: **chiến đấu mang tính chiến thuật xoay hệ bắt buộc**, kết hợp chặt chẽ cả hai quy luật **Tương Khắc (Phá Giáp)** và **Tương Sinh (Cộng Hưởng)**.

### 5.1. Sơ đồ Ngũ Hành Tương Khắc & Tương Sinh

```mermaid
flowchart LR
    subgraph TUONG_SINH["Vòng Tương Sinh (Đổi hệ theo chiều này tăng Cộng Hưởng & Kích Phản Ứng)"]
        M1["Mộc"] -->|"sinh"| H1["Hỏa"]
        H1 -->|"sinh"| T1["Thổ"]
        T1 -->|"sinh"| K1["Kim"]
        K1 -->|"sinh"| W1["Thủy"]
        W1 -->|"sinh"| M1
    end

    subgraph TUONG_KHAC["Ngôi Sao Tương Khắc (Bắt buộc dùng để Kích Hệ phá Giáp Bacterian)"]
        K2["Kim"] ==>|"khắc"| M2["Mộc"]
        M2 ==>|"khắc"| T2["Thổ"]
        T2 ==>|"khắc"| W2["Thủy"]
        W2 ==>|"khắc"| H2["Hỏa"]
        H2 ==>|"khắc"| K2
    end
```

### 5.2. Cơ chế Giáp Nguyên Tố & Kích Hệ Bắt Buộc (Mandatory Counter System)

Mỗi quái Bacterian mang một nguyên tố chủ đạo và sở hữu 2 thanh trạng thái rõ ràng:
- **Thanh Giáp Nguyên Tố (Elemental Armor Bar — màu hệ):** Phủ ngoài thân quái (biểu hiện bằng lớp vảy bạc, vỏ cây, giáp đá, màn nước hoặc áo lửa).
- **Thanh Máu Lõi (Core HP Bar):** Lõi sinh học bên trong.

Công thức tương tác sát thương khi SON dùng nguyên tố `A` tấn công quái mang nguyên tố `B`:

| Quan hệ (`A` đánh `B`) | Sát thương lên Giáp Nguyên Tố | Sát thương lên Máu (khi còn Giáp) | Hiệu ứng đặc biệt & Phản hồi thị giác |
| :--- | :---: | :---: | :--- |
| **Tương Khắc** (`A` khắc `B`) | **×2.5** | **×1.25** | Tích nhanh điểm **Kích Hệ**. Khi Giáp về 0 → nổ **KÍCH HỆ PHÁ GIÁP (Elemental Shatter)**: Choáng `2.5s`, nổ sóng AoE gây `15% MaxHP`, lộ Lõi Trần nhận **×1.75** sát thương từ mọi đòn! |
| **Trung Tính** (không khắc, không trùng) | **×0.25** | **×0.40** | Sát thương bị cản mạnh; âm thanh đục, tia lửa xám mờ. Người chơi vẫn có thể phòng thủ/né nhưng gần như không thể kết liễu nhanh nếu không đổi hệ. |
| **Cùng Hệ** (`A == B`) | **Hấp thụ (-10% hồi Giáp)** | **×0.0** | Đúng bản chất lore **Bacterian hấp thụ nguyên tố**! Quái sáng bừng lên, hút năng lượng đòn đánh, hiện hiệu ứng "HẤP THỤ" và hồi nhẹ Giáp. |
| **Bị Khắc** (`B` khắc `A`) | **×0.0** | **×0.15** | Vũ khí bị dội bật (recoil nhẹ), hiện tia chớp cảnh báo đỏ/xám. |

> [!IMPORTANT]
> **Nguyên tắc chống ức chế (Anti-Frustration Rule):** Nếu quái mang hệ mà người chơi *chưa mở khóa* nguyên tố khắc chế (khi đi lạc vào rìa vùng cao hơn), biểu tượng khóa màu hệ khắc chế sẽ nhấp nháy rõ trên thanh giáp quái khi bạn đánh thử — giúp người chơi hiểu ngay *"Mình cần quay lại khi có hệ X"* thay vì tưởng game bị lỗi cân bằng.

### 5.3. Cơ chế Chuỗi Tương Sinh (Synergy Resonance — Nâng cao trần kỹ năng)

Khi người chơi đã phá giáp hoặc đang giao chiến với nhiều nhóm quái khác hệ, nếu chuyển đổi và tung kỹ năng theo đúng vòng **Tương Sinh** trong cửa sổ **4.0 giây**, hệ thống kích hoạt **Cộng Hưởng Tương Sinh (Harmony Chain)** và tạo ra 1 trong 5 **Phản Ứng Ngũ Hành**:

| Chuỗi Tương Sinh | Tên Phản Ứng | Hiệu ứng thực chiến |
| :--- | :--- | :--- |
| **Mộc → Hỏa** | **Hỏa Thiêu Lâm (Wildfire)** | Dây leo bám trên mục tiêu bùng cháy dữ dội, gây sát thương thiêu đốt lan (DoT) cho các quái đứng gần. |
| **Hỏa → Thổ** | **Dung Nham Kết Thạch (Magma Forge)** | Biến vùng lửa thành lớp giáp hổ phách tạm cho SON (`+25%` lá chắn trong 5s) và làm chậm kẻ địch dính đòn. |
| **Thổ → Kim** | **Tinh Luyện Bạc Sắc (Tempered Edge)** | Cường hóa đòn Kim kế tiếp: tăng `+40%` chí mạng và chém xuyên qua hàng loạt kẻ địch cùng lúc. |
| **Kim → Thủy** | **Ngưng Sương Hồi Năng (Condense)** | Hồi tức thì `20%` Năng Lượng Nguyên Tố (Spirit) và tạo giọt nước lơ lửng sẵn sàng cho **Tidal Bash**. |
| **Thủy → Mộc** | **Tưới Mầm Hồi Sinh (Bloom Mend)** | Mọc ra chồi hoa hồi `10% HP` cho SON và trói chân quái thường trong `1.5s`. |

### 5.4. Bộ kỹ năng chiến đấu 5 hệ & Điều khiển đổi hệ

- **Điều khiển đổi hệ không độ trễ:**
  - *Bàn phím:* Phím `1–5` chọn trực tiếp 5 hệ, hoặc `Q / E` xoay vòng theo đúng thứ tự **Tương Sinh** (thiết kế cực thông minh để người chơi nối combo Tương Sinh chỉ bằng 1 nút `E`!).
  - *Tay cầm (Gamepad):* `LB / RB` xoay vòng Tương Sinh; giữ `LT` mở Bánh xe Ngũ Hành (làm chậm thời gian 70% trong khi chọn).
- **Bộ chiêu thức chung cho mỗi hệ:**
  1. **Combo thường 3 nhịp (`J` / `X`):** Nhanh, linh hoạt, tích Năng Lượng Nguyên Tố.
  2. **Kỹ năng Nguyên Tố (`K` / `Y` — tiêu hao Spirit):** Chiêu đặc trưng khắc hệ mạnh (tốc độ phá giáp cao nhất).
  3. **Tuyệt kỹ Lõi (`U` / `RT` — tiêu hao 100% Nộ Hoa):** Phóng thích đòn diện rộng mang dấu ấn vùng đất.

| Hệ | Phong cách đánh | Đòn Thường (3 nhịp) | Kỹ năng Nguyên Tố (`Spirit`) | Tuyệt kỹ Lõi |
| :--- | :--- | :--- | :--- | :--- |
| **Kim** | Nhanh, sắc, xuyên giáp | 3 nhát chém phiến bạc tạo sóng cắt ngắn | **Liên Trảm Bạc:** Lướt xuyên qua mục tiêu chém 3 vệt cắt liên tiếp | **Bão Kiếm Cánh Bạc:** Triệu hồi vòng lưỡi bạc xoay quanh SON trong 6s |
| **Mộc** | Tầm trung, khống chế | Quất roi dây leo + đâm gai tầm trung | **Rễ Đâm Xuyên Địa:** Gọi cụm rễ gai trồi từ mặt đất khóa chân & phá giáp Thổ | **Cổ Thụ Nở Rộ:** Bung tán hoa khổng lồ vừa gây sát thương diện rộng vừa hồi máu |
| **Thổ** | Nặng, phá thế, tạo khiên | Đập khối hổ phách tầm gần có lực đẩy | **Địa Chấn Hổ Phách:** Dậm mạnh tạo sóng đá hất tung & tạo khiên chắn | **Thiên Thạch Tinh Thể:** Kéo 3 trụ tinh thể lớn giáng xuống diện rộng |
| **Thủy** | Cơ động, dẻo, định hướng | Quạt sóng nước + phóng giọt áp lực | **Thác Cuốn Xoáy:** Bắn tia nước áp suất cao dập lửa & đẩy lùi | **Hải Lưu Tịnh Hóa:** Gọi cột sóng lớn quét sạch đạn thù và phá giáp Hỏa tức thì |
| **Hỏa** | Bùng nổ, diện rộng | Vung vệt lửa ngắn để lại tàn tro | **Cầu Dung Nham:** Bắn quả cầu lửa nổ tung khi va chạm, nung chảy giáp Kim | **Nhật Thực Nở Hoa:** Nổ vụ nổ mặt trời diện rộng quanh SON, đốt cháy mọi mục tiêu |

### 5.5. Phân loại kẻ địch & Thiết kế Boss

- **Quái Thường (Tier 1–2):** 1 hệ cố định, 2–3 đòn tấn công dễ đọc (telegraph rõ 0.4–0.6s).
- **Quái Tinh Anh (Elite Bacterian):** Có **Giáp Nguyên Tố dày** + cơ chế bảo vệ môi trường (ví dụ: *Hải Thú Đáy Sâu* chỉ lộ điểm yếu sau khi bị **Seismic Slam** hất vỡ vỏ).
- **Quái Đột Biến Biến Hệ (Dual-Phase Elite — Mid/Late Game):** Chuyển đổi giữa 2 hệ theo chu kỳ (có animation đổi màu 1.0s rõ rệt), buộc người chơi đổi hệ ngay giữa trận.
- **5 Boss Trùm Vùng (3 Phase chuẩn Metroidvania):**
  - *Phase 1 (100% → 65% HP):* Giới thiệu bộ chiêu cơ bản và buộc người chơi dùng hệ Tương Khắc phá Giáp lần đầu.
  - *Phase 2 (65% → 30% HP):* Biến đổi địa hình phòng Boss (ví dụ: dung nham dâng lên ở Vùng Hỏa, mặt nước xoay ở Vùng Thủy), buộc kết hợp kỹ năng **Traversal** mới học + **Kích Hệ**.
  - *Phase 3 (30% → 0% HP):* Cuồng nộ, tăng tốc độ chiêu thức, mở cửa sổ **Tidal Bash / Phản Công** để tạo khoảnh khắc kết liễu bùng nổ.
- **Trùm Cuối — Hỗn Mang Lõi:** Luân chuyển cả 5 lớp giáp theo chu kỳ ngược chiều Tương Sinh, buộc người chơi thể hiện sự thành thạo cả 5 hệ, cả Tương Khắc lẫn Tương Sinh và toàn bộ kỹ năng di chuyển.

---

## 6. Hệ Thống Tài Nguyên, Chế Tạo Tuyến Tính & Giả Kim

### 6.1. Triết lý Chế Tạo Tuyến Tính (Strict Linear Crafting)

Game **không** có hệ thống chế tạo tự do sáng tạo (không ghép bừa nguyên liệu, không xây khối gạch tự do, không RNG thuộc tính kiểu looter-shooter). Mọi công thức đều được **thiết kế thủ công, minh bạch theo lộ trình nâng cấp từng bậc (Tier I → Tier V)** nhằm mục đích:
1. Người chơi luôn biết rõ **mình cần tìm nguyên liệu gì, ở vùng nào, để mở bước sức mạnh tiếp theo**.
2. Độ khó của từng vùng và từng Boss được cân bằng chính xác theo **ngưỡng chỉ số tuyến tính** (Linear Power Curve).
3. Khuyến khích khám phá ngóc ngách bản đồ để gom đủ nguyên liệu nâng tối đa trang bị trước các trận khó.

### 6.2. Bốn nhánh nâng cấp tuyến tính

#### Nhánh 1: Vũ Khí Lõi (Core Vessel — Sát thương & Phá Giáp)
| Cấp độ | Tên trang bị | Nguyên liệu yêu cầu | Vùng kiếm tài nguyên | Hiệu quả |
| :--- | :--- | :--- | :--- | :--- |
| **Tier I** | Mầm Than Hồng | Mặc định (Chương 0) | Trung Tâm | ATK `10` · Phá Giáp cơ bản |
| **Tier II** | Nhánh Hoa Bạc | `8× Quặng Bạc Rèn` + `1× Tim Goblin Thép` | Vùng Kim | ATK `18` · `+15%` tốc độ đánh |
| **Tier III** | Nhánh Cổ Thụ Bạc | `10× Nhựa Cổ Thụ` + `6× Sợi Leo Bền` + `1× Hạt Bào Tử Vương` | Vùng Mộc | ATK `28` · `+20%` sát thương Kích Hệ |
| **Tier IV** | Lõi Hổ Phách Tịnh Thủy | `12× Tinh Thể Hổ Phách` + `10× Ngọc Biển Sâu` + `1× Răng Megalodon` | Vùng Thổ & Thủy | ATK `42` · Tăng thời gian Choáng Kích Hệ lên `3.2s` |
| **Tier V** | Đóa Hoa Ngũ Hành | `12× Than Lõi Đỏ` + `8× Thủy Tinh Dung Nham` + `1× Trái Tim Hỏa Diệm` | Vùng Hỏa | ATK `60` · Cộng Hưởng Tương Sinh mạnh hơn `+30%` |

#### Nhánh 2: Lá Chắn Nhụy (Petal Armor — Sinh Lực & Kháng Môi Trường)
Đóng vai trò **chìa khóa sinh tồn tuyến tính** giúp SON chịu được môi trường khắc nghiệt ở các vùng sâu:
- **Tier I (Khởi Nguyên):** `100 HP` — Di chuyển an toàn tại Trung Tâm & Vùng Kim.
- **Tier II (Giáp Nhựa Lọc Độc — chế từ tài nguyên Mộc):** `140 HP` — Miễn nhiễm bào tử độc nồng độ thấp ở sâu trong Vùng Mộc.
- **Tier III (Giáp Tinh Thể Địa Chấn — tài nguyên Thổ):** `190 HP` — Giảm 50% đẩy lùi do chấn động & chịu áp suất tầng nông Vùng Thủy.
- **Tier IV (Giáp Lưu Thủy Chịu Áp — tài nguyên Thủy):** `250 HP` — Tự do lặn đáy sâu Vùng Thủy & kháng sóng nhiệt sườn ngoài Vùng Hỏa.
- **Tier V (Giáp Chân Hỏa Bất Diệt — tài nguyên Hỏa):** `320 HP` — Kháng bức xạ dung nham tầng lõi & sẵn sàng tiến vào Tâm Địa Cầu.

#### Nhánh 3: Nâng Cấp 5 Ấn Ngũ Hành (Mỗi Ấn có 3 Bậc cố định)
- **Bậc 1 (Thức Tỉnh):** Nhận trực tiếp sau khi đánh bại Boss Vùng tương ứng.
- **Bậc 2 (Cường Hóa):** Rèn tại Căn Cứ bằng `6× Tài nguyên đặc trưng vùng` + `3× Tinh chất quái Elite` → Mở rộng tầm chiêu & giảm 20% tiêu hao Spirit.
- **Bậc 3 (Hoàn Mỹ):** Rèn bằng `1× Lõi Quái Đột Biến` (từ Nhiệm vụ phụ săn Boss ẩn) → Kích hoạt hiệu ứng phụ đặc biệt (ví dụ: Kim Bậc 3 chém phá đạn thù; Thủy Bậc 3 tạo 2 giọt Bash cùng lúc).

#### Nhánh 4: Hệ Thống Giả Kim Tuyến Tính (Alchemy)
- **Bình Nhựa Hoa (Healing Flask):** Tái nạp miễn phí tại mọi **Đài Hoa Nhụy**. Nâng cấp tuyến tính từ `3 bình (40 HP)` → tối đa `7 bình (110 HP)` bằng tài nguyên **Hạt Sương Lõi** ẩn khắp 6 vùng.
- **5 Lọ Thuốc Bổ Trợ Cố Định (Consumables — mang tối đa 3 lọ/loại):**
  1. *Dầu Nung Kim:* `+25%` tốc độ phá giáp Kim trong 45s.
  2. *Cao Dược Thảo:* Hồi từ từ `60 HP` trong 15s và giải độc bào tử.
  3. *Bột Tinh Thể:* Giảm `30%` sát thương nhận vào trong 30s.
  4. *Sương Ngưng Tụ:* Hồi nhanh thanh Spirit trong 30s.
  5. *Tinh Dầu Tàn Hỏa:* Kéo dài cửa sổ chuỗi **Tương Sinh** từ `4s` lên `7s` trong 60s.

### 6.3. Nâng cấp Căn Cứ Thung Lũng Lõi & Sự kiện Thủ Thành

Thay vì xây dựng tự do, **Thung Lũng Lõi** có **6 ô công trình cố định** nở ra dần theo tiến trình tuyến tính khi bạn cứu được NPC và nộp tài nguyên mốc:
1. **Đài Hoa Lõi** (Cấp 1 → 5 tự động lớn lên theo số vùng đã thanh tẩy).
2. **Lò Rèn Bạc** (Mở sau Vùng Kim).
3. **Vườn Giả Kim** (Mở sau Vùng Mộc).
4. **Đài Khảm Hổ Phách** (Mở sau Vùng Thổ).
5. **Tháp Hải Đồ** (Mở sau Vùng Thủy).
6. **Lò Chân Hỏa** (Mở sau Vùng Hỏa).

Mỗi công trình mở ra cũng làm **hình ảnh cả thung lũng** đổi giai đoạn (6 giai đoạn từ hoang tàn đến rực rỡ, bảng ở §3.2 Vùng 0).

**Sự kiện Đột Kích Căn Cứ (Story Siege Events):** Diễn ra đúng **2 lần trong cốt truyện chính** (sau Chương 2 và Chương 4) như các màn chiến đấu cao trào bảo vệ Đài Hoa Lõi trước 3 đợt Bacterian kéo xuống thung lũng, với sự hỗ trợ bị động từ các NPC đã giải cứu (ví dụ: Mien thả phấn hồi máu, Kiem kích hoạt trụ từ làm chậm quái).

---

## 7. Hệ Thống Nhiệm Vụ Chính – Phụ & Trải Nghiệm Khám Phá

### 7.1. Chuỗi Nhiệm Vụ Chính (Main Questline — 8 Mốc)

1. **`MQ-01` Đóa Hoa Trong Tro Tàn:** Tỉnh dậy tại Thung Lũng Lõi, học cơ chế di chuyển & Tàn Hỏa Sơ Khai, mở cánh cổng đầu tiên sang Vùng Kim.
2. **`MQ-02` Bạc Lạnh Tầng Mây:** Khám phá Phế Đô Giả Kim, cứu Kiem, hạ Goblin Thép Khổng Lồ, lấy lại Lõi Kim.
3. **`MQ-03` Rừng Nguyên Sinh Thở Lại:** Xuyên qua Rừng Nguyên Sinh Cổ Thụ, cứu Mien, giải phóng Cự Viên Cổ Thụ, lấy lại Lõi Mộc.
4. **`MQ-04` Tiếng Gọi Thung Lũng (Đột Kích #1):** Quay về bảo vệ Đài Hoa Lõi trước đợt phản công đầu tiên của Bacterian (hệ Kim + Mộc).
5. **`MQ-05` Mạch Tinh Thể Ngủ Yên:** Vượt bão cát và hang tối của Dãy Núi Vạn Động, cứu Thach, hạ Cự Rết Lòng Núi, lấy lại Lõi Thổ.
6. **`MQ-06` Thành Phố Dưới Biển:** Theo suối, sông, thác ra biển, lặn xuống thành phố chìm, cứu Luu, hạ Megalodon Thành Chìm, lấy lại Lõi Thủy. *(Tiếp nối `MQ-06B`: Đột Kích #2 với đợt quái 4 hệ).*
7. **`MQ-07` Đỉnh Của Đóa Hoa:** Leo lên Đỉnh Hỏa Diệm, cứu Nhat, giải phóng Hỏa Phượng, lấy lại Tinh Linh Hỏa để hoàn thiện Ngũ Hành.
8. **`MQ-08` Khai Sinh Địa Cầu:** Bước xuống Tầng Đáy Trung Tâm, vượt Hành Lang Ngũ Hành và đánh bại Hỗn Mang Lõi.

### 7.2. Hệ Thống Nhiệm Vụ Phụ (Side Quests — 4 Nhóm Thiết Kế)

| Nhóm nhiệm vụ phụ | Số lượng dự kiến | Nội dung & Lối chơi | Phần thưởng |
| :--- | :---: | :--- | :--- |
| **1. Lời Nhờ Của Tàn Linh (NPC Quests)** | 6 nhiệm vụ (1/NPC) | Thu thập vật phẩm đặc biệt bị bỏ quên hoặc mở khóa ký ức của từng NPC tại vùng quê hương của họ. | Mở công thức **Giả Kim cao cấp**, giảm giá nâng cấp, mở khóa đoạn kết mở rộng. |
| **2. Thử Thách Đền Nguyên Tố (Escape / Platforming Trials)** | 5 nhiệm vụ (1/vùng) | Màn rượt đuổi tốc độ cao kiểu *Ori Ginso Tree* (nước dâng, dung nham tràn, sập hang đá, bão từ) không có chiến đấu nặng — thuần kỹ năng di chuyển. | **Hạt Sương Lõi** (tăng số lượng Bình Nhựa Hoa) + Danh hiệu mở khóa. |
| **3. Săn Bacterian Đột Biến (Dual-Element Bounties)** | 5 nhiệm vụ | Săn 5 Mini-Boss ẩn mang 2 nguyên tố luân phiên ở các phòng bí mật cần Backtracking. | **Lõi Quái Đột Biến** để nâng 5 **Ấn Ngũ Hành lên Bậc 3 (Hoàn Mỹ)**. |
| **4. Mảnh Hồi Ức Địa Cầu (Lore Collectibles)** | 15 mảnh (3/vùng) | Các bia tinh thể ẩn ở góc khó tiếp cận, kể về nguồn gốc thật sự của Bacterian và lý do Đóa Hoa SON được sinh ra. | Mở khóa **True Ending** (cảnh hậu truyện sự sống đầu tiên xuất hiện trên Trái Đất). |

### 7.3. Điểm Lưu Game & Dịch Chuyển Nhanh — Đài Hoa Nhụy (Bloom Shrines)

- Mỗi vùng đặt **3–4 Đài Hoa Nhụy** ở các giao điểm chiến lược (đầu vùng, giữa vùng, trước phòng Boss, gần lối tắt Tương Sinh).
- Tương tác với Đài Hoa sẽ: Lưu game tự động · Hồi đầy HP & Spirit · Nạp đầy Bình Nhựa Hoa · Cho phép dịch chuyển nhanh về **Thung Lũng Lõi** hoặc bất kỳ Đài Hoa nào đã mở khóa.

---

## 8. Định Hướng Mỹ Thuật & Pipeline Đồ Họa Hybrid Pixel 32-bit + 3D

### 8.1. Phân tích kết hợp 2 nguồn tham chiếu hình ảnh

````carousel
![Tham chiếu 1: Ori — Tầm nhìn rộng lớn đa tầng, tiền cảnh tối tạo khung, tia nắng xuyên tán cây và tỷ lệ nhân vật nhỏ hùng vĩ](C:/Users/PhiDT/.gemini/antigravity/brain/9ef4390c-3de8-4663-a72a-9cbe1f7300a9/.user_uploaded/media_1797474303880_7398d36c.jpg)
<!-- slide -->
![Tham chiếu 2: Dave the Diver — Địa hình khối 3D bậc thang phủ texture pixel sắc nét kết hợp sprite nhân vật 2D, sương độ sâu và ánh sáng 3D động](C:/Users/PhiDT/.gemini/antigravity/brain/9ef4390c-3de8-4663-a72a-9cbe1f7300a9/.user_uploaded/media_1797474337581_0ed09821.jpg)
````

Sự kết hợp giữa **Ori** và **Dave the Diver** trong **SON** được cụ thể hóa thành 5 nguyên tắc kỹ thuật bắt buộc:

1. **Khối 3D Bậc Thang + Texture Pixel Sắc Nét (Dave the Diver Core):**
   - Địa hình chơi được (`midwall`) không phải Tilemap 2D phẳng hoàn toàn, mà là **Modular 3D Low-Poly Terraced Meshes** (các khối đá, bậc địa hình, vách hang, cột đá vôi có chiều sâu trục `Z` thật) được UV-map chặt theo mật độ **16 texels/unit** với `Filter Mode = Point` và không nén (`Compression = None`).
   - Nhờ đó, khi camera di chuyển ngang/dọc, người chơi nhìn thấy **mặt trên, cạnh nghiêng và độ dày thật của khối đất đá**, tạo chiều sâu 3D rõ rệt nhưng mọi đường nét vẫn là pixel 32-bit sắc sảo.
2. **Sprite 2D Pixel Art có Normal Map trong Không Gian 3D:**
   - Nhân vật SON (`40×56 px` chuẩn hiện tại), quái Bacterian, cây cối nhỏ, vật phẩm rơi là **Sprite 2D vẽ tay 32-bit** (bảng màu phong phú, không bị gò bó bảng màu 8/16-bit), kèm theo **Normal Map pixel** để nhận ánh sáng 3D động (ánh lửa dung nham, ánh sáng tinh thể, bóng đổ thời gian thực) hòa vào môi trường khối 3D.
3. **Tầm Nhìn Đa Tầng Hùng Vĩ (Ori Scale & Framing):**
   - Áp dụng trực tiếp camera **Perspective góc hẹp (FOV `28°–32°`)** đặt ở khoảng cách chuẩn sao cho khung nhìn gốc tương đương `960×540 px` (`60 × 33.75 Unity units` tại `16 PPU`).
   - Tại các **Điểm Ngắm Cảnh (Vista Triggers — Cinemachine Dynamic Zoom)**, camera lùi nhẹ về trục `-Z` mở rộng tầm nhìn thêm `25%–35%` để nhân vật chỉ chiếm khoảng `1/14` chiều cao màn hình — tái hiện trọn vẹn cảm giác choáng ngợp kiểu Ori!
   - Lớp tiền cảnh `nearwall` (cành cây đung đưa `branch.png`, tán lá tối, cột đá sát ống kính) tạo khung viền chiều sâu và độ tương phản mạnh với hậu cảnh rực rỡ.
4. **Kiểm soát Chống Lỗi "Mixels" (Pixel Consistency):**
   - Toàn bộ texture trên mesh 3D và sprite 2D phải tuân thủ cùng một mật độ texel (**16 px/unit**).
   - Không dùng xoay tự do với góc lẻ trên sprite 2D sắc nét nếu làm vỡ hạt pixel; với hiệu ứng ánh sáng, sương khí quyển, tia nắng (god rays) và particle, cho phép dùng **độ phân giải mượt (smooth lighting/fog)** phủ lên lớp pixel sắc nét — đây chính là bí quyết giúp *Dave the Diver* và *Octopath Traveler* trông hiện đại, lung linh và không bị thô cứng.
5. **Chuyển Hóa Màu Sắc Hồi Sinh Thế Giới (World Restoration Shader):**
   - Mỗi vùng đất sở hữu tham số toàn cục `_RestorationFactor` (`0.0` = héo úa/tro tàn trước khi hạ Boss → `1.0` = rực rỡ sức sống sau khi thanh tẩy). Shader môi trường tự động nội suy bảng màu (LUT / Color Grading), mật độ cánh hoa bay và độ ấm của tia nắng theo trạng thái vùng!

### 8.2. Phân tầng Trục Z (Tích hợp trực tiếp `manifest.json` v2)

| Tầng (`group`) | Trục Z (Unity Units) | Hệ số Parallax / Loại hình | Thành phần cụ thể (từ `manifest.json`) |
| :--- | :---: | :--- | :--- |
| **Backwall — Sky** | `Z = +120` | `0.0` (Sky Dome / Quad cố định) | `sky.png` + chu kỳ màu hồi sinh |
| **Backwall — Clouds** | `Z = +95` | `0.015` (trôi ngang vô tận `drift 240s`) | `clouds.png` |
| **Backwall — Far** | `Z = +65` | `0.03` (Silhouettes + Volcanic FX) | `far.png`, `smoke.png` (8f @ 5fps), `crater.png` (6f @ 6fps), đèn `lava` (`#ff6a2a`) + **Far Fog Plane** |
| **Backwall — Mid** | `Z = +35` | `0.06` (Thác xa, tháp xa, tinh thể) | `mid.png`, `falls.png`, `falls-moc.png`, đèn `crystal` (`#ffc451`), `falls` (`#8fe6ff`), emitters `embers`, `sparkle`, `birds` |
| **Backwall — Valley** | `Z = +15` | `0.09` (Thung lũng, ánh mặt trời, mist) | `valley.png`, `glitter.png`, `sun` (`#ffe2b0`), `base` (`#ffb347`), **Volumetric Sunrays** & `px-mist` |
| **Midwall — Playable 3D** | `Z = -2 → +6` | **Không gian chơi thật (`Z = 0` cho SON)** | Địa hình khối 3D bậc thang (pixel texture 16 PPU), `hero.png` (`40×56`), Quái Bacterian, Đài Hoa, NPC, nước phản chiếu 3D |
| **Nearwall — Foreground** | `Z = -6 → -10` | `0.28` (Tạo khung sâu kiểu Ori) | `nearwall.png`, `branch.png` (8f @ 3fps), emitters `petals`, `motes`, **Near Fog Vignette** |

### 8.3. Bảng màu chuẩn Ngũ Hành (Official Palette)

| Vai trò | Mã màu Hex | Ứng dụng |
| :--- | :--- | :--- |
| **Nền Đêm / Khối Than** | `#141238` | Bóng tối sâu, hang ngầm, tiền cảnh `nearwall` |
| **Sương Khí Quyển** | `#8b86c6` | Depth fog phân tách tầng xa – trung cảnh |
| **Hoa Kháng Thể** | `#f48cbf` | Cánh hoa bay, hiệu ứng hồi sinh sự sống |
| **Ánh Sáng Lõi (SON)** | `#ffd36a` | UI accent, hào quang SON, Đài Hoa Nhụy |
| **Hệ Kim** | `#dde3ea` | Bạc sáng, vệt chém, tia lấp lánh Tháp Kim |
| **Hệ Mộc** | `#5db536` | Rừng đá vôi, dây leo, chồi hồi phục |
| **Hệ Thổ** | `#d6a35c` | Đá trầm tích, tinh thể hổ phách (`#ffc451`) |
| **Hệ Thủy** | `#38aee6` | Thác nước, ánh sáng biển sâu (`#8fe6ff`) |
| **Hệ Hỏa** | `#f48a22` | Lửa bập bùng, miệng núi lửa (`#ff6a2a`) |

### 8.4. Thiết kế Âm thanh & Nhạc nền Động (Adaptive Audio)

- **Kiến trúc đa lớp (Vertical Remixing — FMOD hoặc Unity AudioMixer):** Mỗi vùng có 3 lớp nhạc đồng bộ nhịp (BPM):
  1. *Lớp Thám Hiểm (Ambient/Exploration):* Nhẹ nhàng, vang vọng, nhấn mạnh cảm giác bao la cô độc.
  2. *Lớp Chiến Đấu (Combat Intensity):* Tự động fade-in bộ gõ & bass khi vào giao tranh hoặc gặp Boss.
  3. *Lớp Hồi Sinh (Restored Melody):* Thêm giai điệu ấm áp tươi sáng sau khi vùng đã được thanh tẩy.
- **Nhạc cụ đặc trưng 5 hệ:**
  - *Trung Tâm:* Piano trầm ấm + đàn dây nhẹ (gợi cảm xúc kiểu Gareth Coker của *Ori*).
  - *Kim:* Chuông gió kim loại, đàn tranh/celesta thanh mảnh.
  - *Mộc:* Sáo trúc, guitar mộc, tiếng thác nước & gió rừng.
  - *Thổ:* Đàn đá, trống trầm, âm vang hang động.
  - *Thủy:* Harp, synth đệm thủy tinh, tiếng bong bóng dưới nước (muffled low-pass filter khi lặn!).
  - *Hỏa:* Bộ gõ mạnh, dàn đồng (brass), tiếng lửa reo & gió núi cao.
- **Audio Feedback chiến đấu:** Phân biệt cực rõ 3 âm thanh phản hồi tức thì: *Tiếng vỡ pha lê vang dội* (**Kích Hệ Phá Giáp**), *Tiếng kim loại dội đục* (**Trung tính / Bị khắc**), và *Tiếng hút rỗng* (**Bacterian Hấp Thụ**).

### 8.5. Quy mô hùng vĩ & Bộ Nền Thế Giới (cập nhật 21/12/2026)

Phi muốn **mọi thứ hùng vĩ, khổng lồ để SON trông thật nhỏ bé như Ori**, pixel thật đẹp, tham khảo tỉ lệ pixel và hiệu ứng kiểu [pixelfx.io](https://pixelfx.io/).

- **Tỉ lệ:** SON cao 56 px trong khung 960×540 (≈ 1/10 chiều cao màn hình; 1/14 khi Vista zoom). Thứ "lớn" trong cảnh phải lớn gấp nhiều lần SON: núi lửa, cây cổ thụ, đại tàn tích, ngọn núi lớn nhất cao ≥ 400 px hoặc tràn khung (≥ 7× SON); thân cây, cột đá, tường thành ở tầng `midwall` rộng 2–6× SON và chạy ra khỏi mép trên; Thủ Hộ Thú (boss) cao ≥ 6× SON.
- **Bộ nền mỗi vùng** = một `manifest.json` v2 khổ 960×540, 16 PPU, nạp bằng `SON/World/Import World Manifest`: `sky`, `clouds` (trôi), `far`, `mid`, `valley`, `midwall` (dính thế giới, ngay sau mặt chơi), `nearwall` (tiền cảnh tối tạo khung). Mỗi lớp là PNG trong suốt, cùng mật độ 1 px tranh = 1 px màn hình ở vị trí tham chiếu (chống mixels).
- **Ánh sáng tính, không vẽ sẵn:** từng khối có hướng mặt (normal) và vật liệu; ánh sáng chính, ánh lửa/đèn, sương theo tầng được tính rồi chốt về bảng màu (palette snap). Tầng càng xa càng nhạt về màu sương của vùng, ít tông hơn; tiền cảnh dùng 2–3 tông tối nhất.
- **Chuyển động:** dải hình (sprite sheet) cho dung nham chảy, thác nước, cột khói, mắt sinh vật trong rừng, lửa cháy; hạt bay (tàn lửa, mưa, tro, bụi cát, đom đóm, bong bóng, lá) do ParticleSystem lo theo `emitters[]`.
- **Âm thanh nền (ambience)** lặp liền mạch cho từng vùng: gió & lửa reo (Hỏa), mưa & thác (Thủy mặt), nước sâu ù ù (Thủy đáy), côn trùng & chim lạ (Mộc), gió hang & giọt nước & bão cát (Thổ), kim loại kẽo kẹt & máy cũ (Kim), gió hoang (Hub giai đoạn 0) → chim hót, suối & chuông pha lê (Hub giai đoạn 5); mỗi vùng thêm một vòng yên bình cho bản đã giải phóng (chim, gió nhẹ, suối, chuông gió).
- **Công cụ:** `Tools/son-world/` (dựng bằng engine pixelcore: hình khối + ánh sáng + bảng màu) xuất PNG từng lớp, sprite sheet và `manifest.json` vào `Assets/_Project/Art/World/<Vùng>/`. Chạy lại được, không có ảnh vẽ tay dán vào.
- **Hồi Sinh Màu Sắc — mỗi vùng có hai bộ nền (cập nhật theo Phi 22/12/2026):** bản **u ám** lúc người chơi chinh phục, và bản **đã giải phóng** sau khi hạ Thủ Hộ Thú: sáng hơn, tươi hơn, dễ chơi và dễ nhìn hơn. Khi boss ngã, bản đã giải phóng hiện dần đè lên bản u ám (`WorldArtFade`), âm nền chuyển sang bản yên bình (`Amb_<Vùng>_Restored`).
  - *Hỏa:* chiều vàng, núi lửa ngủ dưới một làn khói trắng mảnh, sườn núi và thung lũng xanh trở lại với cây hoa lửa, thân cây cổ thụ cháy sém mọc rêu và hoa, đom đóm thay tro.
  - *Thủy:* hết bão, trời xanh mây trắng, **cầu vồng** trước thác lớn, nước xanh ngọc, rêu sáng, hoa trên bờ, chim bay thay mưa.
  - *Mộc:* nắng rọi qua tán, màu lá tươi sáng, **những đôi mắt rình rập biến mất**, hoa nở trên bụi cây và dây leo, bướm và cánh hoa bay, lõi sáng vàng hiền hòa.
  - *Thổ:* hết bão cát, trời cao trong xanh, vách núi vàng óng dưới nắng, **ốc đảo** với hàng cọ và hồ nước bên khu mỏ, hoa trên đồi cát, pha lê lấp lánh.
  - *Kim:* sương độc tan, trời sáng, đồng thau và thép ánh lên, cỏ hoa phủ lại cánh đồng gỉ giữa các thanh kiếm, dây thường xuân leo giàn thép, vườn trên mái, chim bay.
  - Thung Lũng Lõi thay vì hai bản thì có 6 giai đoạn (§3.2).
- **Không đưa tranh tham khảo** (bộ tranh trên web, ảnh trong `E:\Code\SON\images`, ảnh AI cũ) vào game.

---

## 9. Kiến Trúc Kỹ Thuật Unity (Technical Specification)

### 9.1. Stack & Gói kỹ thuật chuẩn (Unity 6 LTS — URP 3D)

- **Render Pipeline:** URP 3D (hỗ trợ đồng thời Mesh 3D, SpriteRenderer với Lit/Custom Pixel-Lit Shader, Volumetric-style Fake God Ray Quads, Planar Reflection cho mặt nước, Post-Processing Bloom chọn lọc cho nguyên tố phát sáng).
- **Camera:** **Cinemachine 3** với `CinemachinePositionComposer` (Look-ahead theo hướng di chuyển), `CinemachineConfiner3D` (giới hạn từng phòng), và vùng `VistaZoneTrigger` thay đổi khoảng cách camera mượt theo bối cảnh.
- **Input:** **Unity Input System** (hỗ trợ đầy đủ Keyboard/Mouse, Xbox, PlayStation, Switch Pro, Steam Deck; tự động đổi icon nút bấm theo thiết bị đang dùng).
- **World Streaming:** **Addressables + Additive Scene Loading**. Mỗi vùng chia thành `12–20` phòng (Room Scenes) được nạp trước (preload) ở các phòng liền kề theo đồ thị kết nối → di chuyển liền mạch không màn hình loading.
- **Animation & VFX:** Sprite Sheet truyền thống (`Aseprite Importer` chính chủ của Unity!) cho nhân vật & quái + `Unity Particle System / VFX Graph` cho cánh hoa, tàn lửa, bọt nước.

### 9.2. Kiến trúc mã nguồn mô-đun (Folder & System Architecture)

```text
Assets/
├── _Project/
│   ├── Art/
│   │   ├── Palettes/              # Bảng màu & LUT hồi sinh từng vùng
│   │   ├── Sprites/               # Aseprite (.aseprite) 16 PPU, Point Filter
│   │   ├── Terrain3D/             # Modular 3D terraced blocks + pixel atlas
│   │   └── Shaders/               # PixelLit3D, DepthFog, WaterReflect, RestorationLUT
│   ├── Audio/
│   │   ├── Music/                 # Adaptive stems (Explore / Combat / Restored)
│   │   └── SFX/                   # Elemental hits, Shatter, Absorb, Traversal
│   ├── Data/                      # ScriptableObjects (Zero hardcoding!)
│   │   ├── Elements/              # ElementalMatrixSO, ElementSkillSO
│   │   ├── Crafting/              # LinearUpgradeTreeSO, AlchemyRecipeSO
│   │   ├── Quests/                # QuestSO, DialogueGraph
│   │   └── World/                 # BiomeManifestSO (import từ manifest.json)
│   ├── Scenes/
│   │   ├── PersistentCore.unity   # Player, Camera, UI, Managers (luôn giữ)
│   │   ├── Hub_Valley/            # Vùng 0 + Tầng Đáy
│   │   ├── Biome_Kim/             # Các Room scenes nối tiếp nhau
│   │   ├── Biome_Moc/
│   │   ├── Biome_Tho/
│   │   ├── Biome_Thuy/
│   │   └── Biome_Hoa/
│   └── Scripts/
│       ├── Core/                  # EventBus, SaveSystem, SceneStreamer
│       ├── Player/                # StateMachine, OriMovementController, ElementalStance
│       ├── Combat/                # DamageResolver, ElementalArmor, SynergyTracker
│       ├── Enemies/               # BacterianAI, BossPhaseController
│       ├── Progression/           # LinearCraftingService, QuestManager, WorldState
│       └── World/                 # Parallax3DAdapter, RestorationController, VistaTrigger
```

### 9.3. Mô hình Dữ liệu Cốt lõi (C# ScriptableObject / JSON Schema)

```csharp
public enum ElementType { None, Kim, Moc, Tho, Thuy, Hoa }

public enum ElementRelation { Neutral, Counter, SameElement, Resisted, Synergy }

[CreateAssetMenu(menuName = "SON/Combat/ElementalMatrix")]
public class ElementalMatrixSO : ScriptableObject
{
    // Kiểm tra quan hệ Ngũ Hành tại runtime (O(1))
    public ElementRelation EvaluateAttack(ElementType attacker, ElementType defender)
    {
        if (attacker == ElementType.None || defender == ElementType.None)
            return ElementRelation.Neutral;
        if (attacker == defender)
            return ElementRelation.SameElement; // Bacterian hấp thụ!

        // Ngôi sao Tương Khắc: Kim->Mộc->Thổ->Thủy->Hỏa->Kim
        bool isCounter =
            (attacker == ElementType.Kim  && defender == ElementType.Moc)  ||
            (attacker == ElementType.Moc  && defender == ElementType.Tho)  ||
            (attacker == ElementType.Tho  && defender == ElementType.Thuy) ||
            (attacker == ElementType.Thuy && defender == ElementType.Hoa)  ||
            (attacker == ElementType.Hoa  && defender == ElementType.Kim);
        if (isCounter) return ElementRelation.Counter;

        // Bị khắc ngược lại
        bool isResisted = EvaluateAttack(defender, attacker) == ElementRelation.Counter;
        return isResisted ? ElementRelation.Resisted : ElementRelation.Neutral;
    }

    // Vòng tròn Tương Sinh: Mộc->Hỏa->Thổ->Kim->Thủy->Mộc
    public bool IsSynergyTransition(ElementType previous, ElementType next) =>
        (previous == ElementType.Moc  && next == ElementType.Hoa)  ||
        (previous == ElementType.Hoa  && next == ElementType.Tho)  ||
        (previous == ElementType.Tho  && next == ElementType.Kim)  ||
        (previous == ElementType.Kim  && next == ElementType.Thuy) ||
        (previous == ElementType.Thuy && next == ElementType.Moc);
}
```

```json
{
  "saveVersion": 1,
  "activeShrineId": "shrine_moc_02",
  "unlockedElements": ["Hoa_Ember", "Kim", "Moc"],
  "unlockedTraversals": ["WallCling", "VineGrapple", "BloomDoubleJump"],
  "linearTiers": {
    "coreVessel": 3,
    "petalArmor": 2,
    "healingFlask": 4,
    "relics": { "Kim": 2, "Moc": 1, "Tho": 0, "Thuy": 0, "Hoa": 1 }
  },
  "restoredBiomes": {
    "Kim": true,
    "Moc": true,
    "Tho": false,
    "Thuy": false,
    "Hoa": false
  },
  "rescuedNpcs": ["Oru", "Kiem", "Mien"],
  "completedQuests": ["MQ-01", "MQ-02", "MQ-03", "SQ-Kiem-01"],
  "mapDiscoveredRooms": ["hub_01", "kim_01", "kim_02", "moc_01"]
}
```

### 9.4. Tương thích trực tiếp với `manifest.json` hiện tại

Viết một **Editor Importer Tool (`WorldManifestImporter.cs`)** đọc thẳng file `manifest.json` (như file v2 trên `dothephi.com/projects`) để tự động sinh Prefab cảnh nền trong Unity:
- Tự đặt các lớp `sky → clouds → far → mid → valley → midwall → nearwall` vào đúng độ sâu trục `Z` tương ứng với `depth`.
- Tự gắn `SpriteAnimator` theo `frames`, `fps`, `after`.
- Tự đặt `Point Light / Spot Light` theo `lights[]` (`color`, `size`, `anim: pulse/flicker`) và `ParticleSystem` theo `emitters[]` (`embers`, `sparkle`, `spray`, `petals`, `motes`, `birds`).

### 9.5. Ngân sách hiệu năng (Performance Budget)

- **Khung hình mục tiêu:** Khóa mượt **60 FPS** trên cấu hình tầm trung (GTX 1060 / Steam Deck) và hỗ trợ tới 120 FPS trên PC cao cấp.
- **Draw Calls / Batches:** `< 150` trên mỗi cảnh (sử dụng Sprite Atlas theo từng vùng + GPU Instancing cho khối địa hình 3D lặp lại).
- **Bộ nhớ RAM / VRAM:** Tổng VRAM texture `< 512 MB` nhờ pixel art `16 PPU` cực nhẹ + giải phóng Addressables khi rời xa vùng quá 2 phòng.
- **Zero GC Allocation:** Object Pool toàn bộ đạn nguyên tố, số sát thương, hạt VFX và hiệu ứng vỡ giáp để tuyệt đối không giật khung hình (micro-stutter) trong lúc nhảy platforming.

---

## 10. Giao Diện Người Dùng (UI/UX & Readability)

1. **HUD Đóa Hoa Tối Giản (kiểu Ori):**
   - Đặt gọn ở góc dưới-trái hoặc chính giữa dưới màn hình để **giải phóng tối đa tầm nhìn cho nền đa tầng**.
   - **Cụm Đóa Hoa 5 Cánh:** Cánh nguyên tố đang chọn phát sáng lớn hơn; 2 cánh liền kề hiển thị mũi tên nhỏ hướng **Tương Sinh** để người chơi liếc mắt là biết nhấn `E`/`RB` sẽ kích phản ứng gì.
   - **Vòng Nhụy (HP)** và **Vòng Sương (Spirit)** ôm quanh nhụy hoa; bên cạnh là số lượng Bình Nhựa Hoa.
2. **Đọc Thuộc Tính Không Cần Chữ (Diegetic Combat Readability):**
   - Quái Bacterian luôn có **hào quang màu nguyên tố + biểu tượng nhỏ ở góc thanh giáp**.
   - Khi đang cầm đúng hệ **Tương Khắc**, biểu tượng trên đầu quái sẽ có **viền vàng nhấp nháy nhẹ (Target Vulnerable Indicator)** — giúp người chơi mới làm quen cực nhanh mà không cần học thuộc lòng bảng Ngũ Hành ngay phút đầu.
3. **Bản Đồ Thế Giới Hình Đóa Hoa (Interactive Flower Map):**
   - Zoom tổng quan thấy ngay hình dáng 5 cánh hoa quanh Thung Lũng Lõi, thể hiện vùng nào đã hồi sinh màu sắc và vùng nào còn phủ tro.
   - Zoom cận cảnh từng vùng thấy sơ đồ phòng Metroidvania, vị trí Đài Hoa, NPC, tài nguyên chưa gom và **Ghìm Đánh Dấu Tự Động (Auto-Pin)** cho các cửa nguyên tố đã từng chạm mặt nhưng chưa đủ kỹ năng mở.

---

## 11. Lộ Trình Sản Xuất & Quản Trị Rủi Ro Cho Solo Dev

> [!WARNING]
> **Đánh giá thực tế phạm vi (Scope Reality Check):**
> Trên [dothephi.com/projects](https://dothephi-com-website-git-claude-project-thread-97zrr8-phi-ec18.vercel.app/projects), mốc phát hành dự kiến đang để **~6 tháng** cho **1 mình solo dev**. Với quy mô **6 vùng lớn Metroidvania + đồ họa pixel 3D nhiều lớp + 5 Boss + hệ thống nhiệm vụ & crafting**, một bản phát hành hoàn chỉnh (12–16 giờ chơi) thực tế cần **14–20 tháng** nếu làm một mình.
>
> **Giải pháp tối ưu:** Giữ mốc **6 tháng** làm mục tiêu xuất sắc cho **Bản Demo Công Khai / Vertical Slice Chơi Được (Thung Lũng Lõi + Vùng Kim + một phần Vùng Mộc)** — đủ hoàn chỉnh để đăng Steam page, thu hút wishlist, tham gia Steam Next Fest hoặc gọi vốn/cộng tác viên nghệ thuật cho 4 vùng còn lại!

### 11.1. Lộ trình 5 Giai đoạn (khớp với `> git log` trên web)

| Giai đoạn | Thời lượng dự kiến | Mục tiêu & Sản phẩm bàn giao (Definition of Done) |
| :--- | :---: | :--- |
| **Giai đoạn 1: Khung Xương & Prototype Di Chuyển** | Tháng 1 (4 tuần) | Hoàn thiện `OriMovementController` (chạy, nhảy, bám tường, dash, bash), Camera 3D phối cảnh + `WorldManifestImporter`, phòng test Greybox 3D khối bậc thang. |
| **Giai đoạn 2: Lõi Chiến Đấu Ngũ Hành & Chế Tạo Tuyến Tính** | Tháng 2 (4 tuần) | Hoàn thiện `ElementalMatrixSO`, cơ chế Giáp Bacterian + Kích Hệ Phá Giáp + Chuỗi Tương Sinh, 2 hệ đầu tiên (**Tàn Hỏa** & **Kim**), hệ thống Save JSON + UI Đóa Hoa + Lò Rèn tuyến tính. |
| **Giai đoạn 3: Vertical Slice (Thung Lũng Lõi + Vùng Kim Hoàn Chỉnh)** | Tháng 3–4 (8 tuần) | Toàn bộ đồ họa 32-bit 3D cho Vùng 0 & Vùng 1 (`12–15` phòng), 4 loại quái Kim, Boss **Goblin Thép Khổng Lồ**, NPC Kiem, 2 nhiệm vụ phụ, hiệu ứng **Hồi Sinh Màu Sắc Vùng Kim** + nhạc nền động. |
| **Giai đoạn 4: Demo Công Khai (Mở rộng sang Vùng Mộc + Đột Kích #1)** | Tháng 5–6 (8 tuần) | Hoàn thiện **Vùng Mộc (Rừng Nguyên Sinh Cổ Thụ)** với kỹ năng Móc Dây Leo + Nhảy Kép, Boss **Cự Viên Cổ Thụ**, Vườn Giả Kim, Sự kiện Đột Kích #1, tối ưu 60 FPS & bản Demo 1.5–2 giờ lên Steam/Itch.io. |
| **Giai đoạn 5: Sản Xuất Toàn Bộ & Phát Hành (Full Release)** | Tháng 7–16+ | Mở rộng dây chuyền tái sử dụng module sang **Vùng Thổ → Vùng Thủy → Vùng Hỏa → Tâm Địa Cầu**, hoàn thiện 5 Thử thách Đền Nguyên Tố, True Ending, cân bằng độ khó & phát hành chính thức. |

### 11.2. Ma trận Rủi ro & Cách Giảm Thiểu (Risk Mitigation)

| Rủi ro lớn nhất | Tác động | Phương án phòng ngừa ngay từ ngày đầu |
| :--- | :--- | :--- |
| **Nghẽn cổ chai tài sản đồ họa (Art Bottleneck)** khi 1 người vẽ cả 6 vùng | Cao | Thiết kế bộ **Modular 3D Terrain Kit** (chỉ 15–20 khối hình học cơ bản dùng chung cho mọi vùng, thay đổi bộ Texture Atlas 16 PPU + Palette LUT theo từng nguyên tố). |
| **Lệch tỷ lệ pixel (Mixels)** giữa 3D và 2D | Trung bình | Khóa chuẩn `16 PPU` trong Blender/Unity UV tool ngay từ Prototype; lập 1 cảnh kiểm chuẩn (Art Benchmark Scene) kiểm tra kích thước nhân vật `40×56` với từng tài sản mới. |
| **Người chơi bị kẹt (Soft-lock)** do cơ chế bắt buộc Kích Hệ | Cao | Giữ chặt vòng khóa `Tàn Hỏa → Kim → Mộc → Thổ → Thủy → Hỏa` trên tuyến chính; không khóa cửa thoát ở vùng vượt cấp; hiển thị icon gợi ý hệ khắc ngay trên giáp quái. |
| **Phân tán tính năng Căn Cứ / Thủ Thành** làm loãng Metroidvania | Trung bình | Khóa cứng Căn Cứ ở dạng **nâng cấp trạm cố định theo mốc** và chỉ làm **2 trận Đột Kích theo cốt truyện** thay vì cơ chế thủ thành lặp lại vô tận. |

---

## 12. Điểm Cần Xác Nhận Trước Khi Vào Giai Đoạn Prototype

1. **Thứ tự 5 vùng theo ngôi sao Tương Khắc:** Spec đang đề xuất lộ trình **`Trung Tâm (Tàn Hỏa Sơ Khai) → Vùng Kim → Vùng Mộc → Vùng Thổ → Vùng Thủy → Vùng Hỏa (Đỉnh Đóa Hoa) → Tâm Địa Cầu`** để khớp đúng mô tả *"Vùng Hỏa là đỉnh của đóa hoa"* trên web và đưa Rừng Đá Vôi (cảm giác *Ori*) xuất hiện sớm ở Chương 2. Bạn có muốn giữ thứ tự này hay muốn bắt đầu bằng hệ **Mộc** (vì nhân vật là Đóa Hoa)?
2. **Mức độ của cơ chế Thủ Thành (Base Defense):** Bạn muốn giữ **2 trận Đột Kích Căn Cứ theo cốt truyện** (gọn nhẹ, tập trung cho Metroidvania) như trong Spec, hay muốn phát triển thành cơ chế xây trụ phòng thủ lặp lại nhiều đợt như bản nháp cũ trên web?
3. **Mục tiêu mốc 6 tháng:** Bạn muốn chốt mốc 6 tháng là **Demo Công Khai 2 vùng (Trung Tâm + Kim + Mộc)** chất lượng cao, hay muốn cắt giảm quy mô số phòng mỗi vùng để cố hoàn thành đủ 6 vùng trong 6 tháng?
