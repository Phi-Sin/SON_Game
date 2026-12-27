// Cốt truyện mở rộng của chương 1 (P4-07). Cách đọc từng trường: Assets/_Project/Scripts/Chapter/Story.cs và StoryDirector.cs.
const V = 'Ông Vùi', M = 'Mien', R = 'Rỉ', D = 'Bà Đong', T = 'Tích Tắc', C = 'Cô Mực', H = 'Hạc Giấy', K = 'Khiên Già', N = 'Vô Danh', G = 'Đồng', A = 'Thạch', E = 'Tiếng Vọng', P = 'Thép Con', L = 'Lép', S = 'SON', O = 'Lão Oru', KI = 'Kiem';

export const texts = {
  'lep.free': 'Hết việc phải lo rồi. Mình đi dạo thôi, tớ thích đi dạo.',
  'item.wheel': 'Bánh Xe Của Rỉ|Cái bánh xe còn quay tốt. Mang về cho Rỉ ở cuối đường cống Ngoại Ô.',
  'item.pearl': 'Hạt Nước Sạch|Giọt nước cuối cùng chưa nhiễm độc, đông lại thành ngọc. Bà Đong đang tìm nó.',
  'item.page': 'Trang Sách Rời|Một trang bị xé khỏi cuốn sổ của Thư Viện. Cô Mực gom đủ ba trang.',
  'item.tag': 'Thẻ Tên|Chữ khắc đã mòn, chỉ còn đọc được: An. Có người ở cửa kho đang tìm tên mình.',
};

export const dialogs = {
  // ---------- Lòng Than ----------
  lep_1: [
    ['???', 'Ơ. Cậu nhìn thấy tớ hả? Thật không? Đếm thử xem tớ có mấy cái tai.', 'lep'],
    [S, 'Hai.'],
    [L, 'Hai! Cậu thấy tớ thật rồi! Tớ là Lép. Tớ là đốm than rơi ra lúc cái nụ của cậu nở đấy.'],
    [L, 'Tớ không biết đánh nhau, nhưng tớ sáng, và tớ nhớ đường. Cho tớ đi cùng nhé?'],
    [S, '...Ừ.'],
    [L, 'Hay quá! Lúc nào không biết đi đâu thì bấm {T} hỏi tớ. Tớ mà không biết thì tớ sẽ đoán thật tự tin.'],
  ],
  vui_1: [
    ['???', 'Khẽ thôi. Đất đang ngủ.', 'vui'],
    [S, 'Ông là ai?'],
    [V, 'Vùi. Hồi còn sống ta giữ lò cho cả thung lũng. Giờ ta giữ mấy cọng cỏ này, chúng mọc từ tro nên chẳng ai thèm.'],
    [V, 'Hái cho ta một nhánh Cỏ Tro được không? Tay ta giờ xuyên qua mọi thứ.'],
  ],
  vui_wait: [[V, 'Cỏ Tro mọc sát vách, ngọn xám, chạm vào thì ấm. Một nhánh thôi, đừng nhổ cả bụi.']],
  vui_2: [
    [V, 'Đúng nó. Ngửi như buổi sáng ngày xưa ấy.'],
    [V, 'Cầm lấy lọ cao này. Cỏ Tro nghiền với sương là cầm được máu. Dọc đường thấy cây gì lạ cứ hái, đền phép sẽ dạy cháu cách dùng.'],
  ],
  vui_3: [[V, 'Đi lên đi. Ta ở lại canh lửa, dù lửa chẳng cần ta canh nữa.']],
  than_flower: [
    [L, 'Nhìn kìa! Tàn lửa đang tự xếp thành hoa.'],
    [S, 'Chúng đang chào mình.'],
    [L, 'Tớ nghĩ là chào tạm biệt. Trên kia không có lửa nào nhớ cậu lâu như lửa ở đây đâu.'],
  ],
  // ---------- Đất Hoang ----------
  hoang_whale: [
    [L, 'Có con gì đang bơi trên trời!'],
    [S, 'Không thấy bóng của nó dưới đất.'],
    [L, 'Vì nó là ký ức thôi. Ngày xưa ở đây là đáy biển. Đất vẫn còn mơ thấy cá voi.'],
  ],
  mien_1: [
    [M, 'Đừng giẫm! ...À, chưa giẫm. May quá.'],
    [M, 'Tôi là Mien, tôi trồng cây. Đúng hơn là tôi cãi nhau với đất, và đất đang thắng.'],
    [M, 'Cậu đi nhiều đúng không? Kiếm giúp tôi ba nhánh Cỏ Tro. Tôi ủ chúng làm phân, còn cậu thì có thuốc.'],
  ],
  mien_wait1: [[M, 'Ba nhánh Cỏ Tro. Ở đây có, dưới Lòng Than cũng có. Đừng lấy cây bị sói nằm lên.']],
  mien_2: [
    [M, 'Đủ ba. Rễ còn nguyên nữa chứ, cậu có tay làm vườn đấy.'],
    [M, 'Hai lọ cao cho cậu. Còn việc nữa, khó hơn: trong thành phố có Hoa Gỉ, và Địa Y Bạc mọc ở mấy chỗ tối như Thư Viện. Mang cho tôi hai Hoa Gỉ và một Địa Y Bạc nhé.'],
  ],
  mien_wait2: [[M, 'Hai Hoa Gỉ, một Địa Y Bạc. Hoa Gỉ màu cam, mọc trên sắt vụn. Địa Y thì cứ tìm chỗ nào ẩm và buồn.']],
  mien_3: [
    [M, 'Chúng sống được với nhau! Nhìn này, cây mầm không chết trong đêm đầu tiên.'],
    [M, 'Uống thứ này vào thì da cứng như đá một lúc. Đừng hỏi vị nó thế nào.'],
    [S, 'Vị thế nào?'],
    [M, 'Như đất. Đất thắng cả trong khoản đó.'],
  ],
  mien_4: [[M, 'Mầm cây lên thêm một đốt. Tôi đặt tên nó là Lì.']],
  mien_5: [[M, 'Cậu nghe tiếng lá chưa? Tôi khóc từ sáng tới giờ. Đừng kể với Oru.'], [M, 'Khi nào cậu sang phía tây, tôi sẽ đi cùng. Rừng ở đó từng là vườn của mẹ tôi.']],
  oru_memory: [
    [S, 'Tôi đã đọc ba tấm bia.'],
    [O, 'Cả ba à? Vậy đọc lại cho lão nghe đi. Mắt lão kém, còn bia thì toàn khắc chữ nhỏ.'],
    [S, 'Bacterian đến vì đói. Người khổng lồ chỉ biết một mệnh lệnh. Và đóa hoa... là lời xin lỗi.'],
    [O, '...Người khắc mấy tấm bia đó là em gái lão. Nó là người gieo hạt giống của cháu.'],
    [O, 'Cảm ơn cháu đã mang tiếng nó về. Cầm lấy, đây là bình sương nó để lại.'],
  ],
  // ---------- Ngoại Ô ----------
  dong_1: [
    ['???', 'Nước ở đây không uống được đâu, cháu ơi. Bà nếm rồi, bà nếm từng ngày một.', 'badong'],
    [S, 'Bà ở dưới cống một mình?'],
    [D, 'Bà là Đong, người chia nước. Mỗi nhà một gầu, không ai hơn ai. Rồi đến ngày trong kho chỉ còn đúng một giọt sạch.'],
    [D, 'Giọt ấy lăn theo dòng cống về phía đông, đông lại như viên ngọc. Cháu nhặt về cho bà nhé? Bà còn nợ thành phố một gầu nước.'],
  ],
  dong_wait: [[D, 'Đi về phía đông, qua chỗ hơi độc phụt lên. Nó màu xanh, nhỏ thôi, nhưng sáng.']],
  dong_2: [
    [D, 'Ôi. Nó vẫn trong như hôm ấy.'],
    [D, 'Bà sẽ thả nó về nguồn. Một giọt sạch thì cũng là nước sạch.'],
    [D, 'Bình của cháu cũ quá, để bà vá thêm cho một cái.'],
  ],
  dong_3: [[D, 'Nghe không? Tiếng nước nhỏ giọt. Hôm qua nó còn nghe như tiếng ho.']],
  ri_1: [
    [R, 'Dừng! Kiểm tra giấy thông hành! ...Đùa thôi. Ở đây làm gì còn ai mà kiểm.'],
    [R, 'Tớ là Rỉ. Tớ chở thư khắp thành phố, tới khi cái bánh xe chạy trước tớ và không chịu quay lại.'],
    [R, 'Nó lăn lên mấy tầng trên kia kìa. Thấy thì mang về giùm, tớ trả công đàng hoàng!'],
  ],
  ri_wait1: [[R, 'Bánh xe ở tầng ngay trên đầu mình. Nó thích chỗ cao lắm, không giống chủ.']],
  ri_2: [
    [R, 'Bánh xe ơi! Mày gầy đi rồi!'],
    [R, 'Quặng bạc đây, tớ nhặt dọc đường. À, trục xe cũng mòn. Có hai mảnh Đồng Thau thì tớ đúc trục mới, rồi tớ chỉ cậu một mẹo của dân đưa thư.'],
  ],
  ri_wait2: [[R, 'Hai mảnh Đồng Thau. Cứ gõ vào mấy khối vàng vàng trong Ngoại Ô hay Xưởng là ra.']],
  ri_3: [
    [R, 'Chạy êm ru! Mẹo đây: Thuốc Cuồng Lực, uống trước khi đánh, đừng uống lúc đang chạy trốn. Tớ thử cả hai rồi.'],
    [R, 'Tớ còn một lá thư chưa giao, gửi cho một người tên An ở Kho Vũ Khí. Nếu gặp thì bảo người ta là thư vẫn còn đây.'],
  ],
  ri_4: [[R, 'Thư từ thì chậm, nhưng tới nơi. Đó là khẩu hiệu của tớ. Tớ vừa nghĩ ra.']],
  ri_5: [[R, 'Cậu tìm được tên cho người ấy rồi hả? Vậy là lá thư có người nhận. Lâu lắm rồi tớ mới lại được giao thư.']],
  ngoaio_fall: [[L, 'Trần đang kêu! SON, chạy, chạy, chạy!']],
  ngoaio_after: [[L, 'Sợ quá... Tớ tắt mất một nửa rồi. Cậu có sao không?'], [S, 'Không sao.'], [L, 'Nói dối. Nhưng cảm ơn.']],
  ngoaio_fish: [[L, 'Suỵt. Đàn cá đèn.'], [L, 'Chúng bơi trong không khí vì nước độc quá. Vậy mà vẫn bơi thành đàn, không con nào bỏ con nào.']],
  // ---------- Xưởng Giả Kim ----------
  xuong_gear: [[L, 'Bánh răng bằng ánh sáng! Nó quay mà không cần ai đẩy.'], [S, 'Có tiếng gõ nhịp.'], [L, 'Cả xưởng này từng thở theo nhịp đó. Chắc nó vẫn chưa biết là mọi người đi hết rồi.']],
  tictac_1: [
    [T, 'Trễ. Trễ. Trễ mười hai năm, bốn tháng, sáu ngày.'],
    [S, 'Trễ cái gì?'],
    [T, 'Hồi chuông tan ca! Không có chuông thì không ai được về. Tôi vẫn đang trong ca làm đây này!'],
    [T, 'Ba quả chuông trong sảnh lò rèn. Đánh theo một ngày làm việc: bình minh đỏ, rồi giữa trưa vàng, rồi đêm xuống xanh. Sai một quả là đánh lại từ đầu.'],
  ],
  tictac_wait: [[T, 'Đỏ, vàng, xanh. Bình minh, giữa trưa, đêm xuống. Đừng đánh theo thứ tự chúng đứng, người treo chuông hôm ấy say.']],
  tictac_2: [
    [T, 'Chuông tan ca... Tôi được về rồi.'],
    [T, 'Mà về đâu nhỉ? Thôi, tôi ngồi đây nghe cho hết tiếng vang đã. Phần thưởng chuyên cần của tôi, cậu cầm đi.'],
  ],
  tictac_3: [[T, 'Tích. Tắc. Lần này là nhịp nghỉ ngơi, nghe khác hẳn, đúng không?']],
  bells_done: [[L, 'Cả xưởng im rồi. Không phải im đáng sợ đâu, im kiểu tan học ấy.']],
  kiem_ask: [
    [KI, 'Có búa rồi thì phải có việc. Tôi định rèn lại cái chốt cửa thành, lần này để mở chứ không để đóng.'],
    [KI, 'Kiếm cho tôi hai thanh Thép Cổ. Trong Kho Vũ Khí hay Đại Tàn Tích đều có. Thép bây giờ toàn rỗng ruột.'],
  ],
  kiem_steel: [
    [KI, 'Nghe tiếng này. Keng. Thép thật thì nó hát, thép dỏm thì nó ho.'],
    [KI, 'Còn dư quặng, cậu lấy đi. Và... cảm ơn. Tôi chỉ nói một lần thôi đấy.'],
  ],
  // ---------- Thư Viện ----------
  book_light: [[L, 'Mấy trang giấy sáng lên này. Chúng đang tự đọc mình.'], [S, 'Viết gì vậy?'], [L, 'Công thức nấu canh. Cả thư viện toàn phép thuật, mà trang được đọc nhiều nhất là canh bí.']],
  muc_1: [
    [C, 'Trả sách ở quầy bên trái. Không ăn uống. Không bốc cháy. Cậu vi phạm điều cuối rồi.'],
    [S, 'Xin lỗi.'],
    [C, 'Biết xin lỗi là hơn khối người. Tôi là Mực, thủ thư. Cuốn sổ mượn sách bị xé mất ba trang. Không có nó thì tôi quên mất ai từng tới đây.'],
    [C, 'Một trang ở hành lang dưới, một trang trên giá gỗ, trang cuối ở tận góc tây phòng đọc này.'],
  ],
  muc_wait: [[C, 'Ba trang. Hành lang dưới, giá gỗ, góc tây phòng đọc. Xin đừng gấp mép.']],
  muc_2: [
    [C, 'Lan, bảy tuổi, mượn truyện cổ tích. Ông Tư, mượn sách làm vườn, quá hạn chín lần... Tôi nhớ rồi. Tôi nhớ hết rồi.'],
    [C, 'Đây là lọ Sương Tinh Thần, ngày trước dành cho học giả thức khuya. Còn nữa: ở Kho Vũ Khí có một tấm bia tôi chưa chép được. Đọc xong thì về kể tôi nghe.'],
  ],
  muc_wait2: [[C, 'Tấm bia ở Kho Vũ Khí, ngay sau phòng của gã giữ ấn. Đọc chậm thôi, chữ khắc cũng biết mỏi.']],
  muc_3: [
    [S, '"Đóa hoa giữa lòng đất không phải vũ khí. Nó là lời xin lỗi."'],
    [C, '...Tôi sẽ chép câu đó vào trang đầu. Mọi thư viện nên bắt đầu bằng một lời xin lỗi.'],
    [C, 'Cầm mấy thứ này. Tiền phạt trả sách trễ của cả thành phố, tôi miễn hết rồi.'],
  ],
  muc_4: [[C, 'Cậu có thẻ mượn sách rồi đấy. Số một. Người đầu tiên sau mười hai năm.']],
  hac_meet: [[L, 'Ơ, gió ở đâu ra thế? Giấy bay hết lên rồi.'], ['???', 'Đứng yên, đứng yên. Ta sắp gấp xong chính ta rồi.', 'hac']],
  hac_1: [
    [H, 'Ta là Hạc Giấy. Người ta gấp ta từ một câu đố, nên ta chỉ biết nói bằng câu đố.'],
    [H, 'Trả lời đúng thì ta cho cậu thứ giấu trong cánh. Trả lời sai thì... thì trả lời lại. Ta rảnh lắm.'],
  ],
  hac_ok: [[H, 'Đúng! Công thức. Bị đốt mà vẫn còn, vì có người đã thuộc nó.'], [H, 'Đây, thứ giấu trong cánh. Giờ ta nhẹ hơn rồi, chắc ta bay được qua cái cửa sổ kia.']],
  hac_bad: [[H, 'Không phải. Nghĩ xem, ở thư viện này thứ gì quý hơn giấy?']],
  hac_2: [[H, 'Ta đang nghĩ câu đố mới. Đáp án là "SON", nhưng ta chưa nghĩ ra câu hỏi.']],
  // ---------- Kho Vũ Khí ----------
  vodanh_meet: [[L, 'SON... bộ giáp kia vừa thở.'], ['???', 'Đừng rút vũ khí. Tôi không nhớ mình ở phe nào, nên tôi quyết định không đánh ai cả.', 'vodanh']],
  vodanh_1: [
    [N, 'Tôi có một thanh kiếm, một vết thương, và không có tên. Hai thứ đầu thì tôi quen rồi.'],
    [N, 'Lúc bỏ chạy tôi làm rơi thẻ tên trên gác phía đông, chỗ để mấy cây búa. Tôi không dám quay lại. Cậu giúp tôi nhé?'],
  ],
  vodanh_wait: [[N, 'Gác trên, bên phải chỗ để búa. Nếu trên đó ghi một cái tên xấu thì cứ nói dối tôi.']],
  vodanh_2: [
    [S, 'An. Tên cậu là An.'],
    [N, 'An... An. Nghe như tên một người từng có nhà.'],
    [N, 'Có người giao thư cũng từng gọi tên này. Tôi sẽ đi tìm cậu ta. Cầm lấy bẫy gai, tôi không cần đánh nhau nữa.'],
  ],
  vodanh_3: [[N, 'Tôi tập viết tên mình. Có hai chữ cái mà tôi viết sai ba lần.']],
  khien_1: [
    [K, 'Lính mới à? Đứng thẳng lên. Phía trước là tên giữ ấn. Hắn từng là học trò của ta.'],
    [K, 'Giờ thì chẳng còn gì bên trong bộ giáp ấy ngoài lũ ký sinh. Cho hắn nghỉ đi. Ta già rồi, tay không nâng nổi nữa.'],
    [K, 'Nhớ này: thằng cầm khiên nào cũng phải hạ khiên lúc vung tay. Chờ. Rồi đánh.'],
  ],
  khien_wait: [[K, 'Hắn ở ngay phòng bên. Chờ hắn vung tay rồi hãy đánh.']],
  khien_2: [
    [K, 'Xong rồi à. Hắn có... Thôi. Hắn được nghỉ là được.'],
    [K, 'Đây là khẩu phần của ta, để dành mười hai năm. Thép không hỏng đâu, bánh thì đừng ăn.'],
  ],
  khien_3: [[K, 'Khiên là để che cho người đứng sau. Ta quên mất điều đó một lần. Một lần là đủ.']],
  kho_army: [[L, 'Có người đứng xếp hàng... trong suốt luôn.'], [S, 'Họ đang chào.'], [L, 'Họ chờ lệnh giải tán đấy. Cậu nói đi.'], [S, 'Về nhà thôi.']],
  // ---------- Đại Tàn Tích ----------
  tantich_fall: [[L, 'Cột kia nghiêng rồi! Bên trên, bên trên!']],
  dongcon_1: [
    [G, 'Cậu có đem theo ban ngày không? Tớ chờ nó lâu lắm rồi.'],
    [S, 'Ban ngày?'],
    [G, 'Ông tớ là thợ giữ mặt trời đồng. Ông bảo chỉ cần ba tấm gương cùng sáng thì mặt trời sẽ dậy. Nhưng tớ chạy chậm quá, thắp được cái này thì cái kia tắt.'],
    [G, 'Cậu đánh vào cả ba tấm gương thật nhanh giúp tớ với!'],
  ],
  dongcon_wait: [[G, 'Ba tấm gương ngay bên phải mình đó. Phải thắp đủ trước khi cái đầu tiên tắt. Cậu lướt giỏi mà!']],
  sun_done: [[G, 'Dậy rồi! Mặt trời dậy rồi!'], [L, 'Ấm quá. Tớ có họ hàng to thế này cơ à?']],
  dongcon_2: [[G, 'Ông tớ mà thấy thì ông sẽ giả vờ bụi bay vào mắt.'], [G, 'Cho cậu này, tớ nhặt quanh đây. Tớ có cả một mặt trời rồi, không cần mấy cục lấp lánh nữa.']],
  dongcon_3: [[G, 'Nó còn nhỏ, nhưng nó đúng giờ hơn mặt trời thật.']],
  thach_meet: [[L, 'Tảng đá này có mặt.'], ['???', 'Lũ... trẻ... bây giờ... vội... quá.', 'thach'], [L, 'Tảng đá này biết nói!']],
  thach_1: [
    [A, 'Ta... là Thạch. Ta đi từ vùng Thổ... tới đây... mất... một trăm năm.'],
    [A, 'Phòng trước... có rắn. Chúng làm tổ... trên lưng bạn ta. Bạn ta... không nói được... vì buồn.'],
    [A, 'Dọn chúng đi... ta sẽ đợi. Ta... giỏi đợi.'],
  ],
  thach_wait: [[A, 'Rắn... vẫn còn. Ta nghe chúng bò... trên lưng bạn ta.']],
  thach_2: [
    [A, 'Bạn ta... vừa thở ra. Lần đầu... trong bốn mươi năm.'],
    [A, 'Đá từ vùng Thổ... cho cháu. Khi nào cháu tới đó... hãy đi chậm. Đất nhớ... từng bước chân.'],
  ],
  thach_3: [[A, 'Ta sẽ về nhà. Có lẽ... cháu sẽ tới... trước ta.']],
  // ---------- Lò Phản Ứng ----------
  vong_meet: [['???', 'Đừng bước thêm. Nó nghe được tiếng tim.', 'vong'], [L, 'Ai nói đấy? Tớ chỉ thấy khói thôi.']],
  vong_1: [
    [E, 'Ta là người thợ cả đã đặt lõi vào ngực nó. Giờ ta chỉ còn là tiếng vọng trong lò.'],
    [E, 'Nó không ác. Ta chỉ dạy nó một câu: không để ai lấy lõi đi. Ta quên dạy nó câu "xong rồi, con nghỉ đi".'],
    [E, 'Cháu phá hết tinh thể trên người nó thì nó sẽ gục, lõi lò mở ra. Kết thúc cho nó. Thay ta.'],
    [S, 'Tôi sẽ nói câu đó với nó.'],
  ],
  vong_wait: [[E, 'Tinh thể xanh trước, lõi lò sau. Và tránh hai nắm tay của nó, chính ta rèn chúng, ta biết chúng nặng thế nào.']],
  vong_2: [
    [E, 'Im lặng rồi. Lần đầu tiên cái lò này im lặng.'],
    [S, 'Tôi đã nói với nó. "Xong rồi, nghỉ đi."'],
    [E, '...Cảm ơn cháu. Vậy thì ta cũng nghỉ được rồi. Cầm hết thép quý của ta đi, thợ rèn đi xa không mang theo búa.'],
  ],
  vong_3: [[E, 'Nghe kìa. Không còn tiếng vọng nào nữa.']],
  thepcon_1: [
    [P, 'Bíp. Con ra từ... bụng của Bố To.'],
    [L, 'Nó bé xíu! Nó là một con goblin thép bé xíu!'],
    [P, 'Bố To ngủ rồi. Trước khi ngủ, Bố To hết giận. Con biết, con ở bên trong mà.'],
    [P, 'Con đi theo ánh sáng được không? Con ăn ít lắm. Một con ốc mỗi ngày.'],
    [S, 'Về vùng đất hoang đi. Ở đó có người trồng cây.'],
  ],
  thepcon_2: [[P, 'Bíp! Con nhớ đường rồi. Con đi ngay sau hai người.']],
  thepcon_3: [
    [P, 'Bíp! Cô Mien cho con tưới cây! Con tưới nhầm dầu, cô Mien hét, rồi cô cười.'],
    [P, 'Con nhặt cho người này. Đồ sáng. Bố To cũng thích đồ sáng.'],
  ],
  thepcon_4: [[P, 'Cây tên Lì. Con tên Thép Con. Bọn con là bạn.']],
  // ---------- phân cảnh sức mạnh, boss ----------
  power_wall: [[L, 'Cái ấn đang kéo cậu kìa! Hay là cậu đang kéo nó?'], [S, 'Tường... như đang giữ tay tôi lại.']],
  power_kim: [[S, 'Lạnh. Rồi không lạnh nữa.'], [L, 'Cánh hoa thứ hai! SON, tóc cậu có một sợi màu bạc này!']],
  boss_phase2: [['Goblin Thép', 'KHÔNG... AI... ĐƯỢC... LẤY.'], [L, 'Nó đang nóng lên đấy! Bám cho chắc!']],
  boss_phase3: [[L, 'Mắt nó đỏ rực rồi! Nó sắp nện cả hai lần, cẩn thận!']],
  boss_end: [['Goblin Thép', 'LÕI... Ở...'], [S, 'Xong rồi. Nghỉ đi.']],
};

export const npc = (id, name, voice, talks) => ({ id, name, voice, talks });
export const npcs = [
  npc('oru', O, 0.72, [
    { need: 'kim_restored', unless: 'oru_end', dialog: 'oru_5', set: 'oru_end' },
    { need: 'stele_1|stele_2|stele_3', unless: 'memory_told', dialog: 'oru_memory', set: 'memory_told', gift: 'flask 1' },
    { need: 'oru_end', dialog: 'oru_6' }, { need: 'kiem_talk', dialog: 'oru_4' }, { need: 'gate_city', dialog: 'oru_3' }, { need: 'oru_met', dialog: 'oru_2' }, { dialog: 'oru_1', set: 'oru_met' }]),
  npc('kiem', KI, 0.95, [
    { unless: 'kiem_free', dialog: 'kiem_cage' }, { unless: 'kiem_talk', dialog: 'kiem_1', set: 'kiem_talk' },
    { need: 'hammer', unless: 'sq01_done', dialog: 'kiem_hammer', set: 'sq01_done', gift: 'kim_ore 6' },
    { need: 'sq01_done', unless: 'kiem_ask', dialog: 'kiem_ask', set: 'kiem_ask' },
    { need: 'kiem_ask', unless: 'kiem_steel', cost: 'thep_co 2', dialog: 'kiem_steel', set: 'kiem_steel', gift: 'kim_ore 5,cuong 1' },
    { need: 'boss_goblin', dialog: 'kiem_5' }, { need: 'ab_kim', dialog: 'kiem_4' }, { need: 'ab_wall', dialog: 'kiem_3' }, { dialog: 'kiem_2' }]),
  npc('lep', L, 1.65, []),
  npc('vui', V, 0.62, [
    { unless: 'vui_ask', dialog: 'vui_1', set: 'vui_ask' }, { unless: 'vui_done', cost: 'co_tro 1', dialog: 'vui_2', set: 'vui_done', gift: 'cao 1' }, { unless: 'vui_done', dialog: 'vui_wait' }, { dialog: 'vui_3' }]),
  npc('mien', M, 1.22, [
    { unless: 'mien_ask1', dialog: 'mien_1', set: 'mien_ask1' }, { unless: 'mien_ask2', cost: 'co_tro 3', dialog: 'mien_2', set: 'mien_ask2', gift: 'cao 2' }, { unless: 'mien_ask2', dialog: 'mien_wait1' },
    { unless: 'mien_done', cost: 'hoa_gi 2,dia_y_bac 1', dialog: 'mien_3', set: 'mien_done', gift: 'da 2' }, { need: 'kim_restored', unless: 'mien_west', dialog: 'mien_5', set: 'mien_west' }, { unless: 'mien_done', dialog: 'mien_wait2' }, { dialog: 'mien_4' }]),
  npc('badong', D, 0.86, [
    { unless: 'dong_ask', dialog: 'dong_1', set: 'dong_ask' }, { need: 'pearl', unless: 'dong_done', dialog: 'dong_2', set: 'dong_done', gift: 'flask 1' }, { unless: 'dong_done', dialog: 'dong_wait' }, { dialog: 'dong_3' }]),
  npc('rii', R, 1.4, [
    { unless: 'ri_ask1', dialog: 'ri_1', set: 'ri_ask1' }, { need: 'wheel', unless: 'ri_ask2', dialog: 'ri_2', set: 'ri_ask2', gift: 'kim_ore 4' }, { unless: 'ri_ask2', dialog: 'ri_wait1' },
    { unless: 'ri_done', cost: 'dong_thau 2', dialog: 'ri_3', set: 'ri_done', gift: 'cuong 2' }, { unless: 'ri_done', dialog: 'ri_wait2' }, { need: 'vodanh_done', dialog: 'ri_5' }, { dialog: 'ri_4' }]),
  npc('tictac', T, 1.12, [
    { unless: 'tictac_ask', dialog: 'tictac_1', set: 'tictac_ask' }, { need: 'bells', unless: 'tictac_done', dialog: 'tictac_2', set: 'tictac_done', gift: 'kim_ore 5' }, { unless: 'tictac_done', dialog: 'tictac_wait' }, { dialog: 'tictac_3' }]),
  npc('muc', C, 1.05, [
    { unless: 'muc_ask1', dialog: 'muc_1', set: 'muc_ask1' }, { need: 'page_1|page_2|page_3', unless: 'muc_ask2', dialog: 'muc_2', set: 'muc_ask2', gift: 'suong 2' }, { unless: 'muc_ask2', dialog: 'muc_wait' },
    { need: 'stele_3', unless: 'muc_done', dialog: 'muc_3', set: 'muc_done', gift: 'dia_y_bac 2,kim_ore 4' }, { unless: 'muc_done', dialog: 'muc_wait2' }, { dialog: 'muc_4' }]),
  npc('hac', H, 1.5, [{ unless: 'hac_done', dialog: 'hac_1', set: 'hac_ask', quiz: 'hac' }, { dialog: 'hac_2' }]),
  npc('khien', K, 0.6, [
    { unless: 'khien_ask|elite_down', dialog: 'khien_1', set: 'khien_ask' }, { need: 'elite_down', unless: 'khien_done', dialog: 'khien_2', set: 'khien_done', gift: 'thep_co 2' }, { unless: 'khien_done', dialog: 'khien_wait' }, { dialog: 'khien_3' }]),
  npc('vodanh', N, 0.9, [
    { unless: 'vodanh_ask', dialog: 'vodanh_1', set: 'vodanh_ask' }, { need: 'tag', unless: 'vodanh_done', dialog: 'vodanh_2', set: 'vodanh_done', gift: 'gai 2' }, { unless: 'vodanh_done', dialog: 'vodanh_wait' }, { dialog: 'vodanh_3' }]),
  npc('dongcon', G, 1.55, [
    { unless: 'dongcon_ask', dialog: 'dongcon_1', set: 'dongcon_ask' }, { need: 'sun', unless: 'dongcon_done', dialog: 'dongcon_2', set: 'dongcon_done', gift: 'kim_ore 6' }, { unless: 'dongcon_done', dialog: 'dongcon_wait' }, { dialog: 'dongcon_3' }]),
  npc('thach', A, 0.5, [
    { unless: 'thach_ask|zone_DaiTanTich_zone_ran', dialog: 'thach_1', set: 'thach_ask' }, { need: 'zone_DaiTanTich_zone_ran', unless: 'thach_done', dialog: 'thach_2', set: 'thach_done', gift: 'da_den 3,da 1' }, { unless: 'thach_done', dialog: 'thach_wait' }, { dialog: 'thach_3' }]),
  npc('vong', E, 0.55, [
    { unless: 'vong_ask|boss_goblin', dialog: 'vong_1', set: 'vong_ask' }, { need: 'boss_goblin', unless: 'vong_done', dialog: 'vong_2', set: 'vong_done', gift: 'thep_co 2,kim_ore 6' }, { unless: 'vong_done', dialog: 'vong_wait' }, { dialog: 'vong_3' }]),
  npc('thepcon', P, 1.85, [
    { unless: 'thepcon_ask', dialog: 'thepcon_1', set: 'thepcon_ask' }, { unless: 'kim_restored', dialog: 'thepcon_2' }, { unless: 'thepcon_done', dialog: 'thepcon_3', set: 'thepcon_done', gift: 'kim_ore 5' }, { dialog: 'thepcon_4' }]),
];

export const st = (text, done, hint) => ({ text, done, hint });
export const quests = [
  { id: 'MQ-01', title: 'Đóa Hoa Trong Tro Tàn', start: '', steps: [
    st('Tìm đường lên mặt đất', 'visit_DatHoang', 'Ánh sáng ở trên cao, phía bên phải. Cứ đi về phía nào ấm dần lên ấy.'),
    st('Nói chuyện với người canh đài hoa', 'oru_met', 'Có một ông cụ ngồi cạnh bông hoa đá lớn, đi về bên phải là gặp.'),
    st('Nung chảy cổng thép phía đông', 'gate_city', 'Cổng thép ở cuối vùng đất này, phía đông. Cứ đánh vào nó, lửa của cậu nung chảy được.')] },
  { id: 'MQ-02', title: 'Bạc Lạnh Tầng Mây', start: 'gate_city', steps: [
    st('Băng qua ngoại ô, tìm xưởng giả kim', 'visit_XuongGiaKim', 'Phố trên bị chặn rồi. Xuống cống, đi về phía đông, rồi leo lên lại là tới xưởng.'),
    st('Tìm người thợ rèn trong xưởng', 'kiem_free', 'Tớ nghe tiếng ai gõ song sắt ở tầng đáy xưởng, phía tây sân đúc.'),
    st('Nói chuyện với Kiem', 'kiem_talk', 'Anh thợ rèn ra khỏi lồng rồi kìa, lại hỏi chuyện đi.'),
    st('Lấy ấn Bám Tường ở Thư Viện', 'ab_wall', 'Cửa Thư Viện ở phía tây xưởng, bị chốt thép. Ấn nằm ở góc tây phòng đọc lớn.'),
    st('Lấy nguyên tố Kim ở Kho Vũ Khí', 'ab_kim', 'Từ phòng ấn, bám tường leo lên gác mái Thư Viện, bên kia là Kho Vũ Khí. Hạ tên giữ ấn thì lấy được Kim.'),
    st('Cắt xích, xuống Đại Tàn Tích', 'visit_DaiTanTich', 'Đổi sang vũ khí mang Kim rồi đánh vào cổng xích ở phía đông kho, sau đó xuống tận đáy.'),
    st('Hạ Goblin Thép Khổng Lồ', 'boss_goblin', 'Nó ở lò phản ứng, cuối Đại Tàn Tích. Phá hết tinh thể xanh thì nó gục, lúc đó đánh vào lõi trên ngực.'),
    st('Lấy lại Lõi Kim', 'core_kim', 'Lõi Kim ở ngay sau lưng nó, phía bên phải.'),
    st('Trở về vùng đất hoang, gặp Oru', 'oru_end', 'Mình về thôi! Ông Oru đang chờ ở bông hoa đá.')] },
  { id: 'SQ-01', title: 'Búa Của Kiem', giver: 'Kiem', start: 'kiem_talk', steps: [
    st('Tìm cây búa trong Kho Vũ Khí (gác trên)', 'hammer', 'Búa của Kiem ở gác trên Kho Vũ Khí, leo tường mới tới.'), st('Mang búa về cho Kiem', 'sq01_done', 'Có búa rồi, về lò rèn trong xưởng thôi. Dịch chuyển bằng đài hoa cho nhanh.')] },
  { id: 'SQ-02', title: 'Mảnh Hồi Ức', giver: 'Lão Oru', start: 'stele_1|stele_2|stele_3', steps: [
    st('Đọc bia ở Ngoại Ô', 'stele_1', 'Có tấm bia ở tầng trên Ngoại Ô, gần lối vào.'), st('Đọc bia ở Xưởng Giả Kim', 'stele_2', 'Tấm bia thứ hai ở tầng trên Xưởng Giả Kim.'), st('Đọc bia ở Kho Vũ Khí', 'stele_3', 'Tấm thứ ba ở ngay sau phòng của tên giữ ấn, trong Kho Vũ Khí.'),
    st('Kể lại cho Oru', 'memory_told', 'Đủ ba tấm rồi. Ông Oru chắc muốn nghe lắm.')] },
  { id: 'SQ-03', title: 'Một Nhánh Cỏ', giver: 'Ông Vùi', start: 'vui_ask', steps: [st('Hái một nhánh Cỏ Tro cho ông Vùi', 'vui_done', 'Cỏ Tro là bụi xám sát vách, đi ngang là hái được. Rồi quay lại chỗ ông Vùi.')] },
  { id: 'SQ-04', title: 'Cãi Nhau Với Đất', giver: 'Mien', start: 'mien_ask1', steps: [
    st('Mang cho Mien ba nhánh Cỏ Tro', 'mien_ask2', 'Cỏ Tro mọc ở Lòng Than và Đất Hoang. Đủ ba nhánh thì về chỗ Mien, gần cái cây khô.'),
    st('Mang cho Mien hai Hoa Gỉ và một Địa Y Bạc', 'mien_done', 'Hoa Gỉ có ở Ngoại Ô và Xưởng. Địa Y Bạc thì ở Thư Viện, Kho Vũ Khí, Đại Tàn Tích.')] },
  { id: 'SQ-05', title: 'Gầu Nước Cuối Cùng', giver: 'Bà Đong', start: 'dong_ask', steps: [st('Tìm giọt nước sạch trong đường cống', 'pearl', 'Đi về phía đông theo đường cống, viên ngọc xanh nằm trước chỗ hơi độc.'), st('Mang về cho bà Đong', 'dong_done', 'Bà Đong đang chờ cạnh đài hoa ở cửa cống.')] },
  { id: 'SQ-06', title: 'Thư Chậm Nhưng Tới', giver: 'Rỉ', start: 'ri_ask1', steps: [
    st('Tìm bánh xe của Rỉ ở tầng trên', 'wheel', 'Leo lên tầng ngay trên chỗ Rỉ, nhìn về bên phải.'), st('Trả bánh xe cho Rỉ', 'ri_ask2', 'Rỉ ở đoạn cuối đường cống, dưới mình một tầng.'),
    st('Mang cho Rỉ hai mảnh Đồng Thau', 'ri_done', 'Đồng Thau là mấy khối vàng ở Ngoại Ô và Xưởng Giả Kim, đánh vào là ra.')] },
  { id: 'SQ-07', title: 'Tan Ca', giver: 'Tích Tắc', start: 'tictac_ask', steps: [st('Đánh ba quả chuông theo đúng một ngày', 'bells', 'Đỏ là bình minh, vàng là giữa trưa, xanh là đêm. Đánh theo thứ tự đó.'), st('Báo cho Tích Tắc', 'tictac_done', 'Tích Tắc ở ngay lối vào sảnh lò rèn, phía đông.')] },
  { id: 'SQ-08', title: 'Sổ Mượn Sách', giver: 'Cô Mực', start: 'muc_ask1', steps: [
    st('Tìm trang sách ở hành lang dưới', 'page_1', 'Hành lang dưới là đoạn gần cửa vào Thư Viện, trang giấy phát sáng nhẹ.'), st('Tìm trang sách trên giá gỗ', 'page_2', 'Lên một tầng từ hành lang dưới, đi hết giá gỗ bên phải.'), st('Tìm trang sách ở góc tây phòng đọc', 'page_3', 'Đi hết phòng đọc lớn về phía tây, quá chỗ đặt ấn.'),
    st('Trả ba trang cho cô Mực', 'muc_ask2', 'Đủ ba trang rồi. Cô Mực ở cạnh đài hoa phòng đọc.'), st('Đọc bia ở Kho Vũ Khí rồi kể cho cô Mực', 'muc_done', 'Bia ở sau phòng của tên giữ ấn. Đọc xong thì dịch chuyển về phòng đọc cho nhanh.')] },
  { id: 'SQ-09', title: 'Thép Biết Hát', giver: 'Kiem', start: 'kiem_ask', steps: [st('Mang cho Kiem hai thanh Thép Cổ', 'kiem_steel', 'Thép Cổ ở Kho Vũ Khí và Đại Tàn Tích. Đánh vào khối thép là lấy được.')] },
  { id: 'SQ-10', title: 'Câu Đố Của Hạc Giấy', giver: 'Hạc Giấy', start: 'hac_ask', steps: [st('Trả lời câu đố của Hạc Giấy', 'hac_done', 'Ở thư viện này, thứ gì cháy rồi mà vẫn còn trong đầu người ta nhỉ?')] },
  { id: 'SQ-11', title: 'Người Không Tên', giver: 'Vô Danh', start: 'vodanh_ask', steps: [st('Tìm thẻ tên trên gác Kho Vũ Khí', 'tag', 'Gác phía đông, bên phải chỗ để búa. Coi chừng nấm.'), st('Trả thẻ tên cho Vô Danh', 'vodanh_done', 'Người mặc giáp ở gần cửa trên của kho, quay lại đó thôi.')] },
  { id: 'SQ-12', title: 'Học Trò Của Khiên Già', giver: 'Khiên Già', start: 'khien_ask', steps: [st('Hạ kẻ giữ ấn', 'elite_down', 'Hắn ở phòng ngay bên phải Khiên Già. Chờ hắn vung tay rồi hãy đánh.'), st('Báo cho Khiên Già', 'khien_done', 'Quay lại chỗ ông cụ cầm khiên, bên trái phòng.')] },
  { id: 'SQ-13', title: 'Đánh Thức Mặt Trời', giver: 'Đồng', start: 'dongcon_ask', steps: [st('Thắp cả ba tấm gương đồng cùng lúc', 'sun', 'Đánh tấm đầu rồi lướt ngay sang hai tấm sau, chậm là tấm đầu tắt mất.'), st('Nói chuyện với Đồng', 'dongcon_done', 'Mặt trời dậy rồi, về hỏi Đồng xem cậu ấy vui không.')] },
  { id: 'SQ-14', title: 'Lưng Của Bạn Thạch', giver: 'Thạch', start: 'thach_ask', steps: [st('Dọn tổ rắn trong phòng trước', 'zone_DaiTanTich_zone_ran', 'Tổ rắn ở phòng lớn bên phải. Uống đầy bình rồi hãy vào.'), st('Quay lại chỗ Thạch', 'thach_done', 'Thạch vẫn đứng đó. Ông ấy bảo giỏi đợi mà.')] },
  { id: 'SQ-15', title: 'Câu Còn Thiếu', giver: 'Tiếng Vọng', start: 'vong_ask', steps: [st('Cho người khổng lồ được nghỉ', 'boss_goblin', 'Phá tinh thể xanh, né nắm đấm, rồi đánh lõi lò.'), st('Nói chuyện với Tiếng Vọng', 'vong_done', 'Tiếng Vọng đang ở phía sau, cạnh Lõi Kim.')] },
  { id: 'SQ-16', title: 'Đứa Con Của Lò', giver: 'Thép Con', start: 'thepcon_ask', steps: [st('Gặp lại Thép Con ở vùng đất hoang', 'thepcon_done', 'Thép Con đi theo mình về vùng đất hoang rồi. Tìm nó gần đài hoa.')] },
];

export const quizzes = [{ id: 'hac', title: 'Câu đố của Hạc Giấy', question: 'Ta nằm trong thư viện mà không nằm trên giá. Đốt giấy đi ta vẫn còn, miễn là có một người nhớ. Ta là gì?', options: ['Tro', 'Công thức', 'Mực', 'Im lặng'], right: 1, ok: 'hac_ok', bad: 'hac_bad', set: 'hac_done', gift: 'suong 1,nhua 2' }];

export const tip = (id, text, o = {}) => ({ id, text, need: '', unless: '', area: '', when: '', wait: 4, repeat: false, ...o });
export const tips = [
  tip('low1', 'SON, cậu chảy máu nhiều quá! Bấm {R} uống bình hoa đi!', { when: 'low', repeat: true }),
  tip('died1', 'Cậu dậy rồi! Tớ đếm tới một nghìn lẻ ba đấy. Lần này mình đi chậm hơn nhé.', { when: 'died' }),
  tip('died2', 'Lại đau à? Nhìn vệt đỏ dưới đất ấy, chỗ nào đỏ là sắp bị đánh. Lướt bằng {SHIFT} là né được.', { when: 'died' }),
  tip('died3', 'Không sao đâu. Hoa ngày nào cũng rụng rồi nở, cậu cũng vậy.', { when: 'died', repeat: true }),
  tip('boss_died', 'Thằng khổng lồ mạnh thật. Phá tinh thể thấp trước, rồi nhảy lên nắm đấm của nó mà với tới chỗ cao.', { when: 'died', area: 'LoPhanUng', unless: 'boss_goblin' }),
  tip('than1', 'Tớ chưa lên mặt đất bao giờ. Cậu có hồi hộp không? Tớ hồi hộp thay cho cậu rồi đấy.', { area: 'LongThan', wait: 25 }),
  tip('hoang1', 'Rộng quá... Bên phải có bông hoa đá to lắm, lại đó xem đi.', { area: 'DatHoang', unless: 'oru_met', wait: 6 }),
  tip('hoang2', 'Có dấu ! trên đầu ai là người đó đang có chuyện muốn nói. Dấu ? là cậu có đủ thứ họ nhờ rồi.', { area: 'DatHoang', need: 'oru_met', wait: 8 }),
  tip('hoang3', 'Màu xanh kìa! Xanh thật luôn! Tớ khóc được không? Khóc thì tớ có tắt không?', { area: 'DatHoang', need: 'kim_restored', wait: 5 }),
  tip('ngoaio1', 'Nước xanh lè kia độc lắm, đừng đặt chân xuống. Nước mà sủi bọt là nước không thích mình.', { area: 'NgoaiO', wait: 9 }),
  tip('xuong1', 'Máy vẫn chạy mà không có ai. Đứng ngoài đếm nhịp một lượt rồi hãy qua, tớ đếm cùng cậu.', { area: 'XuongGiaKim', wait: 14 }),
  tip('thuvien1', 'Ở đây phải nói nhỏ. Tớ đang nói nhỏ này. Cậu nghe được không?', { area: 'ThuVien', wait: 7 }),
  tip('kho1', 'Nhiều gươm quá. Có thanh nào còn nhớ mình từng là cái cày không nhỉ?', { area: 'KhoVuKhi', wait: 8 }),
  tip('kim1', 'Cậu có hai nguyên tố rồi. Quái giáp thép thì dùng Hỏa, xích thì dùng Kim, đổi bằng {Q}.', { need: 'ab_kim', wait: 3, unless: 'boss_goblin' }),
  tip('tantich1', 'Chỗ này từng có cả nghìn người. Tớ đếm được đúng một mình cậu. Với tớ nữa là hai.', { area: 'DaiTanTich', wait: 8 }),
  tip('lo1', 'Tim cậu đập to quá. Nếu sợ thì cứ sợ, tớ sợ cùng cho đỡ lẻ.', { area: 'LoPhanUng', unless: 'boss_goblin', wait: 2 }),
  tip('lo2', 'Nó ngủ rồi. Cậu cũng ngồi nghỉ một chút đi, tớ canh cho.', { area: 'LoPhanUng', need: 'boss_goblin', wait: 6 }),
  tip('idle1', 'Cậu mỏi chân à? Đứng nghỉ cũng được, tớ sưởi cho.', { when: 'idle', wait: 22 }),
  tip('idle2', 'Không biết đi đâu hả? Bấm {T}, tớ chỉ cho.', { when: 'idle', wait: 40, repeat: true }),
  tip('long1', 'Cậu có khát không? Tớ thì không khát bao giờ, nhưng tớ thấy nên hỏi.', { when: 'long', wait: 480 }),
  tip('long2', 'Này, SON. Cảm ơn vì hôm đó cậu nhìn thấy tớ.', { when: 'long', wait: 900 }),
  tip('long3', 'Mắt cậu có mỏi không? Gần đây có đài hoa thì ghé ngồi một lát nhé.', { when: 'long', wait: 1500, repeat: true }),
];

export const b = (act, o = {}) => ({ act, ...o });
export const look = (who, x, y, t, k = 0) => b('look', { who, x, y, t, k }), say = (key) => b('say', { key }), wait = (t) => b('wait', { t }), back = (t = 0.8) => b('back', { t }), swarm = (key, x, y, k, text, t) => b('swarm', { key, x, y, k, text, t }),
  fx = (key, who, x, y) => b('fx', { key, who, x, y }), shake = (k) => b('shake', { k }), sound = (key) => b('sound', { key }), qte = (key, text) => b('qte', { key, text }), flag = (key) => b('flag', { key }), boss = (key) => b('boss', { key }), title = (text) => b('title', { text }), dash = (k) => b('dash', { k }), strike = b('strike'), jump = b('jump'), face = b('face');
export const wonder = (shape, x, y, size, color, dialog, o = {}) => [face, look('', x, y - size * 0.35, 1.8, o.zoom ?? 0.25), swarm(shape, x, y, size, color, 3.2), say(dialog), wait(1.2), b('disperse', { t: 1.2 }), back()];
export const meet = (id, dialog, shape, color) => [face, look(id, 0, 3, 1.3, -0.15), swarm(shape, 0, 4, 4, color, 1.6), b('reveal', { who: id }), flag(id + '_here'), b('disperse', { t: 0.7 }), say(dialog), back(0.5)];
export const scenes = {
  lep: [face, look('lep', -1, 1.5, 1.4, -0.3), sound('lep_chirp'), wait(0.5), say('lep_1'), fx('react_condense', 'lep', 0, 1.5), flag('lep_met'), back(0.6)],
  wonder_than: wonder('flower', 6, 13, 8, '#ff9a4c', 'than_flower'),
  wonder_hoang: wonder('whale', 8, 21, 15, '#9fd4ff', 'hoang_whale', { zoom: 0.4 }),
  wonder_ngoaio: wonder('fish', 4, 9, 9, '#6df0d0', 'ngoaio_fish'),
  wonder_xuong: wonder('gear', 4, 11, 7, '#ffc860', 'xuong_gear'),
  wonder_thuvien: wonder('book', 0, 10, 7, '#c4b4ff', 'book_light', { zoom: 0.1 }),
  wonder_kho: wonder('army', 0, 11, 10, '#a8c8ff', 'kho_army', { zoom: 0.1 }),
  danger_ngoaio: [sound('boss_step'), shake(0.5), look('son', 0, 9, 0.8, 0.1), shake(0.7), say('ngoaio_fall'), back(0.4), sound('boss_step'), shake(0.9), qte('SHIFT', 'Trần cống sập! Lướt!'), dash(1), fx('boss_slam', '', 0, 0), sound('boss_slam'), shake(1.2), wait(0.7), say('ngoaio_after')],
  danger_tantich: [sound('boss_step'), shake(0.5), look('son', 4, 10, 0.9, 0.1), say('tantich_fall'), back(0.4), qte('SHIFT', 'Cột đá đổ! Lướt!'), dash(1), fx('boss_slam', '', 0, 0), sound('boss_slam'), shake(1), wait(0.35), qte('SPACE', 'Đá lăn tới! Nhảy!'), jump, shake(0.6), sound('crate_break'), wait(0.7)],
  meet_hac: meet('hac', 'hac_meet', 'crane', '#fff0d8'), meet_vodanh: meet('vodanh', 'vodanh_meet', 'army', '#90a8d0'), meet_thach: meet('thach', 'thach_meet', 'gear', '#e0b070'), meet_vong: meet('vong', 'vong_meet', 'sun', '#ffa060'),
  bells_done: [look('', -8, 6, 1.2, 0.1), swarm('gear', -8, 10, 7, '#ffd070', 2.6), say('bells_done'), b('disperse', { t: 1 }), back()],
  sun_done: [look('', -8, 9, 1.4, 0.25), swarm('sun', -8, 14, 9, '#ffc850', 3), shake(0.3), say('sun_done'), wait(0.8), b('disperse', { t: 1 }), back()],
  power_ab_wall: [face, look('', 0, 4, 1.2, -0.25), swarm('gear', 0, 5, 5, '#a0b8ff', 2), say('power_wall'), shake(0.4), fx('react_condense', 'son', 0, 0), b('disperse', { t: 0.6 }), back(0.5)],
  power_ab_kim: [face, look('', 0, 4, 1.2, -0.25), swarm('flower', 0, 6, 6, '#d8ecff', 2.8), say('power_kim'), shake(0.6), fx('kim_ult', 'son', 0, 0), b('disperse', { t: 0.6 }), back(0.5)],
  boss_wake: [look('', 0, 20, 1.6, 0.1), wait(1.9), title('Goblin Thép Khổng Lồ|Kẻ chỉ biết một mệnh lệnh'), wait(1.8), say('boss_intro'), back(0.5), boss('raise'), wait(0.7), qte('SHIFT', 'Nắm đấm giáng xuống! Lướt!'), dash(1), boss('drop'), wait(0.7), boss('rest')],
  boss_phase2: [look('head', 0, -4, 1.1, 0), boss('roar'), say('boss_phase2'), back(0.4), qte('MASH', 'Hơi lò thổi tới! Bấm dồn để trụ vững'), shake(0.6), wait(0.3)],
  boss_phase3: [look('head', 0, -4, 1.1, 0), boss('roar'), say('boss_phase3'), back(0.4), boss('raise'), wait(0.6), qte('SHIFT', 'Lướt!'), dash(0), boss('drop'), wait(0.25), qte('SPACE', 'Sóng chấn động! Nhảy!'), jump, wait(0.6), boss('rest')],
  boss_finish: [look('core', 0, 0, 1, -0.1), qte('J', 'Lõi lò đang hở! Đánh!'), strike, fx('hoa_impact', 'core', 0, 0), shake(0.6), wait(0.35), qte('J', 'Thêm nữa!'), strike, fx('hoa_impact', 'core', 0, 1), shake(0.8), wait(0.35), qte('MASH', 'Dồn hết Tàn Hỏa vào lõi!'), fx('solar_burst', 'core', 0, 0), shake(1.4), wait(0.4), say('boss_end')],
};
