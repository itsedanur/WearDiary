using WearDiary.Domain.Common;
using WearDiary.Domain.Enums;
using WearDiary.Domain.Exceptions;
using WearDiary.Domain.ValueObjects;

namespace WearDiary.Domain.Entities;

public sealed class User : Entity
{
    private readonly List<RefreshToken> _refreshTokens = [];
    private readonly List<ExternalLogin> _externalLogins = [];
    private readonly List<UserStylePreference> _stylePreferences = [];
    private readonly List<UserConsent> _consents = [];

    public string Email { get; private set; } = string.Empty;
    public string EmailNormalized { get; private set; } = string.Empty;
    public bool EmailVerified { get; private set; }
    public DateTimeOffset? EmailVerifiedAtUtc { get; private set; }
    public string Username { get; private set; } = string.Empty;
    public string UsernameNormalized { get; private set; } = string.Empty;
    public string? PasswordHash { get; private set; }
    public AccountStatus Status { get; private set; }
    public int TokenVersion { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public DateTimeOffset? DeletedAtUtc { get; private set; }

    public UserProfile Profile { get; private set; } = null!;
    public UserSettings Settings { get; private set; } = null!;
    public UserPrivacySettings PrivacySettings { get; private set; } = null!;

    public IReadOnlyCollection<RefreshToken> RefreshTokens => _refreshTokens.AsReadOnly();
    public IReadOnlyCollection<ExternalLogin> ExternalLogins => _externalLogins.AsReadOnly();
    public IReadOnlyCollection<UserStylePreference> StylePreferences => _stylePreferences.AsReadOnly();
    public IReadOnlyCollection<UserConsent> Consents => _consents.AsReadOnly();

    private User()
    {
    }

    public static User CreateWithPassword(
        EmailAddress email,
        Username username,
        string passwordHash,
        string firstName,
        string? lastName,
        string preferredLanguage,
        string timezoneId,
        DateTimeOffset utcNow)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException("auth.password_hash_required", "Password hash is required.");
        }

        var user = CreateBase(email, username, emailVerified: false, preferredLanguage, timezoneId, firstName, lastName, utcNow);
        user.PasswordHash = passwordHash;
        return user;
    }

    public static User CreateExternal(
        EmailAddress email,
        Username username,
        bool emailVerified,
        string firstName,
        string? lastName,
        string preferredLanguage,
        string timezoneId,
        DateTimeOffset utcNow)
    {
        return CreateBase(email, username, emailVerified, preferredLanguage, timezoneId, firstName, lastName, utcNow);
    }

    private static User CreateBase(
        EmailAddress email,
        Username username,
        bool emailVerified,
        string preferredLanguage,
        string timezoneId,
        string firstName,
        string? lastName,
        DateTimeOffset utcNow)
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = email.Value,
            EmailNormalized = email.Normalized,
            EmailVerified = emailVerified,
            EmailVerifiedAtUtc = emailVerified ? utcNow : null,
            Username = username.Value,
            UsernameNormalized = username.Normalized,
            Status = AccountStatus.Active,
            TokenVersion = 1,
            CreatedAtUtc = utcNow,
            UpdatedAtUtc = utcNow
        };

        user.Profile = UserProfile.CreateInitial(userId, firstName, lastName, utcNow);
        user.Settings = UserSettings.CreateDefault(userId, preferredLanguage, timezoneId, utcNow);
        user.PrivacySettings = UserPrivacySettings.CreateDefault(userId, utcNow);

        return user;
    }

    public void UpdateUsername(Username newUsername, DateTimeOffset utcNow)
    {
        Username = newUsername.Value;
        UsernameNormalized = newUsername.Normalized;
        UpdatedAtUtc = utcNow;
    }

    public void MarkEmailVerified(DateTimeOffset utcNow)
    {
        if (EmailVerified)
        {
            return;
        }

        EmailVerified = true;
        EmailVerifiedAtUtc = utcNow;
        UpdatedAtUtc = utcNow;
    }

    public void SetInitialPasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException("auth.password_hash_required", "Password hash is required.");
        }
        PasswordHash = passwordHash;
    }

    public void AddConsentForCreation(UserConsent consent) => _consents.Add(consent);

    public void AddExternalLoginForCreation(ExternalLogin login) => _externalLogins.Add(login);

    public void ChangePasswordHash(string newPasswordHash, DateTimeOffset utcNow)
    {
        if (string.IsNullOrWhiteSpace(newPasswordHash))
        {
            throw new DomainException("auth.password_hash_required", "Password hash is required.");
        }

        PasswordHash = newPasswordHash;
        TokenVersion++;
        UpdatedAtUtc = utcNow;
    }

    public void IncrementTokenVersion(DateTimeOffset utcNow)
    {
        TokenVersion++;
        UpdatedAtUtc = utcNow;
    }

    public void Disable(DateTimeOffset utcNow)
    {
        Status = AccountStatus.Disabled;
        TokenVersion++;
        UpdatedAtUtc = utcNow;
    }

    public void MarkPendingDeletion(DateTimeOffset utcNow)
    {
        Status = AccountStatus.PendingDeletion;
        TokenVersion++;
        UpdatedAtUtc = utcNow;
    }

    public void CompleteDeletionAndAnonymize(DateTimeOffset utcNow)
    {
        var anonymousId = Id.ToString("N");
        Email = $"deleted-{anonymousId}@deleted.weardiary.invalid";
        EmailNormalized = Email;
        EmailVerified = false;
        EmailVerifiedAtUtc = null;
        Username = $"deleted_{anonymousId[..12]}";
        UsernameNormalized = Username;
        PasswordHash = null;
        Status = AccountStatus.Deleted;
        TokenVersion++;
        DeletedAtUtc = utcNow;
        UpdatedAtUtc = utcNow;
    }

    public void EnsureCanAuthenticate()
    {
        if (Status == AccountStatus.Disabled)
        {
            throw new DomainException("auth.account_disabled", "This account has been disabled.");
        }

        if (Status == AccountStatus.PendingDeletion || Status == AccountStatus.Deleted)
        {
            throw new DomainException("auth.account_deleted", "This account is no longer active.");
        }
    }
}
