using AppliedInformaticsTraining.Web.Controllers;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Areas.Instructor.Controllers;

/// <summary>
/// Instructor: exams they created or were assigned to prepare (draft → submit for review), and exams an Admin
/// delegated them to review. Once an exam is approved, its author can publish it to the classes they teach
/// (only their own classes; unpublishing stays an Admin step) (Member 3).
/// </summary>
[Area("Instructor")]
[Authorize(Roles = AppRoles.Instructor)]
public class ExamsController(IExamManagementService service, IWebHostEnvironment env) : ExamManagementControllerBase(service, env)
{
    protected override bool IsAdmin => false;

    [HttpPost]
    public async Task<IActionResult> Publish(int id, List<int> classIds, CancellationToken ct) =>
        Back(id, await Service.PublishAsync(id, classIds, UserId, isAdmin: false, ct), "Đã phát hành đề thi cho các lớp đã chọn.");
}
