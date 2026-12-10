# Member 3: Practice Mode, Examination and Automatic Grading

Branch: `feature/practice-exam`. It contains the merged code of `feature/identity-admin` (Member 1), `feature/question-bank` (Member 2) and `feature/progress-ai-analytics` (Member 5), because practice and exams need Topics, Questions and `IProgressService`.

## 1. What this module adds

| Feature | Who | URL |
|---|---|---|
| Choose a module/topic and practise; immediate correctness + explanation | Learner | `/Practice`, `/Practice?topicId=5`, `/Practice?moduleId=2` |
| Adaptive / review practice (uses Member 5's `IAdaptivePracticeService`) | Learner | `/Practice?mode=review` |
| Grade one practice answer (JSON) | Learner | `POST /Practice/Check` |
| Available exams, exam details, start | Learner | `/Examination`, `/Examination/Details/{examId}`, `POST /Examination/Start/{examId}` |
| Take an exam: countdown, question palette, flags, auto-save, submit | Learner | `/Examination/Take/{attemptId}`, `POST /Examination/Save`, `POST /Examination/Submit/{attemptId}` |
| Result with question-by-question review (+ AI explanation for wrong answers) | Learner | `/Examination/Result/{attemptId}` |
| Attempt history with filters and pagination | Learner | `/Examination/History` |
| Exam configuration: settings + topic/difficulty matrix, publish, delete | Instructor (own exams) / Admin (all) | `/Instructor/Exams`, `/Admin/Exams` |
| Exam results: KPIs, attempts list, attempt review, tab-hidden count | Instructor / Admin | `/Instructor/Exams/Attempts/{examId}`, `/Instructor/Exams/Attempt/{attemptId}` |

### New tables (migration `AddPracticeAndExamination`)

| Table | Purpose | Key constraints |
|---|---|---|
| `Exams` | Title, description, duration, question count, pass score, max attempts, shuffle flags, show-answers flag, published, creator | Duration 1-240, count 1-200, pass 0-100 (check constraints) |
| `ExamTopicRules` | Exam matrix: topic + optional difficulty + count | FK Topic Restrict; count 1-200 |
| `ExamAttempts` | Learner, start, **ExpiresAt**, submit, status, score, pass, snapshot of duration/pass score, tab-hidden count | **Filtered unique index (ExamId, LearnerId) WHERE Status = InProgress** → one active attempt |
| `AttemptQuestions` | Snapshot of each question (content, type, difficulty, explanation, image) and its display order | Unique (AttemptId, DisplayOrder) and (AttemptId, QuestionId); FK Question Restrict |
| `AttemptQuestionOptions` | Snapshot of each option, in the shuffled order, with IsCorrect (server only) | Unique (AttemptQuestionId, DisplayOrder) |
| `AttemptAnswers` | Selected options (many-to-many → multiple-answer questions supported) | Unique (AttemptQuestionId, AttemptQuestionOptionId) |

The migration only creates these six tables. The only shared files changed are `ApplicationDbContext.cs` (DbSets), `Program.cs` (service registration), `appsettings.json` (`Exam` section), `DbInitializer.cs` (one line: demo exam seeding) and `README.md` (link to this file).

## 2. Rules (for the report)

| Rule | Implementation |
|---|---|
| Correct answers never reach the browser before grading | Practice and exam pages project only option id + text. Correct ids are returned by `/Practice/Check` *after* the answer is recorded, and exam answers are shown only on the result page |
| Single-answer grading | Correct when exactly the one correct option is selected |
| Multiple-answer grading | **Exact match**: all correct options and no wrong option. No partial credit. Unanswered = wrong |
| Score | `correct / total × 100`, rounded to 2 decimals; passed when score ≥ pass score (`GradingService`) |
| Exam matrix | Specific-difficulty rules are filled first, then "Any" rules from what is left in the same topic; no question twice. Validated on save (when published), on publish and again at start |
| Shuffling | Questions and options shuffled per attempt (configurable); the order is stored in the snapshot |
| Snapshots | Each attempt stores its own copy of questions/options, so editing the question bank never changes old results (TC-11) |
| Timer | `ExpiresAt = StartedAt + duration` is fixed on the server. The browser countdown re-syncs on every auto-save. Answers are accepted until `ExpiresAt + SubmitGraceSeconds` (30 s) |
| Auto-submit | The browser submits at 0:00. If the learner is gone, `ExamExpiryBackgroundService` grades expired attempts every `ExpiryCheckSeconds` (60 s); opening/saving an expired attempt also grades it (TC-06) |
| One active attempt | Filtered unique index + catch of the duplicate-key error → parallel "Start" requests get the same attempt (TC-07). EF logs the rejected insert as an error; this is expected |
| Double submit | Grading "claims" the attempt with a conditional `UPDATE … WHERE Status = InProgress` inside a transaction; the second request changes 0 rows and only shows the result |
| Max attempts | Optional per exam; counted over all attempts |
| Exam with attempts | Cannot be deleted (unpublish instead). Editing it only affects new attempts |
| Ownership | Learners only see their own attempts (id from the sign-in cookie). Instructors see their own exams' attempts; admins see everything |
| Integrity | Leaving the tab is counted (`TabSwitchCount`) and shown to staff as a signal only. A leave-page warning is shown. Start/submit/auto-submit and exam changes are written to the audit log |

### Member 5 integration

- Practice: `progress.RecordQuestionResultsAsync(learnerId, Practice, [new(questionId, isCorrect, seconds)])` after every checked answer.
- Exam: `progress.RecordQuestionResultsAsync(learnerId, Exam, results, sourceRefId: attemptId)` once per graded attempt, inside the grading transaction.
- AI panel: hint before answering, explanation after answering (practice) and for wrong answers on the result page.

### Settings (`appsettings.json` → `Exam`)

| Key | Default |
|---|---|
| `SubmitGraceSeconds` | 30 |
| `AutoSaveSeconds` | 15 |
| `ExpiryCheckSeconds` | 60 |
| `PracticeSetSize` | 10 |

## 3. Demo data

With `Seed:DemoData = true` (Development), `ExamDemoSeeder` adds 12 published questions to the demo topics **only if the question bank is empty**, and one published exam, "Office fundamentals - mock exam" (5 questions, 10 minutes, pass 60%). Demo users: `learner1` / `instructor1`, password from `Seed:DemoPassword`.

## 4. Test cases (run 2026-12-10 against a separate LocalDB test database)

| # | Case | Expected | Result |
|---|---|---|---|
| 1 | Learner opens Practice, Examination, History, Progress pages | 200 | Pass |
| 2 | Learner opens `/Instructor/Exams`; instructor opens `/Admin/Exams` and `/Practice` | Access denied | Pass |
| 3 | Practice page HTML | No `IsCorrect` / correct-answer data (TC-08) | Pass |
| 4 | Check a practice answer | Correctness, correct ids and explanation returned; activity recorded | Pass |
| 5 | Check without antiforgery token | 400 | Pass |
| 6 | Check with an option of another question | "Invalid option." | Pass |
| 7 | Two Start requests at the same time (TC-07) | Both redirected to the same attempt | Pass |
| 8 | Take page HTML | No correct-answer data (TC-08) | Pass |
| 9 | Auto-save answers; save an option from another question | Saved; "invalid option" rejected | Pass |
| 10 | Two Submit requests at the same time | Graded once, both show the result | Pass |
| 11 | Save after submit | Rejected ("already submitted") | Pass |
| 12 | Instructor creates exam asking 50 questions from a topic with 2 | Validation message with available count | Pass |
| 13 | Matrix with the same topic+difficulty twice | "Merge them into one rule" | Pass |
| 14 | 1-minute exam left open, learner gone (TC-06) | Auto-submitted by the background job, status "Auto-submitted (time up)" | Pass |
| 15 | Instructor opens a learner's result through the learner URL | Access denied | Pass |
| 16 | Admin: exams list, edit, attempts, attempt review, audit log | 200; attempt events in audit log | Pass |

Not covered yet: browser UI on mobile widths (TC-13) checked only by layout CSS, not on a device; unit tests (the Tests project was removed from the solution).

## 5. Not done yet / follow-ups

- **Assign exams to classes**: there is no `Class` / `ClassMember` entity yet, so published exams are visible to every learner and instructors see all attempts of their own exams. Add a class filter when Member 1/5 add classes.
- **Merging Member 4**: `feature/practical-submission` was branched from `main`; its migrations/snapshot must be reconciled on `develop` (see Member 5's doc). Not merged here.
- Optional: per-question time tracking in exams (currently only the total time), PDF result slip.
