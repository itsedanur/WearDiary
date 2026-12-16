namespace WearDiary.Domain.Enums;

public enum AccountStatus
{
    Active = 1,
    Disabled = 2,
    PendingDeletion = 3,
    Deleted = 4
}

public enum VisibilityLevel
{
    Private = 0,
    FriendsOnly = 1,
    FollowersOnly = 2,
    Public = 3
}

public enum OnboardingStep
{
    Welcome = 0,
    ProfileSetup = 1,
    StylePreferences = 2,
    UsageGoals = 3,
    PrivacyPreferences = 4,
    Completed = 5
}

public enum StylePreferenceCategory
{
    Style = 1,
    UsageGoal = 2
}

public enum ConsentType
{
    TermsOfService = 1,
    PrivacyNotice = 2,
    Marketing = 3
}

public enum ExternalAuthProvider
{
    Google = 1,
    Apple = 2
}

public enum AccountDeletionStatus
{
    Pending = 1,
    Completed = 2,
    Cancelled = 3
}
