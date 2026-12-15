using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public sealed class SessionRatingConfiguration : IEntityTypeConfiguration<SessionRating>
{
    public void Configure(EntityTypeBuilder<SessionRating> builder)
    {
        builder.HasKey(x => x.Id);

        builder.HasIndex(x => new { x.SessionId, x.RegistrationId })
            .IsUnique();

        builder.ToTable(t => t.HasCheckConstraint(
            "CK_SessionRatings_Value_Range",
            "\"Value\" BETWEEN 1 AND 5"));

        builder.HasOne(r => r.Session)
            .WithMany(s => s.SessionRatings)
            .HasForeignKey(r => r.SessionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Registration)
            .WithMany(r => r.SessionRatings)
            .HasForeignKey(r => r.RegistrationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
