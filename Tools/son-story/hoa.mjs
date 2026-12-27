// Cốt truyện chương 5, vùng Hỏa: "Ngọn Núi Giữ Lửa". Cùng dạng với story.mjs.
// Hỏa Phượng là ngọn lửa đầu tiên loài người thắp được. Nó sợ mình tắt đi thì con người lại lạnh, nên nó cháy mãi, cháy cả thứ nó thương.
import { look, say, wait, back, swarm, fx, shake, sound, qte, boss, title, dash, strike, jump, face, wonder, meet, npc, st, tip } from './story.mjs';
const L = 'Lép', S = 'SON', N = 'Nhật', T = 'Tro Bay', P = 'Thợ Pháo', V = 'Hỏa Phượng';
const b0 = (act, t) => ({ act, t });

export const texts = {
  sign_rungchay: 'RỪNG CHÁY. Cấm lửa. (Tấm biển đã cháy mất một nửa.)',
  sign_dongtro: 'ĐỒNG TRO. Đi khẽ. Mỗi nắm tro ở đây từng là một căn bếp.',
  sign_suonlua: 'SƯỜN LỬA. Không có đường. Chỉ có hơi nóng, và người biết dựa vào nó.',
  stele14: 'Mảnh Hồi Ức XIV: "Người ta bảo con trai tôi làm bằng lửa thì nguy hiểm. Tôi bảo: các vị vẫn nấu cơm bằng gì đấy thôi."',
  stele15: 'Mảnh Hồi Ức XV: "Ngọn lửa đầu tiên do một người lạnh tay thắp lên, cho một người khác lạnh tay hơn. Từ đó tới giờ chưa ai nghĩ ra lý do nào hay hơn."',
  stele16: 'Mảnh Hồi Ức XVI: "Tôi không dạy nó cách cháy to. Cái đó thì lửa nào cũng biết. Tôi dạy nó cách cháy vừa đủ."',
  'hint.glide': 'Đang rơi, giữ {CTRL} để lượn. Gặp cột khí nóng thì nó nâng mình lên cao',
  'ability.ThermalGlide': 'Lượn Nhiệt|Đang ở trên không, giữ {CTRL} để xòe cánh lửa mà lượn. Lượn vào cột khí nóng thì được nâng lên. Thả {CTRL} để rơi.',
  'ability.Hoa': 'Thức Tỉnh Mặt Trời|Ngọn lửa của SON hóa thành Chân Hỏa. Đang ở trên không, giữ {W} và bấm {SHIFT} để bùng nổ phóng thẳng lên trời.',
  'item.core_hoa': 'Lõi Hỏa|Ấm vừa đủ để cầm bằng hai tay. Nó không muốn cháy nữa, nó muốn sưởi.',
  'item.relic_ember': 'Hòn Than Đầu Tiên|Nguội từ lâu rồi mà cầm vẫn thấy ấm. Nhật ở rừng cháy kể về nó suốt.',
  'item.relic_fuse': 'Cuộn Ngòi Nổ|Buộc nơ cẩn thận, có mẩu giấy ghi "để dành". Thợ Pháo ở rừng cháy làm rơi.',
  'exit.hoa_restored': 'Lòng đất phía dưới đang gầm gừ. Phải đưa Lõi Hỏa về trước, có đủ năm cánh hoa mới xuống được.',
  'shrine.rungchay': 'Rừng Cháy', 'shrine.bohoa': 'Bờ hồ lửa', 'shrine.dongtro': 'Đồng Tro', 'shrine.channui': 'Chân Núi Lửa', 'shrine.suonlua': 'Sườn Lửa', 'shrine.lungnui': 'Lưng Núi', 'shrine.truocphuong': 'Trước Miệng Lửa',
};

export const dialogs = {
  nhat_1: [
    [N, 'Dừng ở đó. Cậu là lửa.'], [S, 'Tôi là SON.'], [N, 'Ừ, nhưng mà cậu là lửa. Tôi nhìn ra ngay. Bà tổ của tôi là người đầu tiên thắp được nó.'],
    [L, 'Người đầu tiên luôn á? Của cả thế giới?'], [N, 'Bà bị lạnh tay. Em bà lạnh hơn. Thế là bà cọ hai cái que vào nhau suốt một đêm. Chuyện chỉ có vậy thôi.'],
    [N, 'Ngọn lửa đó lớn lên, mọc cánh, rồi thành Hỏa Phượng. Giờ nó đốt mọi thứ. Nó đốt cả nhà tôi, mà nhà tôi là nhà nó.'],
    [N, 'Bà để lại một hòn than. Hòn than đầu tiên. Tôi làm rơi nó ngoài đồng tro lúc bỏ chạy. Tôi chưa bao giờ nói chuyện này với ai.'],
  ],
  nhat_wait: [[N, 'Ở đồng tro có một mỏm đá treo trên hồ lửa. Khí nóng nâng cậu lên được. Tôi thì... tôi sợ lửa. Buồn cười nhỉ. Con cháu nhà thắp lửa đấy.']],
  nhat_2: [
    [N, 'Nó đây. Bé thế này thôi à? Hồi nhỏ tôi nhớ nó to bằng cái đầu tôi.'], [L, 'Hồi đó đầu bạn bé hơn mà.'],
    [N, 'Nó còn ấm, SON ạ. Mấy nghìn năm rồi mà vẫn ấm.'], [N, 'Cậu cầm đi. Cầm thật ấy. Lõi của nó là một mẩu tim đất, bà tôi bảo thế. Tôi chỉ cần giữ câu chuyện là đủ.'],
  ],
  nhat_3: [[N, 'Tôi sẽ đi lên miệng lửa. Tôi sẽ đi chậm, và tôi sẽ run suốt dọc đường. Nhưng tôi sẽ đi.']],
  nhat_meet: [[L, 'Có ai đang tới. Đi mà run bần bật ấy.'], [N, 'Tôi... tới rồi. Đừng nhìn đầu gối của tôi.', 'nhat']],
  nhat_4: [
    [N, 'Nó ở trong đó. Hồi bé tôi được nó ru ngủ. Nó khép cánh lại quanh cái nôi, và cả mùa đông tôi không biết lạnh là gì.'],
    [S, 'Vì sao nó đốt mọi thứ?'], [N, 'Bacterian ăn hết hơi ấm. Người ta kêu lạnh. Nó nghe thấy, nên nó cháy to hơn. Người ta kêu nóng, kêu đau, nhưng nó chỉ còn nghe được chữ lạnh.'],
    [N, 'Nó sợ nếu nó nhỏ lại thì tất cả chúng tôi sẽ chết cóng. Cậu là lửa. Cậu bảo nó đi. Lửa nhỏ thì vẫn là lửa.'],
  ],
  nhat_5: [[N, 'Nó vỗ cánh theo nhịp ru. Một, hai, nghỉ. Một, hai, nghỉ. Nhảy vào nhịp nghỉ ấy.']],
  nhat_6: [[N, 'Tôi hết run rồi. Cậu xem này, tay tôi đứng yên.']],
  nhat_hoa_end: [
    [N, 'Nó đậu trên mái nhà tôi. Bé bằng con gà. Nó sưởi vừa đúng một căn phòng.'], [L, 'Bằng con gà thôi á? Cho tớ xem với!'],
    [N, 'Nó mổ đấy. Yêu mới mổ.'], [N, 'SON này. Năm cánh hoa của cậu sáng hết rồi. Lúc nãy đất dưới chân tôi thở một cái, như thể có gì đó rất to vừa nhận ra là cậu đang tới.'],
    [S, 'Tôi biết. Tôi cũng nghe thấy.'], [N, 'Lối xuống ở phía tây khu rừng. Nếu lạnh thì nghĩ tới bà tổ của tôi. Hai cái que, một đêm.'],
  ],
  nhat_7: [[N, 'Tôi đang tập nhóm bếp. Hôm nay cháy có một góc áo. Tiến bộ rồi.']],
  phao_1: [
    [P, 'Đừng hắt hơi! ...Được rồi, giờ thì hắt đi. Chào hai cậu, tôi làm pháo hoa.'], [L, 'Pháo hoa! Loại nổ đùng đùng á?'],
    [P, 'Loại nở. Nổ thì ai cũng làm được. Tôi có quả pháo cuối cùng, để dành cho ngày trời hết khói. Nhưng cuộn ngòi thì rơi mất, trên cái bệ đá sau hồ lửa rộng.'],
    [S, 'Trời hết khói thì anh bắn à?'], [P, 'Tôi hứa với cả xóm thế. Xóm không còn ai, nhưng lời hứa thì vẫn còn nguyên.'],
  ],
  phao_wait: [[P, 'Cuộn ngòi buộc nơ đỏ. Tôi buộc nơ cho mọi thứ dễ cháy. Để nhớ mà cẩn thận.']],
  phao_2: [
    [P, 'Nơ vẫn còn! Khô ráo! Cậu tuyệt vời!'], [P, 'Tôi sẽ lắp nó ngay. À, cầm mấy cái này. Đồ bỏ đi của tôi, nhưng quái giẫm vào thì nó không nghĩ là đồ bỏ đi đâu.'],
  ],
  phao_3: [[P, 'Tôi ngồi canh trời. Hôm nào thấy đúng một ngôi sao là tôi bắn.']],
  phao_4: [[P, 'Cậu thấy không? Cậu có thấy không?! Nó nở kín cả trời! Tôi khóc tới mức suýt dập tắt quả thứ hai!'], [L, 'Hóa ra có quả thứ hai!'], [P, 'Luôn luôn có quả thứ hai.']],
  tro_1: [
    [T, 'Uuuu... Ta là hồn ma của đồng tro... Hãy run sợ...'], [L, 'Chào ông ạ!'], [T, 'Cháu không run à? Dạo này chẳng ai run cho ông cả.'],
    [T, 'Ông kể chuyện ma ngày xưa. Bọn trẻ ngồi quanh ba đống lửa, ông kể tới đoạn hay thì cả ba cùng phụt sáng. Hồi đó ông chỉ có mỗi nghề ấy.'],
    [T, 'Giờ lửa tắt hết. Mà kể chuyện ma trong bóng tối thì tối quá, ông tự sợ. Cháu thắp cả ba lên giúp ông với. Phải nhanh, gió ở đây tính hay thổi phù một cái.'],
  ],
  tro_wait: [[T, 'Đánh vào chậu lửa là nó cháy. Cả ba phải cùng sáng thì mới ra không khí. Chạy nhanh lên, một ngọn cháy chừng tám giây thôi.']],
  braziers_done: [[T, 'VÀ RỒI... CÁNH CỬA... MỞ RA!'], [L, 'Á!'], [T, 'Kêu rồi! Có đứa kêu rồi! Ôi, ông hạnh phúc quá.']],
  tro_2: [
    [T, 'Chuyện này ông chưa kể ai. Ngày xưa có một người đàn bà gieo một bông hoa xuống tận đáy Trái Đất. Bà gieo cả một hạt thứ sáu, bé tí, lép kẹp, không ai biết để làm gì.'],
    [L, '...Hạt lép ạ?'], [T, 'Người ta hỏi, bà bảo: hoa thì có cánh, nhưng cánh phải mọc quanh một cái gì đó chứ.'], [L, 'SON... Chuyện này không giống chuyện ma lắm.'],
    [T, 'Chuyện ma hay là chuyện làm người ta nổi da gà. Cầm lấy cái bình này. Ông uống không được, uống vào nó cứ rơi qua người ông.'],
  ],
  tro_3: [[T, 'Tối nay ông kể chuyện "Con than biết đi". Có thật đấy, nó đang đứng trước mặt ông này.']],
  tro_4: [[T, 'Ông lên tận đây xem phượng ngủ. Ông định kể cho nó nghe một chuyện ma. Chuyện nhẹ thôi.']],
  hoa_phoenix: [[L, 'Một con chim lửa! Nó nở ra từ khói kìa!'], [S, 'Nó đang tìm ai đó.'], [L, 'Cái bóng của nó che lên mấy căn nhà cháy. Như kiểu nó đang ấp ấy.']],
  hoa_book: [[L, 'Cuốn sách bằng tàn lửa! Trang nào cũng vẽ một cái bếp.'], [S, 'Mỗi trang là một nhà.'], [L, 'Trang cuối trống. Chắc là để dành cho mình.']],
  hoa_fall: [[L, 'Cây cháy đổ kìa! Nó đổ dây chuyền luôn!']],
  hoa_after: [[L, 'Tớ là than mà tớ còn thấy nóng. Khu rừng này quá đáng thật.']],
  power_glide: [[S, 'Lưng tôi vừa mọc ra cái gì đó.'], [L, 'Cánh! Cánh bằng lửa! Hơi nóng nâng cậu lên kìa!'], [S, 'Nó bảo đừng vùng vẫy. Cứ dang tay ra.']],
  power_hoa: [[S, 'Lửa trong tôi không còn gào nữa. Nó hát.'], [L, 'Cánh hoa thứ năm! Năm cánh đủ rồi! Cậu có mùi như bếp nhà ai lúc năm giờ chiều.'], [S, 'Tôi thích mùi đó.'], [L, 'Tớ cũng thế. Tớ thích từ trước khi tớ biết nó là mùi gì.']],
  phuong_intro: [[V, 'LẠNH... AI... ĐANG... LẠNH?'], [N, 'Con không lạnh nữa! Mẹ phượng ơi, con không lạnh!', 'nhat'], [L, 'Nó không nghe thấy. Lửa của nó kêu to quá.']],
  phuong_phase2: [[V, 'TA... CHÁY... THÊM... CHO.'], [L, 'Nó vỗ cánh rồi! Một, hai, nghỉ! Nhảy theo nhịp đi!']],
  phuong_phase3: [[V, 'ĐỪNG... TẮT. TA... KHÔNG ĐƯỢC... TẮT.'], [L, 'Nó sợ kìa, SON. Nó sợ hệt như tớ hồi đầu.']],
  phuong_end: [[V, 'NẾU TA... NHỎ LẠI... CÁC CON... CÓ LẠNH KHÔNG?'], [S, 'Lửa nhỏ thì người ta mới ngồi lại gần được.'], [V, '...À. Ta... quên mất. Ngồi... gần.'], [L, 'Nó bé lại rồi. Bé xíu. Ấm ghê.']],
};

export const npcs = [
  npc('nhat', N, 1.12, [ { need: 'relic_ember', unless: 'nhat_done', dialog: 'nhat_2', set: 'nhat_done', gift: 'loi_dia_cau 1,than_loi_do 2' },
    { need: 'visit_HanhLang|nhat_hoaend', dialog: 'nhat_loi' }, { need: 'hoa_restored', unless: 'nhat_hoaend', dialog: 'nhat_hoa_end', set: 'nhat_hoaend' }, { need: 'nhat_hoaend|nhat_done', dialog: 'nhat_7' }, { need: 'boss_phuong', dialog: 'nhat_6' },
    { need: 'nhat_here', unless: 'nhat_told', dialog: 'nhat_4', set: 'nhat_told' }, { need: 'nhat_told', dialog: 'nhat_5' },
    { unless: 'nhat_ask', dialog: 'nhat_1', set: 'nhat_ask' }, { unless: 'nhat_done', dialog: 'nhat_wait' }, { dialog: 'nhat_3' }]),
  npc('trobay', T, 0.8, [
    { need: 'boss_phuong|tro_done', dialog: 'tro_4' }, { unless: 'tro_ask', dialog: 'tro_1', set: 'tro_ask' }, { need: 'braziers', unless: 'tro_done', dialog: 'tro_2', set: 'tro_done', gift: 'flask 1' }, { unless: 'tro_done', dialog: 'tro_wait' }, { dialog: 'tro_3' }]),
  npc('thophao', P, 1.02, [
    { need: 'hoa_restored|phao_done', dialog: 'phao_4' }, { unless: 'phao_ask', dialog: 'phao_1', set: 'phao_ask' }, { need: 'relic_fuse', unless: 'phao_done', dialog: 'phao_2', set: 'phao_done', gift: 'gai 3,cuong 2' }, { unless: 'phao_done', dialog: 'phao_wait' }, { dialog: 'phao_3' }]),
];
export const moreTalks = {};

export const quests = [
  { id: 'MQ-07', title: 'Ngọn Núi Giữ Lửa', start: 'thuy_restored', steps: [
    st('Dập màn lửa ở bờ tây bến đò', 'visit_RungChay', 'Bên trái chỗ anh Lưu. Đánh bằng hệ Thủy thì lửa tắt.'),
    st('Học cách dựa vào hơi nóng', 'ab_glide', 'Đi về phía đông. Hồ lửa rộng thì đu hai nụ hoa liền nhau.'),
    st('Lượn qua hồ lửa', 'visit_DongTro', 'Nhảy ra rồi giữ {CTRL}. Vào cột khí nóng là nó nâng mình lên.'),
    st('Băng qua đồng tro tới chân núi', 'visit_SuonLua', 'Gió thổi ngược đấy. Chờ nó nghỉ rồi hãy lượn.'),
    st('Mang lửa lên núi trước khi nó tắt', 'ab_hoa', 'Buồng ấn ở lưng núi. Chạy theo mấy đốm sáng, đừng dừng lại.'),
    st('Bảo Hỏa Phượng rằng lửa nhỏ vẫn là lửa', 'boss_phuong', 'Cửa thép thì Hỏa nung chảy được. Lên ống khói cuối là tới miệng lửa.'),
    st('Lấy Lõi Hỏa', 'core_hoa', 'Buồng ngay phía sau nó.'), st('Đưa Lõi về khu rừng', 'hoa_restored', 'Đi tiếp về bên phải.'),
    st('Nói chuyện với Nhật', 'nhat_hoaend', 'Bạn ấy ở đầu khu rừng, chắc đang nhóm bếp.')] },
  { id: 'SQ-27', title: 'Hòn Than Đầu Tiên', giver: N, start: 'nhat_ask', steps: [st('Tìm hòn than trên mỏm đá treo ở đồng tro', 'relic_ember', 'Hồ lửa thứ hai của đồng tro. Lượn trong cột khí cho cao rồi rẽ sang phải.'), st('Trả hòn than cho Nhật', 'nhat_done', 'Bạn ấy đứng ở đầu rừng cháy.')] },
  { id: 'SQ-28', title: 'Quả Pháo Cuối Cùng', giver: P, start: 'phao_ask', steps: [st('Tìm cuộn ngòi nổ trên bệ đá', 'relic_fuse', 'Qua hồ lửa có hai nụ hoa, nhìn lên trên đầu.'), st('Trả ngòi cho Thợ Pháo', 'phao_done', 'Anh ấy đứng cạnh ngôi đền ở rừng cháy.')] },
  { id: 'SQ-29', title: 'Ba Đống Lửa Kể Chuyện', giver: T, start: 'tro_ask', steps: [st('Thắp cả ba chậu lửa cùng lúc', 'braziers', 'Đánh cái đầu, lướt sang cái thứ hai, rồi cái thứ ba. Đừng dừng lại ngắm.'), st('Nghe Tro Bay kể chuyện', 'tro_done', 'Ông ấy đứng ngay cạnh ba chậu lửa.')] },
];

export const tips = [
  tip('bosuoi_west', 'Bên trái có màn lửa. Lửa mà cháy trên bờ sông thì láo thật. Dùng Thủy đi.', { area: 'BoSuoi', need: 'luu_thuyend', unless: 'visit_RungChay', wait: 10 }),
  tip('rungchay1', 'Mùi này tớ biết. Mùi của tớ. Nhưng mà nhiều quá.', { area: 'RungChay', unless: 'hoa_restored', wait: 8 }),
  tip('rungchay2', 'Quái ở đây là hệ Hỏa. Nước dập lửa, dùng Thủy đi!', { area: 'RungChay', unless: 'hoa_restored', wait: 40 }),
  tip('dongtro1', 'Có ông cụ nào vừa nói "uuuu" với tớ. Dễ thương ghê.', { area: 'DongTro', unless: 'tro_ask', wait: 12 }),
  tip('dongtro2', 'Lượn thì đừng giữ mãi. Tới mỏm đá là thả {CTRL} ra cho rơi xuống.', { area: 'DongTro', need: 'tro_ask', wait: 40 }),
  tip('suonlua1', 'Cột khí này mạnh lắm! Giữ {CTRL} vào, mình thành cái diều luôn!', { area: 'SuonLua', wait: 14 }),
  tip('suonlua2', 'Chuyện của ông Tro Bay ấy... Hạt thứ sáu. Tớ cứ nghĩ mãi.', { area: 'SuonLua', need: 'tro_done', wait: 45 }),
  tip('mienglua1', 'Một, hai, nghỉ. Cậu có nghe thấy không? Nó đang ru.', { area: 'MiengLua', unless: 'boss_phuong', wait: 3 }),
  tip('phuong_died', 'Lông lửa rơi thì nhìn bóng trên sàn. Nó quét cánh hai lần liền nhau, đừng nhảy sớm.', { when: 'died', area: 'MiengLua', unless: 'boss_phuong' }),
];

export const scenes = {
  wonder_hoa: [face, look('', 4, 9, 1.8, 0.45), sound('scene_rumble'), swarm('phoenix', 4, 12, 13, '#ffa050', 3.4), wait(0.7), sound('scene_heart'), say('hoa_phoenix'), wait(1.2), b0('disperse', 1.6), back()],
  wonder_suonlua: wonder('book', 4, 8, 8, '#ffb060', 'hoa_book', { zoom: 0.2 }),
  danger_hoa: [sound('hazard_lava'), shake(0.4), look('son', 4, 8, 0.9, 0.1), say('hoa_fall'), back(0.4), qte('SHIFT', 'Cây cháy đổ! Lướt!'), dash(1), fx('boss_slam', '', 0, 0), sound('boss_slam'), shake(1), wait(0.3), qte('SHIFT', 'Cây thứ hai! Lướt tiếp!'), dash(1), fx('hoa_impact', '', 0, 1), shake(0.9), wait(0.3), qte('SPACE', 'Tàn lửa quét sàn! Nhảy!'), jump, wait(0.7), say('hoa_after')],
  meet_nhat: meet('nhat', 'nhat_meet', 'sun', '#ffb870'),
  braziers_done: [look('', 0, 6, 1.2, 0.25), swarm('phoenix', 0, 9, 8, '#ff9040', 1.8), fx('hoa_blast', 'son', 0, 3), sound('hit_hoa'), shake(0.5), wait(0.7), say('braziers_done'), wait(0.5), b0('disperse', 1.2), back()],
  power_ab_glide: [face, look('', 0, 4, 1.2, -0.25), fx('glide_open', 'son', 0, 1), sound('son_glide'), swarm('butterfly', 0, 6, 6, '#ffa860', 2.2), say('power_glide'), b0('disperse', 0.7), back(0.5)],
  power_ab_hoa: [face, look('', 0, 4, 1.2, -0.25), swarm('sun', 0, 6, 7, '#ffb040', 2.6), say('power_hoa'), shake(0.8), fx('solar_burst', 'son', 0, 0), fx('hoa_ult', 'son', 0, 0), b0('disperse', 0.6), back(0.5)],
  phuong_wake: [look('', 0, 20, 1.6, 0.1), sound('scene_heart'), swarm('phoenix', 0, 16, 13, '#ff8c40', 1.8), wait(1.9), title('Hỏa Phượng|Ngọn lửa đầu tiên của loài người'), wait(1.8), b0('disperse', 0.6), say('phuong_intro'), back(0.5), boss('raise'), wait(0.6), qte('SHIFT', 'Cánh lửa quạt xuống! Lướt!'), dash(1), boss('drop'), wait(0.7), boss('rest')],
  phuong_phase2: [look('head', 0, -4, 1.1, 0), boss('roar'), say('phuong_phase2'), back(0.4), qte('SPACE', 'Một!'), jump, fx('hoa_slash', 'son', 0, 0), wait(0.45), qte('SPACE', 'Hai!'), jump, fx('hoa_slash', 'son', 0, 0), wait(0.9), qte('SHIFT', 'Nghỉ! Lướt qua!'), dash(1), wait(0.3)],
  phuong_phase3: [look('head', 0, -4, 1.1, 0), boss('roar'), say('phuong_phase3'), back(0.4), sound('hazard_lava'), qte('MASH', 'Gió lửa thổi bay! Bám vào sàn!'), fx('hoa_blast', 'son', 0, 1), shake(1.1), wait(0.35), qte('SPACE', 'Một!'), jump, wait(0.45), qte('SPACE', 'Hai!'), jump, wait(0.6), boss('rest')],
  phuong_finish: [look('core', 0, 0, 1, -0.1), qte('J', 'Lớp than cuối cùng! Chém!'), strike, fx('thuy_ult', 'core', 0, 0), shake(0.6), wait(0.35), qte('J', 'Nhát nữa!'), strike, fx('shatter_hoa', 'core', 0, 1), shake(0.8), wait(0.35), qte('MASH', 'Ôm lấy ngọn lửa!'), fx('react_tempered', 'core', 0, 0), shake(1.2), wait(0.6), say('phuong_end'), sound('scene_heart'), wait(0.6)],
};
export const endings = [{ id: 'hoa', shots: [
  { shot: 'light_hoa', text: 'Lõi Hỏa nằm lại giữa tro. Ngọn núi thở ra lần cuối, và lần đầu tiên sau mười hai năm, khói tan.' },
  { shot: 'valley_hoa', text: 'Đêm đó có một bông pháo nở kín bầu trời. Người thợ già đứng dưới, giữ đúng lời hứa với một xóm không còn ai.' }] }];
