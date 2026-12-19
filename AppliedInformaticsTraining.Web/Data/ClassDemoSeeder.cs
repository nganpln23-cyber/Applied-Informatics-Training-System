using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Models;
using AppliedInformaticsTraining.Web.Services.Implementations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Data;

/// <summary>
/// Development demo data for classes (Seed:DemoData = true): a second instructor, a few more learners, one running
/// class (THVP-K02, from 14/12/2026) and one finished class (THVP-K01, 10/10 - 14/12/2026) that is locked automatically.
/// </summary>
public static class ClassDemoSeeder
{
    public static async Task SeedAsync(ApplicationDbContext db, UserManager<ApplicationUser> userManager, IConfiguration config,
        ILogger logger)
    {
        var password = config["Seed:DemoPassword"];
        if (string.IsNullOrWhiteSpace(password)) return;

        await DbInitializer.EnsureDemoUserAsync(userManager, "instructor2", "instructor2@ait.local", "Trần Thị Giảng Viên",
            password, AppRoles.Instructor, logger);
        for (var i = 2; i <= 6; i++)
        {
            await DbInitializer.EnsureDemoUserAsync(userManager, $"learner{i}", $"learner{i}@ait.local", $"Học Viên {i}",
                password, AppRoles.Learner, logger);
        }

        if (await db.Classes.AnyAsync()) return;

        var instructor = await userManager.FindByNameAsync("instructor1");
        var admin = await userManager.FindByNameAsync(config["Seed:Admin:UserName"] ?? "admin");
        var module = await db.Modules.OrderBy(m => m.ModuleId).FirstOrDefaultAsync();
        if (instructor is null || admin is null || module is null) return;

        var running = NewClass("THVP-K02", "Tin học văn phòng - Khoá 02", module.ModuleId, instructor.Id, admin.Id,
            new DateTime(2026, 12, 14), new DateTime(2027, 3, 31), [DayOfWeek.Monday, DayOfWeek.Thursday], "P.A203");
        var finished = NewClass("THVP-K01", "Tin học văn phòng - Khoá 01", module.ModuleId, instructor.Id, admin.Id,
            new DateTime(2026, 10, 10), new DateTime(2026, 12, 14), [DayOfWeek.Monday, DayOfWeek.Thursday], "P.B105");
        db.Classes.AddRange(running, finished);

        var learners = new List<ApplicationUser>();
        foreach (var name in new[] { "learner1", "learner2", "learner3", "learner4", "learner5" })
        {
            if (await userManager.FindByNameAsync(name) is { } u) learners.Add(u);
        }
        foreach (var l in learners)
        {
            running.Enrollments.Add(new ClassEnrollment { LearnerId = l.Id, EnrolledById = admin.Id });
        }
        if (learners.Count > 0)
        {
            finished.Enrollments.Add(new ClassEnrollment { LearnerId = learners[0].Id, EnrolledById = admin.Id });
        }

        await db.SaveChangesAsync();

        // Exams that were already published (demo data) are published to the running class, so learners keep seeing them.
        foreach (var examId in await db.Exams.Where(e => e.IsPublished).Select(e => e.ExamId).ToListAsync())
        {
            db.ExamClasses.Add(new ExamClass { ExamId = examId, ClassId = running.ClassId, AssignedById = admin.Id });
        }
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded demo classes THVP-K01 and THVP-K02");
    }

    private static CourseClass NewClass(string code, string name, int moduleId, string instructorId, string adminId,
        DateTime start, DateTime end, List<DayOfWeek> days, string room)
    {
        var c = new CourseClass
        {
            Code = code,
            Name = name,
            ModuleId = moduleId,
            InstructorId = instructorId,
            StartDate = start,
            EndDate = end,
            SessionCount = 15,
            StudyDays = ClassService.FormatDays(days),
            CreatedById = adminId
        };
        var dates = ClassService.BuildSchedule(start, end, 15, days);
        for (var i = 0; i < dates.Count; i++)
        {
            c.Sessions.Add(new ClassSession
            {
                SessionNumber = i + 1,
                Date = dates[i],
                StartTime = new TimeOnly(7, 30),
                EndTime = new TimeOnly(10, 30),
                Room = room,
                Content = $"Buổi {i + 1}"
            });
        }
        return c;
    }
}
