using UniversiteDomain.DataAdaptersFactory;
using UniversiteDomain.Entities;
using UniversiteDomain.Exceptions;

namespace UniversiteDomain.UseCases.ParcoursUseCases.Create;

public class CreateParcoursUseCase(IRepositoryFactory factory)
{
    public Task<Parcours> ExecuteAsync(string nomParcours, int anneeFormation) =>
        ExecuteAsync(new Parcours { NomParcours = nomParcours, AnneeFormation = anneeFormation });

    public async Task<Parcours> ExecuteAsync(Parcours parcours)
    {
        ArgumentNullException.ThrowIfNull(parcours);
        if (string.IsNullOrWhiteSpace(parcours.NomParcours) || parcours.AnneeFormation <= 0)
            throw new ValeurMetierInvalideException("Le nom et l'année du parcours sont obligatoires.");

        var repository = factory.ParcoursRepository();
        var existants = await repository.FindByConditionAsync(
            p => p.NomParcours == parcours.NomParcours && p.AnneeFormation == parcours.AnneeFormation);
        if (existants.Count > 0) throw new DoublonException("Ce parcours existe déjà pour cette année.");

        var cree = await repository.CreateAsync(parcours);
        await repository.SaveChangesAsync();
        return cree;
    }

    public bool IsAuthorized(string? role) => UniversiteDomain.Entities.Roles.EstPersonnel(role);
}
