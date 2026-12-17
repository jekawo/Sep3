using System.ComponentModel.DataAnnotations;

namespace Tagalong.Client.Models;

/// <summary>The fields of the change password form.</summary>
public class ChangePasswordFormModel
{
    [Required(ErrorMessage = "Enter your current password.")]
    public string CurrentPassword { get; set; } = string.Empty;

    // The same rule as the WebApi and the sign-up form.
    [Required(ErrorMessage = "Enter a new password.")]
    [MinLength(6, ErrorMessage = "Password must be at least 6 characters.")]
    [RegularExpression(
        @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^\w\s]).+$",
        ErrorMessage = "Password must contain uppercase, lowercase, a number and a symbol.")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please repeat your new password.")]
    [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match.")]
    public string RepeatPassword { get; set; } = string.Empty;
}
