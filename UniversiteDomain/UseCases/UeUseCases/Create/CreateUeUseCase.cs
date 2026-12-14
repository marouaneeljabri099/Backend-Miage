using UniversiteDomain.DataAdaptersFactory;
using UniversiteDomain.Entities;
using UniversiteDomain.Exceptions;

namespace UniversiteDomain.UseCases.UeUseCases.Create;

public class CreateUeUseCase(IRepositoryFactory factory)
{
    public Task<Ue> ExecuteAsync(string numeroUe, string intitule) =>
        ExecuteAsync(new Ue { NumeroUe = numeroUe, Intitule = intitule });

    public async Task<Ue> ExecuteAsync(Ue ue)
    {
        ArgumentNullException.ThrowIfNull(ue);
        if (string.IsNullOrWhiteSpace(ue.NumeroUe) || (ue.Intitule?.Trim().Length ?? 0) <= 3)
            throw new ValeurMetierInvalideException("L'UE doit avoir un numéro et un intitulé de plus de 3 caractères.");

        var repository = factory.UeRepository();
        if ((await repository.FindByConditionAsync(u => u.NumeroUe == ue.NumeroUe)).Count > 0)
            throw new DoublonException("Ce numéro d'UE existe déjà.");

        var cree = await repository.CreateAsync(ue);
        await repository.SaveChangesAsync();
        return cree;
    }

    public bool IsAuthorized(string? role) => UniversiteDomain.Entities.Roles.EstPersonnel(role);
}
