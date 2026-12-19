using AppliedInformaticsTraining.Web.Controllers;
using AppliedInformaticsTraining.Web.Data;
using AppliedInformaticsTraining.Web.Helpers;
using AppliedInformaticsTraining.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppliedInformaticsTraining.Web.Areas.Instructor.Controllers;

/// <summary>
/// Instructor: the classes they teach. They can add learners but never remove them; instead they send a removal
/// request with a reason, which an Admin approves or rejects.
/// </summary>
[Area("Instructor")]
[Authorize(Roles = AppRoles.Instructor)]
public class ClassesController(IClassService classes, ApplicationDbContext db) : ClassManagementControllerBase(classes, db)
{
    protected override bool IsAdmin => false;

    [HttpPost]
    public async Task<IActionResult> RequestRemoval(int id, int enrollmentId, string reason, CancellationToken ct) =>
        BackToDetails(id, await Classes.RequestRemovalAsync(enrollmentId, reason, UserId, ct),
            "Đã gửi đề xuất xoá học viên. Quản trị viên sẽ duyệt.");
}
