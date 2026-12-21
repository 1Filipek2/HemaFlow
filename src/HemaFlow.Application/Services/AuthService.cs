using HemaFlow.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HemaFlow.Application.Services;

public sealed record AuthenticatedUser(int Id, string Email, UserRole Role, int? BloodEstablishmentId,
    int? HospitalId);

public sealed class AuthService(IHemaFlowDbContext db, IPasswordHasher<UserAccount> hasher)
{
    public async Task<AuthenticatedUser> VerifyAsync(string email, string password, CancellationToken ct)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var account = await db.UserAccounts.AsNoTracking().FirstOrDefaultAsync(a => a.Email == normalized, ct);
        if (account is null || !PasswordMatches(account, password)) throw new InvalidCredentialsException();

        return new AuthenticatedUser(account.Id, account.Email, account.Role, account.BloodEstablishmentId,
            account.HospitalId);
    }

    private bool PasswordMatches(UserAccount account, string password) =>
        hasher.VerifyHashedPassword(account, account.PasswordHash, password) != PasswordVerificationResult.Failed;
}