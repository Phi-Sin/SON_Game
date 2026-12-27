// Cốt truyện chương 4, vùng Thủy: "Dòng Sông Quên Biển". Cùng dạng với story.mjs.
// Megalodon là thần hộ thành: khi thành phố chìm, nó giữ mái vòm khí cho dân tới hơi cuối cùng. Lõi Thủy làm nó tưởng ngoài kia vẫn còn bão.
import { look, say, wait, back, swarm, fx, shake, sound, qte, boss, title, dash, strike, jump, face, wonder, meet, npc, st, tip } from './story.mjs';
const L = 'Lép', S = 'SON', U = 'Lưu', T = 'Ngọc Trai', D = 'Người Gác Đèn', V = 'Megalodon';
const b0 = (act, t) => ({ act, t });

export const texts = {
  sign_bosuoi: 'BỜ SUỐI. Bến đò Lưu. Khách đợi đò xin ngồi ghế. Ghế gãy thì xin đứng cạnh ghế.',
  sign_thacnuoc: 'THÁC NƯỚC. Tiếng thác át mọi lời nói, nên ở đây người ta chỉ nói những điều quan trọng.',
  sign_daysau: 'ĐÁY SÂU. Hít vào một hơi. Nhớ mặt trời trông thế nào. Rồi hãy đi.',
  stele11: 'Mảnh Hồi Ức XI: "Sông không chảy ra biển vì nó muốn tới biển. Nó chảy vì phía sau có nước khác đang đợi tới lượt."',
  stele12: 'Mảnh Hồi Ức XII: "Tôi hỏi người gác đèn có buồn không. Ông ấy bảo buồn thì có, nhưng tắt đèn thì không."',
  stele13: 'Mảnh Hồi Ức XIII: "Thành phố chìm trong một đêm. Có một con cá lớn đội mái vòm trên lưng cho tới sáng. Tôi viết điều này để có người biết mà cảm ơn nó."',
  'hint.dive': 'Lặn được rồi. {A}{D}{W}{S} để bơi, {SHIFT} để lao nhanh dưới nước. Hết hơi thì tìm bong bóng khí',
  'hint.bash': 'Nhảy tới gần giọt nước lớn, giữ {L} rồi chọn hướng, thả ra để bật đi',
  'ability.HydroDash': 'Lướt Thủy Triều|Lặn được dưới nước sâu. {A}{D}{W}{S} để bơi, {SHIFT} để lao đi như cá. Dưới nước phải canh hơi thở, chạm bong bóng khí để thở lại.',
  'ability.TidalBash': 'Dội Sóng|Gần giọt nước lớn, đạn hoặc quái bay, giữ {L} để dừng lại một nhịp, chọn hướng bằng {A}{D}{W}{S} rồi thả để bật đi.',
  'ability.Thuy': 'Nguyên tố Thủy|Thủy dập được lửa, khắc quái hệ Hỏa. Hơi thở dưới nước dài gấp đôi. Vào đền phép để khảm Thủy cho vũ khí.',
  'item.core_thuy': 'Lõi Thủy|Áp vào tai nghe được tiếng sóng. Áp vào ngực thì sóng nghe lại mình.',
  'item.relic_oar': 'Mái Chèo Cũ|Tay cầm mòn đúng hình một bàn tay. Lưu ở bến đò chỉ có hai tay không.',
  'item.relic_wick': 'Bấc Đèn Biển|Ướt sũng mà ngửi vẫn thấy mùi khói. Người Gác Đèn ở miệng vực đang cần nó.',
  'exit.thuy_restored': 'Bên kia nóng tới mức nước bốc hơi hết. Hãy đưa Lõi Thủy về bến đò trước.',
  'shrine.bosuoi': 'Bến Đò', 'shrine.cuasuoi': 'Cửa suối ngầm', 'shrine.thacnuoc': 'Chân Thác', 'shrine.dinhthac': 'Đỉnh Thác', 'shrine.daysau': 'Miệng Vực', 'shrine.buongthuy': 'Buồng ấn Thủy', 'shrine.truocca': 'Trước Thành Phố Chìm',
};

export const dialogs = {
  luu_1: [
    [U, 'Đò đây. Đi đâu cũng được, miễn là đi xuôi.'], [L, 'Nhưng... làm gì có sông ạ?'], [U, 'Ừ. Tôi cũng thấy hơi cạn.'],
    [U, 'Ba đời nhà tôi chèo đò. Một sáng thức dậy, sông không chảy nữa. Nó đứng lại. Như người đi được nửa đường thì quên mất mình định đi đâu.'],
    [S, 'Anh vẫn đợi khách à?'], [U, 'Tôi đợi sông. Khách thì có rồi, cậu đấy.'],
    [U, 'Chỉ có điều tôi đánh rơi mái chèo ở mé trên, chỗ bệ đá sau vũng nước rộng. Người lái đò không có mái chèo thì chỉ là người ngồi trong thuyền thôi.'],
  ],
  luu_wait: [[U, 'Mái chèo ở trên bệ đá phía đông. Tôi với không tới. Tôi giỏi đường ngang, đường lên thì kém.']],
  luu_2: [
    [U, 'Nó đây rồi. Cậu nhìn chỗ này, ông tôi mòn một nửa, bố tôi mòn một nửa. Phần tôi mới lõm được chút xíu.'],
    [U, 'Cậu nhận cho tôi chỗ san hô này. Khách đi đò thì trả tiền cho tôi, còn cậu trả lại nghề cho tôi, tôi phải trả lại cậu.'],
    [L, 'Vậy sông chạy về đâu mất rồi ạ?'], [U, 'Xuống. Cứ đi theo tiếng thác. Nước mà quên đường thì nó toàn đi xuống.'],
  ],
  luu_3: [[U, 'Tôi đang tập chèo trên cạn. Tới giờ đi được hai gang tay.']],
  luu_meet: [[L, 'Có con thuyền đang trôi... trong không khí!'], [U, 'Bám sát mạn thuyền nhé. Tôi vừa chèo qua cái thác.', 'luu']],
  luu_4: [
    [U, 'Tôi nghe thấy sông. Nó ở dưới này, nó cuộn quanh thành phố này mà ngủ.'], [S, 'Con cá phía trước giữ nó sao?'],
    [U, 'Đừng gọi nó là quái. Đêm thành phố chìm, nó đội mái vòm lên lưng để dân có không khí mà thở. Ông tôi chở những người cuối cùng ra khỏi đây. Ông kể là nó nháy mắt chào.'],
    [U, 'Nó tưởng ngoài kia bão chưa tan. Chừng nào nó còn tưởng thế, nó sẽ còn giữ nước lại.'], [L, 'Vậy mình phải bảo nó là trời tạnh rồi!'],
  ],
  luu_5: [[U, 'Nó há miệng ra thì nhìn vào mắt nó, đừng nhìn vào răng. Răng thì nhiều lắm, đếm không kịp.']],
  luu_6: [[U, 'Nó nháy mắt với tôi. Đúng như ông kể.']],
  luu_thuy_end: [
    [U, 'Cậu nghe kìa! Nó chảy rồi! Nó nhớ ra rồi!'], [L, 'Thuyền anh nổi lên rồi kìa! Khoan, dây buộc đâu ạ?'], [U, 'Tôi có buộc bao giờ đâu. Mười hai năm nó có trôi đi đâu mất.'],
    [U, 'Lên đi, tôi chở. Khách đầu tiên thì không lấy tiền.'], [S, 'Chúng tôi phải đi về phía lửa.'],
    [U, 'Phía tây kia hả. Nóng lắm. Tôi chở được tới chỗ nước bắt đầu sôi thôi. Đoạn còn lại, cậu nhớ rằng sau lưng cậu có một dòng sông.'],
  ],
  luu_7: [[U, 'Hôm nay chở được ba con vịt với một ông già kể chuyện ma. Nghề đang lên.']],
  trai_1: [
    [T, '...'], [L, 'Chào bạn! Bạn tên gì?'], [T, '...!'], [L, 'Bạn ấy chỉ gật thôi, SON. Bạn ấy có viên ngọc trong tay kìa.'],
    [L, 'Bạn ấy chỉ vào ba cái cửa cống. Rồi lăn viên ngọc... sang bên phải. Rồi sang bên trái. Rồi dừng ở giữa.'], [T, '...!!'],
    [L, 'Gật mạnh lắm! Tớ nghĩ là mình đoán đúng rồi. Hoặc là bạn ấy đang nhảy.'],
  ],
  trai_wait: [[T, '...'], [L, 'Viên ngọc lại lăn: phải, trái, rồi giữa. Bạn ấy kiên nhẫn ghê.']],
  sluices_done: [[L, 'Nước chảy qua cả ba cửa! Thác đổ mạnh lên rồi!'], [T, '...!!!'], [L, 'Bạn ấy vỗ tay mà nước bắn hết vào tớ!']],
  trai_2: [
    [T, '...'], [L, 'Bạn ấy đưa cho cậu cái bình. Bạn ấy chỉ lên trời, rồi chỉ xuống nước, rồi chỉ vào tim.'], [S, 'Tôi hiểu.'], [L, 'Cậu hiểu á? Nghĩa là gì?'],
    [S, 'Cảm ơn.'], [T, '...!'], [L, 'Gật rồi! Sao cậu giỏi thế!'],
  ],
  trai_3: [[T, '...'], [L, 'Bạn ấy đang nghe thác. Mình đứng nghe cùng một lúc đi.']],
  trai_4: [[T, 'Chào.'], [L, 'BẠN ẤY NÓI RỒI! SON! Bạn ấy vừa NÓI!'], [T, '...'], [L, 'Thôi, một chữ cũng được. Chữ đẹp mà.']],
  den_1: [
    [D, 'Ai đó? Nói to lên. Tôi gác đèn, nên tôi nhìn xa thì giỏi, nhìn gần thì chịu.'], [S, 'Tôi là SON.'], [D, 'Con trai à. Tốt. Tôi cũng từng có một đứa ở ngoài khơi.'],
    [D, 'Đèn này tắt đúng đêm nó về. Tôi đã thắp lại mỗi đêm từ đó, nhưng bấc thì hết rồi. Tôi thắp bằng... thói quen.'],
    [L, 'Bấc đèn ở đâu ạ?'], [D, 'Rơi xuống hang ngập phía dưới. Ở đó tối, tôi biết chứ. Tại tôi mà nó tối.'],
  ],
  den_wait: [[D, 'Đáy hang ngập, chính giữa. Bơi từ bong bóng này sang bong bóng kia. Đừng vội mà cũng đừng ngắm cảnh.']],
  den_2: [
    [D, 'Bấc... Đưa đây. Tay tôi run, nhưng tay nào thắp đèn mà chẳng run.'], [L, 'Sáng rồi! Sáng xuống tận đáy luôn!'],
    [D, 'Cậu có thấy thuyền nào không? ...Thôi, không cần trả lời. Đèn đâu phải để thấy thuyền. Đèn là để thuyền thấy.'],
    [D, 'Cầm lấy viên ngọc này. Sóng đem tới, chắc là trả tiền đèn.'],
  ],
  den_3: [[D, 'Đêm qua có người nháy đèn lại với tôi. Ở tít dưới sâu. Chắc là cá. Nhưng tôi cứ chào.']],
  den_4: [[D, 'Con cá đó. Hóa ra nó nhìn thấy đèn của tôi suốt. Nó tưởng tôi giữ đèn cho nó.'], [L, 'Thế ông trả lời sao ạ?'], [D, 'Tôi bảo: ừ.']],
  thuy_rain: [[L, 'SON... mưa đang rơi lên.'], [S, 'Nó đang về trời.'], [L, 'Tớ mở miệng ra hứng mà chẳng được giọt nào. Phải trồng cây chuối mới uống được.']],
  thuy_falls: [[L, 'Con hạc nước! Nó bay ngược dòng thác kìa!'], [S, 'Nó bay về đầu nguồn.'], [L, 'Tớ chúc nó đừng quên đường. Ở đây hay quên lắm.']],
  thuy_deep: [[L, 'Cá voi! Lần này thì có nước thật rồi!'], [S, 'Nó đang hát.'], [L, 'Tớ nghe bằng bụng ấy. Nghe như "về nhà ăn cơm".']],
  thuy_flood: [[L, 'Cái gì ầm ầm thế? Đập vỡ rồi! Nước tới kìa!']],
  thuy_after: [[L, 'Ướt hết cả rồi. Tớ kêu xèo xèo luôn đây này. Đừng lo, tớ chưa tắt.']],
  power_dive: [[S, 'Nước không đẩy tôi ra nữa.'], [L, 'Cậu là lửa mà! Sao cậu không xèo?'], [S, 'Nó bảo nó nhớ có một ngọn lửa từng sưởi cho nó.']],
  power_bash: [[L, 'Cậu vừa đạp lên một giọt nước rồi bay đi!'], [S, 'Tôi mượn sức nó. Nó đang định đi hướng kia sẵn rồi.']],
  power_thuy: [[S, 'Đừng giữ. Cứ để nó đưa đi.'], [L, 'Cánh hoa màu xanh biển! Bốn cánh rồi! Cậu có mùi như... như lúc tắm xong.'], [S, 'Thơm à?'], [L, 'Ừ! Trước đó cậu có mùi khét.']],
  megalo_intro: [[V, 'BÃO... CHƯA... TAN. VÀO TRONG... ĐI.'], [L, 'Nó đang che cho mấy ngôi nhà trống kìa. Nó không biết là chẳng còn ai trong đó.']],
  megalo_phase2: [[V, 'NƯỚC... LẠI LÊN. GIỮ... LẤY... VÒM.'], [L, 'Nó há miệng kìa! Nhiều răng quá, SON ơi!']],
  megalo_phase3: [[V, 'TA... CÒN... ĐỘI ĐƯỢC. TA... CÒN...'], [L, 'Nó mệt lắm rồi mà nó không chịu buông!']],
  megalo_end: [[V, 'TRỜI... SÁNG... CHƯA?'], [S, 'Sáng rồi. Mọi người về bờ hết rồi.'], [V, 'Tốt... Lưng ta... mỏi quá.'], [L, 'Nó nháy mắt kìa, SON! Nháy lại đi, nhanh lên!']],
};

export const npcs = [
  npc('luu', U, 1.06, [ { need: 'relic_oar', unless: 'luu_done', dialog: 'luu_2', set: 'luu_done', gift: 'san_ho_thep 4,cao 2' },
    { need: 'visit_HanhLang|luu_thuyend', dialog: 'luu_loi' }, { need: 'thuy_restored', unless: 'luu_thuyend', dialog: 'luu_thuy_end', set: 'luu_thuyend' }, { need: 'luu_thuyend|luu_done', dialog: 'luu_7' }, { need: 'boss_megalo', dialog: 'luu_6' },
    { need: 'luu_here', unless: 'luu_told', dialog: 'luu_4', set: 'luu_told' }, { need: 'luu_told', dialog: 'luu_5' },
    { unless: 'luu_ask', dialog: 'luu_1', set: 'luu_ask' }, { unless: 'luu_done', dialog: 'luu_wait' }, { dialog: 'luu_3' }]),
  npc('ngoctrai', T, 1.6, [
    { need: 'thuy_restored|trai_done', dialog: 'trai_4' }, { unless: 'trai_ask', dialog: 'trai_1', set: 'trai_ask' }, { need: 'sluices', unless: 'trai_done', dialog: 'trai_2', set: 'trai_done', gift: 'flask 1' }, { unless: 'trai_done', dialog: 'trai_wait' }, { dialog: 'trai_3' }]),
  npc('gacden', D, 0.74, [ { need: 'relic_wick', unless: 'den_done', dialog: 'den_2', set: 'den_done', gift: 'ngoc_bien_sau 2,suong 2' },
    { need: 'boss_megalo|den_done', dialog: 'den_4' }, { unless: 'den_ask', dialog: 'den_1', set: 'den_ask' }, { unless: 'den_done', dialog: 'den_wait' }, { dialog: 'den_3' }]),
];
export const moreTalks = {};

export const quests = [
  { id: 'MQ-06', title: 'Dòng Sông Quên Biển', start: 'tho_restored', steps: [
    st('Qua màn nước ở bờ tây hẻm núi', 'visit_BoSuoi', 'Ngay bên trái chỗ bác Thạch đứng. Đánh bằng hệ Thổ thì nước rẽ ra.'),
    st('Học cách thở của nước', 'ab_dive', 'Đi về phía đông. Mưa tạt mạnh lắm, chờ nó ngớt rồi hãy nhảy.'),
    st('Lặn qua suối ngầm', 'visit_ThacNuoc', 'Bấm {SHIFT} dưới nước là lao nhanh. Hết hơi thì chạm vào bong bóng.'),
    st('Tìm giọt nước biết bật', 'ab_bash', 'Ngay dưới chân thác, qua cái hồ sâu.'),
    st('Bật qua từng giọt nước lên đỉnh thác, rồi xuống đáy sâu', 'visit_DaySau', 'Giữ {L} gần giọt nước, chọn hướng lên trên rồi thả. Tới đỉnh thì nhảy xuống cột nước.'),
    st('Bơi thuận dòng để hiểu hệ Thủy', 'ab_thuy', 'Hồ tròn ở cuối đáy sâu. Cứ theo mấy đốm sáng, đừng cưỡng lại dòng.'),
    st('Báo cho Megalodon là trời đã tạnh', 'boss_megalo', 'Màn lửa ở đáy sâu, Thủy dập được. Qua đó là thành phố chìm.'),
    st('Lấy Lõi Thủy', 'core_thuy', 'Buồng ngay phía sau nó.'), st('Đưa Lõi về bến đò', 'thuy_restored', 'Đi tiếp về bên phải.'),
    st('Nói chuyện với Lưu', 'luu_thuyend', 'Anh ấy ở bến đò chứ còn ở đâu nữa.')] },
  { id: 'SQ-24', title: 'Mái Chèo Ba Đời', giver: U, start: 'luu_ask', steps: [st('Tìm mái chèo trên bệ đá phía đông', 'relic_oar', 'Sau vũng nước rộng nhất, bệ đá treo ngay trên đầu.'), st('Trả mái chèo cho Lưu', 'luu_done', 'Anh ấy ngồi trong con thuyền không có sông.')] },
  { id: 'SQ-25', title: 'Ba Cửa Nước', giver: T, start: 'trai_ask', steps: [st('Mở ba cửa cống đúng thứ tự', 'sluices', 'Bên phải trước, rồi bên trái, rồi ở giữa.'), st('Quay lại gặp Ngọc Trai', 'trai_done', 'Bạn ấy đứng ngay cạnh cống, gật liên tục.')] },
  { id: 'SQ-26', title: 'Đèn Để Thuyền Thấy', giver: D, start: 'den_ask', steps: [st('Lặn xuống hang ngập tìm bấc đèn', 'relic_wick', 'Đáy hang, chính giữa. Nhớ canh hơi thở nhé.'), st('Trả bấc cho Người Gác Đèn', 'den_done', 'Ông ấy ở miệng vực, chỗ mình vừa vào.')] },
];

export const tips = [
  tip('hemnui_west', 'Nghe thấy tiếng nước không? Bên trái, sau màn nước ấy. Thổ chặn được nước.', { area: 'HemNui', need: 'thach_thoend', unless: 'visit_BoSuoi', wait: 10 }),
  tip('bosuoi1', 'Mưa. Tớ trốn vào tóc cậu nhé. Tớ là than, tớ không thích mưa lắm.', { area: 'BoSuoi', unless: 'thuy_restored', wait: 8 }),
  tip('bosuoi2', 'Quái ở đây là hệ Thủy. Đất thì chặn nước, dùng Thổ đi!', { area: 'BoSuoi', unless: 'thuy_restored', wait: 40 }),
  tip('thacnuoc1', 'Tớ phải nói to vì thác to quá! TỚ BẢO LÀ THÁC TO QUÁ!', { area: 'ThacNuoc', wait: 9 }),
  tip('thacnuoc2', 'Mấy giọt nước kia không rơi. Nó đợi cậu đấy. Lại gần rồi giữ {L}.', { area: 'ThacNuoc', need: 'ab_bash', wait: 5 }),
  tip('daysau1', 'Mấy chấm sáng quanh đầu cậu là hơi thở đấy. Tắt hết thì tớ lo lắm.', { area: 'DaySau', wait: 18 }),
  tip('thanhpho1', 'Bàn ghế vẫn còn nguyên. Có cái bát ăn dở nữa. Mình đi nhẹ thôi nhé.', { area: 'ThanhPhoChim', unless: 'boss_megalo', wait: 6 }),
  tip('megalo_died', 'Cột nước phun lên từ chỗ sàn sáng. Nó lặn thì cứ chạy vòng quanh, đừng đứng lại.', { when: 'died', area: 'ThanhPhoChim', unless: 'boss_megalo' }),
];

export const scenes = {
  wonder_thuy: [face, look('', 0, 8, 1.8, 0.45), swarm('rain', 0, 10, 14, '#a8e4ff', 3.4), wait(0.8), sound('scene_heart'), say('thuy_rain'), wait(1.2), b0('disperse', 1.6), back()],
  wonder_thac: wonder('crane', 4, 10, 11, '#b8f0ff', 'thuy_falls', { zoom: 0.3 }),
  wonder_daysau: wonder('whale', 4, 8, 11, '#80d8ff', 'thuy_deep', { zoom: 0.3 }),
  danger_thuy: [sound('scene_rumble'), shake(0.5), look('son', 6, 5, 0.9, 0.1), say('thuy_flood'), back(0.4), qte('SPACE', 'Nước tràn tới! Nhảy!'), jump, fx('thuy_splash', 'son', 0, 0), sound('water_splash'), shake(0.9), wait(0.4), qte('SHIFT', 'Khúc gỗ lao tới! Lướt!'), dash(1), fx('water_splash', 'son', 0, 0), shake(0.7), wait(0.3), qte('MASH', 'Bám lấy mỏm đá!'), sound('water_splash'), wait(0.7), say('thuy_after')],
  meet_luu: meet('luu', 'luu_meet', 'fish', '#90e0ff'),
  sluices_done: [look('', 0, 6, 1.2, 0.25), sound('gate_open'), fx('thuy_splash', 'son', 0, 2), sound('water_splash'), swarm('rain', 0, 8, 8, '#90e0ff', 1.8), wait(0.8), say('sluices_done'), wait(0.5), b0('disperse', 1.2), back()],
  power_ab_dive: [face, look('', 0, 4, 1.2, -0.25), swarm('fish', 0, 6, 6, '#80e0ff', 2.2), say('power_dive'), fx('hydro_dash', 'son', 0, 0), sound('son_dive'), b0('disperse', 0.7), back(0.5)],
  power_ab_bash: [face, look('', 0, 4, 1.2, -0.25), swarm('rain', 0, 6, 6, '#a0e8ff', 2), say('power_bash'), fx('thuy_splash', 'son', 0, 0), sound('water_splash'), jump, b0('disperse', 0.7), back(0.5)],
  power_ab_thuy: [face, look('', 0, 4, 1.2, -0.25), swarm('flower', 0, 6, 7, '#70d0ff', 2.6), say('power_thuy'), shake(0.5), fx('thuy_ult', 'son', 0, 0), b0('disperse', 0.6), back(0.5)],
  megalo_wake: [look('', 0, 18, 1.6, 0.1), sound('scene_rumble'), wait(1.9), title('Megalodon Thành Chìm|Người đội mái vòm tới sáng'), wait(1.8), say('megalo_intro'), back(0.5), boss('raise'), wait(0.6), qte('SHIFT', 'Vây nó bổ xuống! Lướt!'), dash(1), boss('drop'), sound('water_splash'), wait(0.7), boss('rest')],
  megalo_phase2: [look('head', 0, -4, 1.1, 0), boss('roar'), say('megalo_phase2'), back(0.4), qte('MASH', 'Hàm nó khép lại! Chống ra!'), shake(1), wait(0.3), qte('MASH', 'Đẩy nữa!'), shake(1.2), wait(0.3), qte('SHIFT', 'Hở rồi! Lướt ra ngoài!'), dash(1), fx('thuy_splash', 'son', 0, 0), wait(0.4)],
  megalo_phase3: [look('head', 0, -4, 1.1, 0), boss('roar'), say('megalo_phase3'), back(0.4), sound('water_splash'), qte('SPACE', 'Sóng lớn! Nhảy!'), jump, shake(0.9), wait(0.4), boss('raise'), wait(0.5), qte('SHIFT', 'Lướt!'), dash(0), boss('drop'), wait(0.6), boss('rest')],
  megalo_finish: [look('core', 0, 0, 1, -0.1), qte('J', 'Ngạnh san hô cuối cùng! Chém!'), strike, fx('tho_ult', 'core', 0, 0), shake(0.7), wait(0.35), qte('J', 'Nhát nữa!'), strike, fx('shatter_thuy', 'core', 0, 1), shake(0.8), wait(0.35), qte('MASH', 'Đỡ mái vòm giúp nó!'), fx('react_condense', 'core', 0, 0), shake(1.2), wait(0.6), say('megalo_end'), sound('scene_heart'), wait(0.6)],
};
export const endings = [{ id: 'thuy', shots: [
  { shot: 'light_thuy', text: 'Lõi Thủy tan vào dòng suối cạn. Con sông giật mình, xin lỗi vì đã ngủ quên, rồi chạy một mạch ra biển.' },
  { shot: 'valley_thuy', text: 'Có một con đò trôi ngang ngọn hải đăng. Hai bên nháy đèn chào nhau, dù trời đang sáng.' }] }];
