# Báo cáo GĐ11 – Bài học / slide lý thuyết có ảnh minh hoạ

- Ngày: 2026-12-19
- Người thực hiện: nganpln23-cyber
- Nhánh: integration/all-members

## Thay đổi theo từng thành viên

| Thành viên | Thay đổi |
|---|---|
| M1 identity-admin | Menu: thêm "Bài học lý thuyết" cho Admin, GV và học viên |
| M2 question-bank | Không sửa (ảnh câu hỏi đã có sẵn từ trước qua `Question.ImagePath`) |
| M3 practice-exam | Cuối bài học có nút "Luyện câu hỏi chủ đề này" dẫn sang `/Practice?topicId=` |
| M4 practical-submission | Thông báo lỗi của trình soạn chuyển sang câu chung "Nội dung …" (dùng chung cho bài làm và bài học) |
| M5 progress-ai-analytics | Lưu tiến độ đọc bài học (`LessonProgress`: slide xa nhất đã xem, thời điểm hoàn thành) |

## Chi tiết
- Migration `AddTheoryLessons`, gồm 3 bảng:
  - `Lessons`: chủ đề, tên, tóm tắt, thứ tự, công bố hay nháp, người soạn.
  - `LessonSlides`: thứ tự, tiêu đề, nội dung dạng Quill Delta.
  - `LessonProgress`: khoá chính (bài, học viên); `LastSlide`; `CompletedAt`.
- Soạn bài (`/Admin/Lessons`, `/Instructor/Lessons`):
  - Một form gồm nhiều slide; thêm, xoá, đổi thứ tự bằng nút ↑ ↓; tối đa 40 slide.
  - Mỗi slide có trình soạn Quill: chữ, tiêu đề, danh sách, màu, chèn hoặc dán ảnh.
  - Có trang xem trước; nút Quay lại cảnh báo khi chưa lưu.
- Phân quyền (kiểm tra ở service):
  - GV chỉ sửa, xoá bài của mình. Bài đã công bố của GV khác chỉ xem được.
  - Bản nháp chỉ người soạn và Admin thấy.
  - Admin sửa được mọi bài.
- Học viên (`/Lessons`):
  - Chỉ thấy bài đã công bố của chủ đề thuộc môn của lớp mình (lớp đã khoá vẫn xem được, vì chỉ là đọc).
  - Đọc từng slide bằng nút Trước / Sau (mũi tên) hoặc phím ← →.
  - Có thanh tiến độ và mục lục; slide cuối có "Hoàn thành bài học", "Luyện câu hỏi" và "Bài tiếp".
- Ảnh minh hoạ:
  - Ảnh tự chèn được lưu dạng data URL đã nén.
  - Ngoài ra cho phép ảnh tĩnh của hệ thống `/images/lessons/*.png|jpg|webp` (regex chặt, không cho `../`, không cho URL ngoài).
  - 4 ảnh minh hoạ tự vẽ: Excel SUM, Excel IF, định dạng Word, bố cục PowerPoint.
- Seed `LessonSeeder` (chỉ chạy khi chưa có bài học nào): 4 bài đã công bố – Word 1, Excel 2, PowerPoint 1 – tổng 13 slide.

## Kiểm thử (DB test)
- Học viên:
  - learner1 (lớp K02 – Word) chỉ thấy bài Word. Mở bài Excel, hoặc bấm hoàn thành bài Excel: 404. learner6 không thấy bài nào (404).
  - Đọc slide 1, 2, 99: slide 99 tự về slide cuối. Tiến độ ghi `LastSlide` = 3. "Hoàn thành": `CompletedAt` được ghi; danh sách hiện 1/1 và nhãn "Xong".
- GV và Admin:
  - instructor2 sửa hoặc xoá bài của instructor1: 404 / bị chặn; xem bài đã công bố của người khác: được.
  - Admin sửa được mọi bài. Học viên vào khu GV bị chuyển trang.
  - Tạo bài với ảnh URL ngoài, đường dẫn `../`, hoặc slide không tiêu đề: bị từ chối.
  - Bản nháp: học viên và GV khác nhận 404, Admin xem được. Sau khi công bố, học viên thấy bài.
- Nhật ký ghi "Lesson created" / "Lesson updated".
- JS (Edge headless, trên trang Edit thật lấy từ server): thêm slide, đưa slide mới lên trên, đánh lại số `Slides[i]`, lưu đúng nội dung từng slide.
- Không có lỗi trong log.

## Còn lại
- GĐ12: flashcard, ghép cặp, điền khuyết, đúng/sai, sắp xếp, thi nhanh có xếp hạng.
