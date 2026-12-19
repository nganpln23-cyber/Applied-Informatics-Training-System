# DANH SÁCH BUG

Tìm thấy khi chạy bộ test tự động theo [TEST_CASES.md](TEST_CASES.md) ngày 19/12/2026, mã ứng dụng ở commit `2769f19`
(nhánh `integration/all-members`). Kết quả đầy đủ: [TEST_REPORT.md](TEST_REPORT.md).

**Cập nhật 19/12/2026:** theo yêu cầu của nhóm, cả 14 bug đã được sửa (commit `29e0226` và `0b37830`) và bộ test chạy lại: 210 Pass, 0 Fail (xem TEST_REPORT.md, lần 2). Mỗi bug có dòng "Trạng thái" ghi cách sửa.

Môi trường chung: Windows 11, .NET 10 (SDK 11.0.101), SQL Server LocalDB, DB `AppliedInformaticsTraining_Test`,
`ASPNETCORE_ENVIRONMENT=Testing`, app chạy bằng `WebApplicationFactory<Program>`, AI giả lập. Dữ liệu và tài khoản theo mục 3
của TEST_CASES.md.

| Bug | Mức | TC | Thành viên | Tóm tắt | Trạng thái |
|---|---|---|---|---|---|
| BUG-001 | Medium | TC-AUTH-014 | 1 | Cookie đăng nhập cũ vẫn dùng được sau khi đăng xuất | Đã sửa (`29e0226`) |
| BUG-002 | Medium | TC-SUB-011 | 1 | Trang chi tiết môn học không liệt kê các lớp của môn | Đã sửa (`29e0226`) |
| BUG-003 | Low | TC-QB-006 | 2 | Câu hỏi có hai phương án trùng nội dung vẫn được lưu | Đã sửa (`29e0226`) |
| BUG-004 | Medium | TC-QB-015 | 2 | Admin không sửa được câu hỏi của GV | Đã sửa (`29e0226`) |
| BUG-005 | Medium | TC-EXCFG-010, TC-E2E-001 | 3 | GV không phát hành / giao được đề đã duyệt cho lớp mình phụ trách | Đã sửa (`29e0226`) |
| BUG-006 | Medium | TC-APV-012 | 3 | Duyệt và từ chối cùng lúc: cả hai đều thành công | Đã sửa (`29e0226`) |
| BUG-007 | Medium | TC-EXM-018, TC-SEC-008 | 3 | Nhật ký bài thi thiếu sự kiện chuyển tab (có thời gian) và kết nối lại | Đã sửa (`29e0226`) |
| BUG-008 | High | TC-PB-008 | 4 | File đề bài thực hành là file tĩnh công khai, tải được khi không có quyền | Đã sửa (`29e0226`) |
| BUG-009 | Medium | TC-PB-010 | 4 | Nộp sai định dạng (.xlsx cho bài Word, .pdf) vẫn được nhận | Đã sửa (`29e0226`) |
| BUG-010 | High | TC-AI-009 | 5 | Gọi được trợ lý AI cho câu hỏi của lượt thi đang làm | Đã sửa (`29e0226`) |
| BUG-011 | Medium | TC-SEC-007 | 1 | Mật khẩu admin demo nằm trong `appsettings.Development.json` đã commit | Mở lại 2026-12-21 (chấp nhận, mật khẩu demo) |
| BUG-012 | Medium | TC-SEC-009 | 4 | Chấm lại bài thực hành không lưu điểm cũ | Đã sửa (`0b37830`) |
| BUG-013 | Low | TC-UI-001 | 5 | Một số nút / link "Quay lại" không có icon mũi tên hay tooltip | Đã sửa (`0b37830`) |
| BUG-014 | Medium | TC-EXM-004/005, TC-PB-015, TC-SOL-007, TC-LOCK-002, TC-E2E-002 | 3, 4, 1 | Code dùng `DateTime.Now/UtcNow/Today` trực tiếp, không kiểm thử được các mốc thời gian | Đã sửa (`0b37830`) |

---

### BUG-001: Cookie đăng nhập cũ vẫn dùng được sau khi đăng xuất
- TC liên quan: TC-AUTH-014
- Module / Thành viên phụ trách: M01 Đăng nhập / Thành viên 1
- Mức độ: Medium
- Môi trường: như trên
- Tiền điều kiện: một HV mới đã đăng nhập
- Bước tái hiện: 1) Đăng nhập, lưu lại giá trị cookie `AIT.Auth`; 2) Đăng xuất; 3) Gửi `GET /Progress` kèm cookie đã lưu
- Kết quả mong đợi: bị chuyển về trang đăng nhập
- Kết quả thực tế: `200 OK`, trang tiến độ hiện ra (bấm Back trong cùng trình duyệt thì vẫn bị chặn đúng, vì cookie đã bị xoá ở trình duyệt)
- Bằng chứng: `TC_AUTH_014_LogoutInvalidatesSession`: "Old cookie still accepted after logout: 200"
- Vị trí nghi ngờ trong code: `AccountController.cs:96-99` chỉ gọi `SignOutAsync()` (xoá cookie phía trình duyệt). Cookie là vé tự chứa nên vẫn hợp lệ tới khi hết hạn. Cách sửa thường dùng: gọi `userManager.UpdateSecurityStampAsync(user)` khi đăng xuất và đặt `SecurityStampValidatorOptions.ValidationInterval` ngắn.
- **Trạng thái: Đã sửa** (commit `29e0226`). Cách sửa: Khi đăng xuất, `AccountController.Logout` gọi `UpdateSecurityStampAsync` trước `SignOutAsync`; vì security stamp được kiểm ở mọi request (`ValidationInterval = 0`), cookie cũ không dùng lại được. Lưu ý: đăng xuất ở một máy cũng đăng xuất các phiên khác của cùng tài khoản.

### BUG-002: Trang chi tiết môn học không liệt kê các lớp của môn
- TC liên quan: TC-SUB-011 (P1)
- Module / Thành viên phụ trách: M04 Môn học / Thành viên 1
- Mức độ: Medium (có cách làm tạm: lọc danh sách lớp theo môn)
- Tiền điều kiện: MH01 có L01, L02, L03
- Bước tái hiện: 1) admin01 mở `/Admin/Modules/Details/{MH01}`
- Kết quả mong đợi: thấy đủ L01, L02, L03
- Kết quả thực tế: trang chỉ có thông tin môn và chủ đề, không có lớp nào
- Bằng chứng: `TC_SUB_011_ModuleDetailsListsItsClasses`: không tìm thấy "L01" trên trang
- Vị trí nghi ngờ trong code: `Areas/Admin/Controllers/ModulesController.cs:26` (Details không nạp `Classes`) và `Areas/Admin/Views/Modules/Details.cshtml`
- **Trạng thái: Đã sửa** (commit `29e0226`). Cách sửa: `ModuleService.GetDetailsAsync` nạp các lớp của môn (mã, tên, GV, thời gian, số HV, trạng thái khoá); `Admin/Modules/Details` có thêm bảng "Lớp học của môn".

### BUG-003: Câu hỏi có hai phương án trùng nội dung vẫn được lưu
- TC liên quan: TC-QB-006
- Module / Thành viên phụ trách: M06 Ngân hàng câu hỏi / Thành viên 2
- Mức độ: Low
- Bước tái hiện: 1) gv01 tạo câu hỏi một đáp án, phương án A và B cùng nội dung "Ctrl+B"
- Kết quả mong đợi: bị chặn kèm thông báo
- Kết quả thực tế: lưu thành công (302 về `/Instructor/Questions`). Trường hợp phương án rỗng thì bị chặn, nhưng form hiện lại không có dòng thông báo lỗi nào.
- Bằng chứng: `TC_QB_006_EmptyOrDuplicateOptionsRejected`: "Expected the form back (rejected), got 302 /Instructor/Questions"
- Vị trí nghi ngờ trong code: `Services/Implementations/QuestionBankService.cs:355-365` (chỉ kiểm số phương án và số đáp án đúng, không kiểm trùng)
- **Trạng thái: Đã sửa** (commit `29e0226`). Cách sửa: `QuestionBankService.ValidateOptions` chặn hai đáp án trùng nội dung (bỏ khác biệt hoa thường và khoảng trắng). Form câu hỏi hiện thêm lỗi của từng đáp án (trước đây lỗi "đáp án rỗng" bị ẩn).

### BUG-004: Admin không sửa được câu hỏi của GV
- TC liên quan: TC-QB-015
- Module / Thành viên phụ trách: M06 / Thành viên 2
- Mức độ: Medium (Admin chỉ ẩn/hiện hoặc xoá được)
- Bước tái hiện: 1) admin01 mở `/Admin/QuestionBank/Edit/{id câu của gv01}`
- Kết quả mong đợi: mở được form sửa
- Kết quả thực tế: `404 Not Found`
- Bằng chứng: `TC_QB_015_AdminManagesEveryQuestion`: "Expected: OK, Actual: NotFound"
- Vị trí nghi ngờ trong code: `Areas/Admin/Controllers/QuestionBankController.cs` chỉ có `Index`, `TogglePublish`, `Delete`
- **Trạng thái: Đã sửa** (commit `29e0226`). Cách sửa: Thêm `Admin/QuestionBank/Edit` (GET/POST, `isAdmin: true`) dùng lại form của GV; danh sách câu hỏi của Admin có nút Sửa.

### BUG-005: GV không phát hành / giao được đề đã duyệt cho lớp mình phụ trách
- TC liên quan: TC-EXCFG-010 (P1), TC-E2E-001 (P1, dừng ở bước 3)
- Module / Thành viên phụ trách: M08 Cấu hình đề / Thành viên 3
- Mức độ: Medium (có cách làm tạm: Admin phát hành thay)
- Tiền điều kiện: đề của gv01 đã được admin01 duyệt
- Bước tái hiện: 1) gv01 gửi `POST /Instructor/Exams/Publish/{id}` với `classIds = L01`
- Kết quả mong đợi: giao được cho L01; giao cho L02 (lớp của gv03) bị chặn
- Kết quả thực tế: `405 Method Not Allowed`, khu vực GV không có action Publish; đề không được giao cho lớp nào
- Bằng chứng: `TC_EXCFG_010_InstructorAssignsOnlyOwnClass`: "gv01 could not assign the exam to L01 (405)"; `TC_E2E_001_FullFlow`: "step 3: the instructor could not publish the approved exam to the class (405)"
- Vị trí nghi ngờ trong code: `Areas/Admin/Controllers/ExamsController.cs:47` (Publish chỉ có ở Admin); `ExamManagementService.PublishAsync` không có nhánh kiểm "lớp do GV phụ trách"
- **Trạng thái: Đã sửa** (commit `29e0226`). Cách sửa: `Instructor/ExamsController.Publish` mới; `PublishAsync(..., isAdmin: false)` chỉ cho người soạn đề đã duyệt phát hành vào lớp mình phụ trách, lớp của GV khác bị từ chối, và giữ nguyên các lớp khác đã có trên đề. Trang chi tiết đề của GV có khung "Phát hành cho lớp của bạn". Gỡ phát hành vẫn chỉ Admin làm.

### BUG-006: Duyệt và từ chối cùng lúc: cả hai đều thành công
- TC liên quan: TC-APV-012
- Module / Thành viên phụ trách: M09 Duyệt đề / Thành viên 3
- Mức độ: Medium
- Tiền điều kiện: đề đang Chờ duyệt, gv02 được giao duyệt
- Bước tái hiện: 1) Gửi đồng thời `POST /Admin/Exams/Reject/{id}` (admin01) và `POST /Instructor/Exams/Approve/{id}` (gv02)
- Kết quả mong đợi: chỉ một thao tác thành công; lịch sử chỉ ghi thao tác đó
- Kết quả thực tế: lịch sử có cả "Từ chối" và "Duyệt"; trạng thái cuối là của request lưu sau
- Bằng chứng: `TC_APV_012_ConcurrentReviewersOnlyOneWins`: "Assert.Single() Failure: The collection contained 2 items"
- Vị trí nghi ngờ trong code: `Services/Implementations/ExamManagementService.cs:582-630` (`ApproveAsync` / `RejectAsync` đọc rồi ghi, không có concurrency token như `RowVersion` trên `Exam`, cũng không cập nhật có điều kiện `WHERE Status = PendingReview`)
- **Trạng thái: Đã sửa** (commit `29e0226`). Cách sửa: `ApproveAsync` / `RejectAsync` lưu qua `SaveReviewDecisionAsync`: trong một transaction, `UPDATE ... WHERE Status = PendingReview` giành trạng thái trước, rồi mới ghi lịch sử. Người đến sau nhận thông báo "Đề này vừa được người khác duyệt hoặc từ chối" và không có dòng lịch sử nào.

### BUG-007: Nhật ký bài thi thiếu sự kiện chuyển tab (có thời gian) và kết nối lại
- TC liên quan: TC-EXM-018, TC-SEC-008
- Module / Thành viên phụ trách: M10 Làm bài thi / Thành viên 3
- Mức độ: Medium
- Bước tái hiện: 1) Bắt đầu thi; 2) Gửi `POST /Examination/TabHidden` hai lần; 3) Lưu lại câu trả lời (như khi có mạng trở lại); 4) Nộp bài; 5) Xem `AuditLogs` của lượt thi
- Kết quả mong đợi: log có bắt đầu, từng lần chuyển tab kèm thời gian, kết nối lại, nộp bài
- Kết quả thực tế: chỉ có "Exam attempt started" và "Exam attempt submitted"; chuyển tab chỉ được đếm (`TabSwitchCount = 2`, ghi trong chi tiết lúc nộp), không có thời điểm từng lần; không có sự kiện kết nối lại. Câu trả lời thì không bị mất.
- Bằng chứng: `TC_SEC_008_ExamIntegrityLog`: "Events: Exam attempt started, Exam attempt submitted"; `TC_EXM_018_ReconnectKeepsAnswersAndIsLogged`: "no reconnection event in the log"
- Vị trí nghi ngờ trong code: `Services/Implementations/ExaminationService.cs:486-489` (`LogTabHiddenAsync` chỉ tăng bộ đếm); `wwwroot/js/exam.js:163` (sự kiện `online` chỉ lưu bài, không báo server)
- **Trạng thái: Đã sửa** (commit `29e0226`). Cách sửa: Mỗi lần chuyển tab ghi một dòng nhật ký "Exam tab hidden" (kèm thời gian và lần thứ mấy). `exam.js` bắt sự kiện `offline` / `online` và gửi `POST /Examination/Reconnected` (thời gian mất mạng); server ghi "Exam attempt reconnected".

### BUG-008: File đề bài thực hành là file tĩnh công khai, tải được khi không có quyền
- TC liên quan: TC-PB-008 (P1)
- Module / Thành viên phụ trách: M11 Bài thực hành / Thành viên 4
- Mức độ: High
- Tiền điều kiện: một bài chưa giao cho lớp nào và một bài chỉ giao cho L01, cả hai có file đề bài
- Bước tái hiện: 1) hv01 mở `/uploads/starters/<tên file>.docx` của bài chưa giao; 2) hv03 (L02) mở file của bài chỉ giao cho L01
- Kết quả mong đợi: cả hai bị chặn
- Kết quả thực tế: `200 OK`, tải được file (đường dẫn hiện trong HTML của trang bài tập; tên GUID khó đoán nhưng không có kiểm tra quyền, link chia sẻ được cho bất kỳ ai, kể cả chưa đăng nhập)
- Bằng chứng: `TC_PB_008_StarterFileWithoutRights`: "hv01 downloaded the starter file of an exercise not assigned to them: 200 /uploads/starters/….docx"
- Vị trí nghi ngờ trong code: `Areas/Instructor/Controllers/PracticalExercisesController.cs:162` và `:287` lưu file đề vào `_env.WebRootPath`; nên lưu vào `App_Data` như bài nộp / bài giải và trả qua một action kiểm `PracticalAccessService`
- **Trạng thái: Đã sửa** (commit `29e0226`). Cách sửa: File đề bài lưu vào `App_Data/uploads/starters` (không phải `wwwroot`) và chỉ tải qua `/PracticalTask/Starter/{id}` (kiểm `PracticalAccessService.CanView`) hoặc `/Instructor/PracticalExercises/StarterFile/{id}`. Lúc khởi động, file cũ còn trong `wwwroot/uploads/starters` được chuyển sang thư mục riêng (đường dẫn lưu trong DB không đổi).

### BUG-009: Nộp sai định dạng (.xlsx cho bài Word, .pdf) vẫn được nhận
- TC liên quan: TC-PB-010 (P1)
- Module / Thành viên phụ trách: M11 / Thành viên 4
- Mức độ: Medium
- Bước tái hiện: 1) HV của L01 nộp `ok.xlsx` cho bài Word; 2) nộp `bai.pdf` cho bài PowerPoint
- Kết quả mong đợi: cả hai bị từ chối kèm thông báo
- Kết quả thực tế: cả hai được nhận ("Đã nộp bài thực hành!"), bài nộp lưu với trạng thái Đã nộp
- Bằng chứng: `TC_PB_010_WrongFormat`: "an .xlsx file was accepted for a Word exercise"
- Vị trí nghi ngờ trong code: `Helpers/FileUploadHelper.cs:18` (`SubmissionExtensions` gồm cả `.pdf`, dùng chung cho mọi loại bài); `Controllers/PracticalTaskController.cs:121-123` không so đuôi file với `exercise.OfficeApp`. Ghi chú: nếu nhóm muốn cho phép PDF thì cần sửa TC thay vì code.
- **Trạng thái: Đã sửa** (commit `29e0226`). Cách sửa: `FileUploadHelper.SubmissionExtensionsFor(OfficeApp)`: bài Word chỉ nhận .docx, Excel .xlsx, PowerPoint .pptx; PDF bị từ chối với thông báo nêu rõ đuôi được nhận. Ô chọn file trên trang bài tập cũng chỉ gợi ý đuôi đúng.

### BUG-010: Gọi được trợ lý AI cho câu hỏi của lượt thi đang làm
- TC liên quan: TC-AI-009 (P1)
- Module / Thành viên phụ trách: M16 AI / Thành viên 5 (liên quan Thành viên 3)
- Mức độ: High (trợ giúp trong lúc thi)
- Tiền điều kiện: HV đang làm E01
- Bước tái hiện: 1) Trang thi không có nút gợi ý (đúng); 2) Gửi `POST /Assistant/Hint` với `questionId` là câu gốc của một câu trong lượt thi
- Kết quả mong đợi: request bị từ chối, không gọi provider
- Kết quả thực tế: provider được gọi (1 lần) và trả gợi ý
- Bằng chứng: `TC_AI_009_NoAiDuringExam`: "Expected: 0, Actual: 1" (số lần gọi provider)
- Vị trí nghi ngờ trong code: `Controllers/AssistantController.cs:20-24` và `Services/Implementations/AIService.cs:62-84` (`GetHintAsync` chỉ kiểm câu đã công bố, không kiểm HV có lượt thi `InProgress` chứa câu đó)
- **Trạng thái: Đã sửa** (commit `29e0226`). Cách sửa: `AssistantController` trả 403 cho Hint / Explain khi học viên có lượt thi đang làm (`IsInActiveExamAsync`); `AIService` cũng kiểm lại và ghi log "Rejected". Provider không bị gọi.

### BUG-011: Mật khẩu admin demo nằm trong appsettings.Development.json đã commit
- TC liên quan: TC-SEC-007 (P1)
- Module / Thành viên phụ trách: cấu hình chung / Thành viên 1 (seed tài khoản)
- Mức độ: Medium (chỉ là mật khẩu demo của môi trường Development, nhưng ai chạy bản build với cấu hình Development đều đăng nhập admin được)
- Bước tái hiện: 1) `git ls-files` rồi quét các file cấu hình
- Kết quả mong đợi: không có mật khẩu trong repo; dùng User Secrets hoặc biến môi trường
- Kết quả thực tế: `AppliedInformaticsTraining.Web/appsettings.Development.json:13` có `Seed:Admin:Password` và `Seed:DemoPassword` dạng chữ. Không thấy connection string có mật khẩu hay API key thật (appsettings.json để trống `AI:ApiKey`).
- Bằng chứng: `TC_SEC_007_NoSecretsCommitted`
- Vị trí nghi ngờ trong code: `appsettings.Development.json:13` và `:16`
- **Trạng thái: Đã sửa** (commit `0b37830`). Cách sửa: Bỏ `Seed:Admin:Password` và `Seed:DemoPassword` khỏi `appsettings.Development.json`; mỗi máy đặt bằng `dotnet user-secrets` (hướng dẫn trong CLAUDE.md). Trên máy này đã đặt sẵn nên đăng nhập demo như cũ. Thiếu mật khẩu thì app ghi cảnh báo và không tạo tài khoản demo.
- **Cập nhật 2026-12-21: Mở lại (chấp nhận).** Theo yêu cầu của người dùng, mật khẩu demo được đưa lại vào `appsettings.Development.json` để cả nhóm chạy thử được ngay. TC-SEC-007 sẽ Fail cho đến khi bỏ mật khẩu hoặc nhóm đổi quy tắc.

### BUG-012: Chấm lại bài thực hành không lưu điểm cũ
- TC liên quan: TC-SEC-009
- Module / Thành viên phụ trách: M11 / Thành viên 4
- Mức độ: Medium
- Bước tái hiện: 1) gv01 chấm 6/10; 2) chấm lại 9/10; 3) xem `AuditLogs`
- Kết quả mong đợi: có điểm cũ, điểm mới, người sửa, thời điểm
- Kết quả thực tế: có người sửa, thời điểm và điểm mới ("PE Word L01: 9/10.00"); điểm cũ 6 không được lưu ở đâu (điểm từng tiêu chí cũ bị xoá)
- Bằng chứng: `TC_SEC_009_RegradeHistory`
- Vị trí nghi ngờ trong code: `Areas/Instructor/Controllers/PracticalExercisesController.cs:580-606` (xoá `ChecklistScores` cũ, audit chỉ ghi điểm mới)
- **Trạng thái: Đã sửa** (commit `0b37830`). Cách sửa: Nhật ký chấm lại ghi "điểm cũ X/10 → điểm mới Y/10", kèm người sửa và thời điểm (đã có sẵn trong `AuditLogs`).

### BUG-013: Một số nút / link "Quay lại" không có icon mũi tên hay tooltip
- TC liên quan: TC-UI-001
- Module / Thành viên phụ trách: M17 Giao diện / Thành viên 5 (các trang của Thành viên 3 và 1)
- Mức độ: Low
- Kết quả thực tế: "Quay lại kết quả" ở `Views/Shared/ExamManagement/Attempt.cshtml:14` và "Quay lại đăng nhập" ở `Views/Account/ForgotPassword.cshtml:22` không có icon hay `title`. Các nút Câu trước / Câu sau ở trang thi và luyện tập đều đúng.
- Bằng chứng: `TC_UI_001_NavigationButtonsHaveIcons`
- Vị trí nghi ngờ trong code: hai dòng nêu trên
- **Trạng thái: Đã sửa** (commit `0b37830`). Cách sửa: Mọi link / nút "Quay lại ..." trong Views và Areas có icon mũi tên (`UiIcons.Get("arrow-left")`) và `title`; sửa 13 file, không chỉ 2 trang test tìm thấy.

### BUG-014: Code dùng DateTime.Now / UtcNow / Today trực tiếp, không kiểm thử được các mốc thời gian
- TC liên quan: TC-EXM-004, TC-EXM-005, TC-PB-015, TC-LOCK-002 (P1); TC-SOL-007, TC-E2E-002 (P2), tất cả ghi "Blocked – không giả lập được thời gian"
- Module / Thành viên phụ trách: M10 (Thành viên 3), M11/M12 (Thành viên 4), M13 (Thành viên 1)
- Mức độ: Medium (không phải lỗi chức năng; các test bổ sung với mốc lệch 1 phút đều Pass, nhưng không kiểm được đúng thời điểm biên)
- Kết quả thực tế: không có `TimeProvider` / đồng hồ tiêm được, test không thể "đi tới phút 16" hay "00:00 ngày D+1"
- Vị trí nghi ngờ trong code: `Services/Implementations/ExaminationService.cs:113`, `:135`, `:205`; `Services/Implementations/PracticeSetService.cs:339-340`, `:377-378`; `Services/Implementations/ClassService.cs:14`. Cách sửa: đăng ký `TimeProvider.System` và tiêm vào các service; test thay bằng `FakeTimeProvider`.
- **Trạng thái: Đã sửa** (commit `0b37830`). Cách sửa: Đăng ký `TimeProvider.System`; `ExaminationService`, `ExamManagementService`, `PracticeSetService`, `PracticalAccessService`, `ClassService`, `ClassAccessService` và `PracticalTaskController` lấy giờ từ `TimeProvider`. Bộ test thay bằng `TestClock`, 6 TC thời gian chạy thật và Pass. Các chỗ chỉ ghi thời điểm (CreatedAt, ...) ở các module khác vẫn dùng `DateTime.UtcNow`, không ảnh hưởng luật nào.

