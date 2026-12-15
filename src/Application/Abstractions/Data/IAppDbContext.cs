using Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Application.Abstractions.Data;

public interface IAppDbContext
{
    DbSet<ApplicationUser> Users { get; }
    DbSet<IdentityRole<Guid>> Roles { get; }
    DbSet<IdentityUserRole<Guid>> UserRoles { get; }
    DbSet<Conference> Conferences { get; }
    DbSet<Room> Rooms { get; }
    DbSet<Speaker> Speakers { get; }
    DbSet<Session> Sessions { get; }
    DbSet<Registration> Registrations { get; }
    DbSet<ConferenceCheckIn> ConferenceCheckIns { get; }
    DbSet<SessionCheckIn> SessionCheckIns { get; }
    DbSet<SessionRating> SessionRatings { get; }
    DbSet<FavouriteSession> FavouriteSessions { get; }
    DbSet<ConferenceDoorStaff> ConferenceDoorStaff { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
