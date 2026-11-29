using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public sealed class FavouriteSessionConfiguration : IEntityTypeConfiguration<FavouriteSession>
{
    public void Configure(EntityTypeBuilder<FavouriteSession> builder)
    {
        builder.HasKey(x => x.Id);

        builder.HasIndex(x => new { x.UserId, x.SessionId })
            .IsUnique();

        builder.HasOne(fs => fs.Session)
            .WithMany()
            .HasForeignKey(x => x.SessionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(fs => fs.User)
            .WithMany()
            .HasForeignKey(fs => fs.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
