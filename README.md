# AI-Powered-Online-Learning-Platform

**AILearningPlatform**: an AI-powered online learning platform built with **ASP.NET Core 10 MVC**. It covers courses and lessons, enrollment and progress tracking, quizzes with automatic grading, and AI features (chat tutor, content generation, analytics) backed by multiple interchangeable AI providers.

> Course project: *Application Development of Advanced Web* (Group 1, 5 members).

---

## 1. Technology Stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core 10 MVC (`net10.0`) |
| ORM | Entity Framework Core 10 |
| Database | SQL Server / SQL Server LocalDB |
| Authentication | ASP.NET Core Identity (cookie auth, roles) |
| UI | Razor Views, Bootstrap 5, jQuery |
| AI | Multi-provider abstraction (OpenAI, Gemini, Claude, DeepSeek, Grok, Mistral, OpenRouter, Ollama) |
| Source control | Git + GitHub (Git Flow–style branching) |

## 2. System Requirements

- .NET SDK **10.0** or later (`dotnet --list-sdks`)
- SQL Server 2019+ **or** SQL Server Express LocalDB (bundled with Visual Studio)
- Visual Studio 2022/2026 (workload *ASP.NET and web development*) **or** VS Code + C# Dev Kit
- Git 2.40+
- EF Core CLI tools: `dotnet tool install --global dotnet-ef`
- (Optional) [Ollama](https://ollama.com) for running local AI models

## 3. Installation

```bash
git clone https://github.com/nganpln23-cyber/AI-Powered-Online-Learning-Platform.git
cd AI-Powered-Online-Learning-Platform
dotnet restore
dotnet build
```

Run the app:

```bash
dotnet run --project AILearningPlatform
```

Then open the URL shown in the console (see `AILearningPlatform/Properties/launchSettings.json`).

## 4. Project Structure

```
AILearningPlatform.slnx
AILearningPlatform/
├── Areas/Identity/        # ASP.NET Core Identity UI
├── Controllers/
├── Data/                  # ApplicationDbContext + EF Core migrations
├── Models/
├── Views/
├── wwwroot/               # static files (css, js, lib)
├── appsettings.json       # non-secret defaults only
└── Program.cs
```

## 5. Database Configuration

The default connection string in `appsettings.json` uses **LocalDB with Windows authentication**, so it contains no password:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=aspnet-AILearningPlatform-...;Trusted_Connection=True;MultipleActiveResultSets=true"
}
```

If you use a full SQL Server with a username and password, **do not edit `appsettings.json`**. Override the value with **User Secrets** instead:

```bash
cd AILearningPlatform
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=AILearningPlatform;User Id=sa;Password=<your-password>;TrustServerCertificate=True"
```

## 6. EF Core Migrations

All commands run from the repository root:

```bash
# Apply migrations / create the database
dotnet ef database update --project AILearningPlatform

# Add a new migration after changing entities
dotnet ef migrations add <MigrationName> --project AILearningPlatform --output-dir Data/Migrations

# Remove the last (unapplied) migration
dotnet ef migrations remove --project AILearningPlatform

# Generate an idempotent SQL script
dotnet ef migrations script --idempotent --project AILearningPlatform -o migrate.sql
```

**Migration rules for the team**
- Name migrations descriptively, e.g. `AddCourseAndLesson`, `AddQuizAttempt`.
- Pull the latest `develop` and run `dotnet ef database update` **before** creating a migration.
- If two branches add migrations at the same time, the second one to merge must rebase onto `develop`, remove its migration, and re-create it. Never hand-edit `ApplicationDbContextModelSnapshot.cs` to resolve conflicts.

## 7. Git Branching Strategy

```
main ──────────────●───────────────────●──────  (stable releases only)
                    \                 /
develop ─────────────●───●───●───●───●────────  (integration branch)
                      \   \   \   \   \
feature/auth-user      ●   \   \   \   \
feature/course-lesson       ●   \   \   \
feature/enrollment-progress      ●   \   \
feature/quiz-assessment               ●   \
feature/ai-analytics                       ●
```

| Branch | Purpose |
|---|---|
| `main` | Production-ready code. Changes arrive **only** through a reviewed PR from `develop`. |
| `develop` | Integration branch. Feature branches are merged here via Pull Request. |
| `feature/*` | One branch per module/member. Branch from `develop`, merge back into `develop`. |

**Rules**
- Never push directly to `main`. Never use `git push --force` on shared branches.
- Every merge into `develop` or `main` goes through a Pull Request with at least **1 approval**.
- Keep feature branches up to date: `git pull origin develop` (or rebase) regularly.
- Commit messages follow [Conventional Commits](https://www.conventionalcommits.org/): `feat:`, `fix:`, `chore:`, `docs:`, `refactor:`, `test:`.

## 8. Team Responsibilities

| Member | Branch | Scope |
|---|---|---|
| Member 1 | `feature/auth-user` | Authentication, Authorization, Identity, Profile, Admin User Management |
| Member 2 | `feature/course-lesson` | Category, Course, Lesson Management |
| Member 3 | `feature/enrollment-progress` | Enrollment, Learning Progress, Certificate, Gamification, Course Recommendation |
| Member 4 | `feature/quiz-assessment` | Quiz, Question, Answer, Quiz Attempt, Automatic Grading |
| Member 5 | `feature/ai-analytics` | Multi-provider AI Integration, AI Chat, AI Content Generation, Analytics Dashboard, Shared UI Design |

## 9. Development Workflow

```bash
# 1. First time: clone and switch to your branch
git clone https://github.com/nganpln23-cyber/AI-Powered-Online-Learning-Platform.git
cd AI-Powered-Online-Learning-Platform
git checkout feature/<your-branch>

# 2. Daily: sync with develop before working
git fetch origin
git merge origin/develop          # resolve conflicts locally if any

# 3. Work and commit in small steps
git add .
git commit -m "feat(course): add course CRUD"

# 4. Push your branch
git push

# 5. When a feature is done, open a Pull Request: feature/<your-branch> -> develop
```

Before opening a PR, make sure that:
- `dotnet build` succeeds with no new warnings.
- Migrations apply cleanly on a fresh database.
- No secrets, `bin/`, `obj/` or `.vs/` files are included (`git status` / `git diff --staged`).

## 10. Multi-provider AI Architecture

AI features depend on one abstraction, so the provider can be switched through configuration without code changes.

```
Controllers / Services (AI Chat, Content Generation, Analytics)
                     │
                     ▼
              IAiChatService  ◄── IAiProviderFactory (selects by config / per request)
                     │
   ┌──────┬──────┬───┴────┬─────────┬──────┬─────────┬────────────┬────────┐
 OpenAI Gemini  Claude  DeepSeek    Grok  Mistral  OpenRouter   Ollama
```

**Planned design**
- `IAiProvider`: `Task<AiResponse> CompleteAsync(AiRequest request, CancellationToken ct)` (plus streaming).
- One implementation per provider, each using a typed `HttpClient` registered via `AddHttpClient<T>()`.
- `AiProviderFactory` resolves the provider by name from `AiSettings:DefaultProvider`, with optional fallback order.
- OpenAI-compatible providers (DeepSeek, Grok, Mistral, OpenRouter, Ollama) can share one base client with a different `BaseUrl`.

**Configuration** (`appsettings.json` holds non-secret values only):

```json
"AiSettings": {
  "DefaultProvider": "OpenAI",
  "FallbackProviders": [ "Gemini", "Ollama" ],
  "Providers": {
    "OpenAI":     { "BaseUrl": "https://api.openai.com/v1",            "Model": "<model>" },
    "Gemini":     { "BaseUrl": "https://generativelanguage.googleapis.com", "Model": "<model>" },
    "Claude":     { "BaseUrl": "https://api.anthropic.com",            "Model": "<model>" },
    "DeepSeek":   { "BaseUrl": "https://api.deepseek.com",             "Model": "<model>" },
    "Grok":       { "BaseUrl": "https://api.x.ai/v1",                  "Model": "<model>" },
    "Mistral":    { "BaseUrl": "https://api.mistral.ai/v1",            "Model": "<model>" },
    "OpenRouter": { "BaseUrl": "https://openrouter.ai/api/v1",         "Model": "<model>" },
    "Ollama":     { "BaseUrl": "http://localhost:11434",               "Model": "<model>" }
  }
}
```

API keys are **never** placed in this file. Set them with User Secrets:

```bash
cd AILearningPlatform
dotnet user-secrets set "AiSettings:Providers:OpenAI:ApiKey" "<key>"
dotnet user-secrets set "AiSettings:Providers:Claude:ApiKey" "<key>"
```

In production, use environment variables (`AiSettings__Providers__OpenAI__ApiKey`) or a secret store such as Azure Key Vault.

## 11. Security Guidelines

- **Never commit secrets**: API keys, passwords, connection strings with credentials, certificates (`.pfx`, `.pem`, `.key`), or `.env` files. `.gitignore` blocks the common ones, but always review `git diff --staged` before committing.
- Use **User Secrets** in development and **environment variables / Key Vault** in production.
- If a secret is committed by mistake, **revoke and rotate it immediately**. Deleting it in a later commit does not remove it from history.
- Protect `main` and `develop` on GitHub: require Pull Requests and block force pushes.
- Use `[Authorize]` / role policies on controllers. Validate all input with model validation and keep anti-forgery tokens on forms.
- Never expose provider API keys to the browser. All AI calls go through the server.
- Sanitize and size-limit user prompts sent to AI providers, and do not send personal data unless necessary.
- Keep NuGet packages updated (`dotnet list package --vulnerable`).
