using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public sealed class ConferenceDoorStaffConfiguration : IEntityTypeConfiguration<ConferenceDoorStaff>
{
    public void Configure(EntityTypeBuilder<ConferenceDoorStaff> builder)
    {
        builder.HasKey(cd => cd.Id);

        builder.HasIndex(cd => new { cd.ConferenceId, cd.UserId })
            .IsUnique();

        builder.HasOne(cd => cd.Conference)
            .WithMany(c => c.DoorStaff)
            .HasForeignKey(cd => cd.ConferenceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(cd => cd.User)
            .WithMany()
            .HasForeignKey(cd => cd.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
