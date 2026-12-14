using UniversiteDomain.DataAdaptersFactory;
using UniversiteDomain.Entities;

namespace UniversiteDomain.UseCases.EtudiantUseCases.Get;

public sealed class GetEtudiantByIdUseCase(IRepositoryFactory factory)
{
    public Task<Etudiant?> ExecuteAsync(long id) => factory.EtudiantRepository().FindAsync(id);

    public bool IsAuthorized(string? role, long? etudiantConnecteId, long idDemande) => UniversiteDomain.Entities.Roles.EstPersonnel(role) || (role == UniversiteDomain.Entities.Roles.Etudiant && etudiantConnecteId == idDemande);
}
