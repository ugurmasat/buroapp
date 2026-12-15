namespace BuroApp.Core.Entities;

public class CaseDocument : BaseEntity
{
    public int CaseFileId { get; set; }
    public CaseFile? CaseFile { get; set; }

    public string FileName { get; set; } = "";      // Kullanıcıya gösterilen ad
    public string StoredPath { get; set; } = "";     // Diskteki gerçek yol
    public long FileSizeBytes { get; set; }
    public string? Description { get; set; }

    public int UploadedByUserId { get; set; }
    public AppUser? UploadedByUser { get; set; }
}