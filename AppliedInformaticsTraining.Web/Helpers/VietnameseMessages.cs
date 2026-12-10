using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace AppliedInformaticsTraining.Web.Helpers;

/// <summary>Vietnamese texts for ASP.NET Core Identity errors (password rules, duplicate user name, ...).</summary>
public class VietnameseIdentityErrorDescriber : IdentityErrorDescriber
{
    private static IdentityError E(string code, string text) => new() { Code = code, Description = text };

    public override IdentityError DefaultError() => E(nameof(DefaultError), "Đã xảy ra lỗi không xác định.");
    public override IdentityError ConcurrencyFailure() => E(nameof(ConcurrencyFailure), "Dữ liệu đã bị thay đổi bởi người khác. Vui lòng thử lại.");
    public override IdentityError PasswordMismatch() => E(nameof(PasswordMismatch), "Mật khẩu không đúng.");
    public override IdentityError InvalidToken() => E(nameof(InvalidToken), "Mã xác thực không hợp lệ hoặc đã hết hạn.");
    public override IdentityError LoginAlreadyAssociated() => E(nameof(LoginAlreadyAssociated), "Tài khoản đăng nhập này đã được liên kết.");
    public override IdentityError InvalidUserName(string? userName) => E(nameof(InvalidUserName), $"Tên đăng nhập '{userName}' không hợp lệ: chỉ dùng chữ cái, chữ số, dấu chấm và dấu gạch dưới.");
    public override IdentityError InvalidEmail(string? email) => E(nameof(InvalidEmail), $"E-mail '{email}' không hợp lệ.");
    public override IdentityError DuplicateUserName(string userName) => E(nameof(DuplicateUserName), $"Tên đăng nhập '{userName}' đã được sử dụng.");
    public override IdentityError DuplicateEmail(string email) => E(nameof(DuplicateEmail), $"E-mail '{email}' đã được sử dụng.");
    public override IdentityError InvalidRoleName(string? role) => E(nameof(InvalidRoleName), $"Vai trò '{role}' không hợp lệ.");
    public override IdentityError DuplicateRoleName(string role) => E(nameof(DuplicateRoleName), $"Vai trò '{role}' đã tồn tại.");
    public override IdentityError UserAlreadyHasPassword() => E(nameof(UserAlreadyHasPassword), "Người dùng đã có mật khẩu.");
    public override IdentityError UserLockoutNotEnabled() => E(nameof(UserLockoutNotEnabled), "Chưa bật chức năng khoá tài khoản cho người dùng này.");
    public override IdentityError UserAlreadyInRole(string role) => E(nameof(UserAlreadyInRole), $"Người dùng đã có vai trò '{role}'.");
    public override IdentityError UserNotInRole(string role) => E(nameof(UserNotInRole), $"Người dùng không có vai trò '{role}'.");
    public override IdentityError PasswordTooShort(int length) => E(nameof(PasswordTooShort), $"Mật khẩu phải có ít nhất {length} ký tự.");
    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) => E(nameof(PasswordRequiresUniqueChars), $"Mật khẩu phải có ít nhất {uniqueChars} ký tự khác nhau.");
    public override IdentityError PasswordRequiresNonAlphanumeric() => E(nameof(PasswordRequiresNonAlphanumeric), "Mật khẩu phải có ít nhất một ký tự đặc biệt.");
    public override IdentityError PasswordRequiresDigit() => E(nameof(PasswordRequiresDigit), "Mật khẩu phải có ít nhất một chữ số (0-9).");
    public override IdentityError PasswordRequiresLower() => E(nameof(PasswordRequiresLower), "Mật khẩu phải có ít nhất một chữ thường (a-z).");
    public override IdentityError PasswordRequiresUpper() => E(nameof(PasswordRequiresUpper), "Mật khẩu phải có ít nhất một chữ hoa (A-Z).");
    public override IdentityError RecoveryCodeRedemptionFailed() => E(nameof(RecoveryCodeRedemptionFailed), "Mã khôi phục không đúng.");
}

/// <summary>
/// Gives every validation attribute that has no ErrorMessage of its own a Vietnamese message
/// ({0} = the field's display name). Attributes with an explicit ErrorMessage are left unchanged.
/// </summary>
public class VietnameseValidationMetadataProvider : IValidationMetadataProvider
{
    // EmailAddress, Phone and Url report their built-in English text through ErrorMessage,
    // so compare with a fresh instance to tell it apart from a message written by us.
    private static bool IsFrameworkDefault(ValidationAttribute attribute)
    {
        if (string.IsNullOrEmpty(attribute.ErrorMessage)) return true;
        return attribute is EmailAddressAttribute or PhoneAttribute or UrlAttribute
               && Activator.CreateInstance(attribute.GetType()) is ValidationAttribute fresh
               && fresh.ErrorMessage == attribute.ErrorMessage;
    }

    public void CreateValidationMetadata(ValidationMetadataProviderContext context)
    {
        foreach (var attribute in context.ValidationMetadata.ValidatorMetadata.OfType<ValidationAttribute>())
        {
            if (attribute.ErrorMessageResourceType is not null || !IsFrameworkDefault(attribute))
            {
                continue;
            }
            var message = attribute switch
            {
                RequiredAttribute => "Vui lòng nhập {0}.",
                StringLengthAttribute s when s.MinimumLength > 0 => "{0} phải có từ {2} đến {1} ký tự.",
                StringLengthAttribute => "{0} không được vượt quá {1} ký tự.",
                MaxLengthAttribute => "{0} không được vượt quá {1} ký tự.",
                MinLengthAttribute => "{0} phải có ít nhất {1} ký tự.",
                RangeAttribute => "{0} phải nằm trong khoảng từ {1} đến {2}.",
                EmailAddressAttribute => "{0} không đúng định dạng e-mail.",
                PhoneAttribute => "{0} không phải số điện thoại hợp lệ.",
                UrlAttribute => "{0} không phải đường dẫn hợp lệ.",
                CompareAttribute => "{0} và {1} không khớp.",
                RegularExpressionAttribute => "{0} không đúng định dạng.",
                _ => null
            };
            if (message is not null)
            {
                attribute.ErrorMessage = message;
            }
        }
    }
}

/// <summary>Vietnamese texts for model binding errors (empty or wrongly typed values).</summary>
public static class VietnameseModelBindingMessages
{
    public static void Apply(DefaultModelBindingMessageProvider p)
    {
        p.SetValueMustNotBeNullAccessor(_ => "Vui lòng nhập giá trị.");
        p.SetMissingBindRequiredValueAccessor(name => $"Thiếu giá trị cho '{name}'.");
        p.SetMissingKeyOrValueAccessor(() => "Vui lòng nhập giá trị.");
        p.SetMissingRequestBodyRequiredValueAccessor(() => "Thiếu dữ liệu gửi lên.");
        p.SetAttemptedValueIsInvalidAccessor((value, name) => $"Giá trị '{value}' không hợp lệ cho {name}.");
        p.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"Giá trị '{value}' không hợp lệ.");
        p.SetUnknownValueIsInvalidAccessor(name => $"Giá trị của {name} không hợp lệ.");
        p.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Giá trị không hợp lệ.");
        p.SetValueIsInvalidAccessor(value => $"Giá trị '{value}' không hợp lệ.");
        p.SetValueMustBeANumberAccessor(name => $"{name} phải là một số.");
        p.SetNonPropertyValueMustBeANumberAccessor(() => "Giá trị phải là một số.");
    }
}

/// <summary>
/// Vietnamese label for view-model properties that have no [Display(Name)] of their own,
/// so &lt;label asp-for&gt; and validation messages do not show English property names.
/// </summary>
public class VietnameseDisplayNameProvider : IDisplayMetadataProvider
{
    private static readonly Dictionary<string, string> Names = new()
    {
        ["ConfirmPassword"] = "Xác nhận mật khẩu",
        ["Content"] = "Nội dung",
        ["Count"] = "Số câu",
        ["CurrentPassword"] = "Mật khẩu hiện tại",
        ["Description"] = "Mô tả",
        ["Difficulty"] = "Độ khó",
        ["DisplayOrder"] = "Thứ tự hiển thị",
        ["DurationMinutes"] = "Thời gian (phút)",
        ["Email"] = "E-mail",
        ["Explanation"] = "Giải thích",
        ["FullName"] = "Họ tên",
        ["ImageFile"] = "Ảnh minh hoạ",
        ["InstructorFeedback"] = "Nhận xét của giảng viên",
        ["IsActive"] = "Đang hoạt động",
        ["IsPublished"] = "Xuất bản",
        ["MaxAttempts"] = "Số lượt làm tối đa",
        ["MaxScore"] = "Điểm tối đa",
        ["ModuleId"] = "Học phần",
        ["Name"] = "Tên",
        ["NewPassword"] = "Mật khẩu mới",
        ["Notes"] = "Ghi chú",
        ["PassScore"] = "Điểm đạt (%)",
        ["Password"] = "Mật khẩu",
        ["PhoneNumber"] = "Số điện thoại",
        ["QuestionType"] = "Loại câu hỏi",
        ["RememberMe"] = "Ghi nhớ đăng nhập",
        ["RemoveImage"] = "Xoá ảnh",
        ["Role"] = "Vai trò",
        ["SampleResultFile"] = "Tệp kết quả mẫu",
        ["ShowAnswersAfterSubmit"] = "Hiện đáp án sau khi nộp",
        ["ShuffleOptions"] = "Trộn đáp án",
        ["ShuffleQuestions"] = "Trộn câu hỏi",
        ["StarterFile"] = "Tệp đề bài",
        ["Title"] = "Tiêu đề",
        ["TopicId"] = "Chủ đề",
        ["UserName"] = "Tên đăng nhập",
        ["UserNameOrEmail"] = "Tên đăng nhập hoặc e-mail",
    };

    public void CreateDisplayMetadata(DisplayMetadataProviderContext context)
    {
        if (context.Key.MetadataKind != ModelMetadataKind.Property || context.Key.Name is null)
        {
            return;
        }
        var hasOwnName = context.Attributes.OfType<DisplayAttribute>().Any(a => a.Name is not null)
                         || context.Attributes.OfType<System.ComponentModel.DisplayNameAttribute>().Any();
        if (!hasOwnName && Names.TryGetValue(context.Key.Name, out var vi))
        {
            context.DisplayMetadata.DisplayName = () => vi;
        }
    }
}
