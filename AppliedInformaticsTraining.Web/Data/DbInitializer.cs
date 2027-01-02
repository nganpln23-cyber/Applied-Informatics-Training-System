using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Data;

/// <summary>
/// Applies migrations, seeds the three roles, the first Administrator and (Development only) demo data.
/// The Administrator password is read from configuration (User Secrets / environment variable), never hard-coded:
///   Seed:Admin:UserName, Seed:Admin:Email, Seed:Admin:FullName, Seed:Admin:Password
/// </summary>
public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");
        var db = sp.GetRequiredService<ApplicationDbContext>();
        var config = sp.GetRequiredService<IConfiguration>();

        try
        {
            await db.Database.MigrateAsync();
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("pending changes", StringComparison.OrdinalIgnoreCase))
        {
            logger.LogError(ex,
                "The EF Core model changed but no migration exists. Run: dotnet ef migrations add <Name> --project AppliedInformaticsTraining.Web");
            throw;
        }

        await SeedRolesAsync(sp.GetRequiredService<RoleManager<IdentityRole>>());

        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
        await SeedAdminAsync(userManager, config, logger);

        if (config.GetValue<bool>("Seed:DemoData"))
        {
            await SeedDemoDataAsync(db, userManager, config, logger);
            await ExamDemoSeeder.SeedAsync(db, userManager, logger); // Member 3: demo questions + mock exam
            await ClassDemoSeeder.SeedAsync(db, userManager, config, logger); // demo classes, learners, timetable
            await PracticalBankSeeder.SeedAsync(db, userManager, config, logger); // 150 practical exercises + demo practice sets
            await PracticalBankSeeder.SeedExcelAutoChecksAsync(db, logger);       // online spreadsheet + formula checks for E01 / E04
            await PracticalBankSeeder.SeedStartersAsync(db, FileUploadHelper.PrivateRoot(sp.GetRequiredService<IWebHostEnvironment>()), logger); // starter files, time limits
            await LessonSeeder.SeedAsync(db, userManager, logger);                 // demo theory lessons with illustrations
            await StudyGameSeeder.SeedAsync(db, userManager, logger);              // demo review games (GĐ12)
            await StudyGameSeeder.SeedQuizQuestionsAsync(db, userManager, logger); // enough questions for the quick quiz
            await MosContentSeeder.SeedAsync(db, userManager, logger);             // MOS topics, lessons, questions, mock exams (new and existing databases)
        }
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }

    private static async Task SeedAdminAsync(UserManager<ApplicationUser> userManager, IConfiguration config, ILogger logger)
    {
        var password = config["Seed:Admin:Password"];
        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Seed:Admin:Password is not configured - no Administrator account was seeded.");
            return;
        }

        var userName = config["Seed:Admin:UserName"] ?? "admin";
        if (await userManager.FindByNameAsync(userName) is not null)
        {
            return;
        }

        var admin = new ApplicationUser
        {
            UserName = userName,
            Email = config["Seed:Admin:Email"] ?? "admin@ait.local",
            FullName = config["Seed:Admin:FullName"] ?? "System Administrator",
            EmailConfirmed = true,
            IsActive = true
        };

        await CreateUserAsync(userManager, admin, password, AppRoles.Admin, logger);
    }

    private static async Task SeedDemoDataAsync(ApplicationDbContext db, UserManager<ApplicationUser> userManager,
        IConfiguration config, ILogger logger)
    {
        var password = config["Seed:DemoPassword"];
        if (!string.IsNullOrWhiteSpace(password))
        {
            await EnsureDemoUserAsync(userManager, "instructor1", "instructor1@ait.local", "Demo Instructor",
                password, AppRoles.Instructor, logger);
            await EnsureDemoUserAsync(userManager, "learner1", "learner1@ait.local", "Demo Learner",
                password, AppRoles.Learner, logger);
        }
        else
        {
            logger.LogWarning("Seed:DemoPassword is not configured - demo users were not created. Set it with: dotnet user-secrets set Seed:DemoPassword <password>");
        }

        if (await db.Modules.AnyAsync())
        {
            return;
        }

        db.Modules.AddRange(
            new Module
            {
                Name = "Word Processing",
                Description = "Document formatting, styles, tables, mail merge and references.",
                Topics =
                [
                    new Topic { Name = "Text formatting", DisplayOrder = 1 },
                    new Topic { Name = "Styles and templates", DisplayOrder = 2 },
                    new Topic { Name = "Tables and layout", DisplayOrder = 3 }
                ]
            },
            new Module
            {
                Name = "Spreadsheets",
                Description = "Formulas, functions, charts and data analysis.",
                Topics =
                [
                    new Topic { Name = "Basic formulas", DisplayOrder = 1 },
                    new Topic { Name = "Lookup functions", DisplayOrder = 2 },
                    new Topic { Name = "Charts and pivot tables", DisplayOrder = 3 }
                ]
            },
            new Module
            {
                Name = "Presentations",
                Description = "Slide design, transitions and presenting.",
                Topics =
                [
                    new Topic { Name = "Slide masters", DisplayOrder = 1 },
                    new Topic { Name = "Animations and transitions", DisplayOrder = 2 }
                ]
            });

        await db.SaveChangesAsync();
    }

    internal static async Task EnsureDemoUserAsync(UserManager<ApplicationUser> userManager, string userName, string email,
        string fullName, string password, string role, ILogger logger)
    {
        if (await userManager.FindByNameAsync(userName) is not null)
        {
            return;
        }

        var user = new ApplicationUser
        {
            UserName = userName,
            Email = email,
            FullName = fullName,
            EmailConfirmed = true,
            IsActive = true
        };

        await CreateUserAsync(userManager, user, password, role, logger);
    }

    private static async Task CreateUserAsync(UserManager<ApplicationUser> userManager, ApplicationUser user,
        string password, string role, ILogger logger)
    {
        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            logger.LogError("Could not seed user {UserName}: {Errors}", user.UserName,
                string.Join("; ", result.Errors.Select(e => e.Description)));
            return;
        }

        await userManager.AddToRoleAsync(user, role);
    }
}