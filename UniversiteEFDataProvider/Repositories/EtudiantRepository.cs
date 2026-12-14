using Microsoft.EntityFrameworkCore;
using UniversiteDomain.DataAdapters;
using UniversiteDomain.Entities;
using UniversiteDomain.Exceptions;
using UniversiteEFDataProvider.Data;

namespace UniversiteEFDataProvider.Repositories;

public class EtudiantRepository(UniversiteDbContext context) : Repository<Etudiant>(context), IEtudiantRepository
{
    public override Task<Etudiant?> FindAsync(long id) =>
        Entities.Include(e => e.ParcoursSuivi).SingleOrDefaultAsync(e => e.Id == id);

    public Task<Etudiant?> FindEtudiantCompletAsync(long id) =>
        Entities.AsNoTracking().Include(e => e.ParcoursSuivi).Include(e => e.Notes).ThenInclude(n => n.Ue)
            .SingleOrDefaultAsync(e => e.Id == id);

    public async Task AffecterParcoursAsync(long idEtudiant, long idParcours)
    {
        var etudiant = await FindAsync(idEtudiant)
            ?? throw new EntiteIntrouvableException("Étudiant introuvable.");
        var parcours = await Context.Parcours.FindAsync(idParcours)
            ?? throw new EntiteIntrouvableException("Parcours introuvable.");
        if (etudiant.ParcoursSuivi is not null && etudiant.ParcoursSuivi.Id != idParcours)
            throw new ValeurMetierInvalideException("L'étudiant suit déjà un autre parcours.");
        etudiant.ParcoursSuivi = parcours;
        await SaveChangesAsync();
    }

    public Task AffecterParcoursAsync(Etudiant etudiant, Parcours parcours) =>
        AffecterParcoursAsync(etudiant.Id, parcours.Id);
}
