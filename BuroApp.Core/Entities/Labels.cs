using BuroApp.Core.Entities;

namespace BuroApp.Core;

public static class Labels
{
    public static string Of(Enum value) => value switch
    {
        UserRole r => r switch
        {
            UserRole.PartnerLawyer => "Ortak Avukat",
            UserRole.Lawyer => "Avukat",
            UserRole.Secretary => "Sekreter",
            UserRole.Intern => "Stajyer",
            UserRole.Accountant => "Muhasebe",
            _ => r.ToString()
        },
        ClientType t => t switch
        {
            ClientType.Individual => "Gerçek Kişi",
            ClientType.Company => "Tüzel Kişi",
            _ => t.ToString()
        },
        CaseStatus s => s switch
        {
            CaseStatus.Open => "Açık",
            CaseStatus.Pending => "Beklemede",
            CaseStatus.Appeal => "İstinaf/Temyiz",
            CaseStatus.Closed => "Kapalı",
            CaseStatus.Archived => "Arşiv",
            _ => s.ToString()
        },
        CaseType c => c switch
        {
            CaseType.Civil => "Hukuk",
            CaseType.Criminal => "Ceza",
            CaseType.Enforcement => "İcra",
            CaseType.Administrative => "İdare",
            CaseType.Labor => "İş",
            CaseType.Family => "Aile",
            CaseType.Commercial => "Ticaret",
            CaseType.Other => "Diğer",
            _ => c.ToString()
        },
        FeeType f => f switch
        {
            FeeType.Fixed => "Sabit Tutar",
            FeeType.Percentage => "Yüzdelik",
            _ => f.ToString()
        },
        InstallmentStatus i => i switch
        {
            InstallmentStatus.Pending => "Bekliyor",
            InstallmentStatus.Partial => "Kısmi Ödendi",
            InstallmentStatus.Paid => "Ödendi",
            InstallmentStatus.Overdue => "Gecikmiş",
            _ => i.ToString()
        },
        PaymentMethod m => m switch
        {
            PaymentMethod.Cash => "Nakit",
            PaymentMethod.BankTransfer => "Havale/EFT",
            PaymentMethod.CreditCard => "Kredi Kartı",
            PaymentMethod.Check => "Çek",
            PaymentMethod.Other => "Diğer",
            _ => m.ToString()
        },
        ExpenseType x => x switch
        {
            ExpenseType.CourtFee => "Harç",
            ExpenseType.Notification => "Tebligat",
            ExpenseType.ExpertFee => "Bilirkişi Ücreti",
            ExpenseType.Travel => "Yol/Seyahat",
            ExpenseType.Other => "Diğer",
            _ => x.ToString()
        },
        CaseEventType ce => ce switch
        {
            CaseEventType.Hearing => "Duruşma",
            CaseEventType.Discovery => "Keşif",
            CaseEventType.DetentionReview => "Tutukluluk İncelemesi",
            CaseEventType.JudicialControlReview => "Adli Kontrol İncelemesi",
            CaseEventType.Other => "Diğer",
            _ => ce.ToString()
        },


        _ => value.ToString()
    };
}