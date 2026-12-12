namespace BuroApp.Core.Entities;

public class Client : BaseEntity
{
    public ClientType Type { get; set; }
    public string FullName { get; set; } = "";      // Ad soyad veya unvan
    public string? NationalOrTaxId { get; set; }    // TC kimlik / vergi no
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;

    public List<CaseFile> Cases { get; set; } = new();
}