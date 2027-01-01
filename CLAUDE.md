# CLAUDE.md - read this first

Applied Informatics Practical Skills Training System (ASP.NET Core 10 MVC, EF Core 10, SQL Server LocalDB, Identity, Bootstrap 5).
Solution: `AppliedInformaticsTraining.sln`, single web project `AppliedInformaticsTraining.Web`.

## Exam requirements (mandatory, read before every change)

The exam paper (general requirements + Topic 11) is recorded in `docs/REQUIREMENTS.md` and imported here, so it is loaded in every session:

@docs/REQUIREMENTS.md

For every change, without being asked:
1. Name the requirement codes it touches (B01, A03, Q02...) and keep every "Đạt" requirement working.
2. Add or update a `TC_...` test for new behaviour and for every bug fixed.
3. Run the related modules while working, then all tests once at the end: `bash tools/test.sh`. Fix every "LỖI MỚI"; never delete,
   skip or loosen a test to pass, and do not add lines to `docs/known-failures.txt` without the user's agreement.
4. Update the status, test and note columns of `docs/REQUIREMENTS.md` in the same commit, and tell the user the test result.

Do not start building missing ("Một phần" / "Chưa") requirements on your own: propose them and wait for the user's choice.

## Source of truth

- Change reports after every push: `docs/reports/` (read the latest one to see where work stopped).
- **Full project plan (visual blueprint):** `docs/Project_Plan.html` - roles, 5-member work division, database design,
  validation rules, security rules, roadmap, test cases TC-01..TC-13. Read the "Member 3" section before working.
- Per-member docs: `docs/Member3-Practice-Exam.md` (this machine's module), `docs/Member5-Progress-Analytics-AI.md`.

## Who works on this machine

- This checkout belongs to **Member 3 - Practice mode, Examination and Automatic Grading**, branch `feature/practice-exam`.
- Other members: M1 `feature/identity-admin`, M2 `feature/question-bank`, M4 `feature/practical-submission`,
  M5 `feature/progress-ai-analytics`. Do not rewrite their modules; only extend shared files minimally
  (`ApplicationDbContext` DbSets, `Program.cs` registrations, `appsettings.json` sections).

## Start of every session

1. `git fetch --all --prune`
2. `git checkout integration/all-members` && `git pull`
3. Merge any new work from teammates: `git merge origin/feature/identity-admin origin/feature/question-bank origin/feature/practice-exam origin/feature/practical-submission origin/feature/progress-ai-analytics` (resolve conflicts, keep the shared DbContext, regenerate migrations if needed)
4. `dotnet build`, then continue from "Status / next steps" below and update that section when done.

## Git rules (mandatory)

- Commit identity for this repo (since 2026-12-10, requested by the user): `user.name = nganpln23-cyber`,
  `user.email = nganpln23@uef.edu.vn` (set with `git config` in this repo, not global).
  Earlier Member 3 commits were made as `quocvinh10102005-debug`; do not rewrite them.
- **Every update is committed and pushed to `integration/all-members`** (work on that branch, then
  `git push origin integration/all-members`). Fetch and merge teammates' feature branches into it first.
- **Never add `Co-Authored-By: Claude ...`, "Generated with Claude Code" or any Claude/AI attribution** to commit
  messages or PR descriptions. Commits must look like normal commits by the author above.
- Commit messages: `feat(practice-exam): ...`, `fix(practice-exam): ...`, `docs: ...`.
- Do not push other branches unless the user asks. Never force-push shared branches without the user's explicit request.
- Never commit secrets (connection strings with passwords, AI keys) - use User Secrets.

## Reports after every push / finished task (mandatory)

After each push or each finished task, write a report in Vietnamese in `docs/reports/`, named
`YYYY-MM-DD_NN_<short-topic>.md` (NN = next number). Each report must contain: date, who did it, branch + commit
hashes, a table **"Thay đổi theo từng thành viên"** listing every member (1-5) and what was changed/merged for them
(write "Không sửa" if nothing), new and modified files, test results and remaining work. If the work touches several
separate topics, write one report per topic. Commit the report together with the work (or right after) and push it.
Also summarise the report to the user in the chat. Examples: `docs/reports/2026-12-10_01_member3-practice-exam.md`.

## Conventions used in the code

- Services in `Services/Interfaces` + `Services/Implementations`, returning `OperationResult` for validation errors.
- Role names from `Helpers/AppRoles`; Admin/Instructor areas are protected automatically by `AreaAuthorizationConvention`.
- Lists use `PaginatedList<T>` + `_Pager` partial; flash messages via `TempData["Success"|"Error"|"Info"]`.
- UI classes from `wwwroot/css/components.css` (`page-header`, `panel`, `kpi-grid`, `table-ait`, `badge-soft`, `filter-bar`, `empty-state`).
- Correct-answer flags (`IsCorrect`) must never be sent to the browser before grading; grade on the server.
- After grading, call Member 5's `IProgressService.RecordQuestionResultsAsync` (Practice / Exam source).
- New migration: `cd AppliedInformaticsTraining.Web && dotnet ef migrations add <Name>`; check it only touches your tables.
- Local test run without touching the dev DB: set env `ConnectionStrings__DefaultConnection` to a separate LocalDB database
  (e.g. `AIT_Member3_Test`), `ASPNETCORE_ENVIRONMENT=Development`, then `dotnet run --no-launch-profile`.
  Demo users: `admin`, `instructor1`, `learner1`. Their demo passwords are in `appsettings.Development.json` and README section 3
  (since 2026-12-21, requested by the user so everyone can run the app; TC-SEC-007 fails because of this).
  Override them per machine with `dotnet user-secrets` (`Seed:Admin:Password`, `Seed:DemoPassword`).

## Integration branch

`integration/all-members` = `main` + all 5 member branches + integration fixes (see `docs/reports/2026-12-10_04_integration-all-members.md`).
Waiting for ngancyber (Member 5, integration lead) to review and merge it into `develop`. After that, new work branches from `develop`.
To refresh it: checkout it, merge the updated feature branches, fix conflicts, build, test, write a report.

## Status / next steps (Member 3)

Done (2026-12-10): practice mode (topic / module / adaptive review), exam configuration with topic-difficulty matrix
(Instructor + Admin), generation with shuffling and snapshots, timed exam with auto-save, server-side expiry,
background auto-submit, one-active-attempt index, double-submit protection, grading (exact match), result review,
attempt history, staff results pages, audit logging, demo seed, migration `AddPracticeAndExamination`, docs.

Since then: classes, exam approval and class publishing, practice sets, online submission, lessons, games, MOS content, exams on Office
files, and the test project `AppliedInformaticsTraining.Tests` were added (see `docs/reports/`).

Next: the open requirements are the rows marked "Một phần" or "Chưa" in `docs/REQUIREMENTS.md`.
