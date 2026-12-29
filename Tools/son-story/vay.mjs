// Hai trận Đột Kích thung lũng (spec §6.3), năm quái hai màu (§5.4) và kết thúc thật (§7.2). Cùng dạng với story.mjs, đứng sau mọi chương
// để nhiệm vụ giữ thung lũng hiện lên trên nhiệm vụ của vùng kế tiếp.
import { look, say, wait, back, swarm, fx, shake, sound, face, st, tip } from './story.mjs';
const L = 'Lép', S = 'SON', O = 'Lão Oru', KI = 'Kiem', M = 'Mien', A = 'Thạch', U = 'Lưu';

export const dialogs = {
  siege1_call: [
    [O, 'Cậu về kịp rồi. Nghe thấy không? Đất đang run, mà không phải tại tôi già.'],
    [KI, 'Chúng ngửi thấy hai cánh hoa sáng. Cả bầy đang kéo xuống thung lũng.'],
    [M, 'Tôi mang phấn hoa theo đây. Không giỏi đánh nhau, nhưng tôi giỏi băng bó.'],
    [L, 'Chúng còn sống thì chúng còn hút Đài Hoa. Đứng gần thì hút nhanh hơn, nên kéo chúng ra xa nha!'],
    [O, 'Khi nào sẵn sàng thì đánh cái chuông bên phải đài hoa. Không ai giục cậu cả.'],
  ],
  siege1_end: [
    [KI, 'Hết rồi. Tôi đếm lại hai lần, vì tôi không tin.'],
    [M, 'Đài hoa còn sáng. Nhỏ thôi, nhưng còn sáng.'],
    [O, 'Bốn mươi năm tôi ngồi đây một mình canh nó. Hôm nay là lần đầu tôi thấy chật chỗ. Dễ chịu lắm.'],
    [S, 'Chúng sẽ quay lại.'],
    [O, 'Ừ. Mà mình thì vẫn ở đây.'],
  ],
  siege1_oru: [
    [O, 'Có chuyện này tôi thấy lúc chúng rút đi. Vài con không chạy. Chúng nuốt lẫn nhau, rồi đổi màu.'],
    [O, 'Một con mang hai hệ thì không có hệ nào khắc được lâu. Đợi nó đổi màu xong hãy ra đòn.'],
    [L, 'Tớ sẽ chấm đỏ trên bản đồ chỗ nào có chúng. Mở bản đồ bằng phím {M} đó.'],
  ],
  siege2_call: [
    [U, 'Tôi chèo một mạch từ bến về đây. Chúng đi dọc theo bờ suối, đông tới mức nước phải tránh sang bên.'],
    [A, 'Tôi đã xếp đá quanh đài. Sẽ đỡ được vài đòn. Đá thì không hứa nhiều hơn thế.'],
    [KI, 'Lần này đủ bốn hệ. Trụ từ của tôi giữ chân chúng được mấy nhịp thở, cậu dùng cho khéo.'],
    [M, 'Còn tôi thì vẫn băng bó. Lần này tôi mang gấp đôi.'],
    [O, 'Chuông ở chỗ cũ. Đánh đi, con trai. Tụi tôi đứng sau lưng cậu.'],
  ],
  siege2_end: [
    [U, 'Nước lặng rồi. Tôi nghe được tiếng mình thở.'],
    [A, 'Tảng đá thứ ba bị mẻ một góc. Tôi sẽ để nguyên vậy. Nó có chuyện để kể rồi.'],
    [L, 'SON này, hồi mới gặp cậu, tụi mình có hai người. Tớ vừa đếm lại, tớ đếm phải dùng cả hai tay.'],
    [S, 'Cậu làm gì có tay.'],
    [L, 'Thì tớ đếm mượn tay cậu.'],
  ],
  mutant_done: [
    [O, 'Năm con hai màu, cậu dọn sạch cả năm. Lúc tan ra, trông chúng nhẹ nhõm hơn tôi tưởng.'],
    [O, 'Mang hai thứ trái nhau trong một cái bụng thì mệt lắm. Tôi biết. Cầm lấy cái này, tôi để dành cho người chịu ngồi nghe.'],
  ],
  lep_true: [
    [L, 'Cậu đọc hết rồi hả? Cả mười tám mảnh?'],
    [S, 'Bà ấy gọi tôi là con trai.'],
    [L, 'Còn tớ thì bà ấy cất trong túi áo. Hạt lép. Người ta hay bỏ hạt lép đi, mà bà ấy không bỏ.'],
    [S, 'Vậy tụi mình là anh em.'],
    [L, 'Ừ. Tớ nghĩ tớ biết từ lâu rồi, mà tớ đợi cậu tự đọc. Đi với tớ một chút không? Có chỗ này tớ muốn cậu xem.'],
  ],
  lep_true2: [[L, 'Ngày mai tụi mình trồng gì? Không cần cứu ai hết. Chỉ trồng thôi.']],
};

export const moreTalks = {
  oru: [
    { need: 'mutant_kim|mutant_moc|mutant_tho|mutant_thuy|mutant_hoa', unless: 'mutant_done', dialog: 'mutant_done', set: 'mutant_done', gift: 'flask 1' },
    { need: 'siege_1', unless: 'mutant_ask', dialog: 'siege1_oru', set: 'mutant_ask' },
  ],
  lep: [{ need: 'lep_loiend|memory_all', unless: 'true_end', dialog: 'lep_true', set: 'true_end' }, { need: 'true_end', dialog: 'lep_true2' }],
};

export const quests = [
  { id: 'MQ-04B', title: 'Tiếng Gọi Thung Lũng', start: 'mien_mocend', steps: [
    st('Trở về vùng đất hoang', 'scene_siege1_call', 'Ông Oru gọi mình đó. Tới đền nào đã dựng rồi dịch chuyển về cho nhanh.'),
    st('Đánh chuông, giữ Đài Hoa Lõi qua ba đợt', 'siege_1', 'Chuông ở bên phải đài hoa. Kéo quái ra xa đài, đừng để con nào sống lâu.')] },
  { id: 'MQ-06B', title: 'Tất Cả Cùng Đứng Dậy', start: 'luu_thuyend', steps: [
    st('Trở về vùng đất hoang lần nữa', 'scene_siege2_call', 'Lần này chúng kéo cả bốn hệ. Mọi người đang đợi mình ở đài hoa.'),
    st('Giữ Đài Hoa Lõi trước đợt tổng phản công', 'siege_2', 'Khảm hai hệ khác nhau vào hai vũ khí trước khi đánh chuông nha.')] },
  { id: 'SQ-30', title: 'Năm Con Hai Màu', giver: O, start: 'mutant_ask', steps: [
    st('Hạ con hai màu ở Kho Vũ Khí', 'mutant_kim', 'Chỗ Hiệp Sĩ Rỗng từng đứng. Kim rồi Thủy, nhìn màu mà đổi vũ khí.'),
    st('Hạ con hai màu ở Rễ Cổ Thụ', 'mutant_moc', 'Chỗ con bướm lớn. Mộc rồi Hỏa.'),
    st('Hạ con hai màu ở Mỏ Quặng', 'mutant_tho', 'Sảnh Người Đá. Thổ rồi Kim. Vùng Thổ phải hồi sinh trước đã.'),
    st('Hạ con hai màu ở Thác Nước', 'mutant_thuy', 'Hang bạch tuộc. Thủy rồi Mộc. Vùng Thủy phải hồi sinh trước đã.'),
    st('Hạ con hai màu ở Sườn Lửa', 'mutant_hoa', 'Chỗ Đao Phủ Tro. Hỏa rồi Thổ. Vùng Hỏa phải hồi sinh trước đã.'),
    st('Kể cho Lão Oru nghe', 'mutant_done', 'Ông ấy vẫn ngồi cạnh đài hoa thôi.')] },
  { id: 'SQ-31', title: 'Điều Người Gieo Hạt Giấu', giver: L, start: 'lep_loiend', steps: [
    st('Đọc đủ mười tám Mảnh Hồi Ức', 'memory_all', 'Mở bản đồ bằng phím {M} mà xem khu nào còn thiếu bia.'),
    st('Đi với Lép', 'true_end', 'Tớ đợi ở đầu Vùng Đất Hoang.')] },
];

export const tips = [
  tip('siege1_near', 'Chuông ở ngay bên phải đài hoa. Đánh là chúng kéo tới liền đó, uống nước chưa?', { area: 'DatHoang', need: 'scene_siege1_call', unless: 'siege_1', wait: 8 }),
  tip('siege2_near', 'Bốn hệ cùng tới. Hai vũ khí, hai hệ khác nhau, đổi qua đổi lại nha.', { area: 'DatHoang', need: 'scene_siege2_call', unless: 'siege_2', wait: 8 }),
];

export const scenes = {
  siege1_call: [face, sound('siege_horn'), shake(0.6), look('', 6, 8, 1.6, 0.3), swarm('gear', 14, 12, 9, '#ff5a50', 2.4), wait(1), say('siege1_call'), { act: 'disperse', t: 0.8 }, back()],
  siege1_end: [face, look('', 0, 7, 1.6, 0.2), sound('scene_heart'), swarm('flower', 0, 10, 9, '#ffd0f0', 2.6), fx('react_bloom', '', 0, 2), wait(1.2), say('siege1_end'), { act: 'disperse', t: 1.2 }, back()],
  siege2_call: [face, sound('siege_horn'), shake(0.9), look('', 6, 9, 1.6, 0.4), swarm('gear', 14, 13, 11, '#ff4038', 2.4), wait(0.9), sound('scene_rumble'), say('siege2_call'), { act: 'disperse', t: 0.8 }, back()],
  siege2_end: [face, look('', 0, 8, 1.8, 0.25), sound('scene_heart'), swarm('flower', -8, 9, 5, '#e0ecff', 2), swarm('flower', 0, 13, 6, '#b0f080', 2), swarm('flower', 8, 9, 5, '#70d8ff', 2), fx('react_bloom', '', 0, 2), wait(1.4), say('siege2_end'), { act: 'disperse', t: 1.2 }, back()],
};

export const endings = [{ id: 'that', shots: [
  { shot: 'ash', text: 'Rất lâu về trước, có một người gieo sáu hạt giống. Năm hạt nảy mầm. Hạt thứ sáu, bà giữ lại, vì không nỡ.' },
  { shot: 'ember', text: 'Bà thổi hơi ấm cuối cùng của mình vào một đốm than, và gọi nó là con.' },
  { shot: 'petals', text: 'Bây giờ hạt lép ấy đã nằm trong đất, giữa năm cánh hoa, chỗ ấm nhất.' },
  { shot: 'valley_moc', text: 'Sáng hôm sau có một mầm xanh, bé bằng đầu ngón tay. Nó không thuộc về Kim, Mộc, Thổ, Thủy hay Hỏa. Nó chỉ sống.' },
  { shot: 'valley_thuy', text: 'Bacterian ngửi thấy nó, rồi nằm xuống quanh nó như một bầy chó canh nhà. Không con nào há miệng.' },
  { shot: 'light_hoa', text: 'SON tưới nước. Lép đứng bên cạnh, kể cho cái mầm nghe mọi chuyện từ đầu. Chuyện dài lắm. Không sao cả, tụi mình có thời gian.' }] }];
