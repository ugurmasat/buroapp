namespace BuroApp.Core.Entities;

public class Expense : BaseEntity
{
    public int CaseFileId { get; set; }
    public CaseFile? CaseFile { get; set; }

    public ExpenseType Type { get; set; }
    public decimal Amount { get; set; }
    public DateOnly ExpenseDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public string? Description { get; set; }
    public string? ReceiptNo { get; set; }

    // Masraf müvekkilden geri tahsil edildi mi
    public bool IsReimbursed { get; set; }
    public DateOnly? ReimbursedDate { get; set; }

    public int RecordedByUserId { get; set; }
    public AppUser? RecordedByUser { get; set; }
}