using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UniversiteDomain.Entities;
using UniversiteDomain.Exceptions;
using UniversiteDomain.UseCases.EtudiantUseCases.Create;
using UniversiteDomain.UseCases.NoteUseCases.Create;
using UniversiteDomain.UseCases.ParcoursUseCases.EtudiantDansParcours;
using UniversiteDomain.UseCases.ParcoursUseCases.UeDansParcours;
using UniversiteEFDataProvider.Data;
using UniversiteEFDataProvider.RepositoryFactories;

namespace UniversiteDomainUnitTests;

public class DataProviderIntegrationTests
{
    private SqliteConnection _connection = null!;
    private DbContextOptions<UniversiteDbContext> _options = null!;

    [SetUp]
    public async Task SetUp()
    {
        _connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await _connection.OpenAsync();
        _options = new DbContextOptionsBuilder<UniversiteDbContext>().UseSqlite(_connection).Options;
        await using var db = new UniversiteDbContext(_options);
        await new RepositoryFactory(db).EnsureCreatedAsync();
    }

    [TearDown]
    public async Task TearDown() => await _connection.DisposeAsync();

    [Test]
    public async Task LeCrudEtudiantPersisteLesChangements()
    {
        long id;
        await using (var db = new UniversiteDbContext(_options))
        {
            var repos = new RepositoryFactory(db);
            var repository = repos.EtudiantRepository();
            Assert.That(repos.EtudiantRepository(), Is.SameAs(repository));
            var etudiant = await new CreateEtudiantUseCase(repos).ExecuteAsync(
                "E001", "Martin", "Lou", "lou.martin@example.org");
            id = etudiant.Id;
            Assert.That(id, Is.GreaterThan(0));
        }

        await using (var db = new UniversiteDbContext(_options))
        {
            var repo = new RepositoryFactory(db).EtudiantRepository();
            var etudiant = (await repo.FindByConditionAsync(e => e.NumEtud == "E001")).Single();
            Assert.That(etudiant.Id, Is.EqualTo(id));
            etudiant.Prenom = "Louise";
            await repo.UpdateAsync(etudiant);
        }

        await using (var db = new UniversiteDbContext(_options))
        {
            var repo = new RepositoryFactory(db).EtudiantRepository();
            Assert.That((await repo.FindAsync(id))?.Prenom, Is.EqualTo("Louise"));
            await repo.DeleteAsync(id);
            Assert.That(await repo.FindAllAsync(), Is.Empty);
        }
    }

    [Test]
    public async Task LesRelationsEtLaNoteSontReluesDansUnNouveauContexte()
    {
        long idEtudiant, idUe, idParcours, idAutreParcours;
        await using (var db = new UniversiteDbContext(_options))
        {
            var repos = new RepositoryFactory(db);
            idParcours = (await repos.ParcoursRepository().CreateAsync(new Parcours { NomParcours = "MIAGE" })).Id;
            idAutreParcours = (await repos.ParcoursRepository().CreateAsync(new Parcours { NomParcours = "Informatique" })).Id;
            idUe = (await repos.UeRepository().CreateAsync(new Ue { NumeroUe = "UE4", Intitule = "Architecture" })).Id;
            idEtudiant = (await new CreateEtudiantUseCase(repos).ExecuteAsync(
                "E002", "Dupont", "Alex", "alex.dupont@example.org")).Id;
            var inscription = new AddEtudiantDansParcoursUseCase(repos);
            var ajoutUe = new AddUeDansParcoursUseCase(repos);
            await inscription.ExecuteAsync(idParcours, idEtudiant);
            await ajoutUe.ExecuteAsync(idParcours, idUe);
            await ajoutUe.ExecuteAsync(idAutreParcours, idUe);
        }

        await using (var db = new UniversiteDbContext(_options))
        {
            var repos = new RepositoryFactory(db);
            var uc = new CreateNoteUseCase(repos);
            await uc.ExecuteAsync(idEtudiant, idUe, 17.50m);
            Assert.ThrowsAsync<DoublonException>(async () => await uc.ExecuteAsync(idEtudiant, idUe, 15m));
        }

        await using (var db = new UniversiteDbContext(_options))
        {
            var repos = new RepositoryFactory(db);
            var note = await repos.NoteRepository().FindAsync(idEtudiant, idUe);
            var etudiant = await repos.EtudiantRepository().FindAsync(idEtudiant);
            var parcours = await repos.ParcoursRepository().FindAsync(idParcours);
            var autreParcours = await repos.ParcoursRepository().FindAsync(idAutreParcours);
            Assert.Multiple(() =>
            {
                Assert.That(note?.Valeur, Is.EqualTo(17.50m));
                Assert.That(etudiant?.ParcoursSuivi?.Id, Is.EqualTo(idParcours));
                Assert.That(parcours?.Inscrits.Select(e => e.Id), Is.EquivalentTo(new[] { idEtudiant }));
                Assert.That(parcours?.UesEnseignees.Select(ue => ue.Id), Is.EquivalentTo(new[] { idUe }));
                Assert.That(autreParcours?.UesEnseignees.Select(ue => ue.Id), Is.EquivalentTo(new[] { idUe }));
            });
        }
    }

    [Test]
    public async Task LaBaseAppliqueLuniciteDuNumeroEtudiant()
    {
        await using var db = new UniversiteDbContext(_options);
        var repo = new RepositoryFactory(db).EtudiantRepository();
        await repo.CreateAsync(new Etudiant { NumEtud = "E003", Nom = "Martin", Email = "a@example.org" });
        Assert.ThrowsAsync<DbUpdateException>(async () =>
            await repo.CreateAsync(new Etudiant { NumEtud = "E003", Nom = "Dupont", Email = "b@example.org" }));
    }
}
