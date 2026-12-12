namespace BuroApp.Core.Entities;

public class Installment : BaseEntity
{
    public int FeeAgreementId { get; set; }
    public FeeAgreement? FeeAgreement { get; set; }

    public int InstallmentNo { get; set; }      // 1, 2, 3 ...
    public decimal Amount { get; set; }          // KDV dahil tutar
    public DateOnly DueDate { get; set; }
    public InstallmentStatus Status { get; set; } = InstallmentStatus.Pending;
    public List<Payment> Payments { get; set; } = new();
}