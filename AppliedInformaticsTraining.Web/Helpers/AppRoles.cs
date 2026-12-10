namespace AppliedInformaticsTraining.Web.Helpers;

/// <summary>Role names shared by the whole team. Do not hard-code role strings elsewhere.</summary>
public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Instructor = "Instructor";
    public const string Learner = "Learner";

    public static readonly string[] All = [Admin, Instructor, Learner];

    public static bool IsValid(string? role) => role is not null && All.Contains(role);
}

/// <summary>Authorization policy names applied to the Admin / Instructor Areas.</summary>
public static class AppPolicies
{
    public const string AdminArea = "AdminArea";
    public const string InstructorArea = "InstructorArea";
}