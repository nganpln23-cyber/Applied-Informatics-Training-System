# Báo cáo 01 — Member 3: Practice mode, Examination & Automatic Grading

- **Ngày:** 2026-12-10
- **Người thực hiện:** quocvinh10102005-debug (Member 3)
- **Nhánh:** `feature/practice-exam` (commit `a1b5d4a` sau khi viết lại lịch sử, trước đó là `2caa727`)
- **Loại thay đổi:** tính năng mới + merge code của các thành viên khác

## Thay đổi theo từng thành viên

| Thành viên | Nhánh | Đã sửa gì trong lần này |
|---|---|---|
| Member 1 (chan325-ndc) | `feature/identity-admin` | **Không sửa code.** Chỉ merge nhánh này vào `feature/practice-exam` để dùng Identity, Module, Topic, audit log. |
| Member 2 (Thinhhh) | `feature/question-bank` | **Không sửa code.** Merge vào `feature/practice-exam`; dùng `Question`/`AnswerOption` để sinh đề và luyện tập (Member 3 tự truy vấn, không đổi file của Member 2). |
| Member 3 (quocvinh10102005-debug) | `feature/practice-exam` | **Toàn bộ phần mới** (xem chi tiết bên dưới). |
| Member 4 (HongHanh-software) | `feature/practical-submission` | **Không sửa, không merge.** Nhánh này tách từ `main` cũ, migration xung đột; cần gộp trên `develop`. |
| Member 5 (nganpln23-cyber) | `feature/progress-ai-analytics` | **Không sửa code.** Merge vào `feature/practice-exam`; Member 3 gọi `IProgressService.RecordQuestionResultsAsync` sau khi chấm, dùng `IAdaptivePracticeService` cho chế độ ôn tập và `_AssistantPanel` cho gợi ý/giải thích AI. |

## Chi tiết phần Member 3

**File mới**
- Models: `Exam`, `ExamTopicRule`, `ExamAttempt`, `AttemptQuestion` (+ `AttemptQuestionOption`), `AttemptAnswer`, `ExamEnums`
- EF: `Data/Configurations/ExamConfiguration.cs`, migration `20261210124512_AddPracticeAndExamination` (chỉ tạo 6 bảng mới)
- Services: `GradingService`, `ExamGenerationService`, `ExamManagementService`, `ExaminationService`, `PracticeService`, `ExamExpiryBackgroundService`
- Controllers: `PracticeController`, `ExaminationController`, `ExamManagementControllerBase`, `Areas/Instructor/.../ExamsController`, `Areas/Admin/.../ExamsController`
- Views: `Views/Practice/*`, `Views/Examination/*`, `Views/Shared/ExamManagement/*`, `Views/Shared/_AttemptReview.cshtml`
- JS/CSS: `wwwroot/js/practice.js`, `exam.js`, `exam-form.js`, `wwwroot/css/exam.css`
- Seed demo: `Data/ExamDemoSeeder.cs`
- Tài liệu: `docs/Member3-Practice-Exam.md`, `docs/Project_Plan.html`, `CLAUDE.md`

**File dùng chung bị sửa (sửa tối thiểu)**
- `Data/ApplicationDbContext.cs`: thêm 6 `DbSet`
- `Program.cs`: đăng ký service Member 3 + background job
- `appsettings.json`: thêm mục `Exam`
- `Data/DbInitializer.cs`: thêm 1 dòng gọi `ExamDemoSeeder`
- `Migrations/ApplicationDbContextModelSnapshot.cs`: cập nhật tự động bởi EF
- `README.md`: thêm link tới tài liệu Member 3

## Kết quả kiểm thử
Build thành công, 0 warning. 16 test end-to-end trên database test riêng đều pass (chi tiết trong `docs/Member3-Practice-Exam.md`, mục 4).

## Việc còn lại
- Gán đề thi cho lớp khi có entity `Class`/`ClassMember`.
- Ảnh chụp màn hình + phần báo cáo cho practice/exam.
- Gộp nhánh Member 4 trên `develop`.
