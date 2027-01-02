using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Middleware;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Implementations;
using AppliedInformaticsTraining.Web.Services.Implementations.AiProviders;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---------- Database ----------
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// ---------- Identity (accounts, password hashing, roles) ----------
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    // Password rules from the blueprint: >= 8 chars, upper + lower + digit + symbol.
    options.Password.RequiredLength = ValidationRules.PasswordMin;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireDigit = true;
    options.Password.RequireNonAlphanumeric = true;

    // Account lockout after repeated failed logins.
    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);

    // Unique e-mail; user name = letters, digits, dot, underscore only.
    options.User.RequireUniqueEmail = true;
    options.User.AllowedUserNameCharacters = ValidationRules.AllowedUserNameCharacters;

    // No SMTP server in the course project, so e-mail confirmation is not required to sign in.
    options.SignIn.RequireConfirmedAccount = false;
})
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddClaimsPrincipalFactory<AppUserClaimsPrincipalFactory>()
    .AddErrorDescriber<VietnameseIdentityErrorDescriber>()   // Vietnamese password / user name errors
    .AddDefaultTokenProviders();

var cookieSecurePolicy = builder.Environment.IsDevelopment()
    ? CookieSecurePolicy.SameAsRequest   // the "http" launch profile must still work locally
    : CookieSecurePolicy.Always;

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.Name = "AIT.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = cookieSecurePolicy;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});

// Re-validate the security stamp on every request so that deactivating a user or changing a role
// takes effect immediately instead of when the cookie expires.
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.Zero);

builder.Services.AddAntiforgery(options => options.Cookie.SecurePolicy = cookieSecurePolicy);

// ---------- Authorization ----------
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(AppPolicies.AdminArea, policy => policy.RequireRole(AppRoles.Admin))
    .AddPolicy(AppPolicies.InstructorArea, policy => policy.RequireRole(AppRoles.Instructor));

// ---------- MVC ----------
builder.Services.AddControllersWithViews(options =>
{
    // CSRF protection for every POST/PUT/DELETE action.
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    // Accept "2.5" (number inputs) as well as "2,5" whatever the server culture is.
    options.ModelBinderProviders.Insert(0, new FlexibleDecimalModelBinderProvider());
    // Every controller in the Admin / Instructor Areas is protected automatically.
    options.Conventions.Add(new AreaAuthorizationConvention());
    // The UI is in Vietnamese: default validation and model binding messages too.
    options.ModelMetadataDetailsProviders.Add(new VietnameseValidationMetadataProvider());
    options.ModelMetadataDetailsProviders.Add(new VietnameseDisplayNameProvider());
    VietnameseModelBindingMessages.Apply(options.ModelBindingMessageProvider);
});

// Write Vietnamese letters as-is in the HTML instead of &#x...; entities.
builder.Services.Configure<Microsoft.Extensions.WebEncoders.WebEncoderOptions>(options =>
    options.TextEncoderSettings = new System.Text.Encodings.Web.TextEncoderSettings(System.Text.Unicode.UnicodeRanges.All));

// ---------- Application services ----------
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<IUserManagementService, UserManagementService>();
builder.Services.AddScoped<IModuleService, ModuleService>();
builder.Services.AddScoped<ITopicService, TopicService>();
builder.Services.AddSingleton<IAppEmailSender, LoggingEmailSender>();

// ---------- Classes: enrollments, timetable, lock / removal ----------
builder.Services.AddScoped<IClassService, ClassService>();
builder.Services.AddScoped<IClassAccessService, ClassAccessService>();
builder.Services.AddScoped<ITimetableService, TimetableService>();
builder.Services.AddScoped<IPracticeSetService, PracticeSetService>();
builder.Services.AddScoped<IPracticalAccessService, PracticalAccessService>();
builder.Services.AddScoped<IInstructorDashboardService, InstructorDashboardService>();
builder.Services.AddScoped<ILessonService, LessonService>();
builder.Services.AddScoped<IStudyGameService, StudyGameService>();
builder.Services.AddScoped<IQuickQuizService, QuickQuizService>();

// ---------- Question Bank ----------
builder.Services.AddScoped<IQuestionSelectionService, QuestionSelectionService>();
builder.Services.AddScoped<IQuestionBankService, QuestionBankService>();
builder.Services.AddScoped<IQuestionImageService, QuestionImageService>();
builder.Services.AddScoped<IQuestionExchangeService, QuestionExchangeService>();

// ---------- Progress, analytics, adaptive practice and AI assistant (Member 5) ----------
builder.Services.Configure<ProgressOptions>(builder.Configuration.GetSection(ProgressOptions.SectionName));
builder.Services.Configure<AIOptions>(builder.Configuration.GetSection(AIOptions.SectionName));
builder.Services.AddScoped<IAdaptivePracticeService, AdaptivePracticeService>();
builder.Services.AddScoped<IProgressService, ProgressService>();
builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();
builder.Services.AddScoped<IAchievementService, AchievementService>();
builder.Services.AddScoped<IStudyPlanService, StudyPlanService>();
// AI provider chosen by "AI:Provider" (Anthropic | Gemini); see docs/AI_API_REPORT.md.
builder.Services.AddHttpClient(GeminiTextProvider.HttpClientName);
builder.Services.AddSingleton<AnthropicTextProvider>();
builder.Services.AddSingleton<GeminiTextProvider>();
builder.Services.AddSingleton<IAiTextProvider>(sp =>
    string.Equals(builder.Configuration["AI:Provider"], AIProviders.Gemini, StringComparison.OrdinalIgnoreCase)
        ? sp.GetRequiredService<GeminiTextProvider>()
        : sp.GetRequiredService<AnthropicTextProvider>());
builder.Services.AddScoped<IAssistantService, AIService>();

// ---------- Practice mode, examinations and automatic grading (Member 3) ----------
builder.Services.Configure<ExamOptions>(builder.Configuration.GetSection(ExamOptions.SectionName));
builder.Services.AddScoped<IGradingService, GradingService>();
builder.Services.AddScoped<IExamGenerationService, ExamGenerationService>();
builder.Services.AddScoped<IExamManagementService, ExamManagementService>();
// One clock for every time-based rule (exam deadline, submission deadline, class lock), so tests can move time (TC-EXM-004/005, TC-PB-015, TC-LOCK-002).
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IExaminationService, ExaminationService>();
builder.Services.AddScoped<IOfficeExamService, OfficeExamService>();
builder.Services.AddScoped<IPracticeService, PracticeService>();
builder.Services.AddHostedService<ExamExpiryBackgroundService>();

var app = builder.Build();

// ---------- HTTP pipeline ----------
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();
// Empty 4xx answers (page not found, not allowed to see it, expired form) get a page with the user's menu.
app.UseStatusCodePagesWithReExecute("/Home/StatusPage", "?code={0}");
app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// Area routes (Admin, Instructor) must be registered before the default route.
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Migrate the database, seed roles + first Administrator (+ demo data in Development).
await DbInitializer.InitializeAsync(app.Services);

// Starter files are no longer public static files: move any left in wwwroot from older versions.
AppliedInformaticsTraining.Web.Helpers.FileUploadHelper.MoveLegacyStartersToPrivate(app.Environment);

app.Run();