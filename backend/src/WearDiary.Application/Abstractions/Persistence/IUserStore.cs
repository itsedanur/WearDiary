using WearDiary.Domain.Entities;
using WearDiary.Domain.Enums;

namespace WearDiary.Application.Abstractions.Persistence;

public sealed record BlockedUserSummary(
    Guid UserId,
    string Username,
    string DisplayName,
    DateTimeOffset BlockedAtUtc);

public sealed record ConsentSnapshot(ConsentType Type, bool Granted, string DocumentVersion, DateTimeOffset RecordedAtUtc, DateTimeOffset? WithdrawnAtUtc);

public interface IUserStore
{
    Task<List<ConsentSnapshot>> GetConsentsAsync(Guid userId, CancellationToken cancellationToken);
    Task<User?> GetUserWithDetailsByIdAsync(Guid userId, CancellationToken cancellationToken);
    Task<User?> GetUserWithDetailsByUsernameAsync(string normalizedUsername, CancellationToken cancellationToken);
    Task<bool> IsUsernameTakenByOtherAsync(string normalizedUsername, Guid? excludeUserId, CancellationToken cancellationToken);

    Task<IReadOnlyList<UserStylePreference>> GetPreferencesAsync(Guid userId, CancellationToken cancellationToken);
    Task ReplacePreferencesAsync(Guid userId, StylePreferenceCategory category, IReadOnlyCollection<string> values, DateTimeOffset utcNow, CancellationToken cancellationToken);

    Task<bool> IsBlockedEitherWayAsync(Guid firstUserId, Guid secondUserId, CancellationToken cancellationToken);
    Task<bool> HasBlockAsync(Guid blockerId, Guid blockedId, CancellationToken cancellationToken);
    Task AddBlockAsync(UserBlock block, CancellationToken cancellationToken);
    Task<bool> RemoveBlockAsync(Guid blockerId, Guid blockedId, CancellationToken cancellationToken);
    Task<IReadOnlyList<BlockedUserSummary>> ListBlockedUsersAsync(Guid blockerId, CancellationToken cancellationToken);

    Task<List<AccountDeletionRequest>> PendingDeletionsAsync(DateTimeOffset before, CancellationToken cancellationToken);
    Task AddDeletionRequestAsync(AccountDeletionRequest request, CancellationToken cancellationToken);
    Task PurgeUserTokensAndPreferencesAsync(Guid userId, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
