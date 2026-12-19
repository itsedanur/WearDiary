using FluentValidation;
using WearDiary.Application.Abstractions.Clock;
using WearDiary.Application.Abstractions.Persistence;
using WearDiary.Application.Abstractions.Security;
using WearDiary.Application.Abstractions.Storage;
using WearDiary.Application.Common.Errors;
using WearDiary.Application.Common.Validation;
using WearDiary.Domain.Entities;
using WearDiary.Domain.Enums;
using WearDiary.Domain.Exceptions;
using WearDiary.Domain.ValueObjects;

namespace WearDiary.Application.Features.Users;

public sealed class ResourceAuthorizationService(IUserStore userStore) : IResourceAuthorizationService
{
    public Task<bool> IsBlockedEitherWayAsync(Guid firstUserId, Guid secondUserId, CancellationToken cancellationToken) =>
        userStore.IsBlockedEitherWayAsync(firstUserId, secondUserId, cancellationToken);

    public async Task<bool> CanViewUserProfileAsync(
        Guid? viewerUserId,
        User targetUser,
        CancellationToken cancellationToken)
    {
        if (targetUser.Status != AccountStatus.Active)
        {
            return false;
        }

        if (viewerUserId.HasValue && viewerUserId.Value == targetUser.Id)
        {
            return true;
        }

        // Public visibility must NEVER grant access to blocked users; anonymous viewers cannot bypass blocking.
        if (!viewerUserId.HasValue)
        {
            return false;
        }

        if (await userStore.IsBlockedEitherWayAsync(viewerUserId.Value, targetUser.Id, cancellationToken))
        {
            return false;
        }

        // Phase 2 default-deny: Friendships & Follows launch in Phase 6, so only Public profiles are visible to other users right now.
        return targetUser.PrivacySettings.ProfileVisibility == VisibilityLevel.Public;
    }
}

public sealed record AccountExport(MyProfileResponse Profile, IReadOnlyList<ConsentSnapshot> Consents,
    IReadOnlyList<BlockedUserDto> BlockedUsers, DateTimeOffset ExportedAtUtc);

public sealed class UserAccountService(
    IUserStore userStore,
    IAuthStore authStore,
    IPasswordHashingService passwordHasher,
    WearDiary.Application.Abstractions.Auth.IExternalAuthVerifier identities,
    IResourceAuthorizationService authz,
    IMediaStorageService mediaStorage,
    IImageSanitizerService imageSanitizer,
    WearDiary.Application.Abstractions.Email.IEmailSender mail,
    IDateTimeProvider clock,
    IValidator<UpdateProfileRequest> profileValidator,
    IValidator<UpdateSettingsRequest> settingsValidator,
    IValidator<ChangePasswordRequest> changePasswordValidator,
    IValidator<DeleteAccountRequest> deleteAccountValidator)
{
    public async Task<AccountExport> ExportAsync(Guid userId, CancellationToken ct) =>
        new(await GetMeAsync(userId, ct), await userStore.GetConsentsAsync(userId, ct),
            await ListBlockedUsersAsync(userId, ct), clock.UtcNow);

    public async Task<MyProfileResponse> GetMeAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await LoadActiveUserOrThrowAsync(userId, cancellationToken);
        var prefs = await userStore.GetPreferencesAsync(userId, cancellationToken);
        return MapMyProfile(user, prefs);
    }

    public async Task<MyProfileResponse> UpdateMeAsync(
        Guid userId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        await profileValidator.ValidateAndThrowAppAsync(request, cancellationToken);
        var user = await LoadActiveUserOrThrowAsync(userId, cancellationToken);
        var utcNow = clock.UtcNow;

        if (request.Username is not null)
        {
            var newUsername = Username.Create(request.Username);
            if (await userStore.IsUsernameTakenByOtherAsync(newUsername.Normalized, user.Id, cancellationToken))
            {
                throw new ApplicationLayerException(AppErrorCode.Conflict, "auth.username_taken", "This username is already taken.");
            }
            user.UpdateUsername(newUsername, utcNow);
        }

        user.Profile.UpdateProfile(
            request.DisplayName,
            request.FirstName,
            request.LastName,
            request.Bio,
            request.City,
            utcNow);

        await userStore.SaveChangesAsync(cancellationToken);
        var prefs = await userStore.GetPreferencesAsync(userId, cancellationToken);
        return MapMyProfile(user, prefs);
    }

    public async Task<PublicUserProfileResponse> GetProfileByUsernameAsync(
        Guid viewerUserId,
        string rawUsername,
        CancellationToken cancellationToken)
    {
        var normalized = rawUsername.Trim().ToLowerInvariant();
        var target = await userStore.GetUserWithDetailsByUsernameAsync(normalized, cancellationToken);
        if (target is null)
        {
            throw new ApplicationLayerException(AppErrorCode.NotFound, "user.not_found", "Profile not found.");
        }

        var canView = await authz.CanViewUserProfileAsync(viewerUserId, target, cancellationToken);
        if (!canView)
        {
            // Return 404/403 consistently without leaking private details or block status
            throw new ApplicationLayerException(AppErrorCode.Forbidden, "privacy.access_denied", "You do not have permission to view this profile.");
        }

        var prefs = await userStore.GetPreferencesAsync(target.Id, cancellationToken);
        var styles = prefs
            .Where(p => p.Category == StylePreferenceCategory.Style)
            .Select(p => p.Value)
            .ToArray();

        return new PublicUserProfileResponse(
            target.Id,
            target.Username,
            target.Profile.DisplayName,
            target.Profile.Bio,
            target.Profile.City,
            BuildAvatarUrl(target, thumbnail: false),
            BuildAvatarUrl(target, thumbnail: true),
            styles,
            target.PrivacySettings.ProfileVisibility,
            target.CreatedAtUtc);
    }

    public async Task<UsernameAvailabilityResponse> CheckUsernameAvailabilityAsync(
        string rawUsername,
        Guid? currentUserId,
        CancellationToken cancellationToken)
    {
        try
        {
            var username = Username.Create(rawUsername);
            var taken = await userStore.IsUsernameTakenByOtherAsync(username.Normalized, currentUserId, cancellationToken);
            return new UsernameAvailabilityResponse(username.Value, !taken, taken ? "username.taken" : null);
        }
        catch (DomainException ex)
        {
            return new UsernameAvailabilityResponse(rawUsername.Trim(), false, ex.Code);
        }
    }

    public async Task<AvatarUploadResponse> UploadAvatarAsync(
        Guid userId,
        Stream fileStream,
        string contentType,
        long contentLength,
        CancellationToken cancellationToken)
    {
        var user = await LoadActiveUserOrThrowAsync(userId, cancellationToken);
        var processed = await imageSanitizer.SanitizeAvatarAsync(fileStream, contentType, contentLength, cancellationToken);

        var utcNow = clock.UtcNow;
        var versionGuid = Guid.NewGuid().ToString("N");
        var fullKey = $"avatars/{userId:N}/{versionGuid}-full.jpg";
        var thumbKey = $"avatars/{userId:N}/{versionGuid}-thumb.jpg";

        var oldFullKey = user.Profile.AvatarStorageKey;
        var oldThumbKey = user.Profile.AvatarThumbnailStorageKey;

        await mediaStorage.UploadPrivateAsync(fullKey, processed.SanitizedFullImage, processed.ContentType, cancellationToken);
        try
        {
            await mediaStorage.UploadPrivateAsync(thumbKey, processed.ThumbnailImage, processed.ContentType, cancellationToken);
        }
        catch
        {
            await TryDeleteMediaAsync(fullKey, cancellationToken);
            throw;
        }

        try
        {
            user.Profile.SetAvatar(fullKey, thumbKey, utcNow);
            user.PrivacySettings.BumpMediaAccessVersion(utcNow);
            await userStore.SaveChangesAsync(cancellationToken);
        }
        catch (ApplicationLayerException ex) when (ex.ErrorCode == AppErrorCode.Conflict)
        {
            await TryDeleteMediaAsync(fullKey, cancellationToken);
            await TryDeleteMediaAsync(thumbKey, cancellationToken);
            throw;
        }
        catch
        {
            // Belirsiz commit sonucu: yeni objeleri silme; DB commit olmuş olabilir.
            throw;
        }

        await TryDeleteMediaAsync(oldFullKey, cancellationToken, skip: fullKey);
        await TryDeleteMediaAsync(oldThumbKey, cancellationToken, skip: thumbKey);

        return new AvatarUploadResponse(
            BuildAvatarUrl(user, thumbnail: false)!,
            BuildAvatarUrl(user, thumbnail: true)!,
            user.PrivacySettings.MediaAccessVersion);
    }

    public async Task DeleteAvatarAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await LoadActiveUserOrThrowAsync(userId, cancellationToken);
        var oldFullKey = user.Profile.AvatarStorageKey;
        var oldThumbKey = user.Profile.AvatarThumbnailStorageKey;

        user.Profile.ClearAvatar(clock.UtcNow);
        user.PrivacySettings.BumpMediaAccessVersion(clock.UtcNow);
        await userStore.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(oldFullKey))
        {
            await mediaStorage.DeleteIfExistsAsync(oldFullKey, cancellationToken);
        }
        if (!string.IsNullOrWhiteSpace(oldThumbKey))
        {
            await mediaStorage.DeleteIfExistsAsync(oldThumbKey, cancellationToken);
        }
    }

    public async Task<StoredMediaObject> OpenAuthorizedAvatarMediaAsync(
        Guid viewerUserId,
        Guid targetUserId,
        bool thumbnail,
        int? requestedMediaVersion,
        CancellationToken cancellationToken)
    {
        var target = await userStore.GetUserWithDetailsByIdAsync(targetUserId, cancellationToken);
        if (target is null)
        {
            throw new ApplicationLayerException(AppErrorCode.NotFound, "media.not_found", "Media not found.");
        }

        if (!await authz.CanViewUserProfileAsync(viewerUserId, target, cancellationToken))
        {
            throw new ApplicationLayerException(AppErrorCode.Forbidden, "privacy.access_denied", "Access denied.");
        }

        if (requestedMediaVersion != target.PrivacySettings.MediaAccessVersion)
        {
            throw new ApplicationLayerException(AppErrorCode.Forbidden, "media.access_revoked", "Media access token is outdated due to privacy changes.");
        }

        var key = thumbnail ? target.Profile.AvatarThumbnailStorageKey : target.Profile.AvatarStorageKey;
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ApplicationLayerException(AppErrorCode.NotFound, "media.not_found", "Avatar not found.");
        }

        return await mediaStorage.OpenReadPrivateAsync(key, cancellationToken)
            ?? throw new ApplicationLayerException(AppErrorCode.NotFound, "media.not_found", "Avatar object not found.");
    }

    public async Task<UserSettingsDto> GetSettingsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await LoadActiveUserOrThrowAsync(userId, cancellationToken);
        return new UserSettingsDto(user.Settings.PreferredLanguage, user.Settings.TimezoneId);
    }

    public async Task<UserSettingsDto> UpdateSettingsAsync(
        Guid userId,
        UpdateSettingsRequest request,
        CancellationToken cancellationToken)
    {
        await settingsValidator.ValidateAndThrowAppAsync(request, cancellationToken);
        var user = await LoadActiveUserOrThrowAsync(userId, cancellationToken);
        user.Settings.Update(request.PreferredLanguage, request.TimezoneId, clock.UtcNow);
        await userStore.SaveChangesAsync(cancellationToken);
        return new UserSettingsDto(user.Settings.PreferredLanguage, user.Settings.TimezoneId);
    }

    public async Task<UserPrivacySettingsDto> GetPrivacyAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await LoadActiveUserOrThrowAsync(userId, cancellationToken);
        return MapPrivacy(user.PrivacySettings);
    }

    public async Task<UserPrivacySettingsDto> UpdatePrivacyAsync(
        Guid userId,
        UpdatePrivacySettingsRequest request,
        CancellationToken cancellationToken)
    {
        var user = await LoadActiveUserOrThrowAsync(userId, cancellationToken);
        user.PrivacySettings.Update(
            request.ProfileVisibility,
            request.WardrobeVisibility,
            request.OutfitVisibility,
            request.StyleDiaryVisibility,
            request.FavoriteCollectionsVisibility,
            request.PurchasePriceVisibility,
            request.PersonalNotesVisibility,
            request.PeopleAndLocationsVisibility,
            clock.UtcNow);

        await userStore.SaveChangesAsync(cancellationToken);
        return MapPrivacy(user.PrivacySettings);
    }

    public async Task<IReadOnlyList<BlockedUserDto>> ListBlockedUsersAsync(Guid userId, CancellationToken cancellationToken)
    {
        var list = await userStore.ListBlockedUsersAsync(userId, cancellationToken);
        return list.Select(b => new BlockedUserDto(b.UserId, b.Username, b.DisplayName, b.BlockedAtUtc)).ToArray();
    }

    public async Task BlockUserAsync(Guid blockerId, Guid targetUserId, CancellationToken cancellationToken)
    {
        if (blockerId == targetUserId)
        {
            throw new ApplicationLayerException(AppErrorCode.ValidationFailed, "block.self_not_allowed", "Users cannot block themselves.");
        }

        var blocker = await LoadActiveUserOrThrowAsync(blockerId, cancellationToken);
        var target = await userStore.GetUserWithDetailsByIdAsync(targetUserId, cancellationToken);
        if (target is null || target.Status != AccountStatus.Active)
        {
            throw new ApplicationLayerException(AppErrorCode.NotFound, "user.not_found", "User not found.");
        }

        if (await userStore.HasBlockAsync(blockerId, targetUserId, cancellationToken))
        {
            throw new ApplicationLayerException(AppErrorCode.Conflict, "block.already_exists", "User is already blocked.");
        }

        var utcNow = clock.UtcNow;
        var block = UserBlock.Create(blockerId, targetUserId, utcNow);
        await userStore.AddBlockAsync(block, cancellationToken);

        // Immediately invalidate media access versions so previously cached avatar URLs cannot be re-fetched
        blocker.PrivacySettings.BumpMediaAccessVersion(utcNow);
        target.PrivacySettings.BumpMediaAccessVersion(utcNow);

        await userStore.SaveChangesAsync(cancellationToken);
    }

    public async Task UnblockUserAsync(Guid blockerId, Guid targetUserId, CancellationToken cancellationToken)
    {
        var removed = await userStore.RemoveBlockAsync(blockerId, targetUserId, cancellationToken);
        if (!removed)
        {
            throw new ApplicationLayerException(AppErrorCode.NotFound, "block.not_found", "Block record not found.");
        }

        await userStore.SaveChangesAsync(cancellationToken);
    }

    public async Task ChangePasswordAsync(
        Guid userId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        await changePasswordValidator.ValidateAndThrowAppAsync(request, cancellationToken);
        var user = await LoadActiveUserOrThrowAsync(userId, cancellationToken);

        if (string.IsNullOrWhiteSpace(user.PasswordHash) ||
            !passwordHasher.VerifyPassword(user, user.PasswordHash, request.CurrentPassword))
        {
            throw new ApplicationLayerException(AppErrorCode.Unauthorized, "auth.invalid_credentials", "Current password is incorrect.");
        }

        var utcNow = clock.UtcNow;
        var newHash = passwordHasher.HashPassword(user, request.NewPassword);
        user.ChangePasswordHash(newHash, utcNow);
        await authStore.RevokeAllActiveRefreshTokensAsync(userId, "PasswordChanged", utcNow, cancellationToken);
        await userStore.SaveChangesAsync(cancellationToken);
        await mail.SendPasswordChangedNoticeAsync(user.Email, user.Profile.DisplayName, user.Settings.PreferredLanguage, cancellationToken);
    }

    public async Task<DeleteAccountResponse> DeleteAccountAsync(
        Guid userId,
        DeleteAccountRequest request,
        CancellationToken cancellationToken)
    {
        await deleteAccountValidator.ValidateAndThrowAppAsync(request, cancellationToken);
        var user = await LoadActiveUserOrThrowAsync(userId, cancellationToken);

        if (string.IsNullOrWhiteSpace(user.PasswordHash))
        {
            if (request.Provider is null || string.IsNullOrWhiteSpace(request.IdToken))
                throw new ApplicationLayerException(AppErrorCode.Forbidden, "auth.provider_reauth_required", "Provider reauthentication required.");
            var proof = request.Provider == ExternalAuthProvider.Apple
                ? await identities.VerifyAppleAsync(request.IdToken, request.RawNonce, cancellationToken)
                : await identities.VerifyGoogleAsync(request.IdToken, cancellationToken);
            var owner = await authStore.FindUserByExternalLoginAsync(proof.Provider, proof.Subject, cancellationToken);
            var age = clock.UtcNow.UtcDateTime - proof.IssuedAtUtc;
            if (owner?.Id != userId || age < TimeSpan.Zero || age > TimeSpan.FromMinutes(5))
                throw new ApplicationLayerException(AppErrorCode.Forbidden, "auth.reauthentication_failed", "Fresh provider proof required.");
        }
        else
        {
            if (string.IsNullOrWhiteSpace(request.CurrentPassword) ||
                !passwordHasher.VerifyPassword(user, user.PasswordHash, request.CurrentPassword))
            {
                throw new ApplicationLayerException(
                    AppErrorCode.Unauthorized,
                    "auth.reauthentication_failed",
                    "Current password verification is required before deleting your account.");
            }
        }

        var utcNow = clock.UtcNow;
        var deletionRequest = AccountDeletionRequest.Request(
            userId,
            utcNow,
            "Access terminated. Erasure pending.");

        user.MarkPendingDeletion(utcNow);
        await authStore.RevokeAllActiveRefreshTokensAsync(userId, "AccountDeleted", utcNow, cancellationToken);
        await userStore.AddDeletionRequestAsync(deletionRequest, cancellationToken);
        await userStore.SaveChangesAsync(cancellationToken);
        await FinishDeletionAsync(user, deletionRequest, cancellationToken);
        return new DeleteAccountResponse(deletionRequest.Id, deletionRequest.Status.ToString(), deletionRequest.CompletedAtUtc!.Value);
    }

    public async Task ResumePendingDeletionsAsync(CancellationToken ct)
    {
        var pending = await userStore.PendingDeletionsAsync(clock.UtcNow.AddMinutes(-2), ct);
        foreach (var request in pending)
        {
            var user = await userStore.GetUserWithDetailsByIdAsync(request.UserId, ct);
            if (user?.Status == AccountStatus.PendingDeletion)
                await FinishDeletionAsync(user, request, ct);
        }
    }

    private async Task FinishDeletionAsync(User user, AccountDeletionRequest request, CancellationToken ct)
    {
        if (user.Profile.AvatarStorageKey is { } full)
            await mediaStorage.DeleteIfExistsAsync(full, ct);
        if (user.Profile.AvatarThumbnailStorageKey is { } thumb)
            await mediaStorage.DeleteIfExistsAsync(thumb, ct);
        await userStore.PurgeUserTokensAndPreferencesAsync(user.Id, ct);
        var now = clock.UtcNow;
        user.Profile.ClearPersonalData(now);
        user.Settings.Update("en", "UTC", now);
        user.CompleteDeletionAndAnonymize(now);
        request.Complete(now, "Phase 2 identity and profile erased. Referenced media removed.");
        await userStore.SaveChangesAsync(ct);
    }

    private async Task TryDeleteMediaAsync(string? key, CancellationToken cancellationToken, string? skip = null)
    {
        if (string.IsNullOrWhiteSpace(key) || (!string.IsNullOrWhiteSpace(skip) && string.Equals(key, skip, StringComparison.Ordinal)))
            return;
        try
        {
            await mediaStorage.DeleteIfExistsAsync(key, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Best-effort cleanup: never delete an active key, never throw after a new avatar is committed.
        }
    }

    private async Task<User> LoadActiveUserOrThrowAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userStore.GetUserWithDetailsByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            throw new ApplicationLayerException(AppErrorCode.NotFound, "user.not_found", "User not found.");
        }

        user.EnsureCanAuthenticate();
        return user;
    }

    private static MyProfileResponse MapMyProfile(User user, IReadOnlyList<UserStylePreference> prefs)
    {
        var styles = prefs.Where(p => p.Category == StylePreferenceCategory.Style).Select(p => p.Value).ToArray();
        var goals = prefs.Where(p => p.Category == StylePreferenceCategory.UsageGoal).Select(p => p.Value).ToArray();

        return new MyProfileResponse(
            user.Id,
            user.Email,
            user.EmailVerified,
            user.PasswordHash is not null,
            user.Username,
            user.Profile.FirstName,
            user.Profile.LastName,
            user.Profile.DisplayName,
            user.Profile.Bio,
            user.Profile.City,
            BuildAvatarUrl(user, thumbnail: false),
            BuildAvatarUrl(user, thumbnail: true),
            user.Profile.OnboardingCompleted,
            user.Profile.OnboardingCurrentStep,
            styles,
            goals,
            new UserSettingsDto(user.Settings.PreferredLanguage, user.Settings.TimezoneId),
            MapPrivacy(user.PrivacySettings),
            user.CreatedAtUtc);
    }

    private static UserPrivacySettingsDto MapPrivacy(UserPrivacySettings privacy) =>
        new(
            privacy.ProfileVisibility,
            privacy.WardrobeVisibility,
            privacy.OutfitVisibility,
            privacy.StyleDiaryVisibility,
            privacy.FavoriteCollectionsVisibility,
            privacy.PurchasePriceVisibility,
            privacy.PersonalNotesVisibility,
            privacy.PeopleAndLocationsVisibility,
            privacy.MediaAccessVersion);

    private static string? BuildAvatarUrl(User user, bool thumbnail)
    {
        var key = thumbnail ? user.Profile.AvatarThumbnailStorageKey : user.Profile.AvatarStorageKey;
        if (string.IsNullOrWhiteSpace(key))
        {
            return null;
        }

        var kind = thumbnail ? "thumbnail" : "full";
        return $"/api/v1/users/{user.Id}/avatar/media?kind={kind}&v={user.PrivacySettings.MediaAccessVersion}";
    }
}
