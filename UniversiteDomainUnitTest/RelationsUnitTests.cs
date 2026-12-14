using System.Linq.Expressions;
using Moq;
using UniversiteDomain.DataAdapters;
using UniversiteDomain.DataAdaptersFactory;
using UniversiteDomain.Entities;
using UniversiteDomain.Exceptions;
using UniversiteDomain.UseCases.NoteUseCases.Create;
using UniversiteDomain.UseCases.ParcoursUseCases.Create;
using UniversiteDomain.UseCases.ParcoursUseCases.EtudiantDansParcours;
using UniversiteDomain.UseCases.ParcoursUseCases.UeDansParcours;
using UniversiteDomain.UseCases.UeUseCases.Create;

namespace UniversiteDomainUnitTests;

public class RelationsUnitTests
{
    private Mock<IRepositoryFactory> _factory = null!;
    private Mock<IParcoursRepository> _parcoursRepo = null!;
    private Mock<IEtudiantRepository> _etudiantRepo = null!;
    private Mock<IUeRepository> _ueRepo = null!;
    private Mock<INoteRepository> _noteRepo = null!;
    private Parcours _parcours = null!;
    private Etudiant _etudiant = null!;
    private Ue _ue = null!;

    [SetUp]
    public void Setup()
    {
        _factory = new();
        _parcoursRepo = new();
        _etudiantRepo = new();
        _ueRepo = new();
        _noteRepo = new();
        _factory.Setup(f => f.ParcoursRepository()).Returns(_parcoursRepo.Object);
        _factory.Setup(f => f.EtudiantRepository()).Returns(_etudiantRepo.Object);
        _factory.Setup(f => f.UeRepository()).Returns(_ueRepo.Object);
        _factory.Setup(f => f.NoteRepository()).Returns(_noteRepo.Object);
        _parcours = new() { Id = 1, NomParcours = "MIAGE" };
        _ue = new() { Id = 7, NumeroUe = "UE7", Intitule = "Qualité logicielle" };
        _etudiant = new() { Id = 2, ParcoursSuivi = _parcours };
        _parcoursRepo.Setup(r => r.FindAsync(1L)).ReturnsAsync(_parcours);
        _etudiantRepo.Setup(r => r.FindAsync(2L)).ReturnsAsync(_etudiant);
        _ueRepo.Setup(r => r.FindAsync(7L)).ReturnsAsync(_ue);
    }

    [Test]
    public async Task CreeUnParcoursValide()
    {
        _parcoursRepo.Setup(r => r.FindByConditionAsync(It.IsAny<Expression<Func<Parcours, bool>>>()))
            .ReturnsAsync(new List<Parcours>());
        _parcoursRepo.Setup(r => r.CreateAsync(It.IsAny<Parcours>())).ReturnsAsync(_parcours);
        var resultat = await new CreateParcoursUseCase(_factory.Object).ExecuteAsync("MIAGE", 1);
        Assert.That(resultat.Id, Is.EqualTo(1));
        _parcoursRepo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Test]
    public async Task CreeUneUeValide()
    {
        _ueRepo.Setup(r => r.FindByConditionAsync(It.IsAny<Expression<Func<Ue, bool>>>()))
            .ReturnsAsync(new List<Ue>());
        _ueRepo.Setup(r => r.CreateAsync(It.Is<Ue>(u => u.NumeroUe == "UE7"))).ReturnsAsync(_ue);
        var resultat = await new CreateUeUseCase(_factory.Object).ExecuteAsync(_ue);
        Assert.That(resultat.Id, Is.EqualTo(7));
        _ueRepo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Test]
    public void RefuseUneUeAvecUnIntituleTropCourt()
    {
        Assert.ThrowsAsync<ValeurMetierInvalideException>(
            async () => await new CreateUeUseCase(_factory.Object).ExecuteAsync("UE7", "ABC"));
        _ueRepo.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Test]
    public async Task InscritUnEtudiantExistant()
    {
        _parcoursRepo.Setup(r => r.AddEtudiantAsync(_parcours, _etudiant)).ReturnsAsync(_parcours);
        await new AddEtudiantDansParcoursUseCase(_factory.Object).ExecuteAsync(1, 2);
        _parcoursRepo.Verify(r => r.AddEtudiantAsync(_parcours, _etudiant), Times.Once);
        _parcoursRepo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Test]
    public void InscriptionEnMasseRejeteeSansEcritureSiUnEtudiantManque()
    {
        _etudiantRepo.Setup(r => r.FindAsync(9L)).ReturnsAsync((Etudiant?)null);
        Assert.ThrowsAsync<EntiteIntrouvableException>(async () =>
            await new AddEtudiantDansParcoursUseCase(_factory.Object).ExecuteAsync(1, new long[] { 2, 9 }));
        _parcoursRepo.Verify(r => r.AddEtudiantAsync(It.IsAny<Parcours>(), It.IsAny<Etudiant>()), Times.Never);
        _parcoursRepo.Verify(r => r.AddEtudiantAsync(It.IsAny<Parcours>(), It.IsAny<List<Etudiant>>()), Times.Never);
        _parcoursRepo.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Test]
    public async Task AssocieUneUeExistanteAuParcours()
    {
        _parcoursRepo.Setup(r => r.AddUeAsync(_parcours, _ue)).ReturnsAsync(_parcours);
        await new AddUeDansParcoursUseCase(_factory.Object).ExecuteAsync(1, 7);
        _parcoursRepo.Verify(r => r.AddUeAsync(_parcours, _ue), Times.Once);
        _parcoursRepo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Test]
    public void RefuseUneUeDejaDansLeParcours()
    {
        _parcours.UesEnseignees.Add(_ue);
        Assert.ThrowsAsync<DoublonException>(async () =>
            await new AddUeDansParcoursUseCase(_factory.Object).ExecuteAsync(1, 7));
        _parcoursRepo.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [TestCase(0)]
    [TestCase(20)]
    public async Task AccepteLesBornesDeNote(int valeur)
    {
        _parcours.UesEnseignees.Add(_ue);
        _noteRepo.Setup(r => r.FindByConditionAsync(It.IsAny<Expression<Func<Note, bool>>>()))
            .ReturnsAsync(new List<Note>());
        _noteRepo.Setup(r => r.CreateAsync(It.IsAny<Note>())).ReturnsAsync((Note n) => n);

        var note = await new CreateNoteUseCase(_factory.Object).ExecuteAsync(2, 7, valeur);
        Assert.That(note.Valeur, Is.EqualTo(valeur));
        Assert.That((note.EtudiantId, note.UeId), Is.EqualTo((2L, 7L)));
        _noteRepo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [TestCase(-1)]
    [TestCase(21)]
    public void RefuseUneNoteHorsBareme(int valeur)
    {
        Assert.ThrowsAsync<ValeurMetierInvalideException>(async () =>
            await new CreateNoteUseCase(_factory.Object).ExecuteAsync(2, 7, valeur));
        _noteRepo.Verify(r => r.CreateAsync(It.IsAny<Note>()), Times.Never);
    }

    [Test]
    public void RefuseDeNoterUnEtudiantHorsDuParcoursDeLue()
    {
        Assert.ThrowsAsync<ValeurMetierInvalideException>(async () =>
            await new CreateNoteUseCase(_factory.Object).ExecuteAsync(2, 7, 14));
        _noteRepo.Verify(r => r.CreateAsync(It.IsAny<Note>()), Times.Never);
    }

    [Test]
    public void RefuseUneDeuxiemeNotePourLeMemeEtudiantEtLaMemeUe()
    {
        _parcours.UesEnseignees.Add(_ue);
        var existante = new Note { EtudiantId = 2, UeId = 7, Valeur = 13 };
        _noteRepo.Setup(r => r.FindByConditionAsync(It.IsAny<Expression<Func<Note, bool>>>()))
            .ReturnsAsync((Expression<Func<Note, bool>> p) => new[] { existante }.Where(p.Compile()).ToList());
        Assert.ThrowsAsync<DoublonException>(async () =>
            await new CreateNoteUseCase(_factory.Object).ExecuteAsync(2, 7, 14));
        _noteRepo.Verify(r => r.CreateAsync(It.IsAny<Note>()), Times.Never);
    }
}
