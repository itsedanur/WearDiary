using FluentValidation;
using WearDiary.Application.Abstractions.Auth;
using WearDiary.Application.Abstractions.Clock;
using WearDiary.Application.Abstractions.Email;
using WearDiary.Application.Abstractions.Persistence;
using WearDiary.Application.Abstractions.Security;
using WearDiary.Application.Abstractions.Storage;
using WearDiary.Application.Features.Users;
using WearDiary.Domain.Entities;
using WearDiary.Domain.Enums;
using WearDiary.Domain.ValueObjects;

namespace WearDiary.Application.Tests;

public sealed class UserAccountServiceReliabilityTests
{
    private sealed class FixedClock(DateTimeOffset utcNow) : IDateTimeProvider
    {
        public DateTimeOffset UtcNow { get; set; } = utcNow;
    }

    private sealed class UserStore(User user) : IUserStore
    {
        public int SaveChangesCount { get; private set; }
        public int PurgeCount { get; private set; }
        private bool _purgePending;
        private (AccountStatus Status, string Email, string Username, string? PasswordHash, AccountDeletionStatus ReqStatus, DateTimeOffset? ReqCompleted)? _snapshot;
        public Exception? SaveException { get; set; }
        public bool FailSave { get => SaveException is not null; set => SaveException = value ? new IOException("database write failed") : null; }
        public List<AccountDeletionRequest> Requests { get; } = [];

        public Task<User?> GetUserWithDetailsByIdAsync(Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult<User?>(user);

        public Task<List<AccountDeletionRequest>> PendingDeletionsAsync(DateTimeOffset before, CancellationToken cancellationToken) =>
            Task.FromResult(Requests.Where(r => r.Status == AccountDeletionStatus.Pending && r.RequestedAtUtc < before).ToList());

        public Task AddDeletionRequestAsync(AccountDeletionRequest request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return Task.CompletedTask;
        }

        public Task PurgeUserTokensAndPreferencesAsync(Guid userId, CancellationToken cancellationToken)
        {
            _purgePending = true;
            var req = Requests.Single(r => r.UserId == userId);
            _snapshot = (user.Status, user.Email, user.Username, user.PasswordHash, req.Status, req.CompletedAtUtc);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            SaveChangesCount++;
            if (SaveException is not null)
            {
                if (_snapshot is { } s)
                {
                    // emulate transaction rollback for in-memory test double
                    typeof(User).GetProperty(nameof(User.Status))!.SetValue(user, s.Status);
                    typeof(User).GetProperty(nameof(User.Email))!.SetValue(user, s.Email);
                    typeof(User).GetProperty(nameof(User.Username))!.SetValue(user, s.Username);
                    typeof(User).GetProperty(nameof(User.PasswordHash))!.SetValue(user, s.PasswordHash);
                    typeof(AccountDeletionRequest).GetProperty(nameof(AccountDeletionRequest.Status))!.SetValue(Requests.Single(r => r.UserId == user.Id), s.ReqStatus);
                    typeof(AccountDeletionRequest).GetProperty(nameof(AccountDeletionRequest.CompletedAtUtc))!.SetValue(Requests.Single(r => r.UserId == user.Id), s.ReqCompleted);
                }
                _purgePending = false;
                return Task.FromException(SaveException);
            }
            if (_purgePending) { PurgeCount++; _purgePending = false; }
            return Task.CompletedTask;
        }

        public Task<List<ConsentSnapshot>> GetConsentsAsync(Guid userId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<User?> GetUserWithDetailsByUsernameAsync(string normalizedUsername, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<bool> IsUsernameTakenByOtherAsync(string normalizedUsername, Guid? excludeUserId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<IReadOnlyList<UserStylePreference>> GetPreferencesAsync(Guid userId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task ReplacePreferencesAsync(Guid userId, StylePreferenceCategory category, IReadOnlyCollection<string> values, DateTimeOffset utcNow, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<bool> IsBlockedEitherWayAsync(Guid firstUserId, Guid secondUserId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<bool> HasBlockAsync(Guid blockerId, Guid blockedId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task AddBlockAsync(UserBlock block, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<bool> RemoveBlockAsync(Guid blockerId, Guid blockedId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<IReadOnlyList<BlockedUserSummary>> ListBlockedUsersAsync(Guid blockerId, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class AuthStore : IAuthStore
    {
        public int RevokeCount { get; private set; }

        public Task RevokeAllActiveRefreshTokensAsync(Guid userId, string reason, DateTimeOffset utcNow, CancellationToken cancellationToken)
        {
            RevokeCount++;
            return Task.CompletedTask;
        }

        public Task<User?> FindUserByIdAsync(Guid userId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<User?> FindUserByEmailAsync(string normalizedEmail, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<User?> FindUserByUsernameAsync(string normalizedUsername, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<User?> FindUserByExternalLoginAsync(ExternalAuthProvider provider, string subject, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<bool> UsernameExistsAsync(string normalizedUsername, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task AddUserAsync(User user, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task AddExternalLoginAsync(ExternalLogin externalLogin, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task AddRefreshTokenAsync(RefreshToken refreshToken, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<RefreshToken?> FindRefreshTokenByHashAsync(string tokenHash, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<IReadOnlyList<RefreshToken>> GetRefreshTokensByFamilyAsync(Guid familyId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task AddEmailVerificationTokenAsync(EmailVerificationToken token, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<EmailVerificationToken?> FindEmailVerificationTokenByHashAsync(string tokenHash, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<EmailVerificationToken?> GetLatestEmailVerificationTokenAsync(Guid userId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task InvalidateActiveEmailVerificationTokensAsync(Guid userId, DateTimeOffset utcNow, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task AddPasswordResetTokenAsync(PasswordResetToken token, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<PasswordResetToken?> FindPasswordResetTokenByHashAsync(string tokenHash, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task InvalidateActivePasswordResetTokensAsync(Guid userId, DateTimeOffset utcNow, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task SaveChangesAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class PasswordService : IPasswordHashingService
    {
        public void PerformDummyVerification(string password) { }
        public string HashPassword(User user, string plainPassword) => "hash:" + plainPassword;
        public bool VerifyPassword(User user, string hashedPassword, string providedPassword) => providedPassword == "correct";
    }

    private sealed class IdentityVerifier : IExternalAuthVerifier
    {
        public bool IsConfigured(ExternalAuthProvider provider) => false;
        public Task<VerifiedExternalIdentity> VerifyGoogleAsync(string idToken, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<VerifiedExternalIdentity> VerifyAppleAsync(string identityToken, string? rawNonce, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class AuthorizationService : IResourceAuthorizationService
    {
        public Task<bool> IsBlockedEitherWayAsync(Guid firstUserId, Guid secondUserId, CancellationToken cancellationToken) => Task.FromResult(false);
        public Task<bool> CanViewUserProfileAsync(Guid? viewerUserId, User targetUser, CancellationToken cancellationToken) => Task.FromResult(true);
    }

    private sealed class MediaStorage : IMediaStorageService
    {
        public Dictionary<string, byte[]> Objects { get; } = new(StringComparer.Ordinal);
        public string? FailUploadKeyContains { get; set; }
        public bool FailDelete { get; set; }

        public Task<bool> IsHealthyAsync(CancellationToken cancellationToken) => Task.FromResult(true);

        public Task UploadPrivateAsync(string storageKey, byte[] content, string contentType, CancellationToken cancellationToken)
        {
            if (FailUploadKeyContains is not null && storageKey.Contains(FailUploadKeyContains, StringComparison.Ordinal))
                return Task.FromException(new IOException("thumbnail upload failed"));
            Objects[storageKey] = content;
            return Task.CompletedTask;
        }

        public Task<StoredMediaObject?> OpenReadPrivateAsync(string storageKey, CancellationToken cancellationToken) =>
            Task.FromResult<StoredMediaObject?>(Objects.TryGetValue(storageKey, out var content)
                ? new StoredMediaObject(new MemoryStream(content), "image/jpeg")
                : null);

        public Task DeleteIfExistsAsync(string storageKey, CancellationToken cancellationToken)
        {
            if (FailDelete)
                return Task.FromException(new IOException("storage delete failed"));
            Objects.Remove(storageKey);
            return Task.CompletedTask;
        }
    }

    private sealed class ImageSanitizer : IImageSanitizerService
    {
        public Task<ProcessedImageResult> SanitizeAvatarAsync(Stream inputStream, string declaredContentType, long contentLength, CancellationToken cancellationToken) =>
            Task.FromResult(new ProcessedImageResult([1, 2, 3], [4, 5], "image/jpeg", 2, 2));
    }

    private sealed class EmailSender : IEmailSender
    {
        public Task SendEmailVerificationAsync(string toEmail, string displayName, string verificationToken, string preferredLanguage, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task SendPasswordResetAsync(string toEmail, string displayName, string resetToken, string preferredLanguage, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task SendPasswordChangedNoticeAsync(string toEmail, string displayName, string preferredLanguage, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private static readonly DateTimeOffset Now = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);

    private static User CreateUser() => User.CreateWithPassword(
        EmailAddress.Create("reliability@example.org"),
        Username.Create("reliabilityuser"),
        "hash",
        "Test",
        null,
        "en",
        "UTC",
        Now);

    private static UserAccountService CreateService(
        User user,
        UserStore store,
        AuthStore auth,
        MediaStorage media,
        FixedClock clock) => new(
            store,
            auth,
            new PasswordService(),
            new IdentityVerifier(),
            new AuthorizationService(),
            media,
            new ImageSanitizer(),
            new EmailSender(),
            clock,
            new UpdateProfileRequestValidator(),
            new UpdateSettingsRequestValidator(),
            new ChangePasswordRequestValidator(),
            new DeleteAccountRequestValidator());

    [Fact]
    public async Task UploadAvatar_RemovesFullObjectWhenThumbnailUploadFails()
    {
        var now = Now;
        var user = CreateUser();
        user.Profile.SetAvatar("avatars/old-full.jpg", "avatars/old-thumb.jpg", now);
        var store = new UserStore(user);
        var media = new MediaStorage
        {
            Objects = { ["avatars/old-full.jpg"] = [1], ["avatars/old-thumb.jpg"] = [2] },
            FailUploadKeyContains = "-thumb.jpg"
        };
        var service = CreateService(user, store, new AuthStore(), media, new FixedClock(now));

        await Assert.ThrowsAsync<IOException>(() => service.UploadAvatarAsync(
            user.Id, new MemoryStream([9]), "image/jpeg", 1, CancellationToken.None));

        Assert.Equal(["avatars/old-full.jpg", "avatars/old-thumb.jpg"], media.Objects.Keys.Order().ToArray());
        Assert.Equal("avatars/old-full.jpg", user.Profile.AvatarStorageKey);
        Assert.Equal(0, store.SaveChangesCount);
    }

    [Fact]
    public async Task UploadAvatar_KeepsNewObjectsWhenCommitResultIsAmbiguous()
    {
        var now = Now;
        var user = CreateUser();
        user.Profile.SetAvatar("avatars/old-full.jpg", "avatars/old-thumb.jpg", now);
        var store = new UserStore(user) { FailSave = true };
        var media = new MediaStorage
        {
            Objects = { ["avatars/old-full.jpg"] = [1], ["avatars/old-thumb.jpg"] = [2] }
        };
        var service = CreateService(user, store, new AuthStore(), media, new FixedClock(now));

        await Assert.ThrowsAsync<IOException>(() => service.UploadAvatarAsync(
            user.Id, new MemoryStream([9]), "image/jpeg", 1, CancellationToken.None));

        Assert.Contains("avatars/old-full.jpg", media.Objects.Keys);
        Assert.Contains("avatars/old-thumb.jpg", media.Objects.Keys);
        Assert.Equal(4, media.Objects.Count);
        Assert.Equal(1, store.SaveChangesCount);
    }

    [Fact]
    public async Task UploadAvatar_KeepsNewObjectsWhenOldObjectCleanupFails()
    {
        var now = Now;
        var user = CreateUser();
        user.Profile.SetAvatar("avatars/old-full.jpg", "avatars/old-thumb.jpg", now);
        var store = new UserStore(user);
        var media = new MediaStorage
        {
            Objects = { ["avatars/old-full.jpg"] = [1], ["avatars/old-thumb.jpg"] = [2] },
            FailDelete = true
        };
        var service = CreateService(user, store, new AuthStore(), media, new FixedClock(now));

        var result = await service.UploadAvatarAsync(
            user.Id, new MemoryStream([9]), "image/jpeg", 1, CancellationToken.None);

        Assert.NotNull(user.Profile.AvatarStorageKey);
        Assert.NotNull(user.Profile.AvatarThumbnailStorageKey);
        Assert.Contains(user.Profile.AvatarStorageKey, media.Objects.Keys);
        Assert.Contains(user.Profile.AvatarThumbnailStorageKey, media.Objects.Keys);
        Assert.Contains("avatars/old-full.jpg", media.Objects.Keys);
        Assert.Contains("avatars/old-thumb.jpg", media.Objects.Keys);
        Assert.Equal(1, store.SaveChangesCount);
        Assert.Equal($"/api/v1/users/{user.Id}/avatar/media?kind=full&v={user.PrivacySettings.MediaAccessVersion}", result.AvatarUrl);
    }

    [Fact]
    public async Task UploadAvatar_ConcurrentUpdateConflictRemovesNewObjectsAndPreservesPreviousAvatar()
    {
        var now = Now;
        var user = CreateUser();
        user.Profile.SetAvatar("avatars/old-full.jpg", "avatars/old-thumb.jpg", now);
        var store = new UserStore(user)
        {
            SaveException = new WearDiary.Application.Common.Errors.ApplicationLayerException(
                WearDiary.Application.Common.Errors.AppErrorCode.Conflict,
                "user.concurrent_change",
                "Reload before retrying.")
        };
        var media = new MediaStorage { Objects = { ["avatars/old-full.jpg"] = [1], ["avatars/old-thumb.jpg"] = [2] } };
        var service = CreateService(user, store, new AuthStore(), media, new FixedClock(now));

        var ex = await Assert.ThrowsAsync<WearDiary.Application.Common.Errors.ApplicationLayerException>(() => service.UploadAvatarAsync(
            user.Id, new MemoryStream([9]), "image/jpeg", 1, CancellationToken.None));

        Assert.Equal(WearDiary.Application.Common.Errors.AppErrorCode.Conflict, ex.ErrorCode);
        Assert.Equal(["avatars/old-full.jpg", "avatars/old-thumb.jpg"], media.Objects.Keys.Order().ToArray());
        Assert.Equal(1, store.SaveChangesCount);
    }

    [Fact]
    public async Task ResumePendingDeletions_RetriesAfterStorageFailureAndCompletesWithoutLeavingPersonalData()
    {
        var now = Now;
        var user = CreateUser();
        user.Profile.SetAvatar("avatars/pending-full.jpg", "avatars/pending-thumb.jpg", now);
        user.MarkPendingDeletion(now.AddMinutes(-10));
        var originalEmail = user.Email;
        var originalUsername = user.Username;
        var request = AccountDeletionRequest.Request(user.Id, now.AddMinutes(-10), "retry");
        var store = new UserStore(user);
        store.Requests.Add(request);
        var media = new MediaStorage
        {
            Objects = { ["avatars/pending-full.jpg"] = [1], ["avatars/pending-thumb.jpg"] = [2] },
            FailDelete = true
        };
        var clock = new FixedClock(now);
        var service = CreateService(user, store, new AuthStore(), media, clock);

        await Assert.ThrowsAsync<IOException>(() => service.ResumePendingDeletionsAsync(CancellationToken.None));

        Assert.Equal(AccountStatus.PendingDeletion, user.Status);
        Assert.Equal(AccountDeletionStatus.Pending, request.Status);
        Assert.Equal(originalEmail, user.Email);
        Assert.Equal(originalUsername, user.Username);
        Assert.Equal(0, store.PurgeCount);

        media.FailDelete = false;
        clock.UtcNow = now.AddMinutes(1);
        await service.ResumePendingDeletionsAsync(CancellationToken.None);

        Assert.Equal(AccountStatus.Deleted, user.Status);
        Assert.Equal(AccountDeletionStatus.Completed, request.Status);
        Assert.StartsWith("deleted-", user.Email, StringComparison.Ordinal);
        Assert.StartsWith("deleted_", user.Username, StringComparison.Ordinal);
        Assert.Null(user.PasswordHash);
        Assert.Empty(media.Objects);
        Assert.Equal(1, store.PurgeCount);
        Assert.Equal(1, store.SaveChangesCount);
    }

    [Fact]
    public async Task ResumePendingDeletions_DoesNotPurgeWhenDatabaseSaveFails()
    {
        var now = Now;
        var user = CreateUser();
        user.Profile.SetAvatar("avatars/pending-full.jpg", "avatars/pending-thumb.jpg", now);
        user.MarkPendingDeletion(now.AddMinutes(-10));
        var request = AccountDeletionRequest.Request(user.Id, now.AddMinutes(-10), "retry");
        var store = new UserStore(user) { FailSave = true };
        store.Requests.Add(request);
        var media = new MediaStorage { Objects = { ["avatars/pending-full.jpg"] = [1], ["avatars/pending-thumb.jpg"] = [2] } };
        var service = CreateService(user, store, new AuthStore(), media, new FixedClock(now));

        await Assert.ThrowsAsync<IOException>(() => service.ResumePendingDeletionsAsync(CancellationToken.None));

        Assert.Equal(AccountStatus.PendingDeletion, user.Status);
        Assert.Equal(AccountDeletionStatus.Pending, request.Status);
        Assert.Empty(media.Objects);
        Assert.Equal(0, store.PurgeCount);
        Assert.Equal(1, store.SaveChangesCount);
    }

    [Fact]
    public async Task ResumePendingDeletions_IsIdempotentAfterCompletion()
    {
        var now = Now;
        var user = CreateUser();
        user.Profile.SetAvatar("avatars/pending-full.jpg", "avatars/pending-thumb.jpg", now);
        user.MarkPendingDeletion(now.AddMinutes(-10));
        var request = AccountDeletionRequest.Request(user.Id, now.AddMinutes(-10), "retry");
        var store = new UserStore(user);
        store.Requests.Add(request);
        var media = new MediaStorage { Objects = { ["avatars/pending-full.jpg"] = [1], ["avatars/pending-thumb.jpg"] = [2] } };
        var service = CreateService(user, store, new AuthStore(), media, new FixedClock(now));

        await service.ResumePendingDeletionsAsync(CancellationToken.None);
        await service.ResumePendingDeletionsAsync(CancellationToken.None);

        Assert.Equal(AccountStatus.Deleted, user.Status);
        Assert.Equal(AccountDeletionStatus.Completed, request.Status);
        Assert.Equal(1, store.PurgeCount);
        Assert.Equal(1, store.SaveChangesCount);
        Assert.Empty(media.Objects);
    }

    [Fact]
    public async Task DeleteAccount_WhenAlreadyPendingDeletion_IsRejected()
    {
        var now = Now;
        var user = CreateUser();
        user.MarkPendingDeletion(now.AddMinutes(-1));
        var store = new UserStore(user);
        var service = CreateService(user, store, new AuthStore(), new MediaStorage(), new FixedClock(now));

        await Assert.ThrowsAsync<WearDiary.Domain.Exceptions.DomainException>(() =>
            service.DeleteAccountAsync(user.Id, new DeleteAccountRequest("DELETE", "correct"), CancellationToken.None));

        Assert.Empty(store.Requests);
    }
}
