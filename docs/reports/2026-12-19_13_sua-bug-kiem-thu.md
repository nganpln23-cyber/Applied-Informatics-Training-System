# Báo cáo – Sửa 14 bug từ đợt kiểm thử và chạy lại bộ test

- Ngày: 2026-12-19
- Người thực hiện: nganpln23-cyber
- Nhánh: `integration/all-members`
- Commit: `29e0226` (BUG-001 đến 010), `0b37830` (BUG-011 đến 014, bộ test dùng đồng hồ giả lập), báo cáo này và tài liệu kiểm thử commit ngay sau.
- Yêu cầu: anh Tuân đồng ý sửa các bug trong `docs/BUGS.md`, bắt đầu từ 2 bug High, rồi chạy lại bộ test.

## Kết quả

| Lần chạy | Commit | Pass | Fail | Blocked | Cần xác nhận | Not run | P1 | Tiêu chí kết thúc |
|---|---|---|---|---|---|---|---|---|
| Lần 1 | `2769f19` | 189 | 15 | 10 | 2 | 3 | 94,2 % | Không đạt |
| Lần 2 | `0b37830` | **210** | **0** | 4 | 2 | 3 | **100 %** | **Đạt** |

Không còn bug Critical / High. 4 TC Blocked còn lại là tính năng chưa có (trả bài yêu cầu nộp lại, huy hiệu, import câu hỏi, chứng chỉ). 2 TC "Cần xác nhận" cần nhóm quyết định (số câu của đề, lịch sử bản nộp). Chi tiết: [docs/TEST_REPORT.md](../TEST_REPORT.md), cách sửa từng bug: [docs/BUGS.md](../BUGS.md).

## Thay đổi theo từng thành viên

| Thành viên | Thay đổi |
|---|---|
| M1 identity-admin | BUG-001: đăng xuất đổi security stamp, cookie cũ không dùng lại được. BUG-002: chi tiết môn học có bảng các lớp của môn. BUG-011: bỏ mật khẩu demo khỏi `appsettings.Development.json`, đặt bằng User Secrets (CLAUDE.md có hướng dẫn). Khoá lớp (`ClassService`, `ClassAccessService`) lấy ngày từ `TimeProvider` |
| M2 question-bank | BUG-003: chặn hai đáp án trùng nội dung, form hiện lỗi của từng đáp án. BUG-004: Admin sửa được mọi câu hỏi (`/Admin/QuestionBank/Edit`) |
| M3 practice-exam | BUG-005: GV phát hành đề đã duyệt cho lớp mình (`/Instructor/Exams/Publish`), không được lớp của GV khác. BUG-006: duyệt / từ chối đồng thời chỉ một người thắng. BUG-007: nhật ký từng lần chuyển tab và sự kiện kết nối lại (`/Examination/Reconnected`, `exam.js`). BUG-014: `ExaminationService`, `ExamManagementService` dùng `TimeProvider` |
| M4 practical-submission | BUG-008 (High): file đề bài chuyển vào `App_Data`, tải qua action có kiểm quyền, file cũ trong `wwwroot` tự chuyển khi khởi động. BUG-009: chỉ nhận đúng đuôi file của ứng dụng (Word .docx, Excel .xlsx, PowerPoint .pptx). BUG-012: nhật ký chấm lại có điểm cũ → điểm mới. BUG-014: `PracticeSetService`, `PracticalAccessService`, `PracticalTaskController` dùng `TimeProvider` |
| M5 progress-ai-analytics | BUG-010 (High): trợ lý AI trả 403 khi học viên đang có lượt thi dở, không gọi provider. BUG-013: mọi link "Quay lại" có icon mũi tên và tooltip (13 view) |

## File sửa (ứng dụng)

- `Program.cs` (đăng ký `TimeProvider.System`, chuyển file đề bài cũ), `appsettings.Development.json`, `Data/DbInitializer.cs`
- `Controllers/AccountController.cs`, `AssistantController.cs`, `ExaminationController.cs`, `PracticalTaskController.cs`
- `Areas/Admin/Controllers/ExamsController.cs`, `QuestionBankController.cs`; `Areas/Instructor/Controllers/ExamsController.cs`, `PracticalExercisesController.cs`
- `Services/Implementations/AIService.cs`, `CatalogServices.cs`, `ClassService.cs`, `ExamManagementService.cs`, `ExaminationService.cs`, `PracticeSetService.cs`, `QuestionBankService.cs`; `Services/Interfaces/IAssistantService.cs`, `IExamServices.cs`
- `Helpers/FileUploadHelper.cs`, `Helpers/ViText.cs`, `ViewModels/Admin/CatalogViewModels.cs`
- Views: `Admin/Modules/Details`, `Admin/QuestionBank/Index`, `Instructor/Questions/_QuestionForm`, `Instructor/PracticalExercises/Edit`, `PracticalTask/Details`, `Shared/ExamManagement/Details`, `Shared/ExamManagement/Attempt` và 11 view có link "Quay lại"
- `wwwroot/js/exam.js`
- File mới: `Areas/Admin/Views/QuestionBank/Edit.cshtml`

Không có migration mới, không đổi bảng nào.

## File sửa (bộ test và tài liệu)

- Mới: `AppliedInformaticsTraining.Tests/Infrastructure/TestClock.cs` (đồng hồ thật + độ lệch, thay `TimeProvider` trong test).
- 6 TC thời gian (EXM-004, EXM-005, PB-015, LOCK-002, SOL-007, E2E-002) viết lại bằng `TestClock`, bỏ các test bổ sung tạm thời.
- TC-EXM-018, TC-SEC-008 thêm bước gửi `/Examination/Reconnected` như `exam.js` mới; TC-E2E-001 sửa bộ chọn câu hỏi bị đếm trùng; TC-EXM-004 sửa số câu lưu trước hạn. Không sửa kết quả mong đợi, không nới lỏng assertion (ghi rõ trong TEST_REPORT.md).
- `tools/New-TestReport.ps1`: cột Bug ghi "(đã sửa)" cho TC đã Pass.
- `docs/TEST_REPORT.md` (lần 2), `docs/BUGS.md` (trạng thái và cách sửa), `CLAUDE.md` (mật khẩu demo qua User Secrets).

## Lưu ý cho cả nhóm

- **Mật khẩu demo không còn trong repo.** Trên máy khác, chạy một lần trong `AppliedInformaticsTraining.Web`:
  `dotnet user-secrets set "Seed:Admin:Password" "<mật khẩu>"` và `dotnet user-secrets set "Seed:DemoPassword" "<mật khẩu>"`.
  Trên máy của anh Tuân đã đặt sẵn, đăng nhập như cũ.
- Đăng xuất bây giờ huỷ mọi phiên khác của cùng tài khoản (do đổi security stamp).
- Bài thực hành không còn nhận file PDF. Nếu nhóm muốn nhận PDF thì phải sửa TC-PB-010 trước.
- GV phát hành được đề cho lớp mình; gỡ phát hành vẫn chỉ Admin.

## Việc còn lại

- Nhóm quyết định 2 mục "Cần xác nhận" (TC-EXCFG-005, TC-PB-016).
- 4 tính năng tuỳ chọn chưa có (TC-PB-020, OPT-002, OPT-004, OPT-006).
- Nếu được phép cài Playwright: chạy TC-DEL-002 và E2E bằng trình duyệt thật.
