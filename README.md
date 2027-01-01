# Applied Informatics Practical Skills Training System with Quizzes

**AppliedInformaticsTraining** is a web platform where learners practise IT knowledge, take timed mock examinations, complete practical Office tasks (Word, Excel, PowerPoint), submit files, receive feedback and track mastery by topic. It is built with **ASP.NET Core 10 MVC**.

> Course project: *Application Development of Advanced Web* (Group 1, 5 members).

The exam requirements (general requirements and Topic 11), what the project already meets and the tests behind each one are in
**[docs/REQUIREMENTS.md](docs/REQUIREMENTS.md)**. Read it before changing code, and run `bash tools/test.sh` after every change.

---

## 1. Technology Stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core 10 MVC (`net10.0`), Razor Views, Areas |
| ORM | Entity Framework Core 10 (Code-First migrations, LINQ) |
| Database | SQL Server / SQL Server LocalDB |
| Authentication | ASP.NET Core Identity (cookie auth, roles: Admin, Instructor, Learner) |
| UI | Razor, HTML5, CSS3, Bootstrap 5, JavaScript |
| Optional | Open XML SDK (Office-file checking), AI API, PDF/Excel export library |
| Source control | Git + GitHub |

## 2. System Requirements

- .NET SDK **10.0** or later (`dotnet --list-sdks`)
- SQL Server 2019+ **or** SQL Server Express LocalDB (bundled with Visual Studio)
- Visual Studio 2022/2026 (workload *ASP.NET and web development*) **or** VS Code + C# Dev Kit
- Git 2.40+
- EF Core CLI tools: `dotnet tool install --global dotnet-ef`

## 3. Installation

```bash
git clone https://github.com/nganpln23-cyber/Applied-Informatics-Training-System.git
cd Applied-Informatics-Training-System
dotnet restore AppliedInformaticsTraining.sln
dotnet build AppliedInformaticsTraining.sln
dotnet run --project AppliedInformaticsTraining.Web
```

In Visual Studio, open **`AppliedInformaticsTraining.sln`** and set **AppliedInformaticsTraining.Web** as the startup project.

### Demo accounts (Development only)

The first run in the Development environment creates the database, the demo data and these accounts:

| Role | User name | Password |
|---|---|---|
| Admin | `admin` | `Admin@123` |
| Instructor | `instructor1` | `Demo@123` |
| Learner | `learner1` | `Demo@123` |

The passwords come from `appsettings.Development.json` and are for local testing only; never use them on a deployed site.
Accounts that already exist keep their old password. If login fails, your local database or `dotnet user-secrets` may
still hold other values: remove those secrets and recreate your local demo database.

## 4. Solution Structure

```
AppliedInformaticsTraining.sln
│
├── AppliedInformaticsTraining.Web
│   ├── Areas
│   │   ├── Admin
│   │   │   ├── Controllers
│   │   │   └── Views/Shared/_AdminLayout.cshtml
│   │   ├── Instructor
│   │   │   ├── Controllers
│   │   │   └── Views/Shared/_InstructorLayout.cshtml
│   │   └── Identity              # ASP.NET Core Identity UI (uses _AuthLayout)
│   ├── Controllers               # Home, Account, Learner, Practice, Examination, PracticalTask, Progress
│   ├── Data
│   │   ├── ApplicationDbContext.cs
│   │   └── Configurations        # IEntityTypeConfiguration<T> classes
│   ├── Models                    # Entities (one shared DbContext, no duplicates)
│   ├── ViewModels
│   ├── Services
│   │   ├── Interfaces
│   │   └── Implementations
│   ├── Helpers
│   ├── Middleware
│   ├── Migrations                # EF Core migrations
│   ├── Views
│   │   ├── Shared                # _PublicLayout, _LearnerLayout, _AuthLayout
│   │   ├── Home, Account, Learner, Practice, Examination, PracticalTask, Progress
│   ├── wwwroot                   # css, js, images, uploads, lib
│   ├── Program.cs
│   └── appsettings.json          # non-secret defaults only
│
├── .gitignore
└── README.md
```

### Layouts

| Layout | Path | Used by |
|---|---|---|
| `_AdminLayout` | `Areas/Admin/Views/Shared/` | Admin Area (set in `Areas/Admin/Views/_ViewStart.cshtml`) |
| `_InstructorLayout` | `Areas/Instructor/Views/Shared/` | Instructor Area |
| `_LearnerLayout` | `Views/Shared/` | `Views/Learner`, `Practice`, `Examination`, `PracticalTask`, `Progress` (each has its own `_ViewStart`) |
| `_AuthLayout` | `Views/Shared/` | `Views/Account` and Identity pages |
| `_PublicLayout` | `Views/Shared/` | Home and other public pages (default `_ViewStart`) |

Layouts only control presentation. Every controller/action must still be protected with `[Authorize(Roles = "...")]` or policies. Area routes are registered **before** the default route in `Program.cs`.

## 5. Database Configuration

The default connection string in `appsettings.json` uses **LocalDB with Windows authentication**, so it contains no password. If you use a full SQL Server with a username and password, **do not edit `appsettings.json`**. Use **User Secrets** instead:

```bash
cd AppliedInformaticsTraining.Web
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=AppliedInformaticsTraining;User Id=sa;Password=<your-password>;TrustServerCertificate=True"
```

## 6. EF Core Migrations

All commands run from the repository root:

```bash
# Apply migrations / create the database
dotnet ef database update --project AppliedInformaticsTraining.Web

# Add a new migration after changing entities
dotnet ef migrations add <MigrationName> --project AppliedInformaticsTraining.Web --output-dir Migrations

# Remove the last (unapplied) migration
dotnet ef migrations remove --project AppliedInformaticsTraining.Web
```

**Migration rules for the team**
- One SQL Server database and one `ApplicationDbContext` for everyone. Do not create a separate database or duplicate an entity in another module.
- Name migrations descriptively, e.g. `AddModuleAndTopic`, `AddQuestionBank`, `AddExamAttempt`.
- Pull the latest `develop` and run `dotnet ef database update` **before** creating a migration.
- Do not let several members edit the same migration at once. If two branches add migrations at the same time, the second to merge re-creates its migration on top of `develop`. Never hand-edit `ApplicationDbContextModelSnapshot.cs` to resolve conflicts.

## 7. Git Branching Strategy

```
main
└── develop
    ├── feature/identity-admin          (Member 1)
    ├── feature/question-bank           (Member 2)
    ├── feature/practice-exam           (Member 3)
    ├── feature/practical-submission    (Member 4)
    └── feature/progress-ai-analytics   (Member 5)
```

| Branch | Purpose |
|---|---|
| `main` | Stable code. Changes arrive **only** through a reviewed PR from `develop` after integration testing. |
| `develop` | Integration branch. Feature branches are merged here via Pull Request. |
| `feature/*` | One branch per member/module. Branch from `develop`, merge back into `develop`. |

**Rules**
- Never push directly to `main`. Never use `git push --force` on shared branches.
- Every merge into `develop` or `main` goes through a Pull Request with at least **1 approval** and a successful build.
- Keep feature branches up to date: `git pull origin develop` regularly.
- Commit messages follow [Conventional Commits](https://www.conventionalcommits.org/): `feat:`, `fix:`, `chore:`, `docs:`, `refactor:`, `test:`.

## 8. Team Responsibilities (branch owner notes)

| Member | Branch | Module / Scope |
|---|---|---|
| **Member 1** | `feature/identity-admin` | Project foundation, Identity, Register/Login/Profile, roles and authorization, Admin user management, Module and Topic management |
| **Member 2** | `feature/question-bank` | Question and AnswerOption entities, question CRUD (single and multiple answer), search/filter/pagination, question images, `IQuestionSelectionService` |
| **Member 3** | `feature/practice-exam` | Practice mode, exam configuration (topic/difficulty matrix), exam generation and shuffling, timed exam with server-side expiry, automatic grading, attempt history |
| **Member 4** | `feature/practical-submission` | Practical exercises, grading checklist, starter-file download, learner file upload (DOCX/XLSX/PPTX), instructor grading and feedback, optional Office-file checking |
| **Member 5** | `feature/progress-ai-analytics` | Learner dashboard and topic progress, instructor/class analytics, adaptive practice, AI assistant and AI question drafts, gamification/exports, system integration |

Member 5's module, its configuration and the calls Members 3 and 4 must make after grading are described in [docs/Member5-Progress-Analytics-AI.md](docs/Member5-Progress-Analytics-AI.md).

Member 3's module (practice mode, exam matrix, timed exams, grading, attempt history) is described in [docs/Member3-Practice-Exam.md](docs/Member3-Practice-Exam.md).

Branch renames from the previous project:

| Old branch | New branch | Owner |
|---|---|---|
| `feature/auth-user` | `feature/identity-admin` | Member 1 |
| `feature/course-lesson` | `feature/question-bank` | Member 2 |
| `feature/quiz-assessment` | `feature/practice-exam` | Member 3 |
| `feature/enrollment-progress` | `feature/practical-submission` | Member 4 |
| `feature/ai-analytics` | `feature/progress-ai-analytics` | Member 5 |

If you cloned before the rename, update your local copy:

```bash
git fetch origin --prune
git checkout -b feature/<your-new-branch> origin/feature/<your-new-branch>
```

## 9. Development Workflow

```bash
# 1. First time: clone and switch to your branch
git clone https://github.com/nganpln23-cyber/Applied-Informatics-Training-System.git
cd Applied-Informatics-Training-System
git checkout feature/<your-branch>

# 2. Daily: sync with develop before working
git fetch origin
git merge origin/develop

# 3. Work and commit in small steps
git add .
git commit -m "feat(question-bank): add question CRUD"

# 4. Push your branch, then open a Pull Request: feature/<your-branch> -> develop
git push
```

Before opening a PR, make sure that:
- `dotnet build AppliedInformaticsTraining.sln` succeeds.
- Migrations apply cleanly on a fresh database.
- No secrets, `bin/`, `obj/`, `.vs/` or uploaded files are included (`git status` / `git diff --staged`).

## 10. Security Guidelines

- **Never commit secrets**: API keys, passwords, connection strings with credentials, certificates or `.env` files. Use **User Secrets** locally and environment variables in deployment.
- If a secret is committed by mistake, **revoke and rotate it immediately**. Deleting it in a later commit does not remove it from history.
- Public registration must never allow choosing the Admin role. Seed the first Admin through development configuration.
- Protect each controller/action by role and verify resource ownership (e.g. an instructor grades only their classes).
- Exam timing is calculated on the server; only one active attempt per learner/exam; correct answers are never sent to the browser before submission.
- File uploads: allowlist extensions, limit size (e.g. 20 MB), check file signatures, generate server-side filenames and prevent path traversal.
- AI calls go through the server only, with rate limits and usage logs. Never expose API keys to the browser.
