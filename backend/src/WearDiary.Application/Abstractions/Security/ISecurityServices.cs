using WearDiary.Domain.Entities;

namespace WearDiary.Application.Abstractions.Security;

public interface IPasswordHashingService
{
    void PerformDummyVerification(string password);
    string HashPassword(User user, string plainPassword);
    bool VerifyPassword(User user, string hashedPassword, string providedPassword);
}

public interface ITokenService
{
    string CreateAccessToken(User user, Guid familyId);
    string GenerateOpaqueToken();
    string HashToken(string rawToken);
    TimeSpan AccessTokenLifetime { get; }
    TimeSpan RefreshTokenLifetime { get; }
}

public interface ICurrentUserService
{
    Guid? UserId { get; }
    int? TokenVersion { get; }
    bool IsAuthenticated { get; }
}

public interface IResourceAuthorizationService
{
    Task<bool> IsBlockedEitherWayAsync(Guid firstUserId, Guid secondUserId, CancellationToken cancellationToken);
    Task<bool> CanViewUserProfileAsync(Guid? viewerUserId, User targetUser, CancellationToken cancellationToken);
}
