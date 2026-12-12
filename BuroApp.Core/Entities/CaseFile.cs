namespace BuroApp.Core.Entities;

public class CaseFile : BaseEntity
{
    public string FileNo { get; set; } = "";        // Büro dosya no (örn. 2026/001)
    public int ClientId { get; set; }
    public Client? Client { get; set; }

    public string Title { get; set; } = "";
    public CaseType CaseType { get; set; }
    public CaseStatus Status { get; set; } = CaseStatus.Open;

    public string? Court { get; set; }              // Mahkeme / icra dairesi
    public string? CaseNumber { get; set; }         // Esas no
    public string? OpposingParty { get; set; }
    public DateOnly OpenedDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    public int? ResponsibleLawyerId { get; set; }
    public AppUser? ResponsibleLawyer { get; set; }

    public bool IsConfidential { get; set; }        // Sadece yetkili avukatlar görsün
}