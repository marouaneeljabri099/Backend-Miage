using System.ComponentModel.DataAnnotations;

namespace UniversiteRestApi.Dtos;

public sealed class CreateEtudiantRequest
{
    [Required, StringLength(40)]
    public string NumEtud { get; init; } = string.Empty;

    [Required]
    public string Nom { get; init; } = string.Empty;

    [Required]
    public string Prenom { get; init; } = string.Empty;

    [Required, StringLength(254)]
    public string Email { get; init; } = string.Empty;
}
