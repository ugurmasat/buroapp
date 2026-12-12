namespace BuroApp.Core.Entities;

public class CaseEvent : BaseEntity
{
    public int CaseFileId { get; set; }
    public CaseFile? CaseFile { get; set; }

    public CaseEventType Type { get; set; }
    public string Title { get; set; } = "";
    public DateOnly EventDate { get; set; }
    public TimeOnly? EventTime { get; set; }
    public bool IsCompleted { get; set; }
    public string? Notes { get; set; }

    public int CreatedByUserId { get; set; }
    public AppUser? CreatedByUser { get; set; }
}