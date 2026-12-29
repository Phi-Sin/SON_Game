// Cốt truyện chương 2, vùng Mộc: "Khu Rừng Quên Mùa". Cùng dạng với story.mjs.
// Mẹ của Mien từng gieo cả khu rừng này, rồi gửi Lõi Mộc cho con vượn canh vườn giữ hộ. Nó giữ chặt tới mức rừng không thở được nữa.
import { b, look, say, wait, back, swarm, fx, shake, sound, qte, flag, boss, title, dash, strike, jump, face, wonder, meet, npc, st, tip } from './story.mjs';
const M = 'Mien', L = 'Lép', S = 'SON', R = 'Cụ Rêu', U = 'Đom Đóm Út', H = 'Bé Hạt', T = 'Sáo Tre', B = 'Bà Lá', V = 'Cự Viên';

export const texts = {
  sign_dongco: 'ĐỒNG CỎ LỚN. Xin đi nhẹ, cỏ đang ngủ. (Bên dưới có nét chữ khác: Cỏ ngủ mười hai năm rồi.)',
  sign_biarung: 'BÌA RỪNG. Ai vào rừng xin gọi tên mình thật to, để rừng nhớ mà trả lại.',
  sign_runggia: 'RỪNG GIÀ. Cây ở đây lớn tuổi hơn mọi cái tên. Xin đừng khắc chữ lên thân cây.',
  sign_reco: 'RỄ CỔ THỤ. Đi xuống tức là đi về nhà. Mang theo một hạt giống.',
  stele4: 'Mảnh Hồi Ức IV: "Bầy heo từng cày ruộng cho cả làng mà không cần ai dắt. Khi mùa thôi đến, chúng vẫn cày. Không ai bảo chúng dừng, và chúng không biết phải làm gì khác."',
  stele5: 'Mảnh Hồi Ức V: "Mỗi đứa trẻ trong rừng được gieo một cây cùng tuổi. Cây của con gái tôi mọc nghiêng. Tôi không uốn nó thẳng, tôi chỉ dời cái ghế sang phía có bóng mát."',
  stele6: 'Mảnh Hồi Ức VI: "Bacterian không ăn được mùa xuân, nên chúng ăn trí nhớ về mùa xuân. Cây vẫn sống. Cây chỉ không biết lúc nào thì nên nở."',
  stele7: 'Mảnh Hồi Ức VII: "Tôi giao Lõi cho người bạn già canh vườn. Tôi dặn: đừng buông tay. Tôi quên dặn khi nào thì được buông."',
  'hint.vine': 'Lại gần nụ hoa treo trên cao, giữ {L} để quấn dây. {A}{D} lấy đà, thả {L} để bay ra',
  'hint.bloom': 'Đang ở trên không, bấm {SPACE} lần nữa để nhảy tiếp',
  'hint.seed': 'Bấm {E} ở ụ đất để gieo hạt. Dây leo mọc tới đâu thì có lá đứng được tới đó',
  'ability.VineGrapple': 'Dây Leo|Giữ {L} gần nụ hoa treo để quấn dây và đu. {A}{D} lấy đà, {W}{S} thu và nhả dây, thả {L} để bay ra.',
  'ability.BloomJump': 'Nhảy Nở Hoa|Đang ở trên không, bấm {SPACE} thêm tối đa hai lần. Mỗi lần một bông hoa nở dưới chân và đẩy SON lên.',
  'ability.Moc': 'Nguyên tố Mộc|Mộc phá đá, khắc quái hệ Thổ. Có thể gieo hạt vào ụ đất để dây leo mọc lên. Vào đền phép, mở Chế tạo rồi bấm {E} để khảm Mộc cho vũ khí.',
  'item.core_moc': 'Lõi Mộc|Một nhịp tim màu xanh. Cả khu rừng đang chờ nghe lại nó.',
  'item.ut_lantern': 'Đèn Của Chị Cả|Chiếc đèn lồng bé bằng móng tay, vẫn còn sáng. Đom Đóm Út đang tìm nó ở bìa rừng.',
  'exit.kim_restored': 'Gió phía tây đặc bụi, chưa đi được. Hãy đưa Lõi Kim về trước đã.',
  'exit.ab_moc': 'Đất ở đây cằn quá. Phải hiểu được cây thì hạt mới chịu mọc.',
  'shrine.dongco': 'Đồng Cỏ Lớn', 'shrine.bangtay': 'Đồng Cỏ, bìa tây', 'shrine.biarung': 'Bìa Rừng', 'shrine.runggia': 'Rừng Già', 'shrine.tancay': 'Tán cây khổng lồ', 'shrine.reco': 'Miệng hốc rễ', 'shrine.buongan': 'Buồng ấn Mộc', 'shrine.truocvien': 'Trước Lòng Cây',
};

export const dialogs = {
  mien_moc1: [
    [M, 'Cậu tới rồi. Tôi đứng đây nãy giờ mà chưa dám bước thêm bước nào.'], [S, 'Đây là vườn của mẹ cậu?'],
    [M, 'Từ chỗ tôi đứng tới chỗ mắt cậu không nhìn thấy nữa. Mẹ tôi gieo hết, bằng hai bàn tay và một cái thìa.'],
    [L, 'Một cái thìa thôi á?'], [M, 'Cái thứ hai bị gãy.'],
    [M, 'Rừng này ngày xưa có bốn mùa. Giờ nó chỉ có một mùa duy nhất, mà mùa đó không có tên. Đi với tôi nhé. Tôi không muốn vào nhà một mình.'],
  ],
  mien_moc2: [[M, 'Cứ đi về phía tây. Tôi sẽ đi vòng lối cũ của mẹ, chỗ đó chỉ có tôi chui lọt. Gặp cậu ở trong rừng già.']],
  mien_moc3: [
    [M, 'Cái ghế vẫn còn ở đây. Mẹ tôi hay ngồi vá áo ở chỗ này.'], [S, 'Cái cây bên cạnh mọc nghiêng.'],
    [M, 'Cây của tôi đấy. Bằng tuổi tôi.'], [M, 'Tôi cứ nghĩ nó chết rồi. Nó không chết. Nó chỉ đứng yên chờ ai đó bảo là được lớn tiếp.'],
    [L, 'Cậu bảo nó đi!'], [M, 'Tôi bảo rồi. Nó nặng tai giống tôi.'], [M, 'Cầm lấy này. Thuốc của tôi, lần này không đắng.'],
  ],
  mien_moc4: [[M, 'Đi lên theo thân cây lớn nhất. Trong ruột nó rỗng, đi xuống nữa là tới rễ. Ngày bé tôi bị cấm leo cây đó, nên tôi biết rõ lắm.']],
  mien_moc5: [
    [M, 'Tôi nghe tiếng gầm từ tận trên kia. Rồi nó im. Rồi... cây của tôi rụng một cái lá.'], [L, 'Rụng lá là buồn à?'],
    [M, 'Không. Rụng lá là mùa thu. Nó nhớ ra mùa thu rồi, Lép ơi.'],
    [B, 'Con đứng thẳng lưng lên xem nào.'], [M, '...Mẹ?'], [B, 'Tóc tai thế kia. Con có ăn uống đàng hoàng không đấy?'],
    [M, 'Con có. Con ăn cỏ. Ý con là, cỏ thuốc.'], [B, 'Mẹ không ở lại lâu được. Mẹ chỉ là chỗ rừng còn nhớ mẹ thôi. Rừng khỏe rồi thì nó sẽ nhớ sang chuyện khác.'],
    [M, 'Vậy con sẽ nhớ thay.'],
  ],
  mien_moc6: [[M, 'Tôi ổn. Mắt tôi chỉ đang tưới cây thôi. Cậu mang Lõi về đi, tôi theo ngay.']],
  mien_moc_end: [
    [M, 'Cậu nhìn kìa. Bên trái đang là mùa xuân, bên phải đang là mùa thu. Chúng nó cãi nhau xem ai tới trước.'], [L, 'Mình có phải phân xử không?'],
    [M, 'Không. Cứ để chúng nó cãi. Ồn ào thế này mới là vườn.'], [M, 'Tôi sẽ ở lại đây. Lì cũng ở lại. Oru thì... tôi sẽ viết thư cho Oru, nhờ cái bác rô bốt bé tí ấy mang về.'],
    [S, 'Rỉ. Đi chậm nhưng tới nơi.'], [M, 'Cảm ơn cậu đã đi cùng tôi về nhà, SON.'],
  ],
  mien_moc7: [[M, 'Tôi trồng thêm một cây mới. Nó mọc nghiêng ngay từ đầu. Tôi đã dời cái ghế rồi.']],
  sao_1: [
    [T, 'Khoan, đừng nói gì. ...Hết rồi. Nốt cuối của tôi vừa bay mất.'], [S, 'Anh thổi sáo cho ai?'],
    [T, 'Cho cỏ. Cỏ là khán giả tốt nhất, chúng nó luôn ngả theo điệu nhạc. Có điều dạo này ngả sai nhịp.'],
    [T, 'Sáo của tôi nứt mất rồi. Nếu cậu gặp Dương Xỉ Bạc, hái giúp tôi hai nhánh nhé. Quấn quanh thân sáo thì nó lại hát.'],
  ],
  sao_wait: [[T, 'Dương Xỉ Bạc mọc thành bụi, lá trắng như có sương. Hai nhánh là đủ. Nhạc hay không cần nhiều dây.']],
  sao_2: [
    [T, 'Để tôi thử... Nghe thấy không? Nốt "fa" quay về rồi!'], [L, 'Tớ tưởng đó là nốt "mi".'], [T, 'Nhóc này có tai đấy. Nốt "mi", và tôi đang xấu hổ.'],
    [T, 'Tặng cậu ít sắt rễ tôi nhặt dọc đường. Với một lời khuyên: khi con heo cúi đầu xuống thì đừng đứng trước mặt nó.'],
  ],
  sao_3: [[T, 'Tôi đang viết một bài về cậu. Vần với "SON" khó tìm lắm. Tạm thời tôi dùng chữ "giòn".']],
  sao_4: [[T, 'Cỏ ngả đúng nhịp rồi! Cả một cánh đồng khán giả vỗ tay cho tôi. Tôi sẽ không bao giờ quên hôm nay, và tôi sẽ kể lại hơi quá lên một chút.']],
  hat_1: [
    [H, 'Đừng lại gần! Em chưa nảy mầm, và em không định nảy mầm!'], [L, 'Ơ, cậu cũng là hạt giống à? Tớ cũng thế!'],
    [H, 'Anh... không sợ sao? Nảy mầm là phải nứt ra đấy. Nứt làm đôi luôn.'], [L, 'Tớ chưa biết. Tớ lép mà, chưa nứt được bao giờ.'],
    [H, 'Các anh gan thật. Nếu các anh đánh bại được cái con cứ vo ve ngoài kia thì em sẽ... em sẽ nghĩ lại. Nghĩ thôi đấy nhé.'],
  ],
  hat_wait: [[H, 'Bầy quái ở khoảng đất trống phía tây ấy. Em nghe chúng nó qua hai lớp vỏ và một cái chăn.']],
  hat_2: [
    [H, 'Yên tĩnh rồi. Em nghe được cả tiếng tim em. Hóa ra nó không đập vì sợ, nó đập vì muốn ra ngoài.'], [L, 'Nứt có đau không?'],
    [H, 'Hơi nhột.'], [L, 'Nhột thì tớ chịu được.'], [H, 'Cho anh cái này. Nhựa em để dành để dán vỏ lại. Em nghĩ em không cần dán nữa.'],
  ],
  hat_3: [[H, 'Anh nhìn đỉnh đầu em xem. Có cái lá chưa? Chưa à? Mai anh nhìn lại nhé.']],
  hat_4: [[H, 'Em có HAI cái lá! Cái thứ hai mọc lệch nhưng Mien bảo lệch mới đẹp.']],
  ut_1: [
    [U, 'Chị ơi? ...À, không phải chị.'], [L, 'Cậu bị lạc à?'], [U, 'Em không lạc. Em đứng yên. Mọi người lạc khỏi em thì có.'],
    [U, 'Chị cả đánh rơi đèn ở chỗ cao phía tây, chị quay lại tìm, rồi mấy anh quay lại tìm chị. Giờ chỉ còn em.'],
    [U, 'Đèn đó mà sáng thì cả đàn thấy đường về. Nhưng em bay chưa tới.'], [S, 'Để tôi.'],
  ],
  ut_wait: [[U, 'Cái hốc trên cao, qua hố gai đầu tiên. Phải đu dây mới tới. Em sẽ sáng hết cỡ ở đây để anh nhìn thấy đường quay lại.']],
  ut_2: [
    [U, 'Đèn của chị! Vẫn còn ấm!'], [U, 'Em sẽ mang nó xuống chỗ rễ cây. Chỗ tối nhất là chỗ người ta cần đèn nhất, chị em bảo thế.'],
    [L, 'Cậu dám đi một mình á?'], [U, 'Em không đi một mình. Em đi cùng cái đèn.'],
  ],
  ut_3: [
    [U, 'Anh ơi! Mọi người ở đây hết! Chị cả ngủ quên trong rễ cây, đèn sáng cái là chị dậy ngay!'], [L, 'Cậu tìm thấy cả nhà rồi...'],
    [U, 'Anh Lép cũng vào đi. Đàn em có một trăm bốn mươi mốt con, thêm một nữa cho chẵn hơn.'], [L, 'Tớ... tớ phải đi cùng SON. Nhưng cảm ơn cậu. Tớ sẽ nhớ là ở đây có một chỗ trống.'],
  ],
  ut_4: [[U, 'Chỗ trống của anh Lép vẫn còn nhé. Bọn em xếp hàng chừa ra đấy.']],
  reu_1: [
    [R, 'Khoan... để ta nhớ. Cậu là... mùa đông phải không?'], [S, 'Tôi là SON.'], [R, 'À. Tiếc quá. Ta đợi mùa đông lâu lắm rồi, để còn được ngủ.'],
    [R, 'Ta đã đứng đây ba trăm năm, và ta không nhớ nổi hôm nay là mùa nào. Rừng hỏi ta thì ta trả lời bừa. Thế là cả rừng nở hoa trong lúc rụng lá.'],
    [R, 'Bốn tảng đá mùa ở ngay cạnh ta. Đánh vào chúng cho đúng thứ tự, may ra ta nhớ lại. Bắt đầu từ mùa mà cái gì cũng bắt đầu.'],
  ],
  reu_wait: [[R, 'Mùa mọi thứ bắt đầu, mùa ve kêu, mùa lá rơi, rồi mùa ta được ngủ. Ta nhớ cảm giác, ta chỉ quên mất tên.']],
  seasons_done: [[L, 'Hoa, nắng, lá đỏ, rồi tuyết! Cả bốn mùa chạy qua trong một phút!'], [R, 'Hắt... xì! Ôi. Tuyết rơi vào mũi ta. Tuyệt vời.']],
  reu_2: [
    [R, 'Xuân, hạ, thu, đông. Xuân, hạ, thu, đông. Ta sẽ lẩm nhẩm cho tới khi rễ ta cũng thuộc.'],
    [R, 'Cậu cầm lấy. Bình này hứng sương của đúng một buổi sáng mùa xuân, ta giữ mà quên mất là giữ để làm gì. Chắc là để cho cậu.'],
    [R, 'Còn đứa canh vườn ở dưới kia... Nó từng bế từng cây non lên phía có nắng. Đừng giận nó. Nó chỉ quên mất cách mở tay ra.'],
  ],
  reu_3: [[R, 'Xuân, hạ, thu... Khoan, đừng nhắc. Đông! Thấy chưa, ta nhớ mà.']],
  reu_4: [[R, 'Lá của ta rụng rồi. Ngủ được rồi. Chúc cậu ngủ ngon, mùa đông... à không. Chúc cậu ngủ ngon, SON.']],
  bala_1: [
    [B, 'Cậu đi nhẹ thật. Phần lớn người ta giẫm lên rễ mà không hề hay biết.'], [S, 'Bà là ai?'],
    [B, 'Là chỗ mà khu rừng còn nhớ về một người. Người đó có một đứa con gái, tóc lúc nào cũng dính lá.'], [L, 'Mien! Mien đang ở ngay trên kia!'],
    [B, 'Ta biết. Ta nghe tiếng chân nó. Nó vẫn đi lệch sang bên trái.'],
    [B, 'Phía trước là ấn Mộc. Nó không thử sức cậu đâu, nó thử xem cậu có chịu chờ một cái mầm hay không. Mầm mọc tới đâu, cậu đi tới đó.'],
  ],
  bala_wait: [[B, 'Đứng lên chiếc lá vừa mọc, đừng ngoái lại chiếc lá đã héo. Cây nào cũng leo như thế cả.']],
  bala_2: [[B, 'Cậu nghe được cây rồi. Giờ thì tảng đá kia chỉ là chỗ rễ chưa đi qua thôi. Ta sẽ đợi cậu ở trước Lòng Cây.']],
  bala_meet: [[L, 'Lá bay ngược lên kìa. SON, có ai đó đang dệt chúng lại.'], ['???', 'Xuống tới đây rồi à. Khỏe chân lắm.', 'bala']],
  bala_3: [
    [B, 'Sau cánh cửa này là bạn ta. Nó canh vườn từ hồi vườn mới có đúng ba cái cây.'], [S, 'Chúng tôi phải đánh nó sao?'],
    [B, 'Ngày Bacterian tới, ta đưa Lõi Mộc cho nó và bảo: đừng buông tay. Rồi ta không quay lại nữa.'],
    [B, 'Nó đã nghe lời ta suốt mười hai năm. Lõi mọc rễ vào tay nó, vào ngực nó. Nó đau, nhưng nó không buông.'],
    [B, 'Cậu hãy bẻ những chỗ mục trên người nó. Khi nó mở tay ra, nói với nó giúp ta: vườn vẫn ổn.'],
  ],
  bala_4: [[B, 'Đi đi. Nó chỉ mạnh ở chỗ nào nó sợ mất nhất.']],
  bala_5: [[B, 'Mười hai năm. Vậy mà nó giữ cái Lõi không xước lấy một vết. Cảm ơn cậu đã cho nó nghỉ.']],
  moc_breath: [[L, 'SON, cậu có thấy không? Cả đồng cỏ vừa hít vào.'], [S, 'Giờ thì thở ra.'], [L, 'Cả rừng cũng thở theo. Cùng một nhịp. Giống như có ai đang ngủ rất say ở dưới kia.']],
  moc_deer: [[L, 'Hươu ánh sáng! Nó to bằng cái nhà!'], [S, 'Nó đi mà cỏ không rạp xuống.'], [L, 'Nó đang đi tìm mùa xuân đấy. Tớ đoán vậy, vì nó cứ ngửi mấy cái nụ.']],
  moc_moth: [[L, 'Bướm này... làm từ đom đóm!'], [U, 'Chào anh! Bọn em xếp hình đấy! Chị cả làm cái râu!'], [L, 'Đẹp quá. Tớ ghi điểm mười.']],
  moc_fall: [[L, 'Cái cây kia đang nghiêng! Nó ngủ gật kìa, nó đổ về phía mình kìa!']],
  moc_after: [[L, 'Phù... Nó đổ xong vẫn ngáy. Rừng này cần cà phê.']],
  power_vine: [[L, 'Nụ hoa này vừa nắm tay cậu!'], [S, 'Nó bảo... cứ bám vào, rồi hãy buông.'], [L, 'Buông thì ngã chứ?'], [S, 'Buông đúng lúc thì bay.']],
  power_bloom: [[S, 'Dưới chân tôi vừa có gì đó nở ra.'], [L, 'Hoa! Cậu giẫm lên không khí mà nó nở hoa! Làm lại đi, làm lại đi!']],
  power_moc: [[S, 'Tim tôi đập chậm lại. Chậm như cây.'], [L, 'Cánh hoa màu xanh! Cậu có mùi như cơn mưa đầu tiên ấy.'], [S, 'Mưa đầu tiên có mùi gì?'], [L, 'Mùi như có ai đó sắp về nhà.']],
  vien_intro: [[V, 'CỦA... BÀ ẤY. KHÔNG... BUÔNG.'], [L, 'Nó ôm cái Lõi chặt quá. SON, mắt nó đang khóc ra nhựa cây.']],
  vien_phase2: [[V, 'VƯỜN... LẠNH. PHẢI... GIỮ... CHẶT.'], [L, 'Rễ mọc từ dưới đất lên kìa! Nhìn chỗ đất sáng lên thì tránh ra ngay!']],
  vien_phase3: [[V, 'BÀ ẤY... HỨA... SẼ VỀ.'], [L, 'Nó sắp chui xuống đất! Nghe tiếng rung dưới chân nhé!']],
  vien_end: [[V, 'BÀ ẤY... CÓ VỀ... KHÔNG?'], [S, 'Vườn vẫn ổn. Bà ấy nhờ tôi nói với ông như thế.'], [V, 'À... Vậy... ta... mở tay... được rồi.'], [L, 'Nó cười kìa. SON, nó vừa cười.']],
};

export const npcs = [
  npc('sao', T, 0.98, [
    { need: 'moc_restored', dialog: 'sao_4' }, { unless: 'sao_ask', dialog: 'sao_1', set: 'sao_ask' },
    { unless: 'sao_done', cost: 'duong_xi_bac 2', dialog: 'sao_2', set: 'sao_done', gift: 'sat_re 2,cuong 1' }, { unless: 'sao_done', dialog: 'sao_wait' }, { dialog: 'sao_3' }]),
  npc('hat', H, 1.55, [
    { need: 'moc_restored', dialog: 'hat_4' }, { unless: 'hat_ask', dialog: 'hat_1', set: 'hat_ask' },
    { need: 'zone_BiaRung_zone_bia', unless: 'hat_done', dialog: 'hat_2', set: 'hat_done', gift: 'nhua_hoa_thach 2,nhua 1' }, { unless: 'hat_done', dialog: 'hat_wait' }, { dialog: 'hat_3' }]),
  npc('domdom', U, 1.7, [
    { unless: 'ut_ask', dialog: 'ut_1', set: 'ut_ask' }, { need: 'ut_lantern', unless: 'ut_done', dialog: 'ut_2', set: 'ut_done', gift: 'sat_re 2,suong 2' }, { unless: 'ut_done', dialog: 'ut_wait' },
    { unless: 'ut_home', dialog: 'ut_3', set: 'ut_home', gift: 'lan_dem 2' }, { dialog: 'ut_4' }]),
  npc('cureu', R, 0.56, [
    { need: 'moc_restored', dialog: 'reu_4' }, { unless: 'reu_ask', dialog: 'reu_1', set: 'reu_ask' },
    { need: 'seasons', unless: 'reu_done', dialog: 'reu_2', set: 'reu_done', gift: 'flask 1' }, { unless: 'reu_done', dialog: 'reu_wait' }, { dialog: 'reu_3' }]),
  npc('bala', B, 0.9, [
    { need: 'boss_vien', dialog: 'bala_5' }, { need: 'bala_here', unless: 'bala_told', dialog: 'bala_3', set: 'bala_told' }, { need: 'bala_told', dialog: 'bala_4' },
    { need: 'ab_moc', dialog: 'bala_2' }, { need: 'bala_met', dialog: 'bala_wait' }, { dialog: 'bala_1', set: 'bala_met' }]),
];
/** Lời mới của nhân vật cũ, xét trước các lượt cũ của họ. */
export const moreTalks = {
  mien: [
    { need: 'moc_restored', unless: 'mien_mocend', dialog: 'mien_moc_end', set: 'mien_mocend' }, { need: 'mien_mocend', dialog: 'mien_moc7' },
    { need: 'boss_vien', unless: 'mien_moc5', dialog: 'mien_moc5', set: 'mien_moc5' }, { need: 'mien_moc5', dialog: 'mien_moc6' },
    { need: 'visit_RungGia', unless: 'mien_moc3', dialog: 'mien_moc3', set: 'mien_moc3', gift: 'cao 2,da 1' },
    { need: 'visit_DongCo', unless: 'mien_moc1', dialog: 'mien_moc1', set: 'mien_moc1' },
    { need: 'mien_moc3', dialog: 'mien_moc4' }, { need: 'mien_moc1', dialog: 'mien_moc2' },
  ],
};

export const quests = [
  { id: 'MQ-04', title: 'Khu Rừng Quên Mùa', start: 'kim_restored', steps: [
    st('Đi về phía tây, tới đồng cỏ lớn', 'visit_DongCo', 'Vách đá phía tây vùng đất hoang ấy. Bám tường mà leo lên, rồi cứ đi mãi về bên trái.'),
    st('Tìm lối qua hang heo, vào bìa rừng', 'visit_BiaRung', 'Đồng cỏ có chỗ sụt xuống. Rơi xuống rồi đi tiếp về bên trái, bụi gai thì dùng Kim mà cắt.'),
    st('Chạm vào nụ hoa biết nắm tay', 'ab_vine', 'Tớ ngửi thấy mùi hoa, qua cái đầm lầy, ở cuối khoảng đất trống phía tây.'),
    st('Vào rừng già', 'visit_RungGia', 'Đu qua mấy cái hố gai. Giữ {L} gần nụ hoa treo, đung đưa rồi thả tay.'),
    st('Tìm hạt giống nở trên không', 'ab_bloom', 'Ngay dưới gốc cây to nhất, phía tây cụ Rêu.'),
    st('Leo thân cây khổng lồ, chui vào rễ', 'visit_ReCo', 'Nhảy kép lên từng cái bệ. Mỏi thì đứng nghỉ, cây không vội.'),
    st('Leo theo mầm cây để hiểu hệ Mộc', 'ab_moc', 'Buồng ấn ở tầng đáy của rễ. Mầm mọc tới đâu mình đi tới đó.'),
    st('Mở tay Cự Viên Cổ Thụ', 'boss_vien', 'Phá đá, gieo hạt, leo lên hết là tới Lòng Cây. Bẻ mấy chỗ gỗ mục trên người nó.'),
    st('Lấy Lõi Mộc', 'core_moc', 'Lõi ở ngay buồng phía sau nó đấy.'),
    st('Đưa Lõi về đồng cỏ', 'moc_restored', 'Đi tiếp về bên phải, có ánh sáng đưa mình về.'),
    st('Nói chuyện với Mien', 'mien_mocend', 'Mien đang đứng ở đầu đồng cỏ, chỗ mình gặp cậu ấy lần đầu.')] },
  { id: 'SQ-17', title: 'Nốt Nhạc Bay Mất', giver: T, start: 'sao_ask', steps: [st('Hái hai nhánh Dương Xỉ Bạc cho Sáo Tre', 'sao_done', 'Bụi lá trắng bạc, ở ngay đồng cỏ này có mấy bụi.')] },
  { id: 'SQ-18', title: 'Hạt Không Chịu Nảy Mầm', giver: H, start: 'hat_ask', steps: [st('Dọn sạch khoảng đất trống phía tây', 'zone_BiaRung_zone_bia', 'Qua đầm lầy, đi tới khoảng đất rộng là chúng nó ùa ra.'), st('Báo tin cho Bé Hạt', 'hat_done', 'Quay lại chỗ bạn ấy đội mũ quả sồi, phía đông.')] },
  { id: 'SQ-19', title: 'Đèn Của Chị Cả', giver: U, start: 'ut_ask', steps: [st('Tìm chiếc đèn trong hốc cao', 'ut_lantern', 'Đu dây qua hố gai đầu tiên, rồi đu tiếp lên cái hốc ngay trên đầu.'), st('Trả đèn cho Đom Đóm Út', 'ut_done', 'Bạn ấy đứng cạnh đầm lầy, sáng nhất rừng.'), st('Tìm bầy đom đóm trong rễ cây', 'ut_home', 'Tầng giữa của Rễ Cổ Thụ, chỗ nào sáng nhất ấy.')] },
  { id: 'SQ-20', title: 'Bốn Mùa Của Cụ Rêu', giver: R, start: 'reu_ask', steps: [st('Đánh bốn tảng đá theo đúng thứ tự mùa', 'seasons', 'Hoa hồng là xuân, nắng xanh là hạ, lá cam là thu, tuyết trắng là đông.'), st('Quay lại gặp Cụ Rêu', 'reu_done', 'Cụ đứng ngay cạnh mấy tảng đá thôi.')] },
];

export const tips = [
  tip('hoang_west', 'Gió đổi hướng rồi. Phía tây có mùi cỏ. Leo lên vách đá bên trái đi, Mien chờ mình ở đó.', { area: 'DatHoang', need: 'oru_end', unless: 'visit_DongCo', wait: 12 }),
  tip('dongco1', 'Cỏ cao hơn cả tớ! Mà cái gì cũng cao hơn tớ thì phải.', { area: 'DongCo', unless: 'moc_restored', wait: 9 }),
  tip('dongco2', 'Con nhím kia cuộn tròn là sắp lăn đấy. Nhảy qua nó, hoặc lướt xuyên qua.', { area: 'DongCo', unless: 'gate_gai', wait: 40 }),
  tip('dongco3', 'Đồng cỏ xanh lại rồi. Tớ muốn lăn một vòng. Cậu trông đường giúp tớ nhé.', { area: 'DongCo', need: 'moc_restored', wait: 6 }),
  tip('biarung1', 'Quái ở đây là hệ Mộc. Kim cắt được chúng, Hỏa thì đốt, cậu có cả hai này!', { area: 'BiaRung', wait: 8 }),
  tip('biarung2', 'Hố to quá thì đừng cố nhảy. Tìm nụ hoa treo rồi giữ {L}. Đung đưa giống xích đu ấy.', { area: 'BiaRung', need: 'ab_vine', wait: 6 }),
  tip('runggia1', 'Suỵt. Ở đây cây nhiều tuổi tới mức tớ thấy mình phải chào.', { area: 'RungGia', wait: 7 }),
  tip('runggia2', 'Nhảy, rồi nhảy nữa, rồi nữa! Tớ đếm hộ cậu: ba là hết. Phải chạm đất mới đếm lại được.', { area: 'RungGia', need: 'ab_bloom', wait: 5 }),
  tip('reco1', 'Trong này ấm. Giống lúc tớ còn nằm trong vỏ. Tớ kể cậu nghe chưa, tớ nằm trong đó lâu lắm.', { area: 'ReCo', wait: 9 }),
  tip('reco2', 'Ụ đất kia cần một hạt giống. Đừng nhìn tớ! Bấm {E}, cậu có hạt khác mà.', { area: 'ReCo', need: 'gate_re', wait: 10 }),
  tip('longcay1', 'Có tiếng thở. To lắm. Mà nghe... mệt, chứ không giận.', { area: 'LongCay', unless: 'boss_vien', wait: 3 }),
  tip('vien_died', 'Đất sáng lên ở đâu là rễ đâm ở đó. Khi nó lặn mất thì cứ chạy, đừng đứng yên.', { when: 'died', area: 'LongCay', unless: 'boss_vien' }),
  tip('longcay2', 'Nó ngủ rồi. Lần này là ngủ thật.', { area: 'LongCay', need: 'boss_vien', wait: 6 }),
];

export const scenes = {
  wonder_moc: [face, look('', 0, 7, 1.8, 0.4), sound('prop_leaves'), swarm('tree', 0, 11, 13, '#c8f08a', 3.4), wait(0.6), sound('scene_heart'), say('moc_breath'), wait(1), b('disperse', { t: 1.4 }), back()],
  wonder_gia: wonder('deer', -4, 9, 10, '#d8ffb0', 'moc_deer', { zoom: 0.3 }),
  wonder_reco: wonder('butterfly', 5, 9, 7, '#fff08a', 'moc_moth', { zoom: 0.15 }),
  danger_moc: [sound('boss_step'), shake(0.4), look('son', -4, 9, 0.9, 0.1), sound('prop_leaves'), shake(0.6), say('moc_fall'), back(0.4), qte('SHIFT', 'Cây đổ! Lướt!'), dash(1), fx('boss_slam', '', 0, 0), sound('boss_slam'), shake(1.1), wait(0.35), qte('SPACE', 'Cành quật ngang! Nhảy!'), jump, sound('prop_leaves'), shake(0.5), wait(0.8), say('moc_after')],
  meet_bala: meet('bala', 'bala_meet', 'tree', '#a8f0c0'),
  seasons_done: [look('', -10, 6, 1.4, 0.2), swarm('flower', -10, 10, 7, '#ff9ac8', 1.6), wait(0.9), swarm('sun', -10, 11, 7, '#c8ff70', 1.4), wait(0.9), swarm('tree', -10, 9, 8, '#ffa040', 1.6), wait(0.9), swarm('flower', -10, 10, 7, '#d8f0ff', 1.6), say('seasons_done'), wait(0.6), b('disperse', { t: 1.2 }), back()],
  power_ab_vine: [face, look('', 0, 4, 1.2, -0.25), swarm('flower', 0, 6, 5, '#ff9ad0', 2.2), say('power_vine'), shake(0.4), fx('shrine_bloom', 'son', 0, 0), b('disperse', { t: 0.6 }), back(0.5)],
  power_ab_bloom: [face, look('', 0, 4, 1.2, -0.25), fx('bloom_jump', 'son', 0, 0), swarm('flower', 0, 5, 6, '#c8ff8a', 2.2), say('power_bloom'), fx('bloom_jump', 'son', 0, 0), jump, b('disperse', { t: 0.7 }), back(0.5)],
  power_ab_moc: [face, look('', 0, 4, 1.2, -0.25), swarm('tree', 0, 6, 7, '#9cf07a', 2.8), say('power_moc'), shake(0.6), fx('moc_ult', 'son', 0, 0), b('disperse', { t: 0.6 }), back(0.5)],
  vien_wake: [look('', 0, 20, 1.6, 0.1), sound('scene_heart'), wait(1.9), title('Cự Viên Cổ Thụ|Người canh vườn quên cách buông tay'), wait(1.8), say('vien_intro'), back(0.5), boss('raise'), wait(0.7), qte('SHIFT', 'Bàn tay rễ giáng xuống! Lướt!'), dash(1), boss('drop'), wait(0.7), boss('rest')],
  vien_phase2: [look('head', 0, -4, 1.1, 0), boss('roar'), say('vien_phase2'), back(0.4), sound('prop_leaves'), qte('MASH', 'Dây leo quấn chân! Bấm dồn để giằng ra'), fx('shatter_moc', 'son', 0, 1), shake(0.8), wait(0.3)],
  vien_phase3: [look('head', 0, -4, 1.1, 0), boss('roar'), say('vien_phase3'), back(0.4), boss('raise'), wait(0.6), qte('SHIFT', 'Lướt!'), dash(0), boss('drop'), wait(0.25), qte('SPACE', 'Rễ đâm lên! Nhảy!'), jump, wait(0.4), qte('MASH', 'Nó kéo dây lại! Giằng!'), shake(1), wait(0.4), boss('rest')],
  vien_finish: [look('core', 0, 0, 1, -0.1), qte('J', 'Dây leo quanh Lõi đang lỏng! Chém!'), strike, fx('kim_ult', 'core', 0, 0), shake(0.6), wait(0.35), qte('J', 'Thêm sợi nữa!'), strike, fx('shatter_moc', 'core', 0, 1), shake(0.8), wait(0.35), qte('MASH', 'Gỡ từng ngón tay nó ra!'), fx('react_bloom', 'core', 0, 0), shake(1.2), wait(0.6), say('vien_end'), sound('scene_heart'), wait(0.6)],
};
export const endings = [{ id: 'moc', shots: [
  { shot: 'light_moc', text: 'Lõi Mộc chìm vào đất. Khu rừng hít một hơi rất dài, rồi nhớ ra rằng sau mùa đông là mùa xuân.' },
  { shot: 'valley_moc', text: 'Trên đồng cỏ, có cô gái tóc dính lá ngồi khóc và cười cùng một lúc. Không cây nào bắt cô phải chọn.' }] }];
