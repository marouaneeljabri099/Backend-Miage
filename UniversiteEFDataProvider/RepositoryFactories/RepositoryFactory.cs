using Microsoft.AspNetCore.Identity;
using UniversiteEFDataProvider.Entities;
using UniversiteDomain.DataAdapters;
using UniversiteDomain.DataAdaptersFactory;
using UniversiteEFDataProvider.Data;
using UniversiteEFDataProvider.Repositories;

namespace UniversiteEFDataProvider.RepositoryFactories;

public class RepositoryFactory(UniversiteDbContext context,
    UserManager<UniversiteUser>? users = null, RoleManager<UniversiteRole>? roles = null) : IRepositoryFactory
{
    private readonly UniversiteDbContext _context = context ?? throw new ArgumentNullException(nameof(context));
    private IEtudiantRepository? _etudiants;
    private IParcoursRepository? _parcours;
    private IUeRepository? _ues;
    private INoteRepository? _notes;

    public IEtudiantRepository EtudiantRepository() => _etudiants ??= new EtudiantRepository(_context);
    public IParcoursRepository ParcoursRepository() => _parcours ??= new ParcoursRepository(_context);
    public IUeRepository UeRepository() => _ues ??= new UeRepository(_context);
    public INoteRepository NoteRepository() => _notes ??= new NoteRepository(_context);

    public IUniversiteRoleRepository UniversiteRoleRepository() => new UniversiteRoleRepository(
        roles ?? throw new InvalidOperationException("Identity n'est pas configuré."));
    public IUniversiteUserRepository UniversiteUserRepository() => new UniversiteUserRepository(
        users ?? throw new InvalidOperationException("Identity n'est pas configuré."));

    public Task SaveChangesAsync() => _context.SaveChangesAsync();
    public Task<bool> EnsureCreatedAsync() => _context.Database.EnsureCreatedAsync();
    // À réserver à une base de test explicitement choisie.
    public Task<bool> EnsureDeletedAsync() => _context.Database.EnsureDeletedAsync();
}
