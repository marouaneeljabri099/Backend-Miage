using UniversiteDomain.DataAdaptersFactory;
using UniversiteDomain.Entities;

namespace UniversiteDomain.UseCases.EtudiantUseCases.Get;

public sealed class GetEtudiantByIdUseCase(IRepositoryFactory factory)
{
    public Task<Etudiant?> ExecuteAsync(long id) => factory.EtudiantRepository().FindAsync(id);
}
