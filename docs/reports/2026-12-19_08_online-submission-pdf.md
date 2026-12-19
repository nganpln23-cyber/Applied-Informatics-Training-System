# Báo cáo GĐ9 – Nộp PDF và làm bài thực hành trực tiếp trên web (có chèn ảnh)

- Ngày: 2026-12-19
- Người thực hiện: nganpln23-cyber
- Nhánh: integration/all-members

## Thay đổi theo từng thành viên

| Thành viên | Thay đổi |
|---|---|
| M1 identity-admin | Không sửa |
| M2 question-bank | Không sửa |
| M3 practice-exam | Không sửa |
| M4 practical-submission | Bài nộp nhận thêm `.pdf`; học viên có thể làm bài trực tiếp (trình soạn Quill: định dạng chữ, danh sách, liên kết, chèn hoặc dán ảnh); nộp tệp, bài trực tuyến, hoặc cả hai; trang chấm và danh sách bài nộp hiển thị bài trực tuyến |
| M5 progress-ai-analytics | Không sửa |

## Chi tiết
- Migration `AddOnlineSubmissionContent`:
  - `FilePath` và `OriginalFileName` cho phép null.
  - Thêm `OnlineContent` (Quill Delta JSON) và `OnlineTextLength`.
  - Ràng buộc `CK_PracticalSubmissions_HasAnswer`: phải có tệp hoặc bài trực tuyến.
- Thư viện: Quill 2.0.3 (BSD-3-Clause), đặt tại `wwwroot/lib/quill` (khoảng 230 KB), không qua npm.
- An toàn:
  - Bài làm lưu dạng Delta JSON, không lưu HTML. Server (`Helpers/OnlineAnswerHelper.cs`) chỉ giữ lại chữ, các thuộc tính định dạng nằm trong danh sách cho phép, và ảnh `data:image/png|jpeg|gif|webp;base64`.
  - Liên kết `javascript:`, thuộc tính lạ và embed khác (video, ...) bị loại bỏ hoặc từ chối.
  - Giới hạn 4 MB và 10 ảnh mỗi bài.
  - Khi hiển thị, Quill ở chế độ chỉ đọc nên mọi chữ đều được escape.
- Ảnh được thu về cạnh dài tối đa 1280 px và nén JPEG ngay trên trình duyệt trước khi chèn, kể cả khi dán bằng Ctrl+V.
- Nộp lại mà không chọn tệp thì giữ tệp cũ. Có ô "Bỏ tệp đã nộp".

## Kiểm thử
- Nộp rỗng, JSON hỏng, embed video, ảnh `javascript:`: đều bị từ chối với thông báo tiếng Việt.
- Nộp bài trực tuyến hợp lệ: thuộc tính `onclick` và link `javascript:` bị lọc bỏ.
- Nộp PDF thành công; tải lại bằng `MyFile` trả về `application/pdf`. learner2 tải bài của learner1 bị chặn (404).
- Nộp lại không chọn tệp: giữ PDF cũ. Bỏ tệp mà không có bài trực tuyến: bị chặn.
- Trang chấm của GV hiển thị bài trực tuyến; chuỗi `<script>` được escape.
- Chạy JS bằng Edge headless: trình soạn tải lên, nội dung cũ được nạp lại, khi submit ghi đúng Delta, trình xem hiển thị đúng.
- Không có lỗi trong log.

## Còn lại
- GĐ10: bảng tính kiểu Excel trên web và chấm công thức bằng ClosedXML.
- GĐ11: bài học hoặc slide lý thuyết.
- GĐ12: các dạng bài và trò chơi.
