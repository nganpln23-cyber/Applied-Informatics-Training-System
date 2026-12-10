# Báo cáo 04 — Gộp code cả 5 thành viên và sửa lỗi tích hợp

- **Ngày:** 2026-12-10
- **Người thực hiện:** quocvinh10102005-debug, theo hướng dẫn tích hợp của Member 5 (nganpln23-cyber) trong `docs/Member5-Progress-Analytics-AI.md`
- **Nhánh:** `integration/all-members` (tách từ `main`), gồm:
  - `e021562` merge M1 + M2 + M3 + M5 (qua `feature/practice-exam`)
  - `e58af44` merge M4
  - `5c8076e` sửa lỗi tích hợp
- **Đề nghị:** ngancyber (Member 5, phụ trách tích hợp) review rồi merge `integration/all-members` vào `develop`.

## Thay đổi theo từng thành viên

| Thành viên | Nhánh | Đã sửa gì |
|---|---|---|
| Member 1 (chan325-ndc) | `feature/identity-admin` | Không sửa code. Chỉ gỡ link menu tới trang chưa tồn tại trong `_AdminLayout` (Classes, Reports, Settings) và `_InstructorLayout` (My Classes, Submissions) vì đang lỗi 404. Link "Modules" của học viên giờ mở trang `/Practice` |
| Member 2 (Thinhhh) | `feature/question-bank` | Không sửa |
| Member 3 (quocvinh10102005-debug) | `feature/practice-exam` | Không sửa (đã gộp nguyên trạng) |
| Member 4 (HongHanh-software) | `feature/practical-submission` | **Sửa nhiều để chạy chung với project** (chi tiết bên dưới) |
| Member 5 (nganpln23-cyber) | `feature/progress-ai-analytics` | Không sửa. Member 4 giờ gọi `IProgressService.RecordPracticalResultAsync` sau khi chấm, nên dashboard/tiến độ hiển thị điểm thực hành |

## Chi tiết sửa phần Member 4

| Vấn đề | Đã sửa |
|---|---|
| `[Authorize]` bị comment; khách chưa đăng nhập nộp bài được với id `"test-learner"` | `PracticalTaskController` chỉ cho Learner; bỏ fallback `test-learner` |
| Bài nộp và file đáp án mẫu nằm trong `wwwroot/uploads`, ai có link cũng tải được | Lưu vào `App_Data/uploads` (không public). Tải qua action có phân quyền: học viên chỉ tải file của mình; đáp án mẫu chỉ mở sau khi bài đã chấm; giảng viên chỉ tải bài của bài tập mình tạo. Có kiểm tra path traversal |
| Học viên nộp được `.pdf`, `.zip` | Bài nộp chỉ nhận `.docx/.xlsx/.pptx` (vẫn kiểm tra chữ ký file). File mẫu/khởi tạo vẫn nhận pdf/zip |
| Migration tạo từ `main` cũ, xung đột với M1/M2/M3/M5 | Xoá 2 migration cũ, tạo migration mới `20261210130232_AddPracticalExercises` trên model đã gộp (chỉ tạo 4 bảng của M4) |
| `TopicId` là ô nhập số tự do, không có khoá ngoại | Dropdown chọn topic đang hoạt động; FK tới `Topics` (Restrict); hiện tên topic thay vì `#id` |
| `LearnerId` không có FK; giảng viên thấy GUID thay vì tên | FK tới `AspNetUsers`; hiện họ tên học viên |
| Giảng viên sửa/chấm được bài tập của người khác | Chỉ quản lý bài tập do mình tạo |
| Điểm tối đa từng tiêu chí lấy từ hidden field (sửa được bằng DevTools) | Kiểm tra theo checklist lưu trong DB |
| Sửa bài tập xoá hết checklist rồi tạo lại, làm hỏng các bài đã chấm | Cập nhật checklist tại chỗ; không cho xoá tiêu chí đã dùng để chấm |
| Xoá bài tập thì xoá luôn bài nộp của học viên (cascade) | Chặn xoá khi đã có bài nộp |
| Một học viên có thể có 2 bài nộp nếu bấm 2 lần | Unique index (bài tập, học viên) |
| Chưa ghi điểm vào tiến độ học | Gọi `IProgressService.RecordPracticalResultAsync`; chấm lại thì thay điểm cũ; ghi audit log |
| Trang học viên không dùng layout Learner | Thêm `Views/PracticalTask/_ViewStart.cshtml` |

## Kiểm thử (DB test riêng `AIT_Integration_Test`, đăng nhập 3 vai trò)

| # | Trường hợp | Kết quả |
|---|---|---|
| 1 | Mọi link menu của Learner, Instructor, Admin (sau khi sửa) | 200 |
| 2 | Tạo bài tập với topic không tồn tại | Báo "Choose an active topic" |
| 3 | Tạo bài tập hợp lệ, kèm file đáp án mẫu | Thành công, hiện tên topic |
| 4 | Khách chưa đăng nhập mở `/PracticalTask` | Chuyển sang trang đăng nhập |
| 5 | Nộp file `.docx` giả (không phải Office) | Bị từ chối |
| 6 | Nộp file `.zip` | Bị từ chối |
| 7 | Nộp `.docx` hợp lệ | Thành công |
| 8 | Học viên tải file của mình / đáp án mẫu trước khi chấm | 200 / bị chặn |
| 9 | Truy cập trực tiếp `/uploads/submissions/` | 404 |
| 10 | Giảng viên xem bài nộp (tên học viên) và tải file | Thành công |
| 11 | Chấm 50 điểm cho tiêu chí 6 điểm (sửa hidden MaxPoints=100) | Báo "must be between 0 and 6" |
| 12 | Chấm 5+3, rồi chấm lại 6+3 | Thành công; tiến độ học viên hiện 90% (1 bài) |
| 13 | Học viên tải đáp án mẫu sau khi chấm | 200 |
| 14 | Nộp lại sau khi đã chấm | Bị chặn |
| 15 | Xoá bài tập đã có bài nộp | Bị chặn, có thông báo |
| 16 | Admin mở trang giảng viên | Bị chặn |
| 17 | Trang Practice/Examination của Member 3 | 200 |

## Việc mỗi thành viên cần làm
- **Mọi người:** sau khi `integration/all-members` được merge vào `develop`, tạo nhánh mới từ `develop` để làm tiếp. Xoá database local cũ rồi chạy lại migration: `cd AppliedInformaticsTraining.Web`, `dotnet ef database drop -f`, `dotnet ef database update`. Lý do: migration của M4 đã được thay.
- **Member 4:** đọc bảng trên. Các link file trong view giờ dùng `Url.Action(...)`, không dùng đường dẫn trực tiếp nữa.
- **Member 1 / Member 5:** khi có entity `Class`/`ClassMember` thì thêm lại menu Classes; Reports/Settings của Admin chưa có trang.

## Còn lại
- Bài thực hành chưa có hạn nộp, giới hạn thời gian và trạng thái "Returned for resubmission" (kế hoạch có yêu cầu).
- Chưa có lớp học (Class), nên chưa lọc theo lớp.
