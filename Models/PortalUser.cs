using System.ComponentModel.DataAnnotations;

namespace AssignmentTracker.Models;

public class PortalUser
{
    public int Id { get; set; }

    [Required]
    [StringLength(40)]
    public string Provider { get; set; } = string.Empty;

    [Required]
    [StringLength(160)]
    public string ProviderKey { get; set; } = string.Empty;

    [StringLength(200)]
    public string? Email { get; set; }

    [Required]
    [StringLength(160)]
    public string DisplayName { get; set; } = string.Empty;

    [StringLength(500)]
    public string? PhotoUrl { get; set; }

    public LoginRole Role { get; set; } = LoginRole.User;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime LastLoginAtUtc { get; set; } = DateTime.UtcNow;
}