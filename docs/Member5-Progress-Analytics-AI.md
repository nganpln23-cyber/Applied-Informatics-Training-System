# Member 5: Learner Progress, Analytics, AI and System Integration

Branch: `feature/progress-ai-analytics`. It is based on `feature/question-bank`, which already contains Member 1's `feature/identity-admin`.

## 1. What this module adds

| Feature | Who uses it | URL |
|---|---|---|
| Learner dashboard: completed topics, accuracy, study streak, reviews due, last 14 days, practical results | Learner | `/Learner` |
| Topic mastery page, grouped by module, with progress bars and status | Learner | `/Progress` |
| Activity history with filters and pagination | Learner | `/Progress/Activity` |
| Recommended (adaptive) practice and spaced review of missed questions | Learner | `/Progress/Recommended` |
| Adaptive question set as JSON (for Member 3's practice page) | Learner | `GET /Progress/AdaptiveSet?count=10` |
| AI assistant: hint before answering, explanation after answering | Learner | `POST /Assistant/Hint`, `POST /Assistant/Explain` |
| Class analytics: KPIs, daily activity, topic heat map, at-risk learners, question difficulty and discrimination | Instructor | `/Instructor/Analytics` |
| CSV export (topics, questions, learners) | Instructor | `/Instructor/Analytics/Export?report=topics` |
| AI question drafts, saved as **unpublished** questions | Instructor | `/Instructor/AiQuestionDrafts` |
| AI usage log, token use and rate-limit hits | Admin | `/Admin/AiUsage` |

### New tables (migration `AddProgressAnalyticsAndAI`)

| Table | Purpose | Key constraints |
|---|---|---|
| `LearningActivities` | One row per graded answer or graded practical submission. This is the single source for progress, analytics and adaptive practice | FKs to users, topics and questions use Restrict; check constraints on duration and score |
| `LearnerTopicProgress` | Cached progress per learner and topic, always recalculated from `LearningActivities` | Unique (LearnerId, TopicId); accuracy between 0 and 100 |
| `ReviewItems` | Spaced review of missed questions | Unique (LearnerId, QuestionId) |
| `AIUsageLogs` | Each AI request: feature, status, tokens, latency. API keys are never stored | Index on (UserId, CreatedAt) for the rate limit |

The migration only creates these four tables. It does not change any table owned by another member.

## 2. Integration contract for Members 3 and 4

Member 5 does not redefine `ExamAttempt`, `AttemptAnswer` or `PracticalSubmission`. Members 3 and 4 inject `IProgressService` and call it **after grading, in the same request**:

```csharp
// Member 3 - practice mode, after grading one answer
await progress.RecordQuestionResultsAsync(learnerId, LearningActivitySource.Practice,
    [new QuestionResultInput(questionId, isCorrect, secondsSpent)]);

// Member 3 - exam submitted or auto-submitted (once per attempt)
await progress.RecordQuestionResultsAsync(learnerId, LearningActivitySource.Exam,
    gradedQuestions.Select(q => new QuestionResultInput(q.QuestionId, q.IsCorrect, q.Seconds)).ToList(),
    sourceRefId: attempt.AttemptId);

// Member 4 - instructor saved a grade (calling it again for the same submission replaces the old result)
await progress.RecordPracticalResultAsync(submission.LearnerId, exercise.TopicId,
    submission.Score, exercise.MaxScore, submissionId: submission.SubmissionId);
```

Other hooks:

- **AI help panel on practice/review pages (Member 3):** add `<partial name="_AssistantPanel" model="new AssistantPanelModel(questionId, allowHint: true, allowExplain: answered, selectedOptionIds)" />` and `<script src="~/js/assistant.js"></script>`. An explanation is refused until the learner's answer has been recorded through `RecordQuestionResultsAsync`.
- **Adaptive practice:** `/Progress/Recommended` links to `/Practice?topicId={id}` and `/Practice?mode=review`. `IAdaptivePracticeService.GetAdaptiveQuestionIdsAsync` returns question ids; load them through Member 2's `IQuestionSelectionService` so `IsCorrect` never reaches the browser.
- **Deleting questions (Member 2):** a question that learners have answered cannot be deleted, because `LearningActivities` references it with Restrict. This protects learner history. Suggested check in `QuestionBankService.DeleteAsync`: if `db.LearningActivities.Any(a => a.QuestionId == id)`, return "This question has learner history; unpublish it instead."
- **Merging Member 4's branch:** `feature/practical-submission` was branched from `main`, so its migrations and `ApplicationDbContextModelSnapshot.cs` conflict with Members 1, 2 and 5. Resolve this during integration: keep every `DbSet` and configuration, delete the conflicting snapshot, then run `dotnet ef migrations add SyncAfterMerge` once on `develop`.

## 3. Rules and formulas (for the report)

Defaults are in `appsettings.json` → `Progress`:

| Rule | Default |
|---|---|
| A topic is **completed** when accuracy ≥ `CompletionAccuracy` over at least `MinAnswersForCompletion` answers | 80%, 10 answers |
| A topic is **weak** when accuracy over the last `RecentWindow` answers < `WeakAccuracy`, after at least `MinAnswersForWeakness` answers | 10 answers, 60%, 3 answers |
| Exam **passed** (analytics) when the share of correct answers in the attempt ≥ `ExamPassPercent` | 50% |
| Review interval after a wrong answer | 1 day. Each correct review moves it to 3, then 7, then 14 days, after which the question is mastered |
| Adaptive priority | weak topics (lower recent accuracy first) → topics with too few answers → topics below the target → topics not started. Inside a topic: previously wrong → never seen → seen → correct this week |
| Difficulty index *p* | correct answers ÷ all answers to the question |
| Discrimination *D* | *p* of the top 27% of learners minus *p* of the bottom 27% (ranked by overall accuracy; needs at least 4 learners) |
| Study streak | consecutive days with activity ending today, or yesterday if there is no activity today yet |

The calculations are in `ProgressMath` and `AnalyticsMath`, which are static so they are easy to test and explain.

## 4. AI assistant setup

- The AI uses the official Anthropic .NET SDK (`Anthropic` NuGet package) and the model `claude-opus-5-5`, called **only from the server**.
- The SDK's server-side refusal fallback (`server-side-fallback-2026-07-01`, `fallbacks: "default"`) is enabled. If the model declines, the request is retried on a recommended fallback model.
- Store the key in User Secrets. **Never put it in `appsettings.json`:**
  ```bash
  cd AppliedInformaticsTraining.Web
  dotnet user-secrets set "AI:ApiKey" "<your key>"
  ```
  Alternatively, set the `ANTHROPIC_API_KEY` environment variable.
- **No key configured:** hints and explanations fall back to built-in text taken from the question bank, so learners are never blocked. AI question drafts are disabled, and every request is logged with status `Fallback`.
- **Limits:** `AI:MaxRequestsPerHour` per user (default 20), plus input length limits and at most 5 drafts per request. A hint prompt never includes the correct answer. An explanation is only given after the learner has answered.
- AI drafts are always saved with `IsPublished = false` through Member 2's `IQuestionBankService.CreateAsync`. The instructor must edit and publish them. Draft problems (wrong number of correct options, duplicate options) are shown as warnings.

## 5. Test cases

The tests below were run against a test LocalDB database (seeded with 6 learners, 3 topics and 22 questions) and against the running site, logged in as each role.

| # | Case | Expected | Result |
|---|---|---|---|
| 1 | Record practice answers, then an exam attempt | Progress rows recalculated; accuracy and recent accuracy correct | Pass |
| 2 | Grade the same practical submission twice (7.5 then 8.5) | Only the second grade counts (85%) | Pass |
| 3 | Topic at 77.8% accuracy over 18 answers | Not completed (threshold 80%); progress bar at 99% | Pass |
| 4 | Wrong answer | Review item due 1 day later; shown on Recommended once due | Pass |
| 5 | Adaptive set with `count=5` | Due reviews first, then weak-topic questions, no duplicates | Pass, after a fix |
| 6 | Analytics with 6 learners | Pass rate, average exam score, p and D, at-risk learners all calculated | Pass |
| 7 | Analytics filtered by source = Exam and by module | Only exam answers counted | Pass |
| 8 | CSV export | UTF-8 with BOM; formula-like cells such as `=…` prefixed with `'` | Pass |
| 9 | Explain a question the learner has not answered | Refused ("Submit your answer first") and logged as Rejected | Pass |
| 10 | Hint or explanation with no AI key | Rule-based answer, `source = fallback` | Pass |
| 11 | 21st AI request within one hour | Refused with a message, logged as RateLimited | Pass |
| 12 | AI call to `/Assistant/Hint` without antiforgery token | 400 | Pass |
| 13 | Instructor calls a learner endpoint; admin opens Instructor Analytics | Redirect / Access denied | Pass |
| 14 | Draft JSON with 2 correct answers on a single-answer question | Warning shown; draft is not published | Pass |
| 15 | All member 5 pages for Learner, Instructor and Admin | HTTP 200, no server errors | Pass |

Not tested: real AI responses. That needs an API key, and these runs used none.

## 6. Not done yet / follow-ups

- **Class filter:** there is no `Class` / `ClassMember` entity yet, so analytics covers every learner with activity. Add a class filter once the class entity exists.
- **Gamification** (points, badges, leaderboard) and **PDF/Excel export** are optional and not implemented. CSV export opens in Excel.
- **Practice, Examination and PracticalTask pages** belong to Members 3 and 4. The dashboard links to them.
