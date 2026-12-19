# Báo cáo 03 – Quy trình duyệt đề thi (GĐ4, B5) + Upload đề + chọn câu thủ công

- **Ngày:** 19/12/2026
- **Người thực hiện:** nganpln23-cyber (máy Thành viên 3)
- **Nhánh:** `integration/all-members`
- **Commit:** `feat(exams): approval workflow with assignment, delegated review, history, class publishing and uploads`
- **Yêu cầu gốc:** B4 (tạo đề từ ngân hàng: thủ công hoặc ngẫu nhiên; Admin "Upload đề"), B5 (quy trình duyệt), C (badge trạng thái đề)

## 1. Đã làm

### Trạng thái và quy trình
`Nháp → Chờ duyệt → Đã duyệt / Bị từ chối → Đã phát hành`

| Bước | Ai làm | Ràng buộc (kiểm tra ở service, không chỉ ẩn nút) |
|---|---|---|
| Cách 1 – Giao soạn đề | Admin | Chọn GV đang hoạt động, hạn nộp không ở quá khứ; tạo đề Nháp rỗng giao cho GV |
| Cách 2 – Đề xuất đề | GV (hoặc Admin tự upload) | Tạo Nháp |
| Soạn / sửa | Người soạn hoặc Admin | Chỉ khi Nháp / Bị từ chối |
| Gửi duyệt | Người soạn hoặc Admin | Đề phải có câu hỏi và đủ câu đã xuất bản |
| Rút lại | Người soạn | Chỉ khi Chờ duyệt |
| Giao người duyệt thay | Admin | Phải là GV đang hoạt động, không phải người soạn |
| Duyệt / Từ chối | Admin hoặc GV được giao duyệt thay | **Người soạn không tự duyệt** (kể cả Admin tự upload); từ chối bắt buộc lý do ≥ 5 ký tự |
| Phát hành | **Chỉ Admin** | Đề Đã duyệt; chọn ≥ 1 lớp; không phát hành cho lớp đã khoá |
| Gỡ phát hành | Admin | Về Đã duyệt; giữ kết quả các lượt đã làm |
| Mở lại để sửa | Người soạn / Admin | Đề Đã duyệt (chưa phát hành) về Nháp, phải duyệt lại |
| Xoá | Người soạn / Admin | Chỉ Nháp / Bị từ chối và chưa có lượt làm |

- **Lịch sử:** bảng `ExamReviewHistory` ghi ai tạo, ai được giao, ai duyệt, thời điểm, trạng thái trước / sau và lý do. Bảng này hiện ở trang chi tiết đề; ngoài ra mỗi bước đều ghi vào nhật ký hệ thống.
- **Chọn câu hỏi:**
  - *Ngẫu nhiên theo chủ đề:* ma trận như cũ.
  - *Chọn câu thủ công:* bảng chọn câu từ ngân hàng, lọc được theo chủ đề và nội dung, có tuỳ chọn "chỉ câu đã chọn". Bảng mới `ExamQuestions`; sinh đề cho học viên dùng đúng danh sách này.
- **Upload đề:** đính kèm PDF / DOCX (kiểm tra magic bytes, tối đa 20 MB). Tệp lưu ở `App_Data/uploads/exams`, không có link công khai. Chỉ người quản lý đề hoặc người được giao duyệt tải được; người khác nhận 404.
- **Giao diện:**
  - Badge trạng thái đề: Nháp xám, Chờ duyệt vàng, Đã duyệt xanh lá, Bị từ chối đỏ, Đã phát hành xanh dương.
  - Trang mới "Chi tiết đề" (các thao tác theo quyền, nội dung đề, lịch sử) và "Đề cần duyệt" (menu cho Admin và GV).
  - Trang "Giao soạn đề" cho Admin.
  - Form đề có hai nút "Lưu nháp" và "Lưu và gửi duyệt"; nút "Quay lại" cảnh báo khi còn thay đổi chưa lưu.
- **Migration `AddExamApprovalWorkflow`:**
  - Thêm cột vào `Exams` và 3 bảng mới.
  - **Chuyển dữ liệu:** đề đã xuất bản trước đó chuyển sang "Đã phát hành" và có dòng lịch sử.
  - Ràng buộc CHECK: `IsPublished` chỉ bằng 1 khi trạng thái là Đã phát hành.
  - Đề demo được phát hành cho lớp THVP-K02 khi seed lớp.

## 2. Thay đổi theo từng thành viên

| Thành viên | Thay đổi |
|---|---|
| M1 – identity-admin | `UiIcons.cs` (menu "Duyệt đề thi" / "Đề cần duyệt"), `ViText.cs` (nhãn audit), `components.css` (`badge-published`) |
| M2 – question-bank | Không sửa (chỉ đọc ngân hàng câu hỏi để chọn câu thủ công) |
| M3 – practice-exam | Toàn bộ: `Exam`, `ExamEnums`, `ExamWorkflow.cs` (mới), `ExamConfiguration`, `ExamManagementService`, `ExamGenerationService` (chế độ thủ công), `ExaminationService` (nạp câu thủ công), controller và view `ExamManagement/*` (Details, Reviews, Assign, `_ExamTable` mới), `exam-form.js`, `ExamDemoSeeder`, migration |
| M4 – practical-submission | Không sửa |
| M5 – progress-ai-analytics | Không sửa |

## 3. Kiểm thử (DB riêng `AIT_Claude_Test`)
- Build 0 lỗi. Migration chạy trên DB đã có dữ liệu: đề demo chuyển thành "Đã phát hành" và có lịch sử "Đã xuất bản trước khi có quy trình duyệt"; học viên vẫn thấy đề.
- **Cách 2:**
  - instructor1 tạo đề thủ công 3 câu rồi gửi duyệt.
  - Tự duyệt thì bị chặn ("Bạn là người tạo / soạn đề này…").
  - instructor2 chưa được giao thì nhận 404 và bị chặn duyệt.
  - Admin giao instructor2 duyệt thay; danh sách người duyệt không có instructor1.
  - instructor2 từ chối không lý do thì bị chặn; có lý do thì đề chuyển sang Bị từ chối.
  - instructor1 thấy lý do, sửa và gửi lại (câu hỏi không tồn tại bị validate chặn); instructor2 duyệt.
- **Phát hành:**
  - instructor1 gọi `/Admin/Exams/Publish` thì bị chuyển sang AccessDenied.
  - Admin phát hành kèm lớp đã khoá thì bị chặn; không chọn lớp cũng bị chặn; chọn K02 thì phát hành được.
  - Học viên thấy đề và bắt đầu thi được (đề thủ công).
  - Sửa đề đã phát hành bị chặn.
  - Gỡ phát hành thì học viên không còn thấy đề; sau đó mở lại để sửa thì đề về Nháp.
  - Lịch sử ghi đủ 10 bước.
- **Cách 1:**
  - Hạn nộp ở quá khứ bị chặn.
  - Giao instructor1: chỉ instructor1 thấy đề; gửi duyệt khi đề rỗng thì bị chặn; nhập ma trận rồi gửi duyệt được.
  - Admin (người giao) duyệt được. Lỗi Admin bị coi là người soạn được phát hiện và sửa ngay trong lần test này.
- **Admin tự upload:**
  - Tệp giả PDF bị chặn.
  - PDF hợp lệ lưu được và gửi duyệt được; Admin tự duyệt bị chặn; đề không hiện trong hàng chờ của chính Admin.
  - Giao instructor2 duyệt thay thì duyệt được.
- **Tải tệp đề:** Admin 200 (`application/pdf`); instructor2 khi chưa được giao 404, sau khi được giao 200; học viên bị chặn.
- **Smoke test:** các trang Admin / Instructor / Learner liên quan trả 200; log không có exception.

## 4. Còn lại / lưu ý
- Học viên hiện vẫn thấy mọi đề đã phát hành. Việc lọc theo lớp (dùng `ExamClasses`) và chặn thi khi lớp khoá làm ở **GĐ6**.
- Chưa có thông báo e-mail khi đề được giao, duyệt hoặc từ chối; chỉ có badge và hàng chờ trong hệ thống.
- Tiếp theo: **GĐ5** – ngân hàng bài thực hành Word / PPT / Excel, đề luyện tập, đáp án tham khảo.
