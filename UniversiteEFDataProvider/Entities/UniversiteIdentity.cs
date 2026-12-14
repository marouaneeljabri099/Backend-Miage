using Microsoft.AspNetCore.Identity;
using UniversiteDomain.Entities;

namespace UniversiteEFDataProvider.Entities;

public sealed class UniversiteRole : IdentityRole, IUniversiteRole
{
    public UniversiteRole() { }
    public UniversiteRole(string role) : base(role) { }
}

public sealed class UniversiteUser : IdentityUser, IUniversiteUser
{
    public long? EtudiantId { get; set; }
    public Etudiant? Etudiant { get; set; }
}
