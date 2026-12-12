using BuroApp.Core.Entities;

namespace BuroApp.Core;

public static class Permissions
{
    public static bool CanManageUsers(UserRole r) => r == UserRole.PartnerLawyer;
    public static bool CanSeeAccounting(UserRole r) => r is UserRole.PartnerLawyer or UserRole.Accountant;
}