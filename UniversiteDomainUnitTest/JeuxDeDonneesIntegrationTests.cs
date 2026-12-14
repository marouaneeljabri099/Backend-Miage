using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UniversiteDomain.Exceptions;
using UniversiteDomain.JeuxDeDonnees;
using UniversiteDomain.UseCases.EtudiantUseCases.Create;
using UniversiteEFDataProvider.Data;
using UniversiteEFDataProvider.RepositoryFactories;

namespace UniversiteDomainUnitTests;

public class JeuxDeDonneesIntegrationTests
{
    [Test]
    public async Task LeJeuEstCompletEtUnSecondChargementNeDupliqueRien()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<UniversiteDbContext>().UseSqlite(connection).Options;

        await using (var db = new UniversiteDbContext(options))
        {
            await db.Database.EnsureCreatedAsync();
            var factory = new RepositoryFactory(db);
            await new CreateEtudiantUseCase(factory).ExecuteAsync("EXISTANT", "Martin", "Lou", "lou@example.test");
            await new BasicBdBuilder(factory).BuildUniversiteBdAsync();
        }

        await using (var db = new UniversiteDbContext(options))
            await new BasicBdBuilder(new RepositoryFactory(db)).BuildUniversiteBdAsync();

        await using var lecture = new UniversiteDbContext(options);
        var etudiants = await lecture.Etudiants.Include(e => e.ParcoursSuivi).ToListAsync();
        var parcours = await lecture.Parcours.Include(p => p.UesEnseignees).ToListAsync();
        var ues = await lecture.Ues.CountAsync();
        var notes = await lecture.Notes.Include(n => n.Etudiant).Include(n => n.Ue).ToListAsync();
        Assert.Multiple(() =>
        {
            Assert.That(etudiants, Has.Count.EqualTo(7));
            Assert.That(etudiants.Single(e => e.NumEtud == "EXISTANT").ParcoursSuivi, Is.Null);
            Assert.That(etudiants.Single(e => e.NumEtud == "03BDKZ65").ParcoursSuivi?.NomParcours, Is.EqualTo("OSIE"));
            Assert.That(etudiants.Count(e => e.ParcoursSuivi is not null), Is.EqualTo(6));
            Assert.That(parcours, Has.Count.EqualTo(4));
            Assert.That(parcours.Sum(p => p.UesEnseignees.Count), Is.EqualTo(6));
            Assert.That(ues, Is.EqualTo(4));
            Assert.That(notes, Has.Count.EqualTo(9));
            Assert.That(notes.Single(n => n.Etudiant.NumEtud == "PAD89345" && n.Ue.NumeroUe == "INFO_18").Valeur, Is.EqualTo(18.3m));
        });
    }

    [Test]
    public async Task UnNumeroEnConflitNestPasReutiliseEtLaTransactionProtegeLaBase()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<UniversiteDbContext>().UseSqlite(connection).Options;
        await using (var db = new UniversiteDbContext(options))
        {
            await db.Database.EnsureCreatedAsync();
            var factory = new RepositoryFactory(db);
            await new CreateEtudiantUseCase(factory).ExecuteAsync("03BDKZ65", "Martin", "Lou", "lou@example.test");
            await using var transaction = await db.Database.BeginTransactionAsync();
            Assert.ThrowsAsync<DoublonException>(() => new BasicBdBuilder(factory).BuildUniversiteBdAsync());
            await transaction.RollbackAsync();
        }

        await using var lecture = new UniversiteDbContext(options);
        var etudiant = await lecture.Etudiants.SingleAsync();
        var parcours = await lecture.Parcours.CountAsync();
        Assert.Multiple(() =>
        {
            Assert.That(etudiant.Email, Is.EqualTo("lou@example.test"));
            Assert.That(parcours, Is.Zero);
        });
    }
}
