using WearDiary.Domain.Entities;
using WearDiary.Domain.Enums;
using WearDiary.Domain.Exceptions;
using WearDiary.Domain.ValueObjects;

namespace WearDiary.Domain.Tests;

public sealed class AccountRulesTests
{
    [Fact]
    public void VerificationAndResetExpireAtDeadline()
    {
        var now = DateTimeOffset.UtcNow;
        var limit = now.AddMinutes(10);
        var id = Guid.NewGuid();
        var verification = EmailVerificationToken.Create(id, "hash", "member@example.org", now, limit);
        var reset = PasswordResetToken.Create(id, "hash", now, limit);
        Assert.True(verification.IsUsable(now));
        Assert.True(reset.IsUsable(now));
        Assert.False(verification.IsUsable(limit));
        Assert.False(reset.IsUsable(limit));
        verification.Invalidate(now);
        reset.Invalidate(now);
        Assert.False(verification.IsUsable(now));
        Assert.False(reset.IsUsable(now));
    }

    [Fact]
    public void PrivacyFailsClosedAndPreservesZone()
    {
        var id = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var privacy = UserPrivacySettings.CreateDefault(id, now);
        Assert.Equal(VisibilityLevel.FriendsOnly, privacy.ProfileVisibility);
        Assert.All(new[] { privacy.WardrobeVisibility, privacy.OutfitVisibility, privacy.StyleDiaryVisibility,
            privacy.FavoriteCollectionsVisibility, privacy.PurchasePriceVisibility, privacy.PersonalNotesVisibility,
            privacy.PeopleAndLocationsVisibility }, level => Assert.Equal(VisibilityLevel.Private, level));
        Assert.Throws<DomainException>(() => privacy.Update((VisibilityLevel)42, null, null, null, null, null, null, null, now));
        var settings = UserSettings.CreateDefault(id, "tr", "Europe/Istanbul", now);
        Assert.Equal("Europe/Istanbul", settings.TimezoneId);
        Assert.Throws<DomainException>(() => settings.Update(null, "Unknown/Zone", now));
    }

    [Theory]
    [InlineData("ADMIN")]
    [InlineData("ab")]
    [InlineData(".invalid")]
    [InlineData("ends_")]
    public void RejectsInvalidHandles(string raw) => Assert.Throws<DomainException>(() => Username.Create(raw));
}
