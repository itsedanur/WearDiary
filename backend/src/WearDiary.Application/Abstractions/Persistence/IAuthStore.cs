using WearDiary.Domain.Entities;
using WearDiary.Domain.Enums;

namespace WearDiary.Application.Abstractions.Persistence;

public interface IAuthStore
{
    Task<User?> FindUserByIdAsync(Guid userId, CancellationToken cancellationToken);
    Task<User?> FindUserByEmailAsync(string normalizedEmail, CancellationToken cancellationToken);
    Task<User?> FindUserByUsernameAsync(string normalizedUsername, CancellationToken cancellationToken);
    Task<User?> FindUserByExternalLoginAsync(ExternalAuthProvider provider, string subject, CancellationToken cancellationToken);
    Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken);
    Task<bool> UsernameExistsAsync(string normalizedUsername, CancellationToken cancellationToken);

    Task AddUserAsync(User user, CancellationToken cancellationToken);
    Task AddExternalLoginAsync(ExternalLogin externalLogin, CancellationToken cancellationToken);

    Task AddRefreshTokenAsync(RefreshToken refreshToken, CancellationToken cancellationToken);
    Task<RefreshToken?> FindRefreshTokenByHashAsync(string tokenHash, CancellationToken cancellationToken);
    Task<IReadOnlyList<RefreshToken>> GetRefreshTokensByFamilyAsync(Guid familyId, CancellationToken cancellationToken);
    Task RevokeAllActiveRefreshTokensAsync(Guid userId, string reason, DateTimeOffset utcNow, CancellationToken cancellationToken);

    Task AddEmailVerificationTokenAsync(EmailVerificationToken token, CancellationToken cancellationToken);
    Task<EmailVerificationToken?> FindEmailVerificationTokenByHashAsync(string tokenHash, CancellationToken cancellationToken);
    Task<EmailVerificationToken?> GetLatestEmailVerificationTokenAsync(Guid userId, CancellationToken cancellationToken);
    Task InvalidateActiveEmailVerificationTokensAsync(Guid userId, DateTimeOffset utcNow, CancellationToken cancellationToken);

    Task AddPasswordResetTokenAsync(PasswordResetToken token, CancellationToken cancellationToken);
    Task<PasswordResetToken?> FindPasswordResetTokenByHashAsync(string tokenHash, CancellationToken cancellationToken);
    Task InvalidateActivePasswordResetTokensAsync(Guid userId, DateTimeOffset utcNow, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
