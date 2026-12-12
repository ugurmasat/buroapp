using BuroApp.Core.Entities;
using BuroApp.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace BuroApp.Data;

public class AuthService
{
    private readonly BuroDbContext _db;

    public AuthService(BuroDbContext db) => _db = db;

    // Hiç kullanıcı yoksa ilk yöneticiyi oluşturur
    public async Task<bool> CreateFirstAdminAsync(string username, string fullName, string password)
    {
        if (await _db.Users.AnyAsync()) return false;

        _db.Users.Add(new AppUser
        {
            Username = username.Trim(),
            FullName = fullName.Trim(),
            PasswordHash = PasswordService.Hash(password),
            Role = UserRole.PartnerLawyer
        });
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<AppUser?> LoginAsync(string username, string password)
    {
        var user = await _db.Users
            .FirstOrDefaultAsync(u => u.Username == username.Trim() && u.IsActive);

        if (user == null) return null;
        return PasswordService.Verify(password, user.PasswordHash) ? user : null;
    }

    public Task<bool> AnyUserAsync() => _db.Users.AnyAsync();
}