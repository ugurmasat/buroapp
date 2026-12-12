namespace BuroApp.Core.Entities;

public class FeeAgreement : BaseEntity
{
    public int CaseFileId { get; set; }
    public CaseFile? CaseFile { get; set; }

    public FeeType FeeType { get; set; }
    public decimal? FixedAmount { get; set; }      // FeeType = Fixed ise
    public decimal? PercentageRate { get; set; }   // FeeType = Percentage ise (örn. 10 = %10)
    public decimal? CaseValue { get; set; }         // Percentage için dava değeri

    public decimal VatRate { get; set; } = 20;      // KDV oranı, yüzde
    public DateOnly SignedDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;       // Yenilenen sözleşmede eskisi pasifleşir

    public List<Installment> Installments { get; set; } = new();

    // Yüzdelikse hesaplanan tutar, sabitse direkt tutar (KDV hariç)
    public decimal CalculatedTotal =>
        FeeType == FeeType.Fixed
            ? (FixedAmount ?? 0)
            : Math.Round((CaseValue ?? 0) * (PercentageRate ?? 0) / 100m, 2);

    public decimal TotalWithVat => Math.Round(CalculatedTotal * (1 + VatRate / 100m), 2);
}