using UniversiteDomain.DataAdapters;

namespace UniversiteDomain.DataAdaptersFactory;

public interface IRepositoryFactory
{
    IEtudiantRepository EtudiantRepository();
    IParcoursRepository ParcoursRepository();
    IUeRepository UeRepository();
    INoteRepository NoteRepository();
    IUniversiteRoleRepository UniversiteRoleRepository();
    IUniversiteUserRepository UniversiteUserRepository();
}
