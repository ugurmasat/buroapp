using BuroApp.Core.Entities;

namespace BuroApp.Core;

public static class InstallmentCalculator
{
    public static InstallmentStatus DetermineStatus(decimal amount, decimal paid, DateOnly dueDate, DateOnly today)
    {
        if (paid >= amount) return InstallmentStatus.Paid;
        if (paid > 0) return InstallmentStatus.Partial;
        return dueDate < today ? InstallmentStatus.Overdue : InstallmentStatus.Pending;
    }
}