using Microsoft.EntityFrameworkCore;
using Npgsql;
using WearDiary.Application.Abstractions.Persistence;
using WearDiary.Application.Common.Errors;
using WearDiary.Domain.Entities;
using WearDiary.Domain.Enums;

namespace WearDiary.Infrastructure.Persistence.Stores;

internal sealed class EfUserStore(WearDiaryDbContext db) : IUserStore
{
    public Task<List<ConsentSnapshot>> GetConsentsAsync(Guid userId, CancellationToken cancellationToken) =>
        db.UserConsents.Where(c => c.UserId == userId)
            .Select(c => new ConsentSnapshot(c.ConsentType, c.Granted, c.DocumentVersion, c.RecordedAtUtc, c.WithdrawnAtUtc))
            .ToListAsync(cancellationToken);

    public Task<User?> GetUserWithDetailsByIdAsync(Guid userId, CancellationToken cancellationToken) =>
        db.Users
            .Include(u => u.Profile)
            .Include(u => u.Settings)
            .Include(u => u.PrivacySettings)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

    public Task<User?> GetUserWithDetailsByUsernameAsync(string normalizedUsername, CancellationToken cancellationToken) =>
        db.Users
            .Include(u => u.Profile)
            .Include(u => u.Settings)
            .Include(u => u.PrivacySettings)
            .FirstOrDefaultAsync(u => u.UsernameNormalized == normalizedUsername, cancellationToken);

    public Task<bool> IsUsernameTakenByOtherAsync(
        string normalizedUsername,
        Guid? excludeUserId,
        CancellationToken cancellationToken) =>
        db.Users.AnyAsync(
            u => u.UsernameNormalized == normalizedUsername && (!excludeUserId.HasValue || u.Id != excludeUserId.Value),
            cancellationToken);

    public async Task<IReadOnlyList<UserStylePreference>> GetPreferencesAsync(
        Guid userId,
        CancellationToken cancellationToken) =>
        await db.UserStylePreferences
            .Where(p => p.UserId == userId)
            .OrderBy(p => p.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    public async Task ReplacePreferencesAsync(
        Guid userId,
        StylePreferenceCategory category,
        IReadOnlyCollection<string> values,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken)
    {
        var existing = await db.UserStylePreferences
            .Where(p => p.UserId == userId && p.Category == category)
            .ToListAsync(cancellationToken);

        db.UserStylePreferences.RemoveRange(existing);

        foreach (var value in values)
        {
            db.UserStylePreferences.Add(UserStylePreference.Create(userId, category, value, utcNow));
        }
    }

    public Task<bool> IsBlockedEitherWayAsync(
        Guid firstUserId,
        Guid secondUserId,
        CancellationToken cancellationToken) =>
        db.UserBlocks.AnyAsync(
            b => (b.BlockerId == firstUserId && b.BlockedId == secondUserId) ||
                 (b.BlockerId == secondUserId && b.BlockedId == firstUserId),
            cancellationToken);

    public Task<bool> HasBlockAsync(Guid blockerId, Guid blockedId, CancellationToken cancellationToken) =>
        db.UserBlocks.AnyAsync(b => b.BlockerId == blockerId && b.BlockedId == blockedId, cancellationToken);

    public Task AddBlockAsync(UserBlock block, CancellationToken cancellationToken)
    {
        db.UserBlocks.Add(block);
        return Task.CompletedTask;
    }

    public async Task<bool> RemoveBlockAsync(Guid blockerId, Guid blockedId, CancellationToken cancellationToken)
    {
        var existing = await db.UserBlocks
            .FirstOrDefaultAsync(b => b.BlockerId == blockerId && b.BlockedId == blockedId, cancellationToken);

        if (existing is null)
        {
            return false;
        }

        db.UserBlocks.Remove(existing);
        return true;
    }

    public async Task<IReadOnlyList<BlockedUserSummary>> ListBlockedUsersAsync(
        Guid blockerId,
        CancellationToken cancellationToken)
    {
        return await (
            from block in db.UserBlocks
            join target in db.Users on block.BlockedId equals target.Id
            join profile in db.UserProfiles on target.Id equals profile.UserId
            where block.BlockerId == blockerId && target.Status == AccountStatus.Active
            orderby block.CreatedAtUtc descending
            select new BlockedUserSummary(target.Id, target.Username, profile.DisplayName, block.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public Task<List<AccountDeletionRequest>> PendingDeletionsAsync(DateTimeOffset before, CancellationToken cancellationToken) =>
        db.AccountDeletionRequests.Where(r => r.Status == AccountDeletionStatus.Pending && r.RequestedAtUtc < before)
            .OrderBy(r => r.RequestedAtUtc).Take(50).ToListAsync(cancellationToken);

    public Task AddDeletionRequestAsync(AccountDeletionRequest request, CancellationToken cancellationToken)
    {
        db.AccountDeletionRequests.Add(request);
        return Task.CompletedTask;
    }

    public async Task PurgeUserTokensAndPreferencesAsync(Guid userId, CancellationToken cancellationToken)
    {
        var prefs = await db.UserStylePreferences.Where(p => p.UserId == userId).ToListAsync(cancellationToken);
        var verifications = await db.EmailVerificationTokens.Where(t => t.UserId == userId).ToListAsync(cancellationToken);
        var resets = await db.PasswordResetTokens.Where(t => t.UserId == userId).ToListAsync(cancellationToken);
        var externalLogins = await db.ExternalLogins.Where(e => e.UserId == userId).ToListAsync(cancellationToken);
        var blocks = await db.UserBlocks.Where(b => b.BlockerId == userId || b.BlockedId == userId).ToListAsync(cancellationToken);

        db.RefreshTokens.RemoveRange(await db.RefreshTokens.Where(t => t.UserId == userId).ToListAsync(cancellationToken));
        db.UserConsents.RemoveRange(await db.UserConsents.Where(t => t.UserId == userId).ToListAsync(cancellationToken));
        db.UserStylePreferences.RemoveRange(prefs);
        db.EmailVerificationTokens.RemoveRange(verifications);
        db.PasswordResetTokens.RemoveRange(resets);
        db.ExternalLogins.RemoveRange(externalLogins);
        db.UserBlocks.RemoveRange(blocks);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ApplicationLayerException(AppErrorCode.Conflict, "user.concurrent_change", "Reload before retrying.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ApplicationLayerException(AppErrorCode.Conflict, "user.conflict", "A conflicting unique record already exists.");
        }
    }
}
