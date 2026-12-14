using UniversiteDomain.DataAdaptersFactory;
using UniversiteDomain.Entities;
using UniversiteDomain.Exceptions;

namespace UniversiteDomain.UseCases.ParcoursUseCases.UeDansParcours;

public class AddUeDansParcoursUseCase(IRepositoryFactory factory)
{
    public Task<Parcours> ExecuteAsync(Parcours parcours, Ue ue) => ExecuteAsync(parcours.Id, ue.Id);
    public Task<Parcours> ExecuteAsync(Parcours parcours, List<Ue> ues) =>
        ExecuteAsync(parcours.Id, ues.Select(ue => ue.Id).ToArray());
    public Task<Parcours> ExecuteAsync(long idParcours, long idUe) => ExecuteAsync(idParcours, new[] { idUe });

    public async Task<Parcours> ExecuteAsync(long idParcours, long[] idsUes)
    {
        ArgumentNullException.ThrowIfNull(idsUes);
        var parcoursRepo = factory.ParcoursRepository();
        var ueRepo = factory.UeRepository();
        var parcours = await parcoursRepo.FindAsync(idParcours)
            ?? throw new EntiteIntrouvableException("Parcours introuvable.");
        if (idsUes.Length == 0) return parcours;

        var ids = parcours.UesEnseignees.Select(ue => ue.Id).ToHashSet();
        List<Ue> nouvelles = [];
        foreach (var id in idsUes)
        {
            var ue = await ueRepo.FindAsync(id) ?? throw new EntiteIntrouvableException($"UE {id} introuvable.");
            if (!ids.Add(ue.Id)) throw new DoublonException($"L'UE {id} figure déjà dans le parcours ou dans le lot.");
            nouvelles.Add(ue);
        }

        var modifie = nouvelles.Count == 1
            ? await parcoursRepo.AddUeAsync(parcours, nouvelles[0])
            : await parcoursRepo.AddUeAsync(parcours, nouvelles);
        await parcoursRepo.SaveChangesAsync();
        return modifie;
    }

    public bool IsAuthorized(string? role) => UniversiteDomain.Entities.Roles.EstPersonnel(role);
}
