# ERD – Hệ thống đào tạo Tin học ứng dụng

> Cập nhật: 19/12/2026 · Nguồn: các lớp trong `AppliedInformaticsTraining.Web/Models` và cấu hình EF Core trong `Data/Configurations`.
> Sơ đồ chỉ ghi các cột chính. Các bảng ASP.NET Identity (AspNetRoles, AspNetUserRoles, …) không vẽ ra; vai trò là **Admin / Instructor (GV) / Learner (HV)**.
> Bảng **(mới)**: giai đoạn 2 (migration `AddClassesAndEnrollments`) và giai đoạn 4 (`AddExamApprovalWorkflow`).

## 1. Tổng quan

```mermaid
erDiagram
    MODULE ||--o{ TOPIC : "có các chủ đề"
    MODULE ||--o{ CLASS : "mở các lớp"
    USER ||--o{ CLASS : "GV phụ trách (đúng 1 GV / lớp)"
    CLASS ||--o{ CLASS_SESSION : "thời khoá biểu"
    CLASS ||--o{ CLASS_ENROLLMENT : "ghi danh"
    USER ||--o{ CLASS_ENROLLMENT : "HV"
    CLASS_ENROLLMENT ||--o{ ENROLLMENT_REMOVAL_REQUEST : "đề xuất xoá"
    USER ||--o{ ENROLLMENT_REMOVAL_REQUEST : "GV đề xuất / Admin duyệt"

    TOPIC ||--o{ QUESTION : "ngân hàng trắc nghiệm"
    QUESTION ||--o{ ANSWER_OPTION : "phương án"
    TOPIC ||--o{ PRACTICAL_EXERCISE : "ngân hàng bài thực hành"
    PRACTICAL_EXERCISE ||--o{ GRADING_CHECKLIST : "tiêu chí chấm"
    PRACTICAL_EXERCISE ||--o{ PRACTICAL_SUBMISSION : "bài nộp"
    USER ||--o{ PRACTICAL_SUBMISSION : "HV nộp"
    PRACTICAL_SUBMISSION ||--o{ SUBMISSION_CHECKLIST_SCORE : "điểm theo tiêu chí"

    EXAM ||--o{ EXAM_TOPIC_RULE : "lấy ngẫu nhiên theo chủ đề"
    EXAM ||--o{ EXAM_QUESTION : "chọn câu thủ công"
    QUESTION ||--o{ EXAM_QUESTION : ""
    EXAM ||--o{ EXAM_CLASS : "phát hành cho lớp"
    CLASS ||--o{ EXAM_CLASS : ""
    EXAM ||--o{ EXAM_REVIEW_HISTORY : "lịch sử duyệt"
    TOPIC ||--o{ EXAM_TOPIC_RULE : ""
    EXAM ||--o{ EXAM_ATTEMPT : "lượt thi"
    USER ||--o{ EXAM_ATTEMPT : "HV thi"
    EXAM_ATTEMPT ||--o{ ATTEMPT_QUESTION : "đề đã sinh"
    ATTEMPT_QUESTION ||--o{ ATTEMPT_ANSWER : "câu trả lời"

    USER ||--o{ AUDIT_LOG : "nhật ký thao tác"
```

## 2. Lớp học, ghi danh, khoá / xoá (mới)

```mermaid
erDiagram
    MODULE {
        int ModuleId PK
        string Name "Môn học: Word / Excel / PowerPoint"
        bool IsActive
    }
    CLASS {
        int ClassId PK
        string Code UK "VD: THVP-K02"
        string Name
        int ModuleId FK
        string InstructorId FK "đúng 1 GV"
        date StartDate
        date EndDate "CK: EndDate >= StartDate"
        int SessionCount "mặc định 15"
        string StudyDays "thứ học, VD 1,4 = T2,T5"
        int LockMode "0 Tự động theo ngày, 1 Khoá thủ công, 2 Mở thủ công"
        string LockReason
        datetime LockChangedAt
        string LockChangedById FK
        string CreatedById FK
    }
    CLASS_SESSION {
        int SessionId PK
        int ClassId FK "xoá lớp thì xoá buổi"
        int SessionNumber "UK cùng ClassId"
        date Date
        time StartTime
        time EndTime
        string Room
        string Content
    }
    CLASS_ENROLLMENT {
        int EnrollmentId PK
        int ClassId FK
        string LearnerId FK "UK (ClassId, LearnerId) khi IsDeleted = 0"
        datetime EnrolledAt
        string EnrolledById FK
        bool IsLocked "khoá riêng HV: chỉ xem"
        string LockReason
        bool IsDeleted "xoá mềm"
        datetime DeletedAt
        string DeletedById FK
        string DeleteReason "bắt buộc"
    }
    ENROLLMENT_REMOVAL_REQUEST {
        int RequestId PK
        int EnrollmentId FK
        string RequestedById FK "GV của lớp"
        datetime RequestedAt
        string Reason "bắt buộc"
        int Status "1 Chờ duyệt, 2 Đã duyệt, 3 Bị từ chối"
        string ReviewedById FK "Admin"
        datetime ReviewedAt
        string ReviewNote "bắt buộc khi từ chối"
    }
    MODULE ||--o{ CLASS : ""
    CLASS ||--o{ CLASS_SESSION : ""
    CLASS ||--o{ CLASS_ENROLLMENT : ""
    CLASS_ENROLLMENT ||--o{ ENROLLMENT_REMOVAL_REQUEST : ""
```

### Quy tắc nghiệp vụ gắn với các bảng

| Quy tắc | Cách hiện thực |
|---|---|
| Môn học 1–n Lớp; mỗi lớp đúng 1 GV | `Classes.ModuleId`, `Classes.InstructorId` NOT NULL, FK `Restrict` |
| TKB mặc định 15 buổi, có ngày bắt đầu / kết thúc | `SessionCount` = 15; `ClassService.BuildSchedule` xếp buổi theo các thứ đã chọn trong khoảng ngày, báo lỗi nếu không đủ chỗ; từng buổi sửa được |
| Lớp tự khoá sau ngày kết thúc | `ClassLockRules.IsLocked`: `LockMode = Locked` **hoặc** (`LockMode = Auto` **và** hôm nay > `EndDate`). Tính lúc đọc, không cần job chạy nền |
| Admin khoá / mở thủ công | `LockMode` = 1 / 2, kèm người, thời điểm, ghi chú; ghi `AuditLogs` |
| Khoá giữ nguyên dữ liệu, HV chỉ xem | Không xoá gì; `IClassAccessService.GetLearnerAccessAsync` trả `IsReadOnly` để chặn nộp bài (áp vào thi / thực hành ở GĐ6) |
| Xoá chỉ cho HV thêm nhầm, chỉ Admin | Xoá mềm `ClassEnrollments` (không xoá tài khoản), bắt buộc lý do ≥ 5 ký tự, có hộp xác nhận |
| GV đề xuất xoá → Admin duyệt / từ chối | `EnrollmentRemovalRequests`; duyệt thì xoá mềm luôn ghi danh; từ chối bắt buộc ghi chú |
| Được ghi danh lại sau khi xoá nhầm | Chỉ mục duy nhất lọc theo `[IsDeleted] = 0` |

## 3. Đề thi và quy trình duyệt (mới, B5)

```mermaid
erDiagram
    EXAM {
        int ExamId PK
        string Title
        int Status "0 Nháp, 1 Chờ duyệt, 2 Đã duyệt, 3 Bị từ chối, 4 Đã phát hành"
        bool IsPublished "CK: chỉ = 1 khi Status = 4"
        int SelectionMode "0 Ngẫu nhiên theo chủ đề, 1 Chọn câu thủ công"
        int QuestionCount "0 - 200 (0 = đề được giao, chưa soạn)"
        string CreatedById FK
        string AssignedToId FK "cách 1: GV được Admin giao soạn"
        string AssignedById FK
        string AssignmentNote
        date DueDate "hạn nộp đề"
        string ReviewerId FK "GV được Admin giao duyệt thay"
        datetime SubmittedAt
        string ReviewedById FK
        datetime ReviewedAt
        string RejectReason "bắt buộc khi từ chối"
        string PublishedById FK
        datetime PublishedAt
        string AttachmentPath "Upload đề: PDF/DOCX trong App_Data, không public"
    }
    EXAM_TOPIC_RULE {
        int RuleId PK
        int ExamId FK
        int TopicId FK
        int Difficulty "null = bất kỳ"
        int QuestionCount
    }
    EXAM_QUESTION {
        int ExamId PK, FK
        int QuestionId PK, FK
        int DisplayOrder
    }
    EXAM_CLASS {
        int ExamId PK, FK
        int ClassId PK, FK
        datetime AssignedAt
        string AssignedById FK
    }
    EXAM_REVIEW_HISTORY {
        int Id PK
        int ExamId FK
        int Action "Tạo, Giao soạn, Gửi duyệt, Giao người duyệt, Duyệt, Từ chối, Phát hành, Gỡ, Mở lại, Rút lại, Sửa"
        int FromStatus
        int ToStatus
        string ActorId FK "ai làm"
        string TargetUserId FK "GV được giao / người duyệt thay"
        datetime At "lúc nào"
        string Note "lý do / ghi chú"
    }
    EXAM ||--o{ EXAM_TOPIC_RULE : ""
    EXAM ||--o{ EXAM_QUESTION : ""
    EXAM ||--o{ EXAM_CLASS : ""
    EXAM ||--o{ EXAM_REVIEW_HISTORY : ""
```

| Quy tắc | Cách hiện thực |
|---|---|
| Người soạn không được tự duyệt | "Người soạn" = GV được giao (cách 1) hoặc người tạo (cách 2 / Admin tự upload). Service chặn duyệt / từ chối khi người thao tác là người soạn; danh sách "Đề cần duyệt" cũng loại đề của chính mình |
| Admin giao GV khác duyệt thay | `Exams.ReviewerId`; GV đó thấy đề trong "Đề cần duyệt", mở được chi tiết và tải tệp đề |
| Từ chối bắt buộc lý do; bị từ chối thì sửa và gửi lại | `RejectReason` ≥ 5 ký tự; chỉ sửa được đề ở Nháp / Bị từ chối |
| Chỉ Admin phát hành, cho lớp cụ thể | `ExamClasses`; không phát hành cho lớp đã khoá; gỡ phát hành thì về "Đã duyệt", giữ kết quả |
| Lịch sử đầy đủ | Mỗi bước ghi một dòng `ExamReviewHistory`, đồng thời ghi `AuditLogs` |

## 4. Ngân hàng bài thực hành, đề luyện tập, đáp án tham khảo (mới, B3 / B4 / B6)

```mermaid
erDiagram
    TOPIC ||--o{ PRACTICAL_EXERCISE : "1-n"
    PRACTICAL_EXERCISE {
        int Id PK
        string Title
        int TopicId FK
        int OfficeApp "1 Word, 2 Excel, 3 PowerPoint"
        decimal MaxScore
        string SolutionNote "đáp án tham khảo dạng chữ"
        string SampleResultFilePath "đáp án dạng file (App_Data, riêng tư)"
        string CreatedById FK
    }
    PRACTICAL_EXERCISE ||--o{ GRADING_CHECKLIST : "tiêu chí chấm"
    PRACTICAL_EXERCISE ||--o{ PRACTICAL_SUBMISSION : "bài nộp"
    PRACTICE_SET {
        int Id PK
        string Title
        string Description
        string CreatedById FK
        datetime CreatedAt
    }
    PRACTICE_SET_ITEM {
        int PracticeSetId PK,FK
        int PracticalExerciseId PK,FK
        int DisplayOrder
    }
    PRACTICE_ASSIGNMENT {
        int Id PK
        int PracticeSetId FK
        int ClassId FK
        datetime OpenAt
        datetime DueAt "null = không hạn"
        int SolutionMode "0 ngay, 1 sau hạn, 2 sau khi chấm, 3 từ ngày, 4 không mở"
        datetime SolutionOpenAt
        string AssignedById
    }
    PRACTICE_SET ||--o{ PRACTICE_SET_ITEM : ""
    PRACTICAL_EXERCISE ||--o{ PRACTICE_SET_ITEM : ""
    PRACTICE_SET ||--o{ PRACTICE_ASSIGNMENT : ""
    CLASS ||--o{ PRACTICE_ASSIGNMENT : ""
```

| Quy tắc | Cách hiện thực |
|---|---|
| Ngân hàng chia Word / Excel / PowerPoint | `PracticalExercises.OfficeApp` (migration tự gán cho bài cũ theo tên môn học); trang "Ngân hàng bài thực hành" lọc theo ứng dụng / chủ đề. Seed sẵn 50 + 50 + 50 bài, mỗi bài có checklist tổng 10 điểm và gợi ý giải |
| Ngân hàng dùng chung | Mọi GV và Admin xem và chọn bài vào đề luyện tập; chỉ người tạo sửa / xoá bài; bài đã nằm trong đề luyện tập không xoá được (FK Restrict) |
| Đề luyện tập chỉ cho lớp | Học viên chỉ thấy bài thuộc đề đã giao cho lớp mình (ghi danh chưa bị xoá) và đã tới giờ mở; truy cập trực tiếp bài khác trả 404 |
| GV chỉ giao cho lớp mình | Service kiểm tra `Classes.InstructorId`; Admin giao cho mọi lớp; không giao cho lớp đã khoá; mỗi lớp nhận một đề một lần (`UX PracticeSetId + ClassId`), giao lại = cập nhật ngày |
| Hạn nộp, lớp khoá | Sau `DueAt`, khi lớp khoá hoặc học viên bị khoá: chỉ xem, server chặn nộp bài |
| Đáp án tham khảo (B6) | Mở theo `SolutionMode` của lượt giao; kiểm tra lại ở server khi tải file `Sample`, không có link công khai (file nằm trong App_Data) |
| Chấm bài | Người tạo bài hoặc GV phụ trách lớp được giao đề có bài đó; trang "Tiến độ" của lượt giao hiển thị ma trận học viên × bài |
