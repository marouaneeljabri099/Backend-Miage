using Microsoft.EntityFrameworkCore;
using UniversiteDomain.DataAdapters;
using UniversiteDomain.Entities;
using UniversiteDomain.Exceptions;
using UniversiteEFDataProvider.Data;

namespace UniversiteEFDataProvider.Repositories;

public class ParcoursRepository(UniversiteDbContext context) : Repository<Parcours>(context), IParcoursRepository
{
    public override Task<Parcours?> FindAsync(long id) =>
        Entities.Include(p => p.Inscrits).Include(p => p.UesEnseignees)
            .SingleOrDefaultAsync(p => p.Id == id);

    public Task<Parcours> AddEtudiantAsync(Parcours parcours, Etudiant etudiant) =>
        AddEtudiantAsync(parcours.Id, etudiant.Id);

    public Task<Parcours> AddEtudiantAsync(long idParcours, long idEtudiant) =>
        AddEtudiantAsync(idParcours, new[] { idEtudiant });

    public Task<Parcours> AddEtudiantAsync(Parcours parcours, List<Etudiant> etudiants) =>
        AddEtudiantAsync(parcours.Id, etudiants.Select(e => e.Id).ToArray());

    public async Task<Parcours> AddEtudiantAsync(long idParcours, long[] idEtudiants)
    {
        ArgumentNullException.ThrowIfNull(idEtudiants);
        var parcours = await FindAsync(idParcours)
            ?? throw new EntiteIntrouvableException("Parcours introuvable.");
        var demandes = idEtudiants.ToHashSet();
        if (demandes.Count != idEtudiants.Length || parcours.Inscrits.Any(e => demandes.Contains(e.Id)))
            throw new DoublonException("Un étudiant est déjà inscrit ou figure deux fois dans la demande.");

        var ajouts = await Context.Etudiants.Include(e => e.ParcoursSuivi)
            .Where(e => demandes.Contains(e.Id)).ToListAsync();
        if (ajouts.Count != demandes.Count) throw new EntiteIntrouvableException("Un étudiant est introuvable.");
        if (ajouts.Any(e => e.ParcoursSuivi is not null && e.ParcoursSuivi.Id != idParcours))
            throw new ValeurMetierInvalideException("Un étudiant suit déjà un autre parcours.");

        parcours.Inscrits.AddRange(ajouts);
        await SaveChangesAsync();
        return parcours;
    }

    public Task<Parcours> AddUeAsync(Parcours parcours, Ue ue) => AddUeAsync(parcours, new List<Ue> { ue });

    public async Task<Parcours> AddUeAsync(Parcours parcours, List<Ue> ues)
    {
        var existant = await FindAsync(parcours.Id)
            ?? throw new EntiteIntrouvableException("Parcours introuvable.");
        var demandes = ues.Select(u => u.Id).ToHashSet();
        if (demandes.Count != ues.Count || existant.UesEnseignees.Any(u => demandes.Contains(u.Id)))
            throw new DoublonException("Une UE est déjà dans le parcours ou figure deux fois dans la demande.");

        var ajouts = await Context.Ues.Where(u => demandes.Contains(u.Id)).ToListAsync();
        if (ajouts.Count != demandes.Count) throw new EntiteIntrouvableException("Une UE est introuvable.");

        existant.UesEnseignees.AddRange(ajouts);
        await SaveChangesAsync();
        return existant;
    }
}
