using UniversiteDomain.DataAdaptersFactory;
using UniversiteDomain.Entities;
using UniversiteDomain.Exceptions;

namespace UniversiteDomain.UseCases.ParcoursUseCases.EtudiantDansParcours;

public class AddEtudiantDansParcoursUseCase(IRepositoryFactory factory)
{
    public Task<Parcours> ExecuteAsync(Parcours parcours, Etudiant etudiant) =>
        ExecuteAsync(parcours.Id, etudiant.Id);

    public Task<Parcours> ExecuteAsync(Etudiant etudiant, Parcours parcours) =>
        ExecuteAsync(parcours, etudiant);

    public Task<Parcours> ExecuteAsync(Parcours parcours, List<Etudiant> etudiants) =>
        ExecuteAsync(parcours.Id, etudiants.Select(e => e.Id).ToArray());

    public Task<Parcours> ExecuteAsync(long idParcours, long idEtudiant) =>
        ExecuteAsync(idParcours, new[] { idEtudiant });

    public async Task<Parcours> ExecuteAsync(long idParcours, long[] idEtudiants)
    {
        ArgumentNullException.ThrowIfNull(idEtudiants);
        var parcoursRepo = factory.ParcoursRepository();
        var etudiantRepo = factory.EtudiantRepository();
        var parcours = await parcoursRepo.FindAsync(idParcours)
            ?? throw new EntiteIntrouvableException("Parcours introuvable.");
        if (idEtudiants.Length == 0) return parcours;

        var ids = parcours.Inscrits.Select(e => e.Id).ToHashSet();
        List<Etudiant> nouveaux = [];
        foreach (var id in idEtudiants)
        {
            var etudiant = await etudiantRepo.FindAsync(id)
                ?? throw new EntiteIntrouvableException($"Étudiant {id} introuvable.");
            if (!ids.Add(etudiant.Id))
                throw new DoublonException($"L'étudiant {id} figure déjà dans l'inscription.");
            if (etudiant.ParcoursSuivi is not null && etudiant.ParcoursSuivi.Id != parcours.Id)
                throw new ValeurMetierInvalideException($"L'étudiant {id} suit déjà un autre parcours.");
            nouveaux.Add(etudiant);
        }

        var modifie = nouveaux.Count == 1
            ? await parcoursRepo.AddEtudiantAsync(parcours, nouveaux[0])
            : await parcoursRepo.AddEtudiantAsync(parcours, nouveaux);
        await parcoursRepo.SaveChangesAsync();
        return modifie;
    }

    public bool IsAuthorized(string? role) => UniversiteDomain.Entities.Roles.EstPersonnel(role);
}
