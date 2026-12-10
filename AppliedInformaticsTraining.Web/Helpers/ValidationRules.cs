namespace AppliedInformaticsTraining.Web.Helpers;

/// <summary>Validation constants from the project blueprint, shared by ViewModels and Identity configuration.</summary>
public static class ValidationRules
{
    public const string UserNamePattern = @"^[A-Za-z0-9._]+$";
    public const string UserNameMessage = "Tên đăng nhập chỉ gồm chữ cái, chữ số, dấu chấm và dấu gạch dưới (không có dấu cách).";
    public const int UserNameMin = 5;
    public const int UserNameMax = 30;
    public const int EmailMax = 254;
    public const int PasswordMin = 8;
    public const int PasswordMax = 100;

    /// <summary>Characters Identity accepts in a user name (same rule as <see cref="UserNamePattern"/>).</summary>
    public const string AllowedUserNameCharacters =
        "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789._";
}