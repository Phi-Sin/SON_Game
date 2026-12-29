// Cốt truyện chương 3, vùng Thổ: "Dãy Núi Vạn Động". Cùng dạng với story.mjs.
// Ngọn núi ngày xưa nằm yên cho người ta ở nhờ. Cự Rết là người đào hầm giữ mạch núi; Lõi Thổ rơi vào nó, nó thôi biết đâu là nhà, đâu là đất.
import { look, say, wait, back, swarm, fx, shake, sound, qte, boss, title, dash, strike, jump, face, wonder, meet, npc, st, tip } from './story.mjs';
const L = 'Lép', S = 'SON', A = 'Thạch', G = 'Bà Gốm', C = 'Chuột Đào Hầm', V = 'Cự Rết';

export const texts = {
  sign_hemnui: 'HẺM NÚI. Đi sát vách khi có gió. Gió ở đây không xấu tính, nó chỉ không nhìn thấy ai.',
  sign_samac: 'SA MẠC NUỐT TIẾNG. Hãy nói nhỏ. Cát nghe được bước chân, và có thứ dưới cát nghe được cát.',
  sign_moquang: 'MỎ QUẶNG SỐ 1. Hôm nay: 0 tai nạn. (Con số 0 được sơn lại rất nhiều lần.)',
  stele8: 'Mảnh Hồi Ức VIII: "Người miền núi không xây nhà. Họ hỏi xin ngọn núi một chỗ, rồi đợi. Có khi đợi ba đời mới có câu trả lời. Câu trả lời luôn là: vào đi."',
  stele9: 'Mảnh Hồi Ức IX: "Tôi đã đo cơn đói của Bacterian. Nó không có đáy. Nhưng tôi cũng đo được một thứ nữa: chúng luôn chừa lại những chỗ có người đang hát."',
  stele10: 'Mảnh Hồi Ức X: "Muốn đất giữ lấy mình thì phải đứng yên lúc nó rung. Con trai tôi đứng được bốn giây. Tôi vỗ tay như thể nó vừa dời được một quả núi."',
  'hint.slam': 'Nền đá nứt kìa. Nhảy lên rồi giữ {S} và bấm {SHIFT} để dậm xuống cho nó vỡ',
  'hint.pillar': 'Đứng lên bệ hổ phách, giữ {S} và bấm {SHIFT} để dựng cột đá nâng mình lên',
  'ability.SeismicSlam': 'Dậm Địa Chấn|Đang ở trên không, giữ {S} và bấm {SHIFT} để lao thẳng xuống. Phá được nền đá nứt, hất văng quái xung quanh.',
  'ability.AmberPillar': 'Cột Hổ Phách|Đang đứng trên đất, giữ {S} và bấm {SHIFT} để dựng một cột đá dưới chân. Cột đứng được sáu giây, đứng trên đầu cột mà nhảy tiếp.',
  'ability.Tho': 'Nguyên tố Thổ|Thổ chặn được nước, khắc quái hệ Thủy. Vào đền phép, mở Chế tạo rồi bấm {E} để khảm Thổ cho vũ khí.',
  'item.core_tho': 'Lõi Thổ|Nặng bằng một ngọn núi, và nằm gọn trong lòng bàn tay. Nó đã thôi run.',
  'item.relic_shard': 'Mảnh Bình Gốm|Men màu trời chiều, cạnh vỡ còn sắc. Bà Gốm ở hang gió đang gom đủ ba mảnh.',
  'item.relic_map1': 'Nửa Tấm Bản Đồ|Vẽ bằng than, chỗ nào cũng ghi "có lẽ". Chuột Đào Hầm ở đầu hẻm núi đang tìm nó.',
  'item.relic_map2': 'Nửa Bản Đồ Còn Lại|Ở góc có hình trái tim bị gạch đi, rồi vẽ lại. Chuột Đào Hầm chắc sẽ mừng lắm.',
  'exit.moc_restored': 'Vách đá phía đông vẫn đóng chặt. Phải đưa Lõi Mộc về đồng cỏ trước đã.',
  'exit.tho_restored': 'Bên kia là tiếng nước, nhưng đất dưới chân còn run. Hãy đưa Lõi Thổ về trước.',
  'shrine.hemnui': 'Hẻm Núi', 'shrine.hanggio': 'Hang Gió', 'shrine.samac': 'Sa Mạc', 'shrine.mieumo': 'Miệng mộ cổ', 'shrine.moquang': 'Cửa Mỏ', 'shrine.tangtoi': 'Trên tầng tối', 'shrine.truocret': 'Trước Lòng Núi',
};

export const dialogs = {
  chuot_1: [
    [C, 'Đứng lại! Cậu đang giẫm lên... à không, chỗ đó chỉ là đất thôi. Cứ giẫm.'], [L, 'Bạn đang tìm gì à?'],
    [C, 'Bản đồ của tôi! Ba mươi năm đào hầm, tôi vẽ hết vào một tấm giấy. Rồi gió thổi nó làm đôi. Không phải rách làm đôi đâu nhé. Thổi. Mỗi nửa một hướng.'],
    [S, 'Trên bản đồ có gì?'], [C, 'Đường về nhà. Tôi đào giỏi quá nên tôi không biết mình đang ở đâu nữa.'],
    [C, 'Một nửa bay qua vực gai, nửa kia rơi xuống mỏ. Tôi sẽ đợi ở mỏ. Tôi biết đường tới mỏ, vì chỗ nào đào xuống mãi thì cũng ra mỏ.'],
  ],
  chuot_wait: [[C, 'Một nửa ở cái bệ treo bên kia vực gai. Nửa kia ở tầng tối của mỏ. Tôi ngửi thấy mùi than của chính tôi.']],
  chuot_2: [
    [C, 'Hai nửa! Để tôi ghép... Khoan. Sao nhà tôi lại nằm ngay dưới chân tôi thế này?'], [L, 'Vậy là bạn đứng trên nóc nhà mình suốt à?'],
    [C, 'Ba năm. Tôi đã gõ xuống sàn suốt ba năm và tự trả lời "ai đấy" bằng giọng của mình.'],
    [C, 'Cầm lấy, chỗ quặng này tôi giấu cho ngày tìm được nhà. Và tôi nợ cậu một cái hầm. Loại hầm đẹp nhất.'],
  ],
  chuot_3: [[C, 'Tôi đang đào một cái cửa sổ. Dưới đất thì cửa sổ nhìn ra đất, nhưng mà là đất nhìn đẹp.']],
  chuot_meet: [[L, 'Sàn nhà đang phồng lên kìa!'], [C, 'Bụp! Hầm đẹp nhất, như đã hứa. Đường tắt tới tận đây.', 'chuot']],
  chuot_4: [
    [C, 'Con rết ở trong kia ngày xưa là sếp của tôi đấy. Đội trưởng đội đào hầm. Nó đào chậm, vì nó đi vòng qua mọi tổ kiến.'],
    [S, 'Chuyện gì đã xảy ra với nó?'], [C, 'Lõi Thổ rơi trúng lưng nó. Từ đó nó nghe thấy mọi bước chân trên cả dãy núi, cùng một lúc. Cậu thử nghĩ xem cậu có ngủ được không.'],
    [C, 'Khi nó lặn xuống, đừng nhìn nó. Nhìn đất. Đất gợn ở đâu thì nó lên ở đó.'],
  ],
  chuot_5: [[C, 'Sếp thích im lặng. Nên cậu đánh thì đánh, nhưng nhớ đừng hét.']],
  chuot_6: [[C, 'Sếp ngủ rồi. Lần đầu tiên sau mười hai năm. Tôi sẽ đứng đây suỵt bất cứ ai đi qua.']],
  gom_1: [
    [G, 'Nhấc chân cao lên một chút, cháu. Dưới sàn toàn là mảnh của bà.'], [L, 'Bà vỡ ạ?!'], [G, 'Cái bình của bà vỡ. Bà thì mới chỉ rạn thôi.'],
    [G, 'Ngày núi bắt đầu run, mọi thứ trên kệ đi xuống sàn cùng một lúc. Bà vá được hết. Chỉ còn một cái bình, thiếu ba mảnh, cát cuốn ra sa mạc mất rồi.'],
    [S, 'Cái bình đó quan trọng lắm sao?'], [G, 'Không. Nó méo. Nhưng nó là cái đầu tiên con gái bà nặn.'],
  ],
  gom_wait: [[G, 'Ba mảnh men màu trời chiều. Một mảnh mắc trên bệ đá, một mảnh ở trên vách, một mảnh dưới ngôi mộ cổ.']],
  gom_2: [
    [G, 'Để yên cho bà... Đấy. Khít rồi.'], [L, 'Nhưng vẫn nhìn thấy vết nứt mà bà?'], [G, 'Bà tô vàng vào đấy. Chỗ nào từng vỡ mà lành lại được thì nên cho người ta nhìn thấy.'],
    [G, 'Bình này không cắm hoa đâu, méo thế thì hoa đổ. Bà đựng nhựa hoa cho cháu. Cầm lấy, đi đường xa.'],
  ],
  gom_3: [[G, 'Đất sét nhớ dai lắm. Ấn tay vào một lần là nó giữ dấu tay cháu cả nghìn năm.']],
  gom_4: [[G, 'Núi thôi run rồi. Bà vừa đặt một cái bình lên kệ, rồi đứng nhìn nó cả buổi. Nó không rơi. Đẹp thật.']],
  thach_home1: [[L, 'Cát đang tự xếp thành cửa kìa!'], [A, 'Cháu... tới... trước ta. Ta... đã nói... mà.', 'thach']],
  thach_5: [
    [A, 'Đây... là nhà ta. Ta... đi từ đại tàn tích... về đây. Mất... một mùa.'], [L, 'Bọn cháu đi có mấy hôm!'], [A, 'Vội... thì... không thấy đường.'],
    [S, 'Trong mỏ tối quá.'], [A, 'Đèn mỏ... chạy bằng... cân. Ba tảng đá. Nhẹ... trước. Nặng... sau. Đặt đúng... thì sáng.'],
    [A, 'Ta không tự làm được. Ta mà bước lên cân... thì cân... hỏng.'],
  ],
  thach_wait2: [[A, 'Nhẹ nhất... có một chấm... hổ phách. Nặng nhất... có ba. Ta... đợi.']],
  weights_done: [[L, 'Đèn sáng! Từng cái một, xuống tận dưới đáy luôn!'], [A, 'Ngày xưa... mỗi ngọn đèn... là một người thợ. Họ... về... rồi.']],
  thach_6: [
    [A, 'Sáng... rồi. Cháu cầm... cái này. Bình... của người thợ cuối cùng. Anh ấy... để lại... cho người thắp đèn.'],
    [A, 'Dưới kia có ấn Thổ. Nó sẽ rung. Cháu... đừng đánh nó. Nhảy... khi sóng tới. Đứng... khi sóng qua.'],
  ],
  thach_7: [[A, 'Con rết... là bạn ta. Nó gãi lưng... cho núi. Ta nhớ... tiếng chân nó. Nhiều... chân lắm.']],
  thach_8: [
    [A, 'Nó... nằm yên rồi à.'], [S, 'Nó chỉ ngủ thôi.'], [A, 'Tốt. Ta sẽ ngồi... cạnh nó. Ta... giỏi... việc đó.'],
    [L, 'Ông ngồi bao lâu ạ?'], [A, 'Không... lâu. Một... hai trăm năm.'],
  ],
  thach_tho_end: [
    [A, 'Cháu nghe... không?'], [L, 'Cháu có nghe thấy gì đâu?'], [A, 'Đúng. Im... lặng. Mười hai năm... ta mới được nghe lại... nó.'],
    [A, 'Có một dòng sông... phía tây. Nó từng chảy ngang chân ta... và kể chuyện biển. Lâu rồi... nó không kể nữa.'],
    [S, 'Chúng tôi sẽ đi tìm nó.'], [A, 'Đi... chậm thôi. À không. Cháu... cứ... vội đi. Ta... quen rồi.'],
  ],
  thach_9: [[A, 'Màn nước ở bờ tây... Thổ thì chặn được nước. Cháu đi đi. Ta trông... núi.']],
  tho_city: [[L, 'Cát đang mọc lên! Tháp kìa, cửa sổ kìa, có cả dây phơi quần áo!'], [S, 'Một thành phố.'], [L, 'Nó dựng trong có một phút... rồi nó lại tan mất. Chắc cát đang nằm mơ.']],
  tho_whale: [[L, 'Cá voi! Cá voi bằng cát, bơi dưới cồn cát!'], [S, 'Ngày xưa ở đây là biển.'], [L, 'Vậy là cát cũng nhớ. Cái gì cũng nhớ hết. Mình cũng nên nhớ gì đó, SON ạ.']],
  tho_lamps: [[L, 'Bánh răng ánh sáng... Là cái thang máy của mỏ! Nó đang đưa mấy đốm sáng lên trên.'], [S, 'Ca cuối cùng đang về nhà.'], [L, 'Chào các bác! Các bác về cẩn thận!']],
  tho_rock: [[L, 'Trên đầu! Đá lăn!']],
  tho_after: [[L, 'Đá ở đây lăn mà chẳng xin lỗi ai cả. Trừ bác Thạch.']],
  power_slam: [[S, 'Chân tôi nặng quá.'], [L, 'Nặng tốt hay nặng xấu?'], [S, 'Như thể cả mặt đất đang đứng về phía tôi.'], [L, 'Vậy là nặng tốt!']],
  power_pillar: [[L, 'Đất vừa nâng cậu lên! Như bố nâng con ấy!'], [S, 'Nó bảo là cứ đứng lên vai nó.']],
  power_tho: [[S, 'Nó rung, tôi đứng. Rồi nó thôi rung.'], [L, 'Cánh hoa màu hổ phách! Cậu có mùi như mái nhà lúc trời mưa.'], [S, 'Mái nhà của ai?'], [L, 'Của mình. Tớ nghĩ thế. Bao giờ mình có mái nhà.']],
  ret_intro: [[V, 'BƯỚC... CHÂN. BƯỚC CHÂN. BƯỚC CHÂN. BƯỚC CHÂN.'], [L, 'Nó bịt tai bằng hai chục cái chân kìa. SON, nó ồn trong đầu quá.']],
  ret_phase2: [[V, 'IM. IM ĐI. TẤT CẢ... IM ĐI.'], [L, 'Nó sắp cuộn mình quét cả phòng đấy!']],
  ret_phase3: [[V, 'ĐÀO XUỐNG. XUỐNG NỮA. Ở DƯỚI... CHẮC LÀ YÊN.'], [L, 'Nó kéo cả mình xuống theo! Bám lấy lưng nó!']],
  ret_end: [[V, 'NGHE... NÀY.'], [S, 'Tôi không nghe thấy gì.'], [V, 'Đúng... rồi. Không... gì cả. Hay... quá.'], [L, 'Nó cuộn lại ngủ rồi. Suỵt.']],
};

export const npcs = [
  npc('chuot', C, 1.4, [ { need: 'relic_map1|relic_map2', unless: 'chuot_done', dialog: 'chuot_2', set: 'chuot_done', gift: 'quang_sau 4,cuong 1' },
    { need: 'tho_restored|chuot_done', dialog: 'chuot_3' }, { need: 'boss_ret', dialog: 'chuot_6' }, { need: 'chuot_here', unless: 'chuot_told', dialog: 'chuot_4', set: 'chuot_told' }, { need: 'chuot_told', dialog: 'chuot_5' },
    { unless: 'chuot_ask', dialog: 'chuot_1', set: 'chuot_ask' }, { unless: 'chuot_done', dialog: 'chuot_wait' }, { dialog: 'chuot_3' }]),
  npc('bagom', G, 0.86, [
    { need: 'tho_restored|gom_done', dialog: 'gom_4' }, { unless: 'gom_ask', dialog: 'gom_1', set: 'gom_ask' },
    { need: 'relic_shard1|relic_shard2|relic_shard3', unless: 'gom_done', dialog: 'gom_2', set: 'gom_done', gift: 'flask 1' }, { unless: 'gom_done', dialog: 'gom_wait' }, { dialog: 'gom_3' }]),
];
export const moreTalks = {
  thach: [ { need: 'weights', unless: 'thach_lamp', dialog: 'thach_6', set: 'thach_lamp', gift: 'suong 2,ho_phach 3' },
    { need: 'tho_restored', unless: 'thach_thoend', dialog: 'thach_tho_end', set: 'thach_thoend' }, { need: 'thach_thoend', dialog: 'thach_9' },
    { need: 'boss_ret', dialog: 'thach_8' }, { need: 'thach_home', unless: 'thach_weigh', dialog: 'thach_5', set: 'thach_weigh' }, { need: 'thach_lamp', dialog: 'thach_7' }, { need: 'thach_weigh', dialog: 'thach_wait2' },
  ],
};

export const quests = [
  { id: 'MQ-05', title: 'Dãy Núi Vạn Động', start: 'moc_restored', steps: [
    st('Phá vách đá phía đông Đồng Cỏ Lớn', 'visit_HemNui', 'Vách đá ở ngay bên phải chỗ Mien đứng. Đánh bằng hệ Mộc thì nó nứt ra.'),
    st('Nhận sức nặng của núi', 'ab_slam', 'Qua vực gai rồi đi mãi về phía đông. Gió lên thì đứng sát vách, gió lặng thì chạy.'),
    st('Dậm vỡ nền đá nứt, tìm lối ra sa mạc', 'visit_SaMac', 'Nhảy lên, giữ {S} rồi bấm {SHIFT}. Rơi xuống hang gió thì đi về bên phải.'),
    st('Tìm bệ hổ phách', 'ab_pillar', 'Qua mấy vũng cát lún. Đừng đứng lên cát sẫm màu, nó nuốt đấy.'),
    st('Vào mỏ qua ngôi mộ cổ', 'visit_MoQuang', 'Vách cao thì tìm bệ hổ phách, giữ {S} bấm {SHIFT} để dựng cột rồi nhảy lên.'),
    st('Đứng vững trước ấn Thổ', 'ab_tho', 'Xuống tận đáy mỏ. Sóng tới thì nhảy, sóng qua thì đứng.'),
    st('Đưa Cự Rết vào giấc ngủ', 'boss_ret', 'Màn nước ở đáy mỏ, Thổ chặn được. Nó lặn thì nhìn đất gợn mà tránh.'),
    st('Lấy Lõi Thổ', 'core_tho', 'Buồng ngay phía sau nó.'), st('Đưa Lõi về hẻm núi', 'tho_restored', 'Đi tiếp về bên phải, có ánh sáng đưa mình về.'),
    st('Nói chuyện với Thạch', 'thach_thoend', 'Bác ấy đứng ở đầu hẻm núi. Bác ấy bảo sẽ đợi, mà bác ấy đợi thì giỏi lắm.')] },
  { id: 'SQ-21', title: 'Bản Đồ Của Có Lẽ', giver: C, start: 'chuot_ask', steps: [st('Tìm nửa bản đồ bên kia vực gai', 'relic_map1', 'Cái bệ đá treo ngay sau hố gai rộng. Nhảy ba bước là tới.'), st('Tìm nửa bản đồ ở tầng tối của mỏ', 'relic_map2', 'Tầng giữa của Mỏ Quặng, chỗ tối nhất.'), st('Trả bản đồ cho Chuột Đào Hầm', 'chuot_done', 'Bạn ấy ngồi ngay trong tầng tối, tự nói chuyện một mình.')] },
  { id: 'SQ-22', title: 'Cái Bình Méo', giver: G, start: 'gom_ask', steps: [st('Tìm ba mảnh gốm ngoài sa mạc', 'relic_shard1|relic_shard2|relic_shard3', 'Một trên bệ đá sau cồn cát, một trên vách bệ hổ phách, một dưới mộ cổ.'), st('Đem về cho Bà Gốm', 'gom_done', 'Bà ở hang gió, dưới nền đá nứt của hẻm núi.')] },
  { id: 'SQ-23', title: 'Ngọn Đèn Của Người Thợ', giver: A, start: 'thach_weigh', steps: [st('Đánh ba tảng đá theo thứ tự nhẹ tới nặng', 'weights', 'Đếm chấm hổ phách: một, hai, ba.'), st('Báo cho Thạch', 'thach_lamp', 'Bác ấy ở ngay cửa mỏ.')] },
];

export const tips = [
  tip('dongco_east', 'Phía đông có vách đá, cậu ngửi mà xem, mùi như gạch nung. Mộc phá được đá đấy.', { area: 'DongCo', need: 'mien_mocend', unless: 'visit_HemNui', wait: 10 }),
  tip('hemnui1', 'Gió ở đây có giờ giấc hẳn hoi. Nó thổi một lúc rồi nghỉ. Mình đi lúc nó nghỉ.', { area: 'HemNui', unless: 'tho_restored', wait: 9 }),
  tip('hemnui2', 'Quái ở đây là hệ Thổ. Rễ cây thì xuyên được đá, dùng Mộc đi!', { area: 'HemNui', unless: 'tho_restored', wait: 45 }),
  tip('hemnui3', 'Đứng trên núi mà không thấy núi run, lạ thật. Tớ lại thấy hơi nhớ.', { area: 'HemNui', need: 'tho_restored', wait: 6 }),
  tip('samac1', 'Cát sẫm màu là cát lún. Cát nhạt màu là cát ngoan.', { area: 'SaMac', wait: 8 }),
  tip('samac2', 'Cột đá chỉ đứng được một lúc thôi. Lên tới nơi là nhảy ngay nhé!', { area: 'SaMac', need: 'ab_pillar', wait: 5 }),
  tip('moquang1', 'Tối quá. Tớ sáng hết cỡ rồi mà vẫn chỉ thấy mỗi cậu. Thôi, thế cũng được.', { area: 'MoQuang', unless: 'weights', wait: 25 }),
  tip('moquang2', 'Dưới này có ai gõ. Cộc, cộc. Hay là tim tớ nhỉ?', { area: 'MoQuang', need: 'ab_tho', wait: 7 }),
  tip('longnui1', 'Nghe kìa, nhiều chân lắm. Tớ đếm tới bốn mươi rồi bị loạn.', { area: 'LongNui', unless: 'boss_ret', wait: 3 }),
  tip('ret_died', 'Nó lặn xuống thì đừng đứng yên một chỗ. Đất gợn ở đâu là chạy khỏi chỗ đó.', { when: 'died', area: 'LongNui', unless: 'boss_ret' }),
];

export const scenes = {
  wonder_tho: [face, look('', 4, 8, 1.8, 0.4), sound('scene_rumble'), swarm('city', 4, 11, 13, '#ffd890', 3.2), wait(0.8), sound('scene_heart'), say('tho_city'), wait(1), b0('disperse', 1.6), back()],
  wonder_samac: wonder('whale', 4, 10, 13, '#ffcf80', 'tho_whale', { zoom: 0.35 }),
  wonder_moquang: wonder('gear', 4, 8, 7, '#ffc860', 'tho_lamps', { zoom: 0.15 }),
  danger_tho: [sound('quake'), shake(0.5), look('son', 2, 9, 0.9, 0.1), shake(0.7), say('tho_rock'), back(0.4), qte('SHIFT', 'Đá lăn xuống! Lướt!'), dash(1), fx('boss_slam', '', 0, 0), sound('boss_slam'), shake(1.2), wait(0.35), qte('SPACE', 'Tảng thứ hai! Nhảy!'), jump, fx('shatter_tho', '', 0, 1), shake(0.8), wait(0.8), say('tho_after')],
  meet_thach_home: meet('thach', 'thach_home1', 'city', '#e8c070').filter((q) => q.act !== 'reveal').map((q) => (q.act === 'look' && q.who === 'thach' ? look('', 0, 5, 1.3, -0.1) : q.act === 'flag' ? { ...q, key: 'thach_home' } : q)),
  meet_chuot: meet('chuot', 'chuot_meet', 'gear', '#d8a860'),
  weights_done: [look('', 0, 5, 1.2, 0.2), sound('gate_open'), swarm('gear', 0, 8, 6, '#ffc860', 1.8), wait(0.9), swarm('sun', 0, 9, 7, '#ffe0a0', 1.8), say('weights_done'), wait(0.6), b0('disperse', 1.2), back()],
  power_ab_slam: [face, look('', 0, 4, 1.2, -0.25), swarm('gear', 0, 6, 5, '#ffc870', 2), say('power_slam'), shake(0.8), fx('slam_impact', 'son', 0, 0), sound('son_slam'), b0('disperse', 0.6), back(0.5)],
  power_ab_pillar: [face, look('', 0, 4, 1.2, -0.25), fx('pillar_rise', 'son', 0, 0), swarm('city', 0, 6, 6, '#ffb850', 2), shake(0.5), say('power_pillar'), b0('disperse', 0.7), back(0.5)],
  power_ab_tho: [face, look('', 0, 4, 1.2, -0.25), swarm('flower', 0, 6, 7, '#ffc040', 2.6), say('power_tho'), shake(0.8), fx('tho_ult', 'son', 0, 0), b0('disperse', 0.6), back(0.5)],
  ret_wake: [look('', 0, 18, 1.6, 0.1), sound('scene_rumble'), shake(0.6), wait(1.9), title('Cự Rết Lòng Núi|Kẻ nghe thấy mọi bước chân'), wait(1.8), say('ret_intro'), back(0.5), boss('raise'), wait(0.6), qte('SHIFT', 'Càng nó bổ xuống! Lướt!'), dash(1), boss('drop'), wait(0.6), qte('SPACE', 'Sóng đất! Nhảy!'), jump, wait(0.5), boss('rest')],
  ret_phase2: [look('head', 0, -4, 1.1, 0), boss('roar'), say('ret_phase2'), back(0.4), qte('SPACE', 'Thân nó quét ngang! Nhảy!'), jump, shake(0.8), wait(0.4), qte('SHIFT', 'Nó quét ngược lại! Lướt!'), dash(0), wait(0.3)],
  ret_phase3: [look('head', 0, -4, 1.1, 0), boss('roar'), say('ret_phase3'), back(0.4), sound('quake'), shake(1), qte('MASH', 'Nó đang chui xuống! Bám chặt lưng nó!'), fx('shatter_tho', 'son', 0, 1), shake(1.1), wait(0.35), qte('MASH', 'Đá quệt ngang người! Đừng buông!'), shake(1.2), wait(0.35), qte('SPACE', 'Nó trồi lên! Nhảy khỏi lưng nó!'), jump, wait(0.4), boss('rest')],
  ret_finish: [look('core', 0, 0, 1, -0.1), qte('J', 'Đốt giáp cuối cùng hở rồi! Chém!'), strike, fx('moc_ult', 'core', 0, 0), shake(0.6), wait(0.35), qte('J', 'Nhát nữa!'), strike, fx('shatter_tho', 'core', 0, 1), shake(0.8), wait(0.35), qte('MASH', 'Rút Lõi ra khỏi lưng nó!'), fx('react_bloom', 'core', 0, 0), shake(1.2), wait(0.6), say('ret_end'), sound('scene_heart'), wait(0.6)],
};
function b0(act, t) { return { act, t }; }
export const endings = [{ id: 'tho', shots: [
  { shot: 'light_tho', text: 'Lõi Thổ chìm vào lòng núi. Dãy núi duỗi lưng, kêu răng rắc một lượt từ đầu tới cuối, rồi nằm yên.' },
  { shot: 'valley_tho', text: 'Trong một cái hang, có bà cụ đặt chiếc bình méo lên kệ. Lần này nó ở lại trên đó.' }] }];
