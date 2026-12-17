using System.ComponentModel.DataAnnotations;

namespace Tagalong.Client.Models;

/// <summary>The fields of the account form.</summary>
public class AccountFormModel
{
    [Required(ErrorMessage = "Name is required.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Username is required.")]
    [RegularExpression("^[^@]*$", ErrorMessage = "Username cannot contain @.")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = string.Empty;
}
