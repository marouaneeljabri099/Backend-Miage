using UniversiteDomain.DataAdaptersFactory;
using UniversiteDomain.Entities;
using UniversiteDomain.UseCases.SecurityUseCases;

namespace UniversiteRestApi.Security;

public static class SecurityDemo
{
    public static async Task SeedAsync(IRepositoryFactory factory, string? password)
    {
        var createRole = new CreateUniversiteRoleUseCase(factory);
        foreach (var role in new[] { Roles.Scolarite, Roles.Responsable, Roles.Etudiant })
            await createRole.ExecuteAsync(role);
        if (string.IsNullOrWhiteSpace(password)) return;

        var students = await factory.EtudiantRepository().FindByConditionAsync(e =>
            e.Email == "antoine.dupont@example.test");
        var first = students.SingleOrDefault(e => e.Email == "antoine.dupont@example.test");
        await EnsureUser("scolarite@example.test", Roles.Scolarite);
        await EnsureUser("responsable@example.test", Roles.Responsable);
        if (first is not null) await EnsureUser(first.Email, Roles.Etudiant, first.Id);

        async Task EnsureUser(string email, string role, long? studentId = null)
        {
            var existing = await new FindUniversiteUserByEmailUseCase(factory).ExecuteAsync(email);
            if (existing is null)
                await new CreateUniversiteUserUseCase(factory).ExecuteAsync(email, password, role, studentId);
            else if (existing.EtudiantId != studentId || !await new IsInRoleUseCase(factory).ExecuteAsync(existing, role))
                throw new InvalidOperationException("Un compte de démonstration existe avec une affectation différente.");
        }
    }
}
