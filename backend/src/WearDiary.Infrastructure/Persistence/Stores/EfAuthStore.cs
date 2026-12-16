using Microsoft.EntityFrameworkCore;
using Npgsql;
using WearDiary.Application.Abstractions.Persistence;
using WearDiary.Application.Common.Errors;
using WearDiary.Domain.Entities;
using WearDiary.Domain.Enums;

namespace WearDiary.Infrastructure.Persistence.Stores;

internal sealed class EfAuthStore(WearDiaryDbContext db) : IAuthStore
{
    public Task<User?> FindUserByIdAsync(Guid userId, CancellationToken cancellationToken) =>
        db.Users
            .Include(u => u.Profile)
            .Include(u => u.Settings)
            .Include(u => u.PrivacySettings)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

    public Task<User?> FindUserByEmailAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        db.Users
            .Include(u => u.Profile)
            .Include(u => u.Settings)
            .Include(u => u.PrivacySettings)
            .FirstOrDefaultAsync(u => u.EmailNormalized == normalizedEmail, cancellationToken);

    public Task<User?> FindUserByUsernameAsync(string normalizedUsername, CancellationToken cancellationToken) =>
        db.Users
            .Include(u => u.Profile)
            .Include(u => u.Settings)
            .Include(u => u.PrivacySettings)
            .FirstOrDefaultAsync(u => u.UsernameNormalized == normalizedUsername, cancellationToken);

    public Task<User?> FindUserByExternalLoginAsync(
        ExternalAuthProvider provider,
        string subject,
        CancellationToken cancellationToken) =>
        db.Users
            .Include(u => u.Profile)
            .Include(u => u.Settings)
            .Include(u => u.PrivacySettings)
            .Where(u => u.ExternalLogins.Any(e => e.Provider == provider && e.ProviderSubject == subject))
            .FirstOrDefaultAsync(cancellationToken);

    public Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        db.Users.AnyAsync(u => u.EmailNormalized == normalizedEmail, cancellationToken);

    public Task<bool> UsernameExistsAsync(string normalizedUsername, CancellationToken cancellationToken) =>
        db.Users.AnyAsync(u => u.UsernameNormalized == normalizedUsername, cancellationToken);

    public Task AddUserAsync(User user, CancellationToken cancellationToken)
    {
        db.Users.Add(user);
        return Task.CompletedTask;
    }

    public Task AddExternalLoginAsync(ExternalLogin externalLogin, CancellationToken cancellationToken)
    {
        db.ExternalLogins.Add(externalLogin);
        return Task.CompletedTask;
    }

    public Task AddRefreshTokenAsync(RefreshToken refreshToken, CancellationToken cancellationToken)
    {
        db.RefreshTokens.Add(refreshToken);
        return Task.CompletedTask;
    }

    public Task<RefreshToken?> FindRefreshTokenByHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

    public async Task<IReadOnlyList<RefreshToken>> GetRefreshTokensByFamilyAsync(
        Guid familyId,
        CancellationToken cancellationToken) =>
        await db.RefreshTokens.Where(t => t.FamilyId == familyId).ToListAsync(cancellationToken);

    public async Task RevokeAllActiveRefreshTokensAsync(
        Guid userId,
        string reason,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken)
    {
        var activeTokens = await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var token in activeTokens)
        {
            token.Revoke(reason, utcNow);
        }
    }

    public Task AddEmailVerificationTokenAsync(EmailVerificationToken token, CancellationToken cancellationToken)
    {
        db.EmailVerificationTokens.Add(token);
        return Task.CompletedTask;
    }

    public Task<EmailVerificationToken?> FindEmailVerificationTokenByHashAsync(
        string tokenHash,
        CancellationToken cancellationToken) =>
        db.EmailVerificationTokens.FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

    public Task<EmailVerificationToken?> GetLatestEmailVerificationTokenAsync(
        Guid userId,
        CancellationToken cancellationToken) =>
        db.EmailVerificationTokens
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task InvalidateActiveEmailVerificationTokensAsync(
        Guid userId,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken)
    {
        var active = await db.EmailVerificationTokens
            .Where(t => t.UserId == userId && t.UsedAtUtc == null && t.InvalidatedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var token in active)
        {
            token.Invalidate(utcNow);
        }
    }

    public Task AddPasswordResetTokenAsync(PasswordResetToken token, CancellationToken cancellationToken)
    {
        db.PasswordResetTokens.Add(token);
        return Task.CompletedTask;
    }

    public Task<PasswordResetToken?> FindPasswordResetTokenByHashAsync(
        string tokenHash,
        CancellationToken cancellationToken) =>
        db.PasswordResetTokens.FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

    public async Task InvalidateActivePasswordResetTokensAsync(
        Guid userId,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken)
    {
        var active = await db.PasswordResetTokens
            .Where(t => t.UserId == userId && t.UsedAtUtc == null && t.InvalidatedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var token in active)
        {
            token.Invalidate(utcNow);
        }
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException conflict)
        {
            foreach (var token in conflict.Entries.Select(e => e.Entity).OfType<RefreshToken>())
            {
                await db.RefreshTokens.Where(t => t.FamilyId == token.FamilyId && t.RevokedAtUtc == null)
                    .ExecuteUpdateAsync(set => set.SetProperty(t => t.RevokedAtUtc, DateTimeOffset.UtcNow)
                        .SetProperty(t => t.RevokedReason, "ConcurrentReuse"), cancellationToken);
            }
            throw new ApplicationLayerException(
                AppErrorCode.Unauthorized,
                "auth.refresh_token_reused",
                "Session token was already rotated concurrently.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pgEx)
        {
            var code = pgEx.ConstraintName?.Contains("Email", StringComparison.OrdinalIgnoreCase) == true
                ? "auth.email_taken"
                : pgEx.ConstraintName?.Contains("Username", StringComparison.OrdinalIgnoreCase) == true
                    ? "auth.username_taken"
                    : "auth.conflict";

            throw new ApplicationLayerException(
                AppErrorCode.Conflict,
                code,
                "A conflicting unique record already exists.");
        }
    }
}
