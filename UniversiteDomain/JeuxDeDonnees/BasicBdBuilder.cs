using UniversiteDomain.DataAdaptersFactory;
using UniversiteDomain.Entities;
using UniversiteDomain.Exceptions;
using UniversiteDomain.UseCases.EtudiantUseCases.Create;
using UniversiteDomain.UseCases.NoteUseCases.Create;
using UniversiteDomain.UseCases.ParcoursUseCases.Create;
using UniversiteDomain.UseCases.ParcoursUseCases.EtudiantDansParcours;
using UniversiteDomain.UseCases.ParcoursUseCases.UeDansParcours;
using UniversiteDomain.UseCases.UeUseCases.Create;

namespace UniversiteDomain.JeuxDeDonnees;

public sealed class BasicBdBuilder(IRepositoryFactory repositoryFactory) : BdBuilder
{
    private static readonly (string Nom, int Annee)[] Parcours =
        [("M1", 1), ("OSIE", 2), ("ITD", 2), ("IDD", 2)];

    private static readonly (string Numero, string Nom, string Prenom, string Email, string Parcours)[] Etudiants =
    [
        ("03BDKZ65", "Dupont", "Antoine", "antoine.dupont@example.test", "OSIE"),
        ("JEIZ03JZ", "Ntamak", "Romain", "romain.ntamak@example.test", "M1"),
        ("62830483", "Barassi", "Pierre-Louis", "pierre-louis.barassi@example.test", "M1"),
        ("J6HZK922", "Jelong", "Antony", "antony.jelong@example.test", "M1"),
        ("PAD89345", "Akki", "Pita", "pita.akki@example.test", "ITD"),
        ("RG8647FF", "Mauvaka", "Peato", "peato.mauvaka@example.test", "IDD")
    ];

    private static readonly (string Numero, string Intitule)[] Ues =
    [
        ("ISI_01", "Architecture des SI 1"), ("ISI_02", "Conduite de projet"),
        ("GEO_05", "Marketing"), ("INFO_18", "Architecture des SI 2")
    ];

    private static readonly (string Parcours, string Ue)[] Maquette =
    [
        ("M1", "ISI_01"), ("M1", "ISI_02"), ("M1", "GEO_05"),
        ("OSIE", "INFO_18"), ("ITD", "INFO_18"), ("IDD", "INFO_18")
    ];

    private static readonly (string Etudiant, string Ue, decimal Valeur)[] Notes =
    [
        ("JEIZ03JZ", "ISI_01", 12m), ("62830483", "ISI_01", 8.5m), ("J6HZK922", "ISI_01", 16m),
        ("JEIZ03JZ", "ISI_02", 14m), ("62830483", "ISI_02", 6m), ("J6HZK922", "GEO_05", 11.5m),
        ("03BDKZ65", "INFO_18", 10m), ("PAD89345", "INFO_18", 18.3m), ("RG8647FF", "INFO_18", 12m)
    ];

    private readonly Dictionary<string, long> _parcoursIds = [];
    private readonly Dictionary<string, long> _etudiantIds = [];
    private readonly Dictionary<string, long> _ueIds = [];

    protected override async Task BuildParcoursAsync()
    {
        var repo = repositoryFactory.ParcoursRepository();
        var creer = new CreateParcoursUseCase(repositoryFactory);
        foreach (var (nom, annee) in Parcours)
        {
            var parcours = (await repo.FindByConditionAsync(p => p.NomParcours == nom && p.AnneeFormation == annee))
                .SingleOrDefault() ?? await creer.ExecuteAsync(nom, annee);
            _parcoursIds[nom] = parcours.Id;
        }
    }

    protected override async Task BuildEtudiantsAsync()
    {
        var repo = repositoryFactory.EtudiantRepository();
        var creer = new CreateEtudiantUseCase(repositoryFactory);
        foreach (var (numero, nom, prenom, email, _) in Etudiants)
        {
            var etudiant = (await repo.FindByConditionAsync(e => e.NumEtud == numero)).SingleOrDefault();
            if (etudiant is not null && !string.Equals(etudiant.Email, email, StringComparison.OrdinalIgnoreCase))
                throw new DoublonException($"Le numéro {numero} est déjà utilisé par un autre étudiant.");

            etudiant ??= await creer.ExecuteAsync(numero, nom, prenom, email);
            _etudiantIds[numero] = etudiant.Id;
        }
    }

    protected override async Task BuildUesAsync()
    {
        var repo = repositoryFactory.UeRepository();
        var creer = new CreateUeUseCase(repositoryFactory);
        foreach (var (numero, intitule) in Ues)
        {
            Ue ue = (await repo.FindByConditionAsync(u => u.NumeroUe == numero)).SingleOrDefault()
                ?? await creer.ExecuteAsync(numero, intitule);
            _ueIds[numero] = ue.Id;
        }
    }

    protected override async Task BuildMaquetteAsync()
    {
        var repo = repositoryFactory.ParcoursRepository();
        var associer = new AddUeDansParcoursUseCase(repositoryFactory);
        foreach (var groupe in Maquette.GroupBy(lien => lien.Parcours))
        {
            var idParcours = _parcoursIds[groupe.Key];
            var parcours = (await repo.FindAsync(idParcours))!;
            var existantes = parcours.UesEnseignees.Select(ue => ue.Id).ToHashSet();
            var aAjouter = groupe.Select(lien => _ueIds[lien.Ue]).Where(id => !existantes.Contains(id)).ToArray();
            if (aAjouter.Length > 0) await associer.ExecuteAsync(idParcours, aAjouter);
        }
    }

    protected override async Task InscrireEtudiantsAsync()
    {
        var repo = repositoryFactory.EtudiantRepository();
        var inscrire = new AddEtudiantDansParcoursUseCase(repositoryFactory);
        foreach (var (numero, _, _, _, nomParcours) in Etudiants)
        {
            var etudiant = (await repo.FindAsync(_etudiantIds[numero]))!;
            var idParcours = _parcoursIds[nomParcours];
            if (etudiant.ParcoursSuivi is null)
                await inscrire.ExecuteAsync(idParcours, etudiant.Id);
            else if (etudiant.ParcoursSuivi.Id != idParcours)
                throw new ValeurMetierInvalideException($"L'étudiant de démonstration {numero} suit un autre parcours.");
        }
    }

    protected override async Task NoterAsync()
    {
        var repo = repositoryFactory.NoteRepository();
        var noter = new CreateNoteUseCase(repositoryFactory);
        foreach (var (etudiant, ue, valeur) in Notes)
        {
            var idEtudiant = _etudiantIds[etudiant];
            var idUe = _ueIds[ue];
            if (await repo.FindAsync(idEtudiant, idUe) is null)
                await noter.ExecuteAsync(idEtudiant, idUe, valeur);
        }
    }
}
