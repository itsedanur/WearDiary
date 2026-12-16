using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WearDiary.Domain.Entities;

namespace WearDiary.Infrastructure.Persistence.Configurations;

internal sealed class UserStylePreferenceConfiguration : IEntityTypeConfiguration<UserStylePreference>
{
    public void Configure(EntityTypeBuilder<UserStylePreference> builder)
    {
        builder.ToTable("user_style_preferences");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Category).HasConversion<string>().HasMaxLength(24).IsRequired();
        builder.Property(x => x.Value).HasMaxLength(64).IsRequired();

        builder.HasIndex(x => new { x.UserId, x.Category, x.Value }).IsUnique();
        builder.Ignore(x => x.DomainEvents);
    }
}

internal sealed class UserConsentConfiguration : IEntityTypeConfiguration<UserConsent>
{
    public void Configure(EntityTypeBuilder<UserConsent> builder)
    {
        builder.ToTable("user_consents");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ConsentType).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.DocumentVersion).HasMaxLength(32).IsRequired();

        builder.HasIndex(x => new { x.UserId, x.ConsentType });
        builder.Ignore(x => x.DomainEvents);
    }
}

internal sealed class UserBlockConfiguration : IEntityTypeConfiguration<UserBlock>
{
    public void Configure(EntityTypeBuilder<UserBlock> builder)
    {
        builder.ToTable("user_blocks", t =>
            t.HasCheckConstraint("CK_user_blocks_no_self_block", "blocker_id <> blocked_id"));

        builder.HasKey(x => new { x.BlockerId, x.BlockedId });

        builder.Property(x => x.BlockerId).HasColumnName("blocker_id");
        builder.Property(x => x.BlockedId).HasColumnName("blocked_id");

        builder.HasIndex(x => x.BlockedId);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.BlockerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.BlockedId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class AccountDeletionRequestConfiguration : IEntityTypeConfiguration<AccountDeletionRequest>
{
    public void Configure(EntityTypeBuilder<AccountDeletionRequest> builder)
    {
        builder.ToTable("account_deletion_requests");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(24).IsRequired();
        builder.Property(x => x.RetentionNotes).HasMaxLength(1000);

        builder.HasIndex(x => new { x.UserId, x.Status });

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Ignore(x => x.DomainEvents);
    }
}
