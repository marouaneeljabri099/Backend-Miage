using Microsoft.AspNetCore.Identity;
using UniversiteDomain.DataAdapters;
using UniversiteDomain.Entities;
using UniversiteEFDataProvider.Entities;

namespace UniversiteEFDataProvider.Repositories;

public sealed class UniversiteRoleRepository(RoleManager<UniversiteRole> manager) : IUniversiteRoleRepository
{
    public async Task<IUniversiteRole> AddRoleAsync(string role)
    {
        var existing = await manager.FindByNameAsync(role);
        if (existing is not null) return existing;
        var entity = new UniversiteRole(role);
        if (!(await manager.CreateAsync(entity)).Succeeded)
            throw new InvalidOperationException("Impossible de créer le rôle demandé.");
        return entity;
    }
}

public sealed class UniversiteUserRepository(UserManager<UniversiteUser> manager) : IUniversiteUserRepository
{
    public async Task<IUniversiteUser> AddUserAsync(string email, string password, string role, Etudiant? etudiant)
    {
        var entity = new UniversiteUser { UserName = email, Email = email, EtudiantId = etudiant?.Id };
        if (!(await manager.CreateAsync(entity, password)).Succeeded)
            throw new InvalidOperationException("Impossible de créer le compte. Vérifiez le courriel et la politique de mot de passe.");
        if (!(await manager.AddToRoleAsync(entity, role)).Succeeded)
        {
            await manager.DeleteAsync(entity);
            throw new InvalidOperationException("Impossible d'affecter le rôle au compte.");
        }
        return entity;
    }

    public async Task<IUniversiteUser?> FindByEmailAsync(string email) => await manager.FindByEmailAsync(email);
    public Task<bool> IsInRoleAsync(IUniversiteUser user, string role) => manager.IsInRoleAsync((UniversiteUser)user, role);
}
