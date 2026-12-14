namespace BuroApp.Core.Entities;

public enum UserRole { PartnerLawyer, Lawyer, Secretary, Intern, Accountant }
public enum ClientType { Individual, Company }
public enum CaseStatus { Open, Pending, Appeal, Closed, Archived }
public enum CaseType { Civil, Criminal, Enforcement, Administrative, Labor, Family, Commercial, Other }
public enum FeeType { Fixed, Percentage }
public enum InstallmentStatus { Pending, Partial, Paid, Overdue }
public enum PaymentMethod { Cash, BankTransfer, CreditCard, Check, Other }
public enum ExpenseType { CourtFee, Notification, ExpertFee, Travel, Other }
public enum CaseEventType { Hearing, Discovery, DetentionReview, JudicialControlReview, Other }
