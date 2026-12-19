# BÁO CÁO KIỂM THỬ

Ngày chạy: 19/12/2026, lần 2 (sau khi sửa bug) | Commit mã ứng dụng được kiểm thử: `0b37830` (nhánh `integration/all-members`; lần 1 ở `2769f19`) | Môi trường: Windows 11, .NET SDK 11.0.101 / net10.0, SQL Server LocalDB, DB riêng `AppliedInformaticsTraining_Test` | Người chạy: nganpln23-cyber (Member 3), bộ test tự động `AppliedInformaticsTraining.Tests`

Nguồn test case: [docs/TEST_CASES.md](TEST_CASES.md) (219 TC, M01–M20). Lỗi tìm thấy và cách sửa: [docs/BUGS.md](BUGS.md).

**Lần 1** (`2769f19`, chưa sửa code): 189 Pass, 15 Fail, 10 Blocked, 2 Cần xác nhận, 3 Not run; P1 94,2 %, không đạt tiêu chí kết thúc.

**Lần 2** (`0b37830`, đã sửa 14 bug): kết quả bên dưới.

## Cách chạy và phạm vi

- **Bộ test:** xUnit, project `AppliedInformaticsTraining.Tests` (thư mục `Integration/`, hạ tầng ở `Infrastructure/`). Mỗi TC là một test mang mã TC trong tên, ví dụ `TC_APV_007_AssignedReviewerCanApprove`; trait `Module` (M01..M20) và `Priority` (P1..P3).
- **Ứng dụng thật trong bộ nhớ:** `WebApplicationFactory<Program>` chạy đúng pipeline của app (Identity, cookie, antiforgery, phân quyền theo area, redirect). Mọi POST đều gửi antiforgery token thật lấy từ trang; không tắt antiforgery.
- **Cơ sở dữ liệu:** SQL Server LocalDB thật, DB riêng `AppliedInformaticsTraining_Test`, xoá và tạo lại bằng migration của dự án ở đầu mỗi lần chạy, không dùng EF InMemory. Có chốt chặn `AssertTestDatabase()`: test dừng nếu app không nối vào DB test.
- **Dữ liệu test (mục 3):** admin01, gv01–gv03, hv01–hv05; MH01 (Word / PowerPoint / Excel = CD01–CD03), MH02; lớp L01 (gv01: hv01, hv02), L02 (gv03: hv03), L03 (đã kết thúc: hv05); 15 câu đã công bố mỗi chủ đề (3 câu nhiều đáp án), 1 câu nháp mỗi chủ đề; đề E01 (15 phút, 10 câu, đạt 50 %, ma trận 4/3/3) phát hành cho L01; bài thực hành Word / PowerPoint / Excel giao cho L01 qua bộ đề. Mật khẩu test chỉ nằm trong `Infrastructure/TestData.cs`.
- **AI và đồng hồ:** provider AI được thay bằng `FakeAiProvider`, `TimeProvider` được thay bằng `TestClock` trong `ConfigureTestServices`; không có lời gọi nào tới Anthropic / Gemini thật.
- **Môi trường ASP.NET:** `Testing` (không phải Development), tức là cookie `Secure`, trang lỗi chung, HSTS như production. TC-SEC-004 chạy thêm một host `Production` có cổng HTTPS.
- **Thứ tự chạy:** P1 → P2 → P3 → M20 (bốn lần `dotnet test` có `--logger trx`); P1 không vượt 30 % Fail nên chạy tiếp các nhóm sau. Bảng kết quả dưới đây sinh từ file TRX bằng `AppliedInformaticsTraining.Tests/tools/New-TestReport.ps1`.
- **Không có trình duyệt:** Playwright chưa cài trên máy (cài cần tải trình duyệt, chưa được phép). Các TC giao diện được kiểm trên HTML/JS mà server trả về; TC chỉ kiểm được bằng thao tác trình duyệt thật được ghi "Not run".
- **Thời gian:** từ lần 2, mọi luật theo giờ (hạn làm bài, hạn nộp, mở bài giải, khoá lớp) dùng `TimeProvider` tiêm qua DI (sửa BUG-014). Bộ test thay bằng `TestClock` (đồng hồ thật + độ lệch), nên các TC "phút 16", "T ± 1 phút", "23:59 ngày D / 00:00 ngày D+1" chạy thật, không còn Blocked. Giờ Việt Nam = múi giờ của máy chạy test (SE Asia Standard Time).
- **Sự cố khi dựng bộ test:** lần chạy thử đầu tiên, chuỗi kết nối test được đặt sau khi `Program.cs` đã đọc cấu hình, nên app tạo và seed DB dev `AppliedInformaticsTraining` (DB này chưa có trên máy vì repo vừa clone). Đã xoá DB đó ngay, chuyển cấu hình test sang biến môi trường và thêm chốt chặn DB. Không có dữ liệu dev nào bị ảnh hưởng.

Lệnh chạy lại:

```
cd AppliedInformaticsTraining.Tests
dotnet test --filter "Priority=P1&Module!=M20" --logger "trx;LogFileName=P1.trx" --results-directory TestResults
dotnet test --filter "Priority=P2&Module!=M20" --logger "trx;LogFileName=P2.trx" --results-directory TestResults
dotnet test --filter "Priority=P3&Module!=M20" --logger "trx;LogFileName=P3.trx" --results-directory TestResults
dotnet test --filter "Module=M20" --logger "trx;LogFileName=M20.trx" --results-directory TestResults
pwsh tools/New-TestReport.ps1
```

## Bảng map TC → Controller/Action/View

| TC ID | Controller/Action hoặc trang | File test |
|---|---|---|
| TC-AUTH-001..016 | `AccountController` Register, Login, Logout, Profile, ChangePassword, ForgotPassword; Identity lockout; `Views/Account/*` | `Integration/M01_AuthTests.cs` |
| TC-ROLE-001..009 | `AreaAuthorizationConvention`, `_DashboardShell` (body `role-*`), Admin / Instructor / Learner dashboards | `Integration/M02_RoleTests.cs` |
| TC-USR-001..005 | `Admin/UsersController` Index, Create, Edit, ToggleActive, ResetPassword | `Integration/M03_M05_AdminTests.cs` |
| TC-SUB-001..011 | `Admin/ModulesController`, `Admin/TopicsController` Index, Create, Edit, Details, Toggle; Learner `/Practice` | `Integration/M03_M05_AdminTests.cs` |
| TC-CLS-001..010 | `Admin/ClassesController` Create, Edit, Details, Enroll; `Instructor/ClassesController`; `MyClassesController` | `Integration/M03_M05_AdminTests.cs` |
| TC-QB-001..017 | `Instructor/QuestionsController` Create, Edit, Delete, TogglePublish; `Admin/QuestionBankController`; `QuestionBankService`, `QuestionImageService` | `Integration/M06_M07_QuestionPracticeTests.cs` |
| TC-PRC-001..007 | `PracticeController` Index, Check; `Views/Practice/Session.cshtml`; `PracticeService` | `Integration/M06_M07_QuestionPracticeTests.cs` |
| TC-EXCFG-001..011 | `ExamManagementControllerBase` Create, Edit (Instructor / Admin), `Admin/ExamsController` + `Instructor/ExamsController` Publish; `PracticeSetsControllerBase` Create; `ExaminationController` Index | `Integration/M08_M09_ExamConfigApprovalTests.cs` |
| TC-APV-001..016 | `Admin/ExamsController` Assign, AssignReviewer, Approve, Reject, Publish; `Instructor/ExamsController` Submit, Approve, Reviews; `ExamManagementService`; `ExamReviewHistory` | `Integration/M08_M09_ExamConfigApprovalTests.cs` |
| TC-EXM-001..018 | `ExaminationController` Start, Take, Save, Submit, Result, History, TabHidden, Reconnected; `ExaminationService`, `GradingService`, `ExamExpiryBackgroundService`; `Instructor/ExamsController` Attempt | `Integration/M10_ExamTakingTests.cs` |
| TC-PB-001..022 | `Instructor/PracticalExercisesController` Index, Create, Grade, SubmissionFile; `PracticalTaskController` Details, Submit, MyFile, Starter; `FileUploadHelper`; `wwwroot/uploads/starters` | `Integration/M11_M14_PracticalClassTests.cs` |
| TC-SOL-001..007 | `Instructor/PracticalExercisesController` Edit (SampleResultFile); `PracticalTaskController` Sample; `PracticalAccessService` | `Integration/M11_M14_PracticalClassTests.cs` |
| TC-LOCK-001..007 | `Admin/ClassesController` SetLock; `ClassLockRules`; `PracticalTaskController` Submit; `ExaminationController` Start | `Integration/M11_M14_PracticalClassTests.cs` |
| TC-DEL-001..013 | `Admin/ClassesController` RemoveLearner; `Instructor/ClassesController` RequestRemoval; `Admin/RemovalRequestsController` Index, Review; `ClassService` | `Integration/M11_M14_PracticalClassTests.cs` |
| TC-PROG-001..008 | `LearnerController` Index; `ProgressController` Index, Activity, Recommended; `Instructor/AnalyticsController` Index; `ProgressService` | `Integration/M15_M16_ProgressAiTests.cs` |
| TC-AI-001..013 | `AssistantController` Hint, Explain (403 khi đang thi); `Instructor/AiQuestionDraftsController` Generate, Save; `AIService`; `Program.cs` (chọn provider); `AIUsageLogs` | `Integration/M15_M16_ProgressAiTests.cs` |
| TC-UI-001..010 | `Views/Examination/Take.cshtml`, `wwwroot/js/exam.js`, `Views/Practice/Session.cshtml`, `Views/Shared/ExamManagement/Attempt.cshtml`, `Views/Account/*`, `components.css` | `Integration/M17_M20_UiSecurityE2ETests.cs` |
| TC-SEC-001..011 | Các trang hiển thị dữ liệu người dùng nhập; ô tìm kiếm; antiforgery toàn cục; `Program.cs` (HTTPS, cookie, trang lỗi); `AspNetUsers`; `AuditLogs`; danh sách Admin | `Integration/M17_M20_UiSecurityE2ETests.cs` |
| TC-OPT-001..006 | `ProgressController` AdaptiveSet; `QuickQuizController` Leaderboard; `Instructor/AnalyticsController` Export; `PracticalTaskController` CheckSheet | `Integration/M17_M20_UiSecurityE2ETests.cs` |
| TC-E2E-001..002 | Toàn bộ luồng qua HTTP: Modules, Topics, Classes, Questions, PracticalExercises, PracticeSets, Exams, Practice, Examination, PracticalTask, Progress | `Integration/M17_M20_UiSecurityE2ETests.cs` |

## Tổng hợp

| Module | Thành viên | Tổng | Pass | Fail | Blocked | Cần xác nhận | Not run |
|---|---|---|---|---|---|---|---|
| M01 Đăng ký, đăng nhập, hồ sơ | Thành viên 1 | 16 | 16 | 0 | 0 | 0 | 0 |
| M02 Phân quyền và layout | Thành viên 1 | 9 | 9 | 0 | 0 | 0 | 0 |
| M03 Quản lý người dùng | Thành viên 1 | 5 | 5 | 0 | 0 | 0 | 0 |
| M04 Môn học (Module) và chủ đề (Topic) | Thành viên 1 | 11 | 11 | 0 | 0 | 0 | 0 |
| M05 Lớp học | Thành viên 1 (đề xuất) | 10 | 10 | 0 | 0 | 0 | 0 |
| M06 Ngân hàng câu hỏi | Thành viên 2 | 17 | 17 | 0 | 0 | 0 | 0 |
| M07 Luyện tập trắc nghiệm (Practice mode) | Thành viên 3 | 7 | 7 | 0 | 0 | 0 | 0 |
| M08 Cấu hình và tạo đề | Thành viên 3 | 11 | 10 | 0 | 0 | 1 | 0 |
| M09 Quy trình duyệt đề | Thành viên 3 (đề xuất) | 16 | 16 | 0 | 0 | 0 | 0 |
| M10 Làm bài thi có giờ, chấm tự động, lịch sử | Thành viên 3 | 18 | 18 | 0 | 0 | 0 | 0 |
| M11 Bài thực hành, nộp file, chấm checklist | Thành viên 4 | 22 | 20 | 0 | 1 | 1 | 0 |
| M12 Bài giải tham khảo | Thành viên 4 (đề xuất) | 7 | 7 | 0 | 0 | 0 | 0 |
| M13 Khóa lớp học | Thành viên 1 (đề xuất) | 7 | 7 | 0 | 0 | 0 | 0 |
| M14 Xóa học viên và đề xuất xóa | Thành viên 1 (đề xuất) | 13 | 12 | 0 | 0 | 0 | 1 |
| M15 Tiến độ và thống kê | Thành viên 5 | 8 | 8 | 0 | 0 | 0 | 0 |
| M16 AI hỗ trợ | Thành viên 5 | 13 | 12 | 0 | 0 | 0 | 1 |
| M17 Giao diện | Thành viên 5 (tích hợp) | 10 | 9 | 0 | 0 | 0 | 1 |
| M18 Bảo mật chung và toàn vẹn bài thi | Tất cả thành viên | 11 | 11 | 0 | 0 | 0 | 0 |
| M19 Tính năng nâng cao (tùy chọn) | Thành viên 5, 4 | 6 | 3 | 0 | 3 | 0 | 0 |
| M20 Kịch bản đầu cuối (E2E) | Thành viên 5 | 2 | 2 | 0 | 0 | 0 | 0 |
| **Tổng** | | **219** | **210** | **0** | **4** | **2** | **3** |

Theo ưu tiên (tỉ lệ Pass trên số TC đã chạy, không tính Blocked / Not run): P1 100% Pass (124/124 TC đã chạy, 124 TC) | P2 97.1% Pass (68/70 TC đã chạy, 72 TC) | P3 100% Pass (18/18 TC đã chạy, 23 TC)

## Chi tiết

| TC ID | Ưu tiên | Tiêu đề | Trạng thái | Kết quả thực tế | Bug ID | Bằng chứng (test) |
|---|---|---|---|---|---|---|
| TC-AUTH-001 | P1 | Đăng ký hợp lệ | Pass | Như mong đợi |  | `TC_AUTH_001_ValidRegistrationCreatesLearner (0.1 s)` |
| TC-AUTH-002 | P1 | Đăng ký email trùng | Pass | Như mong đợi |  | `TC_AUTH_002_DuplicateEmailRejected (0.1 s)` |
| TC-AUTH-003 | P1 | Đăng ký username trùng | Pass | Như mong đợi |  | `TC_AUTH_003_DuplicateUserNameRejected (0 s)` |
| TC-AUTH-004 | P2 | Độ dài username | Pass | Như mong đợi |  | `TC_AUTH_004_UserNameLength (0.2 s)` |
| TC-AUTH-005 | P2 | Ký tự username | Pass | Như mong đợi |  | `TC_AUTH_005_UserNameCharacters (0.1 s)` |
| TC-AUTH-006 | P2 | Email | Pass | Như mong đợi |  | `TC_AUTH_006_EmailFormatAndLength (0.1 s)` |
| TC-AUTH-007 | P1 | Quy tắc mật khẩu | Pass | Như mong đợi |  | `TC_AUTH_007_PasswordRules(password: "Abcd1234", ruleWord: "ký tự đặc biệt") (0 s)` |
| TC-AUTH-008 | P2 | Xác nhận mật khẩu không khớp | Pass | Như mong đợi |  | `TC_AUTH_008_ConfirmPasswordMismatch (0 s)` |
| TC-AUTH-009 | P1 | Không tự chọn được vai trò khi đăng ký | Pass | Như mong đợi |  | `TC_AUTH_009_RoleCannotBeChosenAtRegistration (0.2 s)` |
| TC-AUTH-010 | P1 | Đăng nhập đúng 3 vai trò | Pass | Như mong đợi |  | `TC_AUTH_010_EachRoleLandsOnItsDashboard (0.5 s)` |
| TC-AUTH-011 | P1 | Sai mật khẩu | Pass | Như mong đợi |  | `TC_AUTH_011_WrongPasswordAndUnknownUserGiveSameMessage (0.1 s)` |
| TC-AUTH-012 | P1 | Khóa tài khoản khi đăng nhập sai nhiều lần | Pass | Như mong đợi |  | `TC_AUTH_012_LockoutAfterRepeatedFailures (0.5 s)` |
| TC-AUTH-013 | P1 | Tài khoản bị vô hiệu không đăng nhập được | Pass | Như mong đợi |  | `TC_AUTH_013_DeactivatedAccountCannotSignIn (0.2 s)` |
| TC-AUTH-014 | P2 | Đăng xuất vô hiệu phiên | Pass | Như mong đợi | BUG-001 (đã sửa) | `TC_AUTH_014_LogoutInvalidatesSession (0.2 s)` |
| TC-AUTH-015 | P2 | Sửa hồ sơ | Pass | Như mong đợi |  | `TC_AUTH_015_EditOwnProfileOnly (0.3 s)` |
| TC-AUTH-016 | P3 | Quên mật khẩu | Pass | Như mong đợi |  | `TC_AUTH_016_ForgotPasswordSameAnswer (0 s)` |
| TC-ROLE-001 | P1 | Chưa đăng nhập mở trang cần quyền | Pass | Như mong đợi |  | `TC_ROLE_001_AnonymousIsSentToLogin (0 s)` |
| TC-ROLE-002 | P1 | Learner mở URL Admin hoặc Instructor | Pass | Như mong đợi |  | `TC_ROLE_002_LearnerCannotOpenAdminOrInstructorPages (0.1 s)` |
| TC-ROLE-003 | P1 | Instructor mở URL Admin | Pass | Như mong đợi |  | `TC_ROLE_003_InstructorCannotOpenAdminPages (0.1 s)` |
| TC-ROLE-004 | P1 | Learner gọi action POST quản trị | Pass | Như mong đợi |  | `TC_ROLE_004_LearnerCannotCallAdminPosts (0.2 s)` |
| TC-ROLE-005 | P1 | GV truy cập lớp không phụ trách (IDOR) | Pass | Như mong đợi |  | `TC_ROLE_005_InstructorCannotOpenOtherClass (0.2 s)` |
| TC-ROLE-006 | P1 | HV truy cập tài nguyên lớp khác (IDOR) | Pass | Như mong đợi |  | `TC_ROLE_006_LearnerCannotOpenOtherClassResources (0.6 s)` |
| TC-ROLE-007 | P3 | Đúng layout theo vai trò | Pass | Như mong đợi |  | `TC_ROLE_007_LayoutPerRole (0.6 s)` |
| TC-ROLE-008 | P2 | Menu đúng theo vai trò | Pass | Như mong đợi |  | `TC_ROLE_008_MenuPerRoleAndNoDirectRemoveForInstructor (0.6 s)` |
| TC-ROLE-009 | P3 | Trang Access Denied | Pass | Như mong đợi |  | `TC_ROLE_009_FriendlyAccessDeniedPage (0.1 s)` |
| TC-USR-001 | P2 | Danh sách người dùng | Pass | Như mong đợi |  | `TC_USR_001_SearchFilterPaging (0.3 s)` |
| TC-USR-002 | P2 | Sửa thông tin cơ bản | Pass | Như mong đợi |  | `TC_USR_002_EditBasicInfo (0.2 s)` |
| TC-USR-003 | P1 | Vô hiệu hóa và kích hoạt | Pass | Như mong đợi |  | `TC_USR_003_DeactivateBlocksNextRequestAndReactivate (0.5 s)` |
| TC-USR-004 | P1 | Gán vai trò | Pass | Như mong đợi |  | `TC_USR_004_AssignInstructorRole (0.4 s)` |
| TC-USR-005 | P1 | Không mất Admin hoạt động cuối cùng | Pass | Như mong đợi |  | `TC_USR_005_LastActiveAdminIsProtected (0.5 s)` |
| TC-SUB-001 | P1 | Tạo module hợp lệ | Pass | Như mong đợi |  | `TC_SUB_001_CreateModule (0.1 s)` |
| TC-SUB-002 | P2 | Trùng tên module | Pass | Như mong đợi |  | `TC_SUB_002_DuplicateModuleName (0.1 s)` |
| TC-SUB-003 | P2 | Độ dài tên module, topic | Pass | Như mong đợi |  | `TC_SUB_003_NameLength (0.2 s)` |
| TC-SUB-004 | P1 | Một module nhiều topic | Pass | Như mong đợi |  | `TC_SUB_004_ModuleHasManyTopicsInOrder (0.2 s)` |
| TC-SUB-005 | P2 | Trùng tên topic | Pass | Như mong đợi |  | `TC_SUB_005_DuplicateTopicName (0.1 s)` |
| TC-SUB-006 | P2 | Topic phải thuộc module | Pass | Như mong đợi |  | `TC_SUB_006_TopicNeedsModule (0.1 s)` |
| TC-SUB-007 | P1 | Xóa topic đang được dùng | Pass | Như mong đợi |  | `TC_SUB_007_TopicInUseCannotBeDeleted (0.2 s)` |
| TC-SUB-008 | P2 | Xóa module đang có topic hoặc lớp | Pass | Như mong đợi |  | `TC_SUB_008_ModuleInUseCannotBeDeleted (0.1 s)` |
| TC-SUB-009 | P2 | Module ngưng hoạt động | Pass | Như mong đợi |  | `TC_SUB_009_InactiveModuleHiddenFromLearners (0.6 s)` |
| TC-SUB-010 | P3 | Tìm kiếm module, topic | Pass | Như mong đợi |  | `TC_SUB_010_SearchModulesAndTopics (0.2 s)` |
| TC-SUB-011 | P1 | Một module nhiều lớp | Pass | Như mong đợi | BUG-002 (đã sửa) | `TC_SUB_011_ModuleDetailsListsItsClasses (0.1 s)` |
| TC-CLS-001 | P1 | Tạo lớp hợp lệ | Pass | Như mong đợi |  | `TC_CLS_001_CreateClassWith15Sessions (0.2 s)` |
| TC-CLS-002 | P1 | Tạo lớp không có GV | Pass | Như mong đợi |  | `TC_CLS_002_ClassWithoutInstructorRejected (0.2 s)` |
| TC-CLS-003 | P1 | Một lớp chỉ một GV | Pass | Như mong đợi |  | `TC_CLS_003_OneInstructorPerClass (0.3 s)` |
| TC-CLS-004 | P2 | Đổi GV phụ trách | Pass | Như mong đợi |  | `TC_CLS_004_ChangeInstructor (0.3 s)` |
| TC-CLS-005 | P2 | Ngày kết thúc trước ngày bắt đầu | Pass | Như mong đợi |  | `TC_CLS_005_EndBeforeStartRejected (0.1 s)` |
| TC-CLS-006 | P2 | TKB 15 buổi | Pass | Như mong đợi |  | `TC_CLS_006_Timetable15SessionsWithinDates (0.1 s)` |
| TC-CLS-007 | P1 | Thêm HV vào lớp | Pass | Như mong đợi |  | `TC_CLS_007_AddLearner (0.3 s)` |
| TC-CLS-008 | P2 | Thêm HV trùng | Pass | Như mong đợi |  | `TC_CLS_008_DuplicateEnrollmentRejected (0.1 s)` |
| TC-CLS-009 | P1 | HV chỉ thấy lớp của mình | Pass | Như mong đợi |  | `TC_CLS_009_LearnerSeesOnlyOwnClasses (0.2 s)` |
| TC-CLS-010 | P2 | Chỉ Learner được thêm làm HV | Pass | Như mong đợi |  | `TC_CLS_010_OnlyLearnersCanBeEnrolled (0.2 s)` |
| TC-QB-001 | P1 | Tạo câu một đáp án hợp lệ | Pass | Như mong đợi |  | `TC_QB_001_CreateSingleChoice (0.1 s)` |
| TC-QB-002 | P1 | Câu một đáp án không có đáp án đúng | Pass | Như mong đợi |  | `TC_QB_002_SingleChoiceWithoutCorrectRejected (0.1 s)` |
| TC-QB-003 | P1 | Câu một đáp án có 2 đáp án đúng | Pass | Như mong đợi |  | `TC_QB_003_SingleChoiceWithTwoCorrectRejected (0.1 s)` |
| TC-QB-004 | P1 | Câu nhiều đáp án hợp lệ | Pass | Như mong đợi |  | `TC_QB_004_CreateMultipleChoice (0.1 s)` |
| TC-QB-005 | P1 | Câu nhiều đáp án chỉ có 1 đúng | Pass | Như mong đợi |  | `TC_QB_005_MultipleChoiceWithOneCorrectRejected (0.1 s)` |
| TC-QB-006 | P2 | Phương án rỗng hoặc trùng | Pass | Như mong đợi | BUG-003 (đã sửa) | `TC_QB_006_EmptyOrDuplicateOptionsRejected (0.1 s)` |
| TC-QB-007 | P2 | Độ dài nội dung câu | Pass | Như mong đợi |  | `TC_QB_007_ContentLength (0.1 s)` |
| TC-QB-008 | P2 | Độ khó ngoài danh sách | Pass | Như mong đợi |  | `TC_QB_008_UnknownDifficultyRejected (0.1 s)` |
| TC-QB-009 | P1 | Câu có hình | Pass | Như mong đợi |  | `TC_QB_009_QuestionImageShownEverywhere (0.6 s)` |
| TC-QB-010 | P1 | File giả dạng ảnh | Pass | Như mong đợi |  | `TC_QB_010_FakeImageRejectedByContent (0.1 s)` |
| TC-QB-011 | P2 | Ảnh vượt dung lượng | Pass | Như mong đợi |  | `TC_QB_011_ImageSizeLimit (0.2 s)` |
| TC-QB-012 | P2 | Lưu ảnh an toàn | Pass | Như mong đợi |  | `TC_QB_012_ImageStoredSafely (0.1 s)` |
| TC-QB-013 | P2 | Tìm, lọc, phân trang, sắp xếp | Pass | Như mong đợi |  | `TC_QB_013_SearchFilterSortPage (0.4 s)` |
| TC-QB-014 | P1 | GV chỉ sửa câu của mình | Pass | Như mong đợi |  | `TC_QB_014_InstructorEditsOnlyOwnQuestions (0.2 s)` |
| TC-QB-015 | P2 | Admin quản lý mọi câu | Pass | Như mong đợi | BUG-004 (đã sửa) | `TC_QB_015_AdminManagesEveryQuestion (0.2 s)` |
| TC-QB-016 | P1 | Câu chưa publish | Pass | Như mong đợi |  | `TC_QB_016_UnpublishedQuestionsNeverUsed (0.7 s)` |
| TC-QB-017 | P1 | HV không đọc được ngân hàng câu hỏi | Pass | Như mong đợi |  | `TC_QB_017_LearnerCannotReadQuestionBank (0.6 s)` |
| TC-PRC-001 | P1 | Tải câu theo topic | Pass | Như mong đợi |  | `TC_PRC_001_OnlyPublishedQuestionsOfTopic (0.2 s)` |
| TC-PRC-002 | P1 | Không lộ đáp án trước khi nộp | Pass | Như mong đợi |  | `TC_PRC_002_NoAnswerOrExplanationBeforeSubmit (0.2 s)` |
| TC-PRC-003 | P1 | Câu một đáp án | Pass | Như mong đợi |  | `TC_PRC_003_SingleChoiceFeedback (0.5 s)` |
| TC-PRC-004 | P1 | Câu nhiều đáp án | Pass | Như mong đợi |  | `TC_PRC_004_MultipleChoiceExactMatch (0.6 s)` |
| TC-PRC-005 | P3 | Nộp khi chưa chọn | Pass | Như mong đợi |  | `TC_PRC_005_SubmitWithoutSelection (0.4 s)` |
| TC-PRC-006 | P3 | Topic chưa có câu | Pass | Như mong đợi |  | `TC_PRC_006_EmptyTopicFriendly (0.1 s)` |
| TC-PRC-007 | P2 | Kết quả luyện tập được lưu | Pass | Như mong đợi |  | `TC_PRC_007_ResultsStoredForProgress (1 s)` |
| TC-EXCFG-001 | P1 | Tạo đề thi hợp lệ | Pass | Như mong đợi |  | `TC_EXCFG_001_CreateExamDraft (0.2 s)` |
| TC-EXCFG-002 | P2 | Thời lượng | Pass | Như mong đợi |  | `TC_EXCFG_002_DurationBounds (0.5 s)` |
| TC-EXCFG-003 | P2 | Số câu | Pass | Như mong đợi |  | `TC_EXCFG_003_QuestionCountBounds (0.6 s)` |
| TC-EXCFG-004 | P1 | Ma trận vượt số câu đang có | Pass | Như mong đợi |  | `TC_EXCFG_004_MatrixLimitedByAvailableQuestions (0.3 s)` |
| TC-EXCFG-005 | P2 | Tổng ma trận khác số câu của đề | Cần xác nhận | Form không có ô "số câu của đề": số câu = tổng ma trận, nên không thể lệch. Giả định 4 không áp dụng được như mô tả. |  | `TC_EXCFG_005_MatrixTotalMustEqualQuestionCount (0.2 s)` |
| TC-EXCFG-006 | P2 | Chọn câu thủ công | Pass | Như mong đợi |  | `TC_EXCFG_006_ManualSelection (0.2 s)` |
| TC-EXCFG-007 | P2 | Đề thi chỉ lấy câu trắc nghiệm | Pass | Như mong đợi |  | `TC_EXCFG_007_ExamOnlyTakesQuizQuestions (0.3 s)` |
| TC-EXCFG-008 | P1 | Đề luyện tập thực hành 3 phần | Pass | Như mong đợi |  | `TC_EXCFG_008_PracticeSetWithWordPowerPointExcel (0.1 s)` |
| TC-EXCFG-009 | P1 | Admin upload đề | Pass | Như mong đợi |  | `TC_EXCFG_009_AdminUploadsExamFile (0.2 s)` |
| TC-EXCFG-010 | P1 | Giao đề cho lớp mình | Pass | Như mong đợi | BUG-005 (đã sửa) | `TC_EXCFG_010_InstructorAssignsOnlyOwnClass (0.5 s)` |
| TC-EXCFG-011 | P1 | HV chỉ thấy đề đã phát hành của lớp mình | Pass | Như mong đợi |  | `TC_EXCFG_011_LearnersSeeOnlyPublishedExamsOfTheirClass (0.4 s)` |
| TC-APV-001 | P1 | Cách 1: Admin chỉ định GV upload | Pass | Như mong đợi |  | `TC_APV_001_AdminAssignsInstructorToUpload (0.4 s)` |
| TC-APV-002 | P1 | Cách 2: GV tự đề xuất | Pass | Như mong đợi |  | `TC_APV_002_InstructorProposesExam (0.3 s)` |
| TC-APV-003 | P1 | Admin duyệt | Pass | Như mong đợi |  | `TC_APV_003_AdminApproves (0.4 s)` |
| TC-APV-004 | P1 | Admin từ chối có lý do | Pass | Như mong đợi |  | `TC_APV_004_AdminRejectsWithReason (0.4 s)` |
| TC-APV-005 | P1 | Từ chối không có lý do | Pass | Như mong đợi |  | `TC_APV_005_RejectWithoutReasonBlocked (0.4 s)` |
| TC-APV-006 | P1 | Gửi lại sau khi bị từ chối | Pass | Như mong đợi |  | `TC_APV_006_ResubmitAfterRejection (0.6 s)` |
| TC-APV-007 | P1 | Admin chỉ định GV khác duyệt | Pass | Như mong đợi |  | `TC_APV_007_AssignedReviewerCanApprove (0.6 s)` |
| TC-APV-008 | P1 | GV không được chỉ định không duyệt được | Pass | Như mong đợi |  | `TC_APV_008_UnassignedInstructorCannotReview (0.5 s)` |
| TC-APV-009 | P1 | Không tự duyệt đề của mình | Pass | Như mong đợi |  | `TC_APV_009_NoSelfReview (0.5 s)` |
| TC-APV-010 | P1 | Phát hành sai trạng thái | Pass | Như mong đợi |  | `TC_APV_010_PublishOnlyApproved (1.1 s)` |
| TC-APV-011 | P2 | Duyệt đề chưa gửi | Pass | Như mong đợi |  | `TC_APV_011_CannotApproveDraft (0.4 s)` |
| TC-APV-012 | P2 | Hai người xử lý cùng lúc | Pass | Như mong đợi | BUG-006 (đã sửa) | `TC_APV_012_ConcurrentReviewersOnlyOneWins (0.6 s)` |
| TC-APV-013 | P1 | Lịch sử duyệt đầy đủ | Pass | Như mong đợi |  | `TC_APV_013_FullReviewHistory (0.8 s)` |
| TC-APV-014 | P1 | Phát hành đề đã duyệt | Pass | Như mong đợi |  | `TC_APV_014_PublishApprovedToClass (0.8 s)` |
| TC-APV-015 | P2 | Sửa đề đã duyệt | Pass | Như mong đợi |  | `TC_APV_015_EditApprovedExam (0.9 s)` |
| TC-APV-016 | P3 | Nhãn trạng thái | Pass | Như mong đợi |  | `TC_APV_016_StatusBadges (0.7 s)` |
| TC-EXM-001 | P1 | Bắt đầu bài thi | Pass | Như mong đợi |  | `TC_EXM_001_StartCreatesAttemptSnapshot (0.4 s)` |
| TC-EXM-002 | P2 | Xáo trộn câu và phương án | Pass | Như mong đợi |  | `TC_EXM_002_QuestionsAndOptionsShuffled (0.9 s)` |
| TC-EXM-003 | P1 | Bắt đầu đồng thời | Pass | Như mong đợi |  | `TC_EXM_003_ConcurrentStartCreatesOneAttempt (0.4 s)` |
| TC-EXM-004 | P1 | Thời gian do server quyết định | Pass | Như mong đợi | BUG-014 (đã sửa) | `TC_EXM_004_ServerDecidesTime (0.5 s)` |
| TC-EXM-005 | P1 | Hết giờ tự nộp | Pass | Như mong đợi | BUG-014 (đã sửa) | `TC_EXM_005_AutoSubmitWhenTimeIsUp (0.9 s)` |
| TC-EXM-006 | P1 | Gửi đáp án sau khi đã nộp | Pass | Như mong đợi |  | `TC_EXM_006_AnswersAfterSubmitRejected (0.6 s)` |
| TC-EXM-007 | P1 | Tự lưu định kỳ | Pass | Như mong đợi |  | `TC_EXM_007_AutoSaveSurvivesReopen (0.5 s)` |
| TC-EXM-008 | P1 | Nộp hai lần | Pass | Như mong đợi |  | `TC_EXM_008_DoubleSubmitGradedOnce (0.5 s)` |
| TC-EXM-009 | P1 | Chấm câu một đáp án | Pass | Như mong đợi |  | `TC_EXM_009_SingleChoiceScore (0.5 s)` |
| TC-EXM-010 | P1 | Chấm câu nhiều đáp án | Pass | Như mong đợi |  | `TC_EXM_010_MultipleChoiceExactMatch (1.1 s)` |
| TC-EXM-011 | P1 | Phương án không thuộc câu hỏi | Pass | Như mong đợi |  | `TC_EXM_011_OptionOfAnotherQuestionRejected (0.4 s)` |
| TC-EXM-012 | P2 | Đạt hoặc không đạt | Pass | Như mong đợi |  | `TC_EXM_012_PassBoundary (1.1 s)` |
| TC-EXM-013 | P1 | Xem lại bài sau khi nộp | Pass | Như mong đợi |  | `TC_EXM_013_ReviewAfterSubmit (0.5 s)` |
| TC-EXM-014 | P1 | Không lộ đáp án trong lúc thi | Pass | Như mong đợi |  | `TC_EXM_014_NoAnswerFlagsWhileTaking (0.4 s)` |
| TC-EXM-015 | P1 | Lịch sử không đổi khi sửa ngân hàng | Pass | Như mong đợi |  | `TC_EXM_015_HistoryUnchangedWhenBankEdited (0.7 s)` |
| TC-EXM-016 | P1 | Quyền xem kết quả | Pass | Như mong đợi |  | `TC_EXM_016_WhoCanSeeAResult (0.7 s)` |
| TC-EXM-017 | P2 | Lịch sử lượt làm | Pass | Như mong đợi |  | `TC_EXM_017_AttemptHistory (5.7 s)` |
| TC-EXM-018 | P2 | Mất kết nối rồi vào lại | Pass | Như mong đợi | BUG-007 (đã sửa) | `TC_EXM_018_ReconnectKeepsAnswersAndIsLogged (0.5 s)` |
| TC-PB-001 | P1 | Seed đủ số lượng | Pass | Như mong đợi |  | `TC_PB_001_SeedCounts (0 s)` |
| TC-PB-002 | P1 | Tạo bài thực hành | Pass | Như mong đợi |  | `TC_PB_002_CreateExercisePerType (0.4 s)` |
| TC-PB-003 | P2 | Điểm tối đa | Pass | Như mong đợi |  | `TC_PB_003_MaxScoreZero (0.1 s)` |
| TC-PB-004 | P1 | Tổng điểm checklist | Pass | Như mong đợi |  | `TC_PB_004_ChecklistTotal (0.2 s)` |
| TC-PB-005 | P2 | Điểm tiêu chí âm | Pass | Như mong đợi |  | `TC_PB_005_NegativeCriterion (0.1 s)` |
| TC-PB-006 | P2 | Lọc theo loại | Pass | Như mong đợi |  | `TC_PB_006_FilterByType (0.2 s)` |
| TC-PB-007 | P1 | Tải file mẫu | Pass | Như mong đợi |  | `TC_PB_007_DownloadStarterFile (0.3 s)` |
| TC-PB-008 | P1 | Tải file mẫu không có quyền | Pass | Như mong đợi | BUG-008 (đã sửa) | `TC_PB_008_StarterFileWithoutRights (0.3 s)` |
| TC-PB-009 | P1 | Nộp đúng định dạng | Pass | Như mong đợi |  | `TC_PB_009_SubmitRightFormats (0.7 s)` |
| TC-PB-010 | P1 | Sai định dạng | Pass | Như mong đợi | BUG-009 (đã sửa) | `TC_PB_010_WrongFormat (0.3 s)` |
| TC-PB-011 | P2 | Dung lượng | Pass | Như mong đợi |  | `TC_PB_011_SizeLimit (1.1 s)` |
| TC-PB-012 | P1 | File đổi đuôi | Pass | Như mong đợi |  | `TC_PB_012_RenamedFile (0.3 s)` |
| TC-PB-013 | P3 | File rỗng | Pass | Như mong đợi |  | `TC_PB_013_EmptyFile (0.3 s)` |
| TC-PB-014 | P1 | Tên file nguy hiểm | Pass | Như mong đợi |  | `TC_PB_014_DangerousFileName (0.5 s)` |
| TC-PB-015 | P1 | Nộp sau hạn | Pass | Như mong đợi | BUG-014 (đã sửa) | `TC_PB_015_DeadlineBoundary (0.6 s)` |
| TC-PB-016 | P2 | Nộp lại | Cần xác nhận | Nộp lại khi chưa chấm: giữ bản mới nhất nhưng file cũ bị xoá, không có lịch sử bản cũ (giả định 8). Nộp lại khi đã chấm: bị chặn đúng. |  | `TC_PB_016_Resubmit (0.5 s)` |
| TC-PB-017 | P1 | Không tải bài của người khác | Pass | Như mong đợi |  | `TC_PB_017_CannotDownloadOthersSubmission (0.6 s)` |
| TC-PB-018 | P1 | GV chấm theo checklist | Pass | Như mong đợi |  | `TC_PB_018_GradeWithChecklist (0.5 s)` |
| TC-PB-019 | P1 | Điểm tiêu chí vượt giới hạn | Pass | Như mong đợi |  | `TC_PB_019_CriterionPointsOutOfRange (0.6 s)` |
| TC-PB-020 | P2 | Trả bài yêu cầu nộp lại | Blocked – chưa triển khai | Blocked – chưa triển khai: SubmissionStatus chỉ có Submitted/Graded, không có trạng thái Returned for Resubmission |  | `TC_PB_020_ReturnForResubmission` |
| TC-PB-021 | P1 | Chấm bài lớp không phụ trách | Pass | Như mong đợi |  | `TC_PB_021_GradeOtherInstructorsClass (0.3 s)` |
| TC-PB-022 | P2 | HV xem điểm và nhận xét | Pass | Như mong đợi |  | `TC_PB_022_LearnerSeesScoreAndFeedback (0.5 s)` |
| TC-SOL-001 | P1 | GV upload bài giải | Pass | Như mong đợi |  | `TC_SOL_001_UploadSolution (0.2 s)` |
| TC-SOL-002 | P1 | Upload cho lớp không phụ trách | Pass | Như mong đợi |  | `TC_SOL_002_UploadForOtherClass (0.1 s)` |
| TC-SOL-003 | P1 | HV tải bài giải đã mở | Pass | Như mong đợi |  | `TC_SOL_003_DownloadOpenedSolution (0.4 s)` |
| TC-SOL-004 | P1 | Tải trước thời điểm mở | Pass | Như mong đợi |  | `TC_SOL_004_BeforeOpeningTime (0.5 s)` |
| TC-SOL-005 | P1 | HV lớp khác tải | Pass | Như mong đợi |  | `TC_SOL_005_OtherClassLearner (0.2 s)` |
| TC-SOL-006 | P1 | Chưa đăng nhập mở link | Pass | Như mong đợi |  | `TC_SOL_006_AnonymousAndStaticPath (0.2 s)` |
| TC-SOL-007 | P2 | Mở sau hạn nộp | Pass | Như mong đợi | BUG-014 (đã sửa) | `TC_SOL_007_OpensAfterDeadline (0.5 s)` |
| TC-LOCK-001 | P1 | Lớp hết hạn tự khóa | Pass | Như mong đợi |  | `TC_LOCK_001_EndedClassLocked (0.1 s)` |
| TC-LOCK-002 | P1 | Biên thời gian khóa | Pass | Như mong đợi | BUG-014 (đã sửa) | `TC_LOCK_002_LockAtMidnight (0.5 s)` |
| TC-LOCK-003 | P1 | HV ở lớp bị khóa | Pass | Như mong đợi |  | `TC_LOCK_003_LearnerOfLockedClass (0.7 s)` |
| TC-LOCK-004 | P1 | Admin khóa thủ công | Pass | Như mong đợi |  | `TC_LOCK_004_AdminLocksClass (0.5 s)` |
| TC-LOCK-005 | P2 | Admin mở khóa | Pass | Như mong đợi |  | `TC_LOCK_005_AdminUnlocksClass (0.5 s)` |
| TC-LOCK-006 | P1 | Khóa không mất dữ liệu | Pass | Như mong đợi |  | `TC_LOCK_006_LockKeepsData (0.8 s)` |
| TC-LOCK-007 | P2 | GV không khóa được lớp | Pass | Như mong đợi |  | `TC_LOCK_007_InstructorCannotLock (0.3 s)` |
| TC-DEL-001 | P1 | Admin xóa HV thêm nhầm | Pass | Như mong đợi |  | `TC_DEL_001_AdminRemovesLearner (0.4 s)` |
| TC-DEL-002 | P2 | Hủy xác nhận | Not run | Not run – cần trình duyệt: nút Hủy của hộp xác nhận (data-confirm, JavaScript) chỉ kiểm được bằng E2E; Playwright chưa được cài |  | `TC_DEL_002_CancelConfirmation` |
| TC-DEL-003 | P1 | Xóa mềm | Pass | Như mong đợi |  | `TC_DEL_003_SoftDelete (0.4 s)` |
| TC-DEL-004 | P1 | Ghi log xóa | Pass | Như mong đợi |  | `TC_DEL_004_RemovalLogged (0.3 s)` |
| TC-DEL-005 | P2 | Xóa không có lý do | Pass | Như mong đợi |  | `TC_DEL_005_RemoveWithoutReason (0.3 s)` |
| TC-DEL-006 | P1 | GV không xóa trực tiếp | Pass | Như mong đợi |  | `TC_DEL_006_InstructorCannotRemoveDirectly (0.2 s)` |
| TC-DEL-007 | P1 | GV gửi đề xuất xóa | Pass | Như mong đợi |  | `TC_DEL_007_InstructorRequestsRemoval (0.3 s)` |
| TC-DEL-008 | P2 | Đề xuất không có lý do | Pass | Như mong đợi |  | `TC_DEL_008_RequestWithoutReason (0.2 s)` |
| TC-DEL-009 | P1 | Admin duyệt đề xuất | Pass | Như mong đợi |  | `TC_DEL_009_AdminApproves (0.6 s)` |
| TC-DEL-010 | P1 | Admin từ chối đề xuất | Pass | Như mong đợi |  | `TC_DEL_010_AdminRejects (0.5 s)` |
| TC-DEL-011 | P1 | Đề xuất ở lớp không phụ trách | Pass | Như mong đợi |  | `TC_DEL_011_RequestInOtherClass (0.1 s)` |
| TC-DEL-012 | P3 | Đề xuất trùng | Pass | Như mong đợi |  | `TC_DEL_012_DuplicateRequest (0.6 s)` |
| TC-DEL-013 | P1 | HV đã bị xóa mất quyền vào lớp | Pass | Như mong đợi |  | `TC_DEL_013_RemovedLearnerLosesAccess (0.7 s)` |
| TC-PROG-001 | P2 | Dashboard HV | Pass | Như mong đợi |  | `TC_PROG_001_LearnerDashboard (1.7 s)` |
| TC-PROG-002 | P1 | Tính độ chính xác theo topic | Pass | Như mong đợi |  | `TC_PROG_002_AccuracyPerTopic (1.8 s)` |
| TC-PROG-003 | P2 | Ngưỡng hoàn thành topic | Pass | Như mong đợi |  | `TC_PROG_003_CompletionThreshold (0.3 s)` |
| TC-PROG-004 | P1 | HV chỉ thấy dữ liệu của mình | Pass | Như mong đợi |  | `TC_PROG_004_OwnDataOnly (3.3 s)` |
| TC-PROG-005 | P2 | Thống kê lớp của GV | Pass | Như mong đợi |  | `TC_PROG_005_InstructorClassStatistics (2 s)` |
| TC-PROG-006 | P1 | GV không xem thống kê lớp khác | Pass | Như mong đợi |  | `TC_PROG_006_OtherClassStatistics (0.4 s)` |
| TC-PROG-007 | P2 | Không trùng dòng tiến độ | Pass | Như mong đợi |  | `TC_PROG_007_OneProgressRowPerTopic (2.7 s)` |
| TC-PROG-008 | P2 | HV chưa có dữ liệu | Pass | Như mong đợi |  | `TC_PROG_008_LearnerWithoutData (0.4 s)` |
| TC-AI-001 | P1 | Không lộ API key | Pass | Như mong đợi |  | `TC_AI_001_NoApiKeyLeaked (0.6 s)` |
| TC-AI-002 | P1 | Gợi ý khi luyện tập | Pass | Như mong đợi |  | `TC_AI_002_HintWithoutAnswer (0.4 s)` |
| TC-AI-003 | P2 | Giải thích câu sai | Pass | Như mong đợi |  | `TC_AI_003_ExplainWrongAnswer (0.5 s)` |
| TC-AI-004 | P1 | Provider lỗi hoặc quá giờ chờ | Pass | Như mong đợi |  | `TC_AI_004_ProviderErrorOrTimeout (0.4 s)` |
| TC-AI-005 | P2 | Hết quota | Pass | Như mong đợi |  | `TC_AI_005_QuotaExceeded (0.4 s)` |
| TC-AI-006 | P2 | Giới hạn số lần gọi | Pass | Như mong đợi |  | `TC_AI_006_RateLimit (2.7 s)` |
| TC-AI-007 | P2 | Giới hạn độ dài input | Pass | Như mong đợi |  | `TC_AI_007_InputLengthLimit (0.6 s)` |
| TC-AI-008 | P2 | Ghi AIUsageLog | Pass | Như mong đợi |  | `TC_AI_008_UsageLog (0.5 s)` |
| TC-AI-009 | P1 | Không có AI trong lúc thi | Pass | Như mong đợi | BUG-010 (đã sửa) | `TC_AI_009_NoAiDuringExam (0.4 s)` |
| TC-AI-010 | P1 | AI yêu cầu đăng nhập | Pass | Như mong đợi |  | `TC_AI_010_LoginRequired (0 s)` |
| TC-AI-011 | P1 | Nháp câu hỏi do AI soạn | Pass | Như mong đợi |  | `TC_AI_011_AiDraftsNeedReview (0.8 s)` |
| TC-AI-012 | P3 | Đổi provider bằng cấu hình | Pass | Như mong đợi |  | `TC_AI_012_ProviderFromConfiguration (0.3 s)` |
| TC-AI-013 | P3 | Báo cáo chi phí AI | Not run | Not run – Manual: đọc docs/AI_API_REPORT.md (provider, cách tính phí, ước tính, nguồn giá, ngày tra cứu) |  | `TC_AI_013_CostReport` |
| TC-UI-001 | P2 | Nút điều hướng có icon | Pass | Như mong đợi | BUG-013 (đã sửa) | `TC_UI_001_NavigationButtonsHaveIcons (1.2 s)` |
| TC-UI-002 | P2 | Nút ở câu đầu và câu cuối | Pass | Như mong đợi |  | `TC_UI_002_FirstAndLastQuestionButtons (0.4 s)` |
| TC-UI-003 | P3 | Đồng nhất nút | Pass | Như mong đợi |  | `TC_UI_003_ConsistentButtons (0.6 s)` |
| TC-UI-004 | P1 | Cảnh báo khi rời bài thi | Pass | Như mong đợi |  | `TC_UI_004_LeaveWarning (0.6 s)` |
| TC-UI-005 | P1 | Màn hình thi | Pass | Như mong đợi |  | `TC_UI_005_ExamScreen (0.6 s)` |
| TC-UI-006 | P3 | Dùng bàn phím | Pass | Như mong đợi |  | `TC_UI_006_KeyboardAndLabels (0.6 s)` |
| TC-UI-007 | P2 | Desktop và mobile | Pass | Như mong đợi |  | `TC_UI_007_DesktopAndMobile (0.3 s)` |
| TC-UI-008 | P3 | Thông báo validation | Pass | Như mong đợi |  | `TC_UI_008_ValidationAtField (0 s)` |
| TC-UI-009 | P3 | Bảng màu | Not run | Not run – Manual: so màu với bảng màu navy/xanh dương/trắng của kế hoạch |  | `TC_UI_009_ColorPalette` |
| TC-UI-010 | P3 | Trạng thái rỗng | Pass | Như mong đợi |  | `TC_UI_010_EmptyStates (0.6 s)` |
| TC-SEC-001 | P1 | Chống XSS | Pass | Như mong đợi |  | `TC_SEC_001_Xss (3.6 s)` |
| TC-SEC-002 | P1 | Chống SQL injection | Pass | Như mong đợi |  | `TC_SEC_002_SqlInjection (0.8 s)` |
| TC-SEC-003 | P1 | Antiforgery | Pass | Như mong đợi |  | `TC_SEC_003_Antiforgery (0.3 s)` |
| TC-SEC-004 | P2 | HTTPS và cookie | Pass | Như mong đợi |  | `TC_SEC_004_HttpsAndCookie (0.4 s)` |
| TC-SEC-005 | P2 | Không lộ stack trace | Pass | Như mong đợi |  | `TC_SEC_005_NoStackTrace (0.1 s)` |
| TC-SEC-006 | P1 | Mật khẩu được hash | Pass | Như mong đợi |  | `TC_SEC_006_PasswordsHashed (0.1 s)` |
| TC-SEC-007 | P1 | Không commit bí mật | Pass | Như mong đợi | BUG-011 (đã sửa) | `TC_SEC_007_NoSecretsCommitted (0.1 s)` |
| TC-SEC-008 | P2 | Ghi log toàn vẹn bài thi | Pass | Như mong đợi | BUG-007 (đã sửa) | `TC_SEC_008_ExamIntegrityLog (1.3 s)` |
| TC-SEC-009 | P2 | Ghi lịch sử sửa điểm | Pass | Như mong đợi | BUG-012 (đã sửa) | `TC_SEC_009_RegradeHistory (1.5 s)` |
| TC-SEC-010 | P2 | Log không sửa được | Pass | Như mong đợi |  | `TC_SEC_010_LogsReadOnly (0.3 s)` |
| TC-SEC-011 | P3 | Danh sách lớn tải nhanh | Pass | Như mong đợi |  | `TC_SEC_011_LargeListsFast (0.5 s)` |
| TC-OPT-001 | P3 | Luyện tập thích ứng | Pass | Như mong đợi |  | `TC_OPT_001_AdaptivePractice (3.1 s)` |
| TC-OPT-002 | P3 | Điểm thưởng, huy hiệu, bảng xếp hạng | Blocked – chưa triển khai | Blocked – chưa triển khai: không có điểm thưởng/huy hiệu (chỉ có bảng xếp hạng thi nhanh và chuỗi ngày học) |  | `TC_OPT_002_PointsBadgesLeaderboard` |
| TC-OPT-003 | P3 | Xuất PDF/Excel | Pass | Như mong đợi |  | `TC_OPT_003_Export (1.7 s)` |
| TC-OPT-004 | P3 | Import ngân hàng câu hỏi | Blocked – chưa triển khai | Blocked – chưa triển khai: không có chức năng import ngân hàng câu hỏi |  | `TC_OPT_004_ImportQuestions` |
| TC-OPT-005 | P3 | Tự kiểm tra file Office | Pass | Như mong đợi |  | `TC_OPT_005_AutoCheckOfficeFile (0.6 s)` |
| TC-OPT-006 | P3 | Chứng chỉ | Blocked – chưa triển khai | Blocked – chưa triển khai: không có chứng chỉ |  | `TC_OPT_006_Certificate` |
| TC-E2E-001 | P1 | Luồng đầy đủ | Pass | Như mong đợi | BUG-005 (đã sửa) | `TC_E2E_001_FullFlow (4.7 s)` |
| TC-E2E-002 | P2 | Luồng cuối khóa | Pass | Như mong đợi | BUG-014 (đã sửa) | `TC_E2E_002_EndOfCourse (2 s)` |

## Kiểm tra bổ sung

Test thêm cho TC đang Blocked vì chưa triển khai: chỉ là bằng chứng phụ, không đổi trạng thái của TC.

| TC ID | Test bổ sung | Kết quả | Ghi chú |
|---|---|---|---|
| TC-OPT-002 | `TC_OPT_002_Supplementary_LeaderboardNoEmail` | Passed |  |


## Đạt tiêu chí kết thúc (mục 4)? **Có**

| Tiêu chí | Lần 1 (`2769f19`) | Lần 2 (`0b37830`) |
|---|---|---|
| 100 % TC P1 đã chạy (trừ Blocked) | Đạt (120/120, 4 Blocked) | Đạt: 124/124, không còn TC P1 Blocked |
| Không còn bug Critical / High đang mở | Không đạt (BUG-008, BUG-010) | Đạt: cả 14 bug đã sửa |
| ≥ 95 % TC P1 Pass | Không đạt (94,2 %) | Đạt: 100 % (124/124) |
| ≥ 85 % tổng TC Pass | Đạt (91,7 %) | Đạt: 98,1 % (210/214 TC đã chạy; 2 TC "Cần xác nhận" tính là chưa Pass) |
| TC-E2E-001 Pass | Không đạt | Đạt |

Còn lại không phải lỗi: 2 TC cần nhóm quyết định, 4 TC tính năng chưa có (Blocked – chưa triển khai), 3 TC cần người kiểm bằng mắt hoặc trình duyệt (Not run).

## Bug Critical/High đang mở

Không còn. BUG-008 và BUG-010 (High) đã sửa ở commit `29e0226`, TC-PB-008 và TC-AI-009 Pass ở lần 2. Chi tiết cách sửa từng bug ở [BUGS.md](BUGS.md).

## Danh sách "Cần xác nhận"

| TC | Giả định trong TEST_CASES.md | Code hiện tại | Cần nhóm quyết định |
|---|---|---|---|
| TC-EXCFG-005 | (4) Tổng ma trận phải bằng số câu của đề | Không có ô "số câu của đề": số câu luôn bằng tổng ma trận, form gửi thêm `QuestionCount` bị bỏ qua | Giữ thiết kế này (sửa TC) hay thêm ô số câu và kiểm tra |
| TC-PB-016 | (8) Nộp lại khi đang chờ chấm thì giữ bản mới nhất và còn lịch sử bản cũ | Giữ bản mới nhất, nhưng file cũ bị xoá, không có lịch sử. Nộp lại khi đã chấm bị chặn đúng | Có cần lưu lịch sử bản nộp không |

Các TC [Giả định] khác chạy đúng theo giả định nên ghi Pass. Riêng giả định 15: giới hạn AI trong cấu hình là 20 lần/giờ (`AI:MaxRequestsPerHour`), không phải 10 lần/phút; TC-AI-006 kiểm theo giá trị cấu hình thật. Giới hạn độ dài (TC-AI-007) là `AI:MaxInputChars × 6` = 6000 ký tự, test đo đúng biên 6000 / 6001.

## Danh sách "Blocked"

| TC | Ưu tiên | Lý do |
|---|---|---|
| TC-PB-020 | P2 | Chưa triển khai: `SubmissionStatus` chỉ có Submitted / Graded, không có "Returned for Resubmission" |
| TC-OPT-002 | P3 | Chưa triển khai: không có điểm thưởng / huy hiệu (có bảng xếp hạng thi nhanh và chuỗi ngày học; test bổ sung: bảng xếp hạng không lộ e-mail, Pass) |
| TC-OPT-004 | P3 | Chưa triển khai: không có import ngân hàng câu hỏi |
| TC-OPT-006 | P3 | Chưa triển khai: không có chứng chỉ |

6 TC từng bị "Blocked – không giả lập được thời gian" ở lần 1 (EXM-004, EXM-005, PB-015, LOCK-002, SOL-007, E2E-002) nay chạy bằng `TestClock` và đều Pass; các test bổ sung tạm thời của lần 1 đã được bỏ.

## Not run

| TC | Lý do |
|---|---|
| TC-DEL-002 | Nút Hủy của hộp xác nhận chạy bằng JavaScript (`data-confirm`), cần trình duyệt; Playwright chưa cài. Đã kiểm form xoá có `data-confirm` (TC-DEL-001) |
| TC-AI-013 | Manual: đọc `docs/AI_API_REPORT.md` |
| TC-UI-009 | Manual: so bảng màu |

## Thay đổi ở bộ test giữa hai lần chạy

Không sửa kết quả mong đợi hay nới lỏng assertion nào. Các thay đổi:
- 6 TC thời gian: viết lại bằng `TestClock` thay cho `Skip` (code đã có `TimeProvider`).
- TC-EXM-018, TC-SEC-008: thêm bước `POST /Examination/Reconnected` mà `exam.js` mới gửi khi có mạng lại (trước đây trang không báo gì cho server nên không có gì để gửi).
- TC-E2E-001: bộ chọn câu hỏi trên trang luyện tập sửa thành `section.practice-question[data-question-id]` (bộ chọn cũ đếm cả khung trợ lý AI nên ra 12 thay vì 6). Lỗi này của test bị che ở lần 1 vì test dừng ở bước 3.
- TC-EXM-004: câu trả lời lưu trước hạn gửi đúng 1 câu (`AnswersAsync(App, id, 1, 1)`), để kiểm được "không câu nào được lưu sau hạn".

## Ghi chú khác

- TC-UI-004 (cảnh báo khi rời bài thi) được kiểm qua HTML/JS: trang thi nạp `exam.js`, script đăng ký `beforeunload` có `preventDefault`, và câu đã lưu vẫn hiện lại sau khi tải lại trang. Hộp thoại của trình duyệt không kiểm được khi không có trình duyệt.
- TC-SEC-011: trong một lần chạy thử trước, `/Admin/PracticalExercises` mất khoảng 25 giây; ở hai lần chạy chính thức trang tải dưới 2 giây. Không ghi bug, nhưng `Index` của PracticalExercises có `Include(Submissions)` (tải toàn bộ bài nộp của mỗi bài), nên theo dõi khi dữ liệu thật nhiều lên.
- TC-OPT-001: "ưu tiên CD03" được hiểu là chủ đề yếu nhất đứng đầu và có nhiều câu nhất trong bộ đề thích ứng (bộ đề chia vòng giữa các chủ đề), và câu từng sai có mặt trong bộ đề.
