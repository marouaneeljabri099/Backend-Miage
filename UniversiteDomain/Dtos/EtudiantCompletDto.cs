namespace UniversiteDomain.Dtos;

public sealed record ParcoursResumeDto(long Id, string NomParcours);
public sealed record UeResumeDto(long Id, string NumeroUe, string Intitule);
public sealed record NoteResumeDto(decimal Valeur, UeResumeDto Ue);
public sealed record EtudiantCompletDto(long Id, string NumEtud, string Nom, string Prenom, string Email,
    ParcoursResumeDto? Parcours, IReadOnlyList<NoteResumeDto> Notes);
