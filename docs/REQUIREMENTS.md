# YÊU CẦU ĐỀ BÀI (đọc trước mỗi lần sửa code)

Nguồn: đề thi cuối kỳ ITE1278E *Application Development of Advanced Web*, học kỳ 1B, 2026-2027 (bản v3, 21 trang, ngày 10/11/2026).
Nhóm làm **Topic 11: Applied Informatics Practical Skills Training System with Quizzes**.
Nguyên văn tiếng Anh được giữ lại; cột "Trạng thái" là kết quả đối chiếu với code ngày **01/01/2027** (commit `6068e0f`).

Trạng thái: **Đạt** · **Một phần** (thiếu gì ghi ở cột Ghi chú) · **Chưa**.

## 0. Quy trình bắt buộc khi sửa code

1. Tìm các mã yêu cầu (B01, A03, Q02...) liên quan tới việc sắp làm. Thay đổi không được làm hỏng yêu cầu đang **Đạt**.
2. Yêu cầu Basic (B), phân quyền (Q) và kỹ thuật (T, F) là bắt buộc; Advanced (A) để lấy điểm cao. Chỉ làm phần còn thiếu khi được giao.
3. Mỗi chức năng mới hoặc lỗi được sửa phải có test tên `TC_<NHÓM>_<SỐ>_<MôTả>`, và được ghi vào cột Test của yêu cầu đó.
4. Trong lúc sửa, chạy module liên quan: `bash tools/test.sh M06 M07`. Xong việc, chạy tất cả: `bash tools/test.sh`.
5. Có "LỖI MỚI" thì sửa code rồi chạy lại. Không xoá, bỏ qua hay nới test để cho qua.
6. Cập nhật cột Trạng thái, Test và Ghi chú trong file này cùng commit với code, rồi báo kết quả test cho người dùng.

GitHub Actions (`.github/workflows/tests.yml`) chạy lại toàn bộ test ở mỗi lần push.
`RequirementTraceTests` kiểm tra file này: mã TC phải có thật, và yêu cầu ghi **Đạt** không được dựa vào test đang bị bỏ qua.

| Sửa ở đâu | Module test cần chạy |
|---|---|
| Tài khoản, người dùng, quyền, menu | M01 M02 M03 M18 |
| Môn học, chủ đề, lớp, thời khoá biểu, khoá lớp, xoá học viên | M04 M05 M13 M14 |
| Ngân hàng câu hỏi, luyện tập | M06 M07 |
| Cấu hình đề, ma trận, duyệt đề, làm bài thi | M08 M09 M10 |
| Bài thực hành, bài giải, thi trên file Office | M11 M12 M21 |
| Tiến độ, thống kê, AI | M15 M16 M19 |
| Giao diện, CSS, layout | M17 |
| `Program.cs`, `ApplicationDbContext`, migration, file dùng chung | tất cả |

## 1. Topic 11

**Problem description.** A training centre prepares learners for applied informatics certificate examinations, in which candidates must
both answer multiple-choice questions on information technology and complete practical tasks in word processing, spreadsheets, and
presentation software. The centre needs a web platform where learners practise by topic, take timed mock examinations generated from a
question bank, download practical task files, upload their finished work, and receive scores with explanations. Instructors maintain the
question bank and the practical exercises, assign examinations to classes, grade practical submissions against a checklist, and follow
the mastery of each learner per topic.

### 1.1. Basic requirements (bắt buộc)

| Mã | Yêu cầu | Trạng thái | Test | Ghi chú |
|---|---|---|---|---|
| B01 | Register, log in, log out, and manage profiles with role-based access (administrator, instructor, learner). | Đạt | TC-AUTH-001..016, TC-ROLE-001..009 | |
| B02 | Manage modules (for example: basic information technology, word processing, spreadsheets, presentation, internet and online collaboration) and the topics inside each module. | Đạt | TC-SUB-001..011 | Dữ liệu mẫu mới có Word, Excel, PowerPoint; chưa có môn "basic IT" và "internet and online collaboration". |
| B03 | Manage the question bank: multiple-choice questions with single or multiple correct answers, difficulty level, topic tag, explanation, and optional image; add, edit, delete, search, filter, and pagination. | Đạt | TC-QB-001..017 | |
| B04 | Manage practical exercises: requirement description, attached starter file, grading checklist, sample result, time limit, and maximum score. | Một phần | TC-PB-002..008, TC-SOL-001 | Thiếu **time limit** của bài thực hành (chỉ có hạn nộp khi giao đề). 150 bài mẫu chưa có file đề kèm theo. |
| B05 | Practice mode: the learner chooses a module and a topic, answers questions, and sees the result and the explanation of each question immediately. | Đạt | TC-PRC-001..007 | |
| B06 | Examination mode: generate a question set from the bank according to a configured number of questions, with a countdown timer, automatic submission when time expires, and automatic grading of the multiple-choice part. | Đạt | TC-EXCFG-001..004, TC-EXM-001..012, TC-UI-005 | |
| B07 | Store the attempt history of each learner (score, time spent, and the result of every question) and allow the learner to review a finished attempt. | Đạt | TC-EXM-013, TC-EXM-015..017 | |
| B08 | Practical part: the learner downloads the task file and uploads the completed file with file type and size validation; the instructor grades it against the checklist and writes comments. | Đạt | TC-PB-007, TC-PB-009..015, TC-PB-018..019, TC-PB-022 | |
| B09 | Track progress per learner: completed topics, accuracy per topic, and list of attempts, with search, filter, and pagination. | Một phần | TC-PROG-001..008, TC-EXM-017 | Lịch sử hoạt động và lượt thi có lọc, phân trang nhưng chưa có ô **tìm theo từ khoá**; trang tiến độ theo chủ đề chưa có tìm, lọc, phân trang. |
| B10 | Responsive, user-friendly interface usable on desktop and mobile. | Đạt | TC-UI-001..008, TC-UI-010 | |

### 1.2. Advanced requirements (để đạt mức điểm cao)

| Mã | Yêu cầu | Trạng thái | Test | Ghi chú |
|---|---|---|---|---|
| A01 | Examination matrix: configure the number of questions per topic and per difficulty level, then automatically generate several equivalent examination versions, with shuffling of questions and of answer options. | Đạt | TC-EXCFG-004, TC-EXM-002 | Mỗi lượt thi là một phiên bản sinh riêng từ ma trận; không có mã đề cố định (101, 102...). |
| A02 | Adaptive practice: choose the next questions according to the weak topics of the learner and bring back previously wrong answers on a spaced-repetition schedule. | Đạt | TC-OPT-001 | |
| A03 | Automatic checking of uploaded practical files: open the submitted .docx, .xlsx, or .pptx file on the server, verify the required formatting, formulas, or slide elements, and produce a score report for each criterion. | Một phần | TC-OPT-005 | Thi trên file Office (M21) tự chấm đủ .docx, .xlsx, .pptx cho 3 đề có sẵn. Bài thực hành do GV tạo chỉ tự kiểm Excel (ô, công thức); Word và PowerPoint chấm tay. |
| A04 | AI assistant that explains why a chosen answer is wrong, gives a hint during practice, and generates draft questions and distractors from a topic for the instructor to review, edit, and approve before publishing. | Đạt | TC-AI-002..004, TC-AI-011..012 | Cần API key khi demo; không có key thì gợi ý theo luật có sẵn. Test dùng AI giả lập. |
| A05 | Analytics dashboards: pass rate per class and module, difficulty and discrimination index of each question, a mastery heat map by topic, and average time per question. | Một phần | TC-PROG-005..006 | Tỉ lệ đạt xem theo từng lớp / môn bằng bộ lọc và dùng ngưỡng chung 50%. Thời gian trung bình mỗi câu chỉ có ở luyện tập, **chưa ghi khi thi**. Heat map mới là ô màu theo chủ đề, chưa có bảng học viên × chủ đề. |
| A06 | Gamification and planning: points, badges, daily streaks, a leaderboard, and a study plan generated from a target examination date with reminders. | Một phần | TC-OPT-002 | Có chuỗi ngày học, bảng xếp hạng (trò chơi, thi nhanh). Chưa có điểm tích luỹ, **huy hiệu**, **kế hoạch học theo ngày thi** và nhắc nhở. |
| A07 | Issue a result slip or a certificate of completion (PDF) and export question banks, attempt results, and class reports to Excel or PDF; import questions from Excel or Word. | Một phần | TC-OPT-003, TC-OPT-004, TC-OPT-006 | Mới xuất được thống kê lớp dạng CSV. Chưa có **phiếu điểm / chứng nhận PDF**, **xuất** ngân hàng câu hỏi và kết quả thi, **import** câu hỏi. |
| A08 | Examination integrity: one active attempt per session, restricted navigation during an examination, logging of tab switches and reconnections, and protection of the AI endpoint with secure configuration, rate limiting, and a usage log. | Đạt | TC-EXM-003, TC-EXM-018, TC-UI-004, TC-SEC-008, TC-AI-001, TC-AI-005..010 | Hạn chế điều hướng là cảnh báo khi rời trang; đồng hồ máy chủ vẫn chạy. |

### 1.3. Authorization

| Mã | Yêu cầu | Trạng thái | Test | Ghi chú |
|---|---|---|---|---|
| Q01 | Admin: manage the entire system, users, modules and topics, question banks, and examination configurations. | Một phần | TC-USR-001..005, TC-SUB-001, TC-QB-015, TC-APV-003 | Admin sửa, xoá, ẩn / hiện được mọi câu hỏi nhưng **chưa có nút tạo câu hỏi mới** ở khu vực Admin. |
| Q02 | Instructor: manage questions and practical exercises, assign examinations to classes, grade practical submissions, and view the analytics of their classes. | Đạt | TC-QB-014, TC-PB-002, TC-EXCFG-010, TC-PB-018, TC-PB-021, TC-PROG-005..006 | |
| Q03 | Learner: practise by topic, take examinations, upload practical work, and view results and personal progress. | Đạt | TC-E2E-001..002, TC-ROLE-002, TC-ROLE-006 | |

## 2. Yêu cầu chung (General requirements)

### 2.1. Mandatory technical requirements

| Mã | Yêu cầu | Trạng thái | Test | Ghi chú |
|---|---|---|---|---|
| T01 | Development platform: ASP.NET Core (MVC, Blazor, or Web API) | Đạt | Kiểm tra tay | ASP.NET Core 10 MVC |
| T02 | User interface: Razor View or Blazor (HTML, CSS, JavaScript, Bootstrap), responsive on desktop and mobile | Đạt | TC-UI-007 | |
| T03 | Database management system: SQL Server or equivalent relational database | Đạt | TC-SEC-002 | Bộ test chạy trên SQL Server thật |
| T04 | Data retrieval technology: Entity Framework Core (Code-First migrations recommended) | Đạt | Kiểm tra tay | Bộ test tạo DB bằng chính các migration |
| T05 | Source code management: Git (with commit history showing the team working process) | Đạt | Kiểm tra tay | Cả 5 thành viên có commit; 3 thành viên chỉ có 1 commit. Không gộp (squash) thêm lịch sử. |
| F01 | User authentication function: login/register/logout for system users (e.g., ASP.NET Core Identity) | Đạt | TC-AUTH-001, TC-AUTH-010, TC-AUTH-014 | |
| F02 | Basic authorization mechanism: role-based access control (e.g., Administrator – User) | Đạt | TC-ROLE-001..009 | |
| F03 | Create, Read, Update, Delete (CRUD) operations for the main entities of the system | Đạt | TC-SUB-001, TC-CLS-001, TC-QB-001, TC-PB-002, TC-EXCFG-001 | |
| F04 | Search and filtering functions for retrieving and managing data efficiently | Đạt | TC-USR-001, TC-SUB-010, TC-QB-013, TC-PB-006 | |
| F05 | User-friendly web interface, ensuring clear layout, easy navigation, responsiveness, and usability | Đạt | TC-UI-001..008, TC-UI-010 | |

### 2.2. Nộp bài và thuyết trình

Đối chiếu với các file đang có trong dự án (báo cáo v5 ngày 20/12/2026). Nhóm có thể có bản khác ở nơi khác.

| Mã | Yêu cầu | Trạng thái | Test | Ghi chú |
|---|---|---|---|---|
| D01 | Project report (Word/PDF format), scientifically structured, clearly presented, logically organized, supported by explanations and references | Một phần | Kiểm tra tay | Xem mục 2.3 |
| D02 | Project presentation (PowerPoint) | Chưa | Kiểm tra tay | Chưa thấy file slide trong dự án |
| D03 | Complete project source code | Một phần | Kiểm tra tay | Bản zip v2 (21/12) cũ hơn code hiện tại, cần đóng gói lại |
| D04 | The web application must run stably and be demonstrated live (demo) during the presentation session | Đạt | TC-E2E-001..002 | |
| D05 | The system must ensure technical correctness and professional implementation, including proper use of web programming concepts, database design, and user interface | Đạt | TC-SEC-001..006, TC-SEC-008..011 | TC-SEC-007 đang Fail: mật khẩu demo nằm trong repo |
| D06 | All group members must participate in the presentation and answer questions related to the project | Chưa | Kiểm tra tay | Buổi thuyết trình; vắng không lý do chính đáng thì điểm thuyết trình bằng 0 |

### 2.3. Report structure

| Mã | Yêu cầu | Trạng thái | Test | Ghi chú |
|---|---|---|---|---|
| R01 | Cover Page; Acknowledgement (optional); Table of Contents (auto-generated); List of Figures & Tables | Đạt | Kiểm tra tay | |
| R02 | Chapter 1 Introduction: Background and Problem Statement; Objectives; Scope and Limitations; Project Significance | Một phần | Kiểm tra tay | Chưa có mục riêng "Project Significance" |
| R03 | Chapter 2 Literature Review & Requirements: Technologies; Requirement analysis (functional & non-functional) | Đạt | Kiểm tra tay | |
| R04 | Chapter 3 System Design: Database design (ERD + description of tables and relationships); UI/UX design (wireframes/mockups); Use-case diagram; System architecture (MVC / Layered Architecture, folder structure) | Một phần | Kiểm tra tay | Chưa mô tả cấu trúc thư mục (folder structure) của dự án |
| R05 | Chapter 4 Implementation & Results: Development environment & tools; Step-by-step installation guide (very detailed); Key code snippets + explanation; Screenshots of main features (desktop and mobile); Conclusion & Future Work (Achievements, Limitations, Suggestions) | Một phần | Kiểm tra tay | Thiếu **hướng dẫn cài đặt từng bước** và **đoạn code**. Không có ảnh chụp màn hình vì giảng viên dặn bỏ (20/12/2026). |
| R06 | References (APA or school format) | Đạt | Kiểm tra tay | |
| R07 | Appendix: GitHub link; Database dump (.sql) and sample configuration file (appsettings.Example.json, without secrets) | Một phần | Kiểm tra tay | Có link GitHub. Báo cáo chưa nhắc tới dump .sql (bản 21/12 thiếu 2 bảng thi trên file Office), repo chưa có `appsettings.Example.json`. |
| R08 | Formatting: Times New Roman 12–13, 1.5 line spacing, standard margins. Total pages: 40–60 | Một phần | Kiểm tra tay | Bản v5 dài **79 trang** |
| R09 | Detailed task division table; clear explanation & citation of AI/tools used (tiêu chí Written Report) | Một phần | Kiểm tra tay | Có bảng phân công. Chưa có mục nêu rõ đã dùng công cụ AI nào, vào việc gì. |

### 2.4. Evaluation criteria (thang điểm)

| Tiêu chí | Trọng số | Mức Excellent (9-10) yêu cầu |
|---|---|---|
| 1. Project Results | 30% | Results are complete, creative, and highly applicable. Meet or exceed the requirements. |
| 2. UI/UX Design & User Experience | 20% | Well-structured, clear, and presented scientifically. Figures and charts are appropriate, informative. |
| 3. Oral Presentation | 20% | Slides are complete, visually appealing, and professional. Confident, engaging presentation. Excellent answers. |
| 4. Written Report | 20% | Complete, well-written, beautifully formatted (cover, TOC, references, page numbers). Detailed task division table. Clear explanation & citation of AI/tools used. Academic language, no spelling/grammar errors. |
| 5. Teamwork | 10% | Outstanding contribution; demonstrates strong teamwork spirit. Actively supports team members. |

Đề bài ghi: *Basic Requirements are mandatory, and groups should implement Advanced Requirements to reach the higher grade bands.*

## 3. Chạy test

- Windows có Visual Studio: `bash tools/test.sh` (Git Bash), dùng sẵn SQL Server LocalDB.
- Máy khác: chạy SQL Server rồi đặt `AIT_TEST_CONNECTION` (xem đầu file `tools/test.sh`). Khi chạy trong container .NET SDK, đặt thêm `TZ=Asia/Ho_Chi_Minh`.
- Bộ test luôn dùng DB riêng `AppliedInformaticsTraining_Test`, xoá và tạo lại mỗi lần chạy; không đụng tới DB của app.
- Các test đang Fail đã biết nằm trong `docs/known-failures.txt`.
