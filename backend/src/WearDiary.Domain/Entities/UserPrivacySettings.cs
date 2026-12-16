using WearDiary.Domain.Enums;

namespace WearDiary.Domain.Entities;

public sealed class UserPrivacySettings
{
    public Guid UserId { get; private set; }
    public VisibilityLevel ProfileVisibility { get; private set; }
    public VisibilityLevel WardrobeVisibility { get; private set; }
    public VisibilityLevel OutfitVisibility { get; private set; }
    public VisibilityLevel StyleDiaryVisibility { get; private set; }
    public VisibilityLevel FavoriteCollectionsVisibility { get; private set; }
    public VisibilityLevel PurchasePriceVisibility { get; private set; }
    public VisibilityLevel PersonalNotesVisibility { get; private set; }
    public VisibilityLevel PeopleAndLocationsVisibility { get; private set; }
    public int MediaAccessVersion { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    private UserPrivacySettings()
    {
    }

    public static UserPrivacySettings CreateDefault(Guid userId, DateTimeOffset utcNow) => new()
    {
        UserId = userId,
        ProfileVisibility = VisibilityLevel.FriendsOnly,
        WardrobeVisibility = VisibilityLevel.Private,
        OutfitVisibility = VisibilityLevel.Private,
        StyleDiaryVisibility = VisibilityLevel.Private,
        FavoriteCollectionsVisibility = VisibilityLevel.Private,
        PurchasePriceVisibility = VisibilityLevel.Private,
        PersonalNotesVisibility = VisibilityLevel.Private,
        PeopleAndLocationsVisibility = VisibilityLevel.Private,
        MediaAccessVersion = 1,
        UpdatedAtUtc = utcNow
    };

    public void Update(
        VisibilityLevel? profileVisibility,
        VisibilityLevel? wardrobeVisibility,
        VisibilityLevel? outfitVisibility,
        VisibilityLevel? styleDiaryVisibility,
        VisibilityLevel? favoriteCollectionsVisibility,
        VisibilityLevel? purchasePriceVisibility,
        VisibilityLevel? personalNotesVisibility,
        VisibilityLevel? peopleAndLocationsVisibility,
        DateTimeOffset utcNow)
    {
        VisibilityLevel?[] levels = [profileVisibility, wardrobeVisibility, outfitVisibility, styleDiaryVisibility,
            favoriteCollectionsVisibility, purchasePriceVisibility, personalNotesVisibility, peopleAndLocationsVisibility];
        if (levels.Any(level => level.HasValue && !Enum.IsDefined(level.Value)))
            throw new WearDiary.Domain.Exceptions.DomainException("privacy.invalid_visibility", "Invalid visibility.");
        var restricted = false;

        if (profileVisibility.HasValue)
        {
            if (profileVisibility.Value < ProfileVisibility) restricted = true;
            ProfileVisibility = profileVisibility.Value;
        }
        if (wardrobeVisibility.HasValue)
        {
            if (wardrobeVisibility.Value < WardrobeVisibility) restricted = true;
            WardrobeVisibility = wardrobeVisibility.Value;
        }
        if (outfitVisibility.HasValue)
        {
            if (outfitVisibility.Value < OutfitVisibility) restricted = true;
            OutfitVisibility = outfitVisibility.Value;
        }
        if (styleDiaryVisibility.HasValue)
        {
            StyleDiaryVisibility = styleDiaryVisibility.Value;
        }
        if (favoriteCollectionsVisibility.HasValue)
        {
            FavoriteCollectionsVisibility = favoriteCollectionsVisibility.Value;
        }
        if (purchasePriceVisibility.HasValue)
        {
            PurchasePriceVisibility = purchasePriceVisibility.Value;
        }
        if (personalNotesVisibility.HasValue)
        {
            PersonalNotesVisibility = personalNotesVisibility.Value;
        }
        if (peopleAndLocationsVisibility.HasValue)
        {
            PeopleAndLocationsVisibility = peopleAndLocationsVisibility.Value;
        }

        if (restricted)
        {
            MediaAccessVersion++;
        }

        UpdatedAtUtc = utcNow;
    }

    public void BumpMediaAccessVersion(DateTimeOffset utcNow)
    {
        MediaAccessVersion++;
        UpdatedAtUtc = utcNow;
    }
}
