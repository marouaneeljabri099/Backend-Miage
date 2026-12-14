namespace UniversiteDomain.Entities;

public static class Roles
{
    public const string Scolarite = "Scolarite";
    public const string Responsable = "Responsable";
    public const string Etudiant = "Etudiant";
    public static bool EstPersonnel(string? role) => role is Scolarite or Responsable;
    public static bool EstConnu(string? role) => EstPersonnel(role) || role == Etudiant;
}
