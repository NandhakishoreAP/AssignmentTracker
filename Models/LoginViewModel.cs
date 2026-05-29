using System.ComponentModel.DataAnnotations;

namespace AssignmentTracker.Models;

public class LoginViewModel
{
    public LoginRole SelectedRole { get; set; } = LoginRole.User;

    [Required]
    public string Username { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }

    public string? ErrorMessage { get; set; }
}