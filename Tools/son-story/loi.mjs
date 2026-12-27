// Chương cuối: "Tâm Địa Cầu". Lép biết mình là ai. Hỗn Mang Lõi là cơn đói của Bacterian mặc giáp của cả năm nguyên tố.
import { look, say, wait, back, swarm, fx, shake, sound, qte, boss, title, dash, strike, jump, face, wonder, npc, st, tip } from './story.mjs';
const L = 'Lép', S = 'SON', V = 'Hỗn Mang Lõi';
const b0 = (act, t) => ({ act, t });

export const texts = {
  sign_hanhlang: 'HÀNH LANG VỰC SÂU. (Không có chữ nào khác. Chỉ có năm dấu bàn tay, và một dấu bé xíu ở giữa.)',
  stele17: 'Mảnh Hồi Ức XVII: "Tôi gieo năm cánh hoa vào năm vùng đất, để chúng lớn lên cùng những người ở đó. Hạt thứ sáu tôi giữ lại trong túi áo. Nó lép. Tôi lại càng thương nó."',
  stele18: 'Mảnh Hồi Ức XVIII: "Bacterian không ác. Chúng đói. Chúng ta đã đốt cả hành tinh để không ai phải đói, trừ chính hành tinh. Con trai, nếu con đọc được dòng này: đừng thắng nó. Hãy cho nó ăn."',
  'item.core_loi': 'Trái Tim Trái Đất|Một nụ hoa khép kín. Ở giữa còn trống một chỗ, bé bằng đốm than.',
  'shrine.hanhlang': 'Hành Lang Vực Sâu', 'shrine.giuahanhlang': 'Giữa hành lang', 'shrine.truochonmang': 'Trước Tâm Lõi',
};

export const dialogs = {
  mien_loi: [[  'Mien', 'Tôi đi cùng rễ cây xuống được tới đây thôi. Cả khu rừng gửi cho cậu một câu: cứ thở đều.']],
  thach_loi: [['Thạch', 'Ta... chạy đấy. Lần đầu... trong đời. Đừng... kể ai. Cháu... đứng vững nhé.']],
  luu_loi: [['Lưu', 'Sông nào rồi cũng xuống tới đây cả. Lúc về, cậu cứ xuôi theo tôi. Tôi đợi. Tôi quen đợi rồi.']],
  nhat_loi: [['Nhật', 'Con phượng nằm trong áo tôi này, nó đòi đi. Hai cái que, một đêm. Cậu nhớ chưa?']],
  oru_loi: [['Lão Oru', 'Cậu về rồi. Em gái ta gieo một bông hoa xuống đáy Trái Đất, và ta cứ tưởng nó gieo cho Trái Đất.'], ['Lão Oru', 'Nó gieo cho cậu đấy. Để cậu có chỗ mà về.']],
  loi_flower: [[L, 'Năm bông hoa ánh sáng... Mỗi bông một màu. Chúng nó xoay quanh một chỗ trống kìa.'], [S, 'Thiếu nhụy hoa.'], [L, 'Ừ... Bé nhỉ, chỗ trống ấy. Bé bằng tớ.']],
  lep_core: [
    [L, 'SON này. Dừng lại chút được không?'], [L, 'Tớ nghĩ ra rồi. Hạt thứ sáu ấy. Cái hạt lép trong túi áo ấy.'], [S, 'Là cậu.'],
    [L, 'Tớ cứ tưởng tớ là đốm than rơi ra lúc cậu nở. Hóa ra tớ là chỗ mà mấy cánh hoa phải mọc quanh.'],
    [L, 'Tớ sợ lắm. Bé Hạt bảo nứt ra thì hơi nhột. Nhưng tớ không sợ nhột. Tớ sợ... xong rồi thì cậu đi một mình.'],
    [S, 'Tôi chưa bao giờ đi một mình.'], [L, '...Ừ. Ừ nhỉ. Vậy đi thôi. Đi nhanh kẻo tớ đổi ý.'],
  ],
  honmang_intro: [[V, 'ĐÓI.'], [L, 'Nó mặc giáp của cả năm vùng. Nó ăn mà chẳng no được cái gì cả.'], [S, 'Giáp nó đổi màu thì mình đổi vũ khí.']],
  honmang_phase2: [[V, 'NỮA. NỮA. NỮA.'], [L, 'Nó bắt chước con vượn! Rồi con rết! Mình đánh mấy con này rồi, mình biết hết!']],
  honmang_phase3: [[V, 'KHÔNG... ĐẦY. KHÔNG BAO GIỜ... ĐẦY.'], [L, 'Mẹ cậu bảo đừng thắng nó. SON... tớ biết phải làm gì rồi.']],
  honmang_end: [
    [V, 'CÁI... GÌ... ĐÂY?'], [S, 'Một bông hoa. Cho ngươi.'], [V, 'KHÔNG... ĂN... ĐƯỢC.'], [L, 'Không phải để ăn đâu. Để ngửi thôi. Thử đi, thơm lắm.'],
    [V, '...'], [V, 'À... Hết... đói... rồi.'], [L, 'Nó tan ra thành phấn hoa kìa...'],
  ],
  five_petals: [
    [L, 'Đấy. Chỗ của tớ.'], [S, 'Cậu có chắc không?'], [L, 'Không. Nhưng tớ có mặt.'],
    [L, 'Nứt rồi này... Nhột thật! Ha ha! Bé Hạt nói đúng!'], [L, 'SON ơi, tớ thấy hết! Mien đang tưới cây! Bác Thạch vừa bước một bước! Anh Lưu chở vịt!'],
    [L, 'Tớ để lại đây một nửa thôi nhé. Trong này chật, mà nửa kia thì đã hứa đi với cậu rồi.'], [S, '...Cảm ơn cậu, Lép.'], [L, 'Tớ hết lép rồi! À mà cứ gọi tớ là Lép. Tớ quen rồi.'],
  ],
  lep_loi_end: [
    [L, 'Cậu về rồi! Tớ mọc lên ở đây trước, đợi cậu nãy giờ. Tớ có HAI cái lá này, thấy không?'], [S, 'Cái thứ hai mọc lệch.'], [L, 'Lệch mới đẹp!'],
    [L, 'Mọi người bảo Trái Đất thở lại rồi. Tớ biết, vì tớ đang nằm trong ngực nó mà. Nó thở nhột lắm.'], [L, 'Giờ mình đi đâu?'],
    [S, 'Về nhà.'], [L, 'Nhà ở đâu?'], [S, 'Ở chỗ có mùi bếp lúc năm giờ chiều.'], [L, 'À! Tớ ngửi thấy rồi. Lối này!'],
  ],
  lep_loi2: [[L, 'Tớ vẫn ở đây mà. Cả ở kia nữa. Và ở dưới đó nữa. Tớ nhiều lắm.']],
};

export const npcs = [];
export const moreTalks = {
  lep: [{ need: 'loi_restored', unless: 'lep_loiend', dialog: 'lep_loi_end', set: 'lep_loiend' }, { need: 'lep_loiend', dialog: 'lep_loi2' }],
  oru: [{ need: 'loi_restored', dialog: 'oru_loi' }], mien: [{ need: 'visit_HanhLang|mien_mocend', dialog: 'mien_loi' }], thach: [{ need: 'visit_HanhLang|thach_thoend', dialog: 'thach_loi' }],
};

export const quests = [
  { id: 'MQ-08', title: 'Tâm Địa Cầu', start: 'hoa_restored', steps: [
    st('Đi xuống lòng đất từ phía tây Rừng Cháy', 'visit_HanhLang', 'Bên trái chỗ Nhật đứng. Đủ năm cánh hoa rồi, cửa sẽ mở.'),
    st('Đi hết hành lang, dùng lại mọi thứ mình đã học', 'visit_TamLoi', 'Đu dây, dậm nền nứt, dựng cột, lặn, rồi lượn. Mình làm được hết mà.'),
    st('Cho Hỗn Mang Lõi thứ nó cần', 'boss_honmang', 'Mỗi lần nó đứng dậy là đổi một hệ. Nhìn chữ hiện lên rồi đổi vũ khí khắc nó.'),
    st('Chạm vào Trái Tim Trái Đất', 'core_loi', 'Buồng ngay phía sau.'), st('Mang bông hoa trở về mặt đất', 'loi_restored', 'Đi về phía ánh sáng, bên phải.'),
    st('Tìm Lép ở vùng đất hoang ngày xưa', 'lep_loiend', 'Tớ ở ngay đầu Vùng Đất Hoang này!')] },
];

export const tips = [
  tip('rungchay_west', 'Lối xuống ở bên trái. Tớ... tớ cứ thấy như có ai gọi tên mình ở dưới đó.', { area: 'RungChay', need: 'nhat_hoaend', unless: 'visit_HanhLang', wait: 10 }),
  tip('hanhlang1', 'Mọi người tới hết rồi. Tớ đếm được bốn người, với một con phượng trong áo.', { area: 'HanhLang', wait: 10 }),
  tip('tamloi1', 'Tim tớ với tim nó đập cùng nhịp. Lạ ghê.', { area: 'TamLoi', unless: 'boss_honmang', wait: 3 }),
  tip('honmang_died', 'Kim khắc Mộc, Mộc khắc Thổ, Thổ khắc Thủy, Thủy khắc Hỏa, Hỏa khắc Kim. Khảm hai vũ khí hai hệ khác nhau rồi đổi qua đổi lại!', { when: 'died', area: 'TamLoi', unless: 'boss_honmang' }),
];

export const scenes = {
  wonder_loi: wonder('flower', 4, 9, 10, '#ffd0f0', 'loi_flower', { zoom: 0.25 }),
  before_core: [face, look('', 0, 4, 1.4, -0.3), sound('scene_heart'), say('lep_core'), back(0.6)],
  five_petals: [face, look('', 0, 6, 1.6, 0.2), swarm('flower', -8, 9, 4, '#e0ecff', 2), swarm('flower', -4, 13, 4, '#b0f080', 2), swarm('flower', 0, 15, 4, '#ffc850', 2), swarm('flower', 4, 13, 4, '#70d8ff', 2), swarm('flower', 8, 9, 4, '#ff9050', 2), sound('scene_heart'), wait(1.4), say('five_petals'), swarm('flower', 0, 9, 13, '#fff0d8', 2.4), fx('react_bloom', 'son', 0, 2), shake(0.6), sound('scene_heart'), wait(2.2), b0('disperse', 2), back(1)],
  honmang_wake: [look('', 0, 20, 1.6, 0.1), sound('scene_rumble'), shake(0.8), wait(1.9), title('Hỗn Mang Lõi|Cơn đói mặc giáp của năm vùng đất'), wait(1.8), say('honmang_intro'), back(0.5), boss('raise'), wait(0.6), qte('SHIFT', 'Nắm đấm thép! Lướt!'), dash(1), boss('drop'), wait(0.5), qte('SPACE', 'Rễ đâm lên! Nhảy!'), jump, wait(0.5), boss('rest')],
  honmang_phase2: [look('head', 0, -4, 1.1, 0), boss('roar'), say('honmang_phase2'), back(0.4), qte('MASH', 'Dây leo quấn chân! Giằng ra!'), fx('shatter_moc', 'son', 0, 1), shake(0.8), wait(0.3), qte('MASH', 'Đất nuốt chân! Bám chặt!'), fx('shatter_tho', 'son', 0, 1), shake(0.9), wait(0.3), qte('SHIFT', 'Hàm nước khép lại! Lướt ra!'), dash(1), fx('thuy_splash', 'son', 0, 0), wait(0.4)],
  honmang_phase3: [look('head', 0, -4, 1.1, 0), boss('roar'), say('honmang_phase3'), back(0.4), qte('SPACE', 'Cánh lửa! Một!'), jump, wait(0.45), qte('SPACE', 'Hai!'), jump, wait(0.5), qte('SHIFT', 'Nó giáng cả năm hệ xuống! Lướt!'), dash(0), fx('react_wildfire', 'son', 0, 1), shake(1.3), wait(0.5), boss('rest')],
  honmang_finish: [look('core', 0, 0, 1, -0.1), qte('J', 'Kim!'), strike, fx('kim_ult', 'core', 0, 0), wait(0.25), qte('J', 'Mộc!'), strike, fx('moc_ult', 'core', 0, 0), wait(0.25), qte('J', 'Thổ!'), strike, fx('tho_ult', 'core', 0, 0), wait(0.25), qte('J', 'Thủy!'), strike, fx('thuy_ult', 'core', 0, 0), wait(0.25), qte('J', 'Hỏa!'), strike, fx('hoa_ult', 'core', 0, 0), shake(1.3), wait(0.5), qte('MASH', 'Đừng đánh nữa. Chìa bông hoa ra!'), fx('react_bloom', 'core', 0, 0), sound('scene_heart'), wait(0.8), say('honmang_end'), wait(0.6)],
};
export const endings = [{ id: 'loi', shots: [
  { shot: 'petals', text: 'Kim, Mộc, Thổ, Thủy, Hỏa. Năm cánh hoa nở cùng một lúc, quanh một đốm than bé xíu không còn lép nữa.' },
  { shot: 'valley_moc', text: 'Trên mặt đất, người ta ngẩng lên. Không ai nói gì. Rồi có một đứa trẻ hỏi: "Mùi gì mà thơm thế?"' },
  { shot: 'valley_thuy', text: 'Bacterian không biến mất. Chúng nằm ngủ dưới lớp đất ấm, no lần đầu tiên, và làm cho cây lớn nhanh hơn một chút.' },
  { shot: 'light_hoa', text: 'Còn người con trai của ngọn lửa thì đi về phía có khói bếp. Trên vai anh, có ai đó nói không ngừng.' }] }];
