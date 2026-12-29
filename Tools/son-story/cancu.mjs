// Căn cứ ở Vùng Đất Hoang (P4-11): năm công trình dựng bằng nguyên liệu của từng vùng. Giá và công dụng nằm ở Editor/Chapter/ArsenalTable.cs.
import { st, tip } from './story.mjs';
const L = 'Lép', S = 'SON', O = 'Lão Oru';

export const dialogs = {
  cancu_done: [
    [O, 'Lò rèn đỏ lửa. Vườn thơm mùi thuốc. Tháp sáng đèn. Tôi cứ tưởng mình ngủ quên.'],
    [S, 'Mọi người cùng dựng. Tôi chỉ đi nhặt đá.'],
    [O, 'Ngày xưa người ta cũng nói vậy, rồi mỗi người giữ một ngọn lửa cho riêng mình. Vì thế Lõi mới tắt.'],
    [L, 'Còn bây giờ thì năm ngọn lửa chung một sân!'],
    [O, 'Ừ. Bấy nhiêu là đủ để một nơi được gọi là nhà. Cầm lấy, SON. Chủ nhà thì phải khỏe.'],
  ],
};

export const texts = { 'title.cancu_done': 'Người Dựng Nhà' };

export const moreTalks = { oru: [{ need: 'site_kim|site_moc|site_tho|site_thuy|site_hoa', unless: 'cancu_done', dialog: 'cancu_done', set: 'cancu_done', gift: 'flask 1' }] };

export const quests = [
  { id: 'SQ-33', title: 'Một Nơi Gọi Là Nhà', giver: O, start: 'kim_restored', steps: [
    st('Dựng Lò Rèn Bạc ở Vùng Đất Hoang', 'site_kim', 'Có nền móng mới hiện ra cạnh Đài Hoa Lõi kìa. Kiem gom sẵn gạch rồi, chỉ thiếu quặng thôi.'),
    st('Dựng Vườn Giả Kim', 'site_moc', 'Phải đưa Lõi Mộc về thì cây thuốc mới chịu mọc ở thung lũng.'),
    st('Dựng Đài Khảm Hổ Phách', 'site_tho', 'Thạch cần hổ phách và quặng sâu, ở Dãy Núi Vạn Động có đó.'),
    st('Dựng Tháp Hải Đồ', 'site_thuy', 'Leo lên tháp là thấy hết. Lưu nói vậy, mà Lưu thì chưa leo bao giờ.'),
    st('Dựng Lò Chân Hỏa', 'site_hoa', 'Nhật xin một chỗ thật thoáng, kẻo cháy mất râu Lão Oru.'),
    st('Cùng Lão Oru ngắm thung lũng', 'cancu_done', 'Đủ năm ngọn lửa rồi! Đi khoe với Lão Oru đi!')] },
];

export const tips = [
  tip('site_kim', 'Có một nền móng dở dang cạnh Đài Hoa Lõi kìa. Lại gần bấm {F} xem nó cần gì đi!', { area: 'DatHoang', need: 'kim_restored', unless: 'site_kim', wait: 6 }),
];
