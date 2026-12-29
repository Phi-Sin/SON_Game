// Năm Thử Thách Đền và năm cổng Tương Sinh (spec §7.2, vòng ngoài). Bản đồ và chỗ đặt cổng nằm ở Tools/son-levels/den.mjs.
import { st, tip } from './story.mjs';
const L = 'Lép', S = 'SON', O = 'Lão Oru';

export const texts = {
  sign_denkim: 'ĐỀN TỪ TRƯỜNG. Người thợ rèn đầu tiên xây chỗ này để thử đôi chân, không phải để thử thanh kiếm. Bão tới thì chạy.',
  sign_denmoc: 'ĐỀN GAI. Rừng không ghét ai cả. Rừng chỉ khép lại sau lưng người đi chậm.',
  sign_dentho: 'ĐỀN LỞ. Núi nói: rơi cũng là một cách đi. Miễn là mình chọn chỗ mà rơi.',
  sign_denthuy: 'ĐỀN TRIỀU. Nước dâng không vội, nhưng nước không bao giờ nghỉ.',
  sign_denhoa: 'ĐỀN DUNG NHAM. Hơi nóng đi lên. Lửa cũng đi lên. Hãy đi lên trước lửa.',
  'chase.storm': 'Bão từ kéo tới sau lưng. Chạy!',
  'chase.thorn': 'Rừng gai đang khép lại. Chạy!',
  'chase.cave': 'Trần hang sập xuống rồi. Rơi nhanh hơn nó!',
  'chase.tide': 'Nước xoáy đang dâng. Leo lên!',
  'chase.lava': 'Dung nham đang dâng. Cưỡi khí nóng mà lên!',
  'title.dew_kim': 'Người Chạy Trước Bão', 'title.dew_moc': 'Kẻ Gai Không Níu Được', 'title.dew_tho': 'Người Rơi Đẹp Nhất', 'title.dew_thuy': 'Bạn Của Con Nước', 'title.dew_hoa': 'Đốm Lửa Đi Trước Lửa', 'title.den_done': 'Đôi Chân Năm Mùa',
  'door.far': 'Cổng này dẫn tới một nơi mình chưa từng đặt chân. Nó chỉ mở cho người biết mặt cả hai đầu.',
  'door.ab_glide': 'Trong cổng là một luồng hơi nóng dựng đứng. Phải biết lượn trên khí nóng mới qua được.',
  'door.ab_dive': 'Bên kia cổng ngập nước tới nóc. Phải biết lướt dưới nước mới qua được.',
  'door.ab_vine': 'Bên kia cổng là khoảng không, chỉ có nụ hoa treo lơ lửng. Phải có dây leo mới qua được.',
  'door.ab_slam': 'Lối đi sau cổng bị một phiến đá bịt kín. Phải biết dậm vỡ nền mới qua được.',
  'door.ab_wall': 'Sau cổng là một vách đứng. Phải biết bám tường mới qua được.',
  'door.kim_restored': 'Cổng im lìm. Có lẽ nó đợi Lõi Kim trở về.',
  'door.moc_restored': 'Cổng im lìm. Có lẽ nó đợi Lõi Mộc trở về.',
  'door.tho_restored': 'Cổng im lìm. Có lẽ nó đợi Lõi Thổ trở về.',
  'door.thuy_restored': 'Cổng im lìm. Có lẽ nó đợi Lõi Thủy trở về.',
  'door.hoa_restored': 'Cổng im lìm. Có lẽ nó đợi Lõi Hỏa trở về.',
};

export const dialogs = {
  den_done: [
    [O, 'Năm giọt sương. Cậu có biết không, người thợ rèn xây năm ngôi đền ấy cho sáu đứa con chạy chơi.'],
    [S, 'Chạy chơi. Với dung nham?'],
    [O, 'Ông ấy là một người cha rất tệ trong khoản chọn đồ chơi. Nhưng lần nào cũng đứng đợi ở cửa ra.'],
    [L, 'Vậy lúc tụi mình ra tới nơi, có ai đứng đợi không?'],
    [O, 'Hôm nay thì có. Tôi đây.'],
  ],
};

export const moreTalks = { oru: [{ need: 'dew_kim|dew_moc|dew_tho|dew_thuy|dew_hoa', unless: 'den_done', dialog: 'den_done', set: 'den_done', gift: 'flask 1' }] };

export const quests = [
  { id: 'SQ-32', title: 'Năm Ngôi Đền', giver: L, start: 'ab_glide', steps: [
    st('Vượt Đền Từ Trường, cổng ở Đại Tàn Tích', 'dew_kim', 'Giờ mình biết lượn rồi, mấy cái cổng đá chắc chịu mở. Có một cái giữa Đại Tàn Tích đó.'),
    st('Vượt Đền Gai, cổng ở Rừng Già', 'dew_moc', 'Cổng nằm ngay đầu Rừng Già, chỗ mình đi từ Bìa Rừng vào.'),
    st('Vượt Đền Lở, cổng ở Mỏ Quặng', 'dew_tho', 'Cổng ở tầng đáy Mỏ Quặng, giữa đền và phòng Người Đá.'),
    st('Vượt Đền Triều, cổng ở Thác Nước', 'dew_thuy', 'Cổng ở chân thác, qua khỏi cái hồ một chút.'),
    st('Vượt Đền Dung Nham, cổng ở Đồng Tro', 'dew_hoa', 'Cổng ở giữa Đồng Tro. Phải đưa Lõi Hỏa về trước nha.'),
    st('Kể cho Lão Oru nghe', 'den_done', 'Ông ấy biết ai xây mấy ngôi đền này đó.')] },
];

export const tips = [
  tip('den_kim', 'Tóc cậu dựng lên hết rồi kìa! Bệ mục thì đạp một cái rồi đi luôn, đừng đứng lại ngắm.', { area: 'DenKim', unless: 'dew_kim', wait: 3 }),
  tip('den_moc', 'Có nụ hoa treo trên kia. Móc vào, đu qua, đừng nhìn xuống.', { area: 'DenMoc', unless: 'dew_moc', wait: 3 }),
  tip('den_tho', 'Khe hở đổi bên liên tục. Nhìn tầng dưới trước khi rơi khỏi tầng này!', { area: 'DenTho', unless: 'dew_tho', wait: 3 }),
  tip('den_thuy', 'Bệ rộng thì chắc chân, bệ hẹp thì nhanh. Nhảy kép giữa trời cũng tính là đường đó.', { area: 'DenThuy', unless: 'dew_thuy', wait: 3 }),
  tip('den_hoa', 'Chỗ nào không khí rung rung là khí nóng. Giữ {CTRL} cho nó bế mình lên.', { area: 'DenHoa', unless: 'dew_hoa', wait: 3 }),
];
