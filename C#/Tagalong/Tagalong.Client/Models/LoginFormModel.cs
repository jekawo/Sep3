using System.ComponentModel.DataAnnotations;

namespace Tagalong.Client.Models;

/// <summary>
/// Represents the login form input and its client-side validation rules.
/// </summary>

public class LoginFormModel
{
    [Required(ErrorMessage = "Username is required.")]  
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    public string Password { get; set; } = string.Empty;
}