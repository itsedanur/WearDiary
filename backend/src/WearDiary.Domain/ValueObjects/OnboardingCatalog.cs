namespace WearDiary.Domain.ValueObjects;

public static class OnboardingCatalog
{
    public static readonly IReadOnlyList<string> StyleOptions =
    [
        "Minimalist",
        "Classic",
        "Business Casual",
        "Office Chic",
        "Old Money",
        "Streetwear",
        "Casual",
        "Elegant",
        "Sporty",
        "Bohemian",
        "Vintage",
        "Trendy",
        "Luxury",
        "Romantic",
        "Creative"
    ];

    public static readonly IReadOnlyList<string> UsageGoals =
    [
        "Organize my wardrobe",
        "Plan my outfits",
        "Remember what I wore",
        "Avoid unnecessary shopping",
        "Get outfit inspiration",
        "Share my style with friends",
        "Create fashion content"
    ];

    public static readonly HashSet<string> SupportedLanguages = new(StringComparer.OrdinalIgnoreCase)
    {
        "en",
        "tr"
    };
}
