using Microsoft.AspNetCore.Identity;
using TableReserve.Core.Entities;
using TableReserve.Core.Exceptions;
using TableReserve.Core.Interfaces;

namespace TableReserve.Core.Services;

public class AuthService : IAuthService
{
    private readonly IRepository<AppUser> _users;
    private readonly IPasswordHasher<AppUser> _hasher;

    public AuthService(IRepository<AppUser> users, IPasswordHasher<AppUser> hasher)
    {
        _users = users;
        _hasher = hasher;
    }

    public async Task<AppUser> RegisterDinerAsync(string email, string fullName, string password)
    {
        email = email.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(fullName)) throw new BookingException("Please enter your name.");
        if (password.Length < 8) throw new BookingException("Password must be at least 8 characters.");

        var existing = await _users.ListAsync(u => u.Email == email);
        if (existing.Count > 0) throw new BookingException("An account with that email already exists.");

        // Self-registration only ever creates diners; managers and admins are created by an admin.
        var user = new AppUser { Email = email, FullName = fullName.Trim(), Role = Roles.Diner };
        user.PasswordHash = _hasher.HashPassword(user, password);

        await _users.AddAsync(user);
        await _users.SaveChangesAsync();
        return user;
    }

    public async Task<AppUser?> ValidateAsync(string email, string password)
    {
        email = email.Trim().ToLowerInvariant();
        var user = (await _users.ListAsync(u => u.Email == email)).FirstOrDefault();
        if (user is null) return null;

        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, password);
        return result == PasswordVerificationResult.Failed ? null : user;
    }
}
