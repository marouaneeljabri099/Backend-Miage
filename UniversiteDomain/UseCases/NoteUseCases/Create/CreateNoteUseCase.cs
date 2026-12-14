using UniversiteDomain.DataAdaptersFactory;
using UniversiteDomain.Entities;
using UniversiteDomain.Exceptions;

namespace UniversiteDomain.UseCases.NoteUseCases.Create;

public class CreateNoteUseCase(IRepositoryFactory factory)
{
    public async Task<Note> ExecuteAsync(long idEtudiant, long idUe, decimal valeur)
    {
        if (valeur is < 0 or > 20)
            throw new ValeurMetierInvalideException("Une note doit être comprise entre 0 et 20.");

        var etudiant = await factory.EtudiantRepository().FindAsync(idEtudiant)
            ?? throw new EntiteIntrouvableException("Étudiant introuvable.");
        var ue = await factory.UeRepository().FindAsync(idUe)
            ?? throw new EntiteIntrouvableException("UE introuvable.");
        if (etudiant.ParcoursSuivi is null)
            throw new ValeurMetierInvalideException("L'étudiant n'est inscrit dans aucun parcours.");

        var parcours = await factory.ParcoursRepository().FindAsync(etudiant.ParcoursSuivi.Id)
            ?? throw new EntiteIntrouvableException("Parcours introuvable.");
        if (!parcours.UesEnseignees.Any(u => u.Id == idUe))
            throw new ValeurMetierInvalideException("L'UE n'appartient pas au parcours de l'étudiant.");

        var repository = factory.NoteRepository();
        if ((await repository.FindByConditionAsync(n => n.EtudiantId == idEtudiant && n.UeId == idUe)).Count > 0)
            throw new DoublonException("L'étudiant a déjà une note dans cette UE.");

        var note = await repository.CreateAsync(new Note
        {
            Etudiant = etudiant, EtudiantId = idEtudiant,
            Ue = ue, UeId = idUe, Valeur = valeur
        });
        await repository.SaveChangesAsync();
        return note;
    }

    public bool IsAuthorized(string? role) => UniversiteDomain.Entities.Roles.EstPersonnel(role);
}
