using UniversiteDomain.DataAdaptersFactory;
using UniversiteDomain.Dtos;
using UniversiteDomain.Entities;

namespace UniversiteDomain.UseCases.EtudiantUseCases.Get;

public sealed class GetEtudiantCompletUseCase(IRepositoryFactory factory)
{
    public bool IsAuthorized(string? role, long? etudiantConnecteId, long idDemande) =>
        Roles.EstPersonnel(role) || (role == Roles.Etudiant && etudiantConnecteId == idDemande);

    public async Task<EtudiantCompletDto?> ExecuteAsync(long id)
    {
        var e = await factory.EtudiantRepository().FindEtudiantCompletAsync(id);
        if (e is null) return null;
        return new(e.Id, e.NumEtud, e.Nom, e.Prenom, e.Email,
            e.ParcoursSuivi is {} p ? new(p.Id, p.NomParcours) : null,
            e.Notes.OrderBy(n => n.Ue.NumeroUe).Select(n =>
                new NoteResumeDto(n.Valeur, new(n.Ue.Id, n.Ue.NumeroUe, n.Ue.Intitule))).ToArray());
    }
}
