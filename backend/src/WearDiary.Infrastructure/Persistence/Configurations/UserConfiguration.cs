using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WearDiary.Domain.Entities;

namespace WearDiary.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.TokenVersion).IsConcurrencyToken();
        builder.Property(x => x.Email).HasMaxLength(254).IsRequired();
        builder.Property(x => x.EmailNormalized).HasMaxLength(254).IsRequired();
        builder.Property(x => x.Username).HasMaxLength(30).IsRequired();
        builder.Property(x => x.UsernameNormalized).HasMaxLength(30).IsRequired();
        builder.Property(x => x.PasswordHash).HasMaxLength(512);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();

        builder.HasIndex(x => x.EmailNormalized).IsUnique();
        builder.HasIndex(x => x.UsernameNormalized).IsUnique();
        builder.HasIndex(x => x.Status);

        builder.HasOne(x => x.Profile)
            .WithOne()
            .HasForeignKey<UserProfile>(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Settings)
            .WithOne()
            .HasForeignKey<UserSettings>(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.PrivacySettings)
            .WithOne()
            .HasForeignKey<UserPrivacySettings>(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.RefreshTokens)
            .WithOne()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.ExternalLogins)
            .WithOne()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.StylePreferences)
            .WithOne()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Consents)
            .WithOne()
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Ignore(x => x.DomainEvents);
    }
}

internal sealed class UserProfileConfiguration : IEntityTypeConfiguration<UserProfile>
{
    public void Configure(EntityTypeBuilder<UserProfile> builder)
    {
        builder.ToTable("user_profiles");
        builder.HasKey(x => x.UserId);

        builder.Property(x => x.FirstName).HasMaxLength(80).IsRequired();
        builder.Property(x => x.LastName).HasMaxLength(80);
        builder.Property(x => x.DisplayName).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Bio).HasMaxLength(500);
        builder.Property(x => x.City).HasMaxLength(100);
        builder.Property(x => x.AvatarMediaVersion).IsConcurrencyToken();
        builder.Property(x => x.AvatarStorageKey).HasMaxLength(256);
        builder.Property(x => x.AvatarThumbnailStorageKey).HasMaxLength(256);
        builder.Property(x => x.OnboardingCurrentStep).HasConversion<string>().HasMaxLength(32).IsRequired();
    }
}

internal sealed class UserSettingsConfiguration : IEntityTypeConfiguration<UserSettings>
{
    public void Configure(EntityTypeBuilder<UserSettings> builder)
    {
        builder.ToTable("user_settings");
        builder.HasKey(x => x.UserId);

        builder.Property(x => x.PreferredLanguage).HasMaxLength(10).IsRequired();
        builder.Property(x => x.TimezoneId).HasMaxLength(64).IsRequired();
    }
}

internal sealed class UserPrivacySettingsConfiguration : IEntityTypeConfiguration<UserPrivacySettings>
{
    public void Configure(EntityTypeBuilder<UserPrivacySettings> builder)
    {
        builder.ToTable("user_privacy_settings");
        builder.HasKey(x => x.UserId);

        builder.Property(x => x.MediaAccessVersion).IsConcurrencyToken();
        builder.Property(x => x.ProfileVisibility).HasConversion<string>().HasMaxLength(24).IsRequired();
        builder.Property(x => x.WardrobeVisibility).HasConversion<string>().HasMaxLength(24).IsRequired();
        builder.Property(x => x.OutfitVisibility).HasConversion<string>().HasMaxLength(24).IsRequired();
        builder.Property(x => x.StyleDiaryVisibility).HasConversion<string>().HasMaxLength(24).IsRequired();
        builder.Property(x => x.FavoriteCollectionsVisibility).HasConversion<string>().HasMaxLength(24).IsRequired();
        builder.Property(x => x.PurchasePriceVisibility).HasConversion<string>().HasMaxLength(24).IsRequired();
        builder.Property(x => x.PersonalNotesVisibility).HasConversion<string>().HasMaxLength(24).IsRequired();
        builder.Property(x => x.PeopleAndLocationsVisibility).HasConversion<string>().HasMaxLength(24).IsRequired();
    }
}
