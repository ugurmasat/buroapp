namespace BuroApp.Core.Entities;

public class Payment : BaseEntity
{
    public int InstallmentId { get; set; }
    public Installment? Installment { get; set; }

    public decimal Amount { get; set; }
    public DateOnly PaymentDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public PaymentMethod Method { get; set; } = PaymentMethod.BankTransfer;
    public string? ReceiptNo { get; set; }
    public string? Notes { get; set; }

    public int RecordedByUserId { get; set; }
    public AppUser? RecordedByUser { get; set; }
}