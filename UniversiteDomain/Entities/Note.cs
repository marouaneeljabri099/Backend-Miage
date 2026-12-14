namespace UniversiteDomain.Entities;

// La paire (EtudiantId, UeId) identifie la note finale.
public class Note
{
    public long EtudiantId { get; set; }
    public long UeId { get; set; }
    public Etudiant Etudiant { get; set; } = null!;
    public Ue Ue { get; set; } = null!;
    public decimal Valeur { get; set; }
}
