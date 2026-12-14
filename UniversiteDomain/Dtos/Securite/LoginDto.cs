using System.ComponentModel.DataAnnotations;

namespace UniversiteDomain.Dtos.Securite;

public sealed class LoginDto
{
    [Required, EmailAddress, StringLength(254)]
    public string Email { get; init; } = "";
    [Required, StringLength(256)]
    public string Password { get; init; } = "";
}
