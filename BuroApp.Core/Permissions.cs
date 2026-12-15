using BuroApp.Core.Entities;

namespace BuroApp.Core;

public static class Permissions
{
    public static bool CanManageUsers(UserRole r) => r == UserRole.PartnerLawyer;
    public static bool CanViewAccounting(UserRole r) => r is UserRole.PartnerLawyer or UserRole.Accountant or UserRole.Lawyer;
    public static bool CanEditAccounting(UserRole r) => r is UserRole.PartnerLawyer or UserRole.Accountant;
    public static bool CanEditCases(UserRole r) => r != UserRole.Intern;
}