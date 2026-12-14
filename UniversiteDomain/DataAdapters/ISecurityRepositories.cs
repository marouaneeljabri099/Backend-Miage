using UniversiteDomain.Entities;

namespace UniversiteDomain.DataAdapters;

// Identity utilise des identifiants texte, contrairement aux entités du TD (long).
public interface IUniversiteRoleRepository
{
    Task<IUniversiteRole> AddRoleAsync(string role);
}

public interface IUniversiteUserRepository
{
    Task<IUniversiteUser> AddUserAsync(string email, string password, string role, Etudiant? etudiant);
    Task<IUniversiteUser?> FindByEmailAsync(string email);
    Task<bool> IsInRoleAsync(IUniversiteUser user, string role);
}
