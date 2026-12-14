using UniversiteDomain.DataAdaptersFactory;
using UniversiteDomain.Entities;

namespace UniversiteDomain.UseCases.SecurityUseCases;

public sealed class CreateUniversiteRoleUseCase(IRepositoryFactory factory)
{
    public Task<IUniversiteRole> ExecuteAsync(string role) => Roles.EstConnu(role)
        ? factory.UniversiteRoleRepository().AddRoleAsync(role)
        : throw new ArgumentOutOfRangeException(nameof(role));
    public bool IsAuthorized(string? role) => Roles.EstPersonnel(role);
}

public sealed class CreateUniversiteUserUseCase(IRepositoryFactory factory)
{
    public async Task<IUniversiteUser> ExecuteAsync(string email, string password, string role, long? etudiantId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        if (!Roles.EstConnu(role) || (role == Roles.Etudiant) != etudiantId.HasValue)
            throw new ArgumentException("Un compte étudiant doit être lié à un seul étudiant.", nameof(role));
        var etudiant = etudiantId is long id
            ? await factory.EtudiantRepository().FindAsync(id)
                ?? throw new InvalidOperationException("Étudiant introuvable.")
            : null;
        return await factory.UniversiteUserRepository().AddUserAsync(email, password, role, etudiant);
    }
    public bool IsAuthorized(string? role) => Roles.EstPersonnel(role);
}

public sealed class FindUniversiteUserByEmailUseCase(IRepositoryFactory factory)
{
    public Task<IUniversiteUser?> ExecuteAsync(string email) => factory.UniversiteUserRepository().FindByEmailAsync(email);
    public bool IsAuthorized(string? role) => Roles.EstConnu(role);
}

public sealed class IsInRoleUseCase(IRepositoryFactory factory)
{
    public Task<bool> ExecuteAsync(IUniversiteUser user, string role) => factory.UniversiteUserRepository().IsInRoleAsync(user, role);
    public bool IsAuthorized(string? role) => Roles.EstConnu(role);
}
