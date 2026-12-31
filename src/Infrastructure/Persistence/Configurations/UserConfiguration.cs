using EnglishSprint.Domain.Users;
using EnglishSprint.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnglishSprint.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<UserRecord>
{
    public void Configure(EntityTypeBuilder<UserRecord> builder)
    {
        builder.ToTable("users", table => table.HasCheckConstraint(
            "ck_users_username",
            "username COLLATE \"C\" ~ '^[a-z0-9][a-z0-9._-]{0,63}$'"));

        builder.HasKey(user => user.Id);

        builder.Property(user => user.Id).HasColumnName("id");
        builder.Property(user => user.AccountId).HasColumnName("account_id").UseIdentityAlwaysColumn();
        builder.Property(user => user.Username).HasColumnName("username").HasMaxLength(Username.MaximumLength).IsRequired();
        builder.Property(user => user.DisplayName).HasColumnName("display_name").HasMaxLength(64).IsRequired();
        builder.Property(user => user.Email).HasColumnName("email").HasMaxLength(254).IsRequired();
        builder.Property(user => user.PasswordHash).HasColumnName("password_hash").HasMaxLength(255).IsRequired();
        builder.Property(user => user.Role).HasColumnName("role").HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(user => user.CreatedAt).HasColumnName("created_at");
        builder.Property(user => user.UpdatedAt).HasColumnName("updated_at");
        builder.Property(user => user.RowVersion).AsRowVersion();

        builder.HasIndex(user => user.AccountId).IsUnique().HasDatabaseName("ux_users_account_id");
        builder.HasIndex(user => user.Username).IsUnique().HasDatabaseName("ux_users_username");
        builder.HasIndex(user => user.Email).IsUnique().HasDatabaseName("ux_users_email");
    }
}
