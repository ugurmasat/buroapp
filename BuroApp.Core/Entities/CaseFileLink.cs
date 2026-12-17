namespace BuroApp.Core.Entities;

public class CaseFileLink : BaseEntity
{
    public int CaseFileId { get; set; }
    public CaseFile? CaseFile { get; set; }

    public int LinkedCaseFileId { get; set; }
    public CaseFile? LinkedCaseFile { get; set; }

    public string? Note { get; set; }
}