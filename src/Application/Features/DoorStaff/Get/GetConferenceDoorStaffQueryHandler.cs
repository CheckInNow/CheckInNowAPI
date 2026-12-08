using Application.Abstractions.Data;
using Application.Abstractions.Identity;
using Application.Abstractions.Messaging;
using Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.DoorStaff.Get;

public sealed class GetConferenceDoorStaffQueryHandler(IAppDbContext dbContext, ICurrentUser currentUser)
    : IQueryHandler<GetConferenceDoorStaffQuery, List<ConferenceDoorStaffResponse>>
{
    public async Task<Result<List<ConferenceDoorStaffResponse>>> Handle(
        GetConferenceDoorStaffQuery query,
        CancellationToken cancellationToken = default)
    {
        var organizerId = await dbContext.Conferences
            .Where(c => c.Id == query.ConferenceId && c.DeletedAt == null)
            .Select(c => (Guid?)c.OrganizerId)
            .FirstOrDefaultAsync(cancellationToken);

        if (organizerId is null)
        {
            return Result.Failure<List<ConferenceDoorStaffResponse>>(
                Error.NotFound("Conference.NotFound", $"Conference with ID '{query.ConferenceId}' was not found."));
        }

        if (currentUser.UserId != organizerId)
        {
            return Result.Failure<List<ConferenceDoorStaffResponse>>(
                Error.Forbidden("Conference.Forbidden", "Only the owner can view door staff of this conference."));
        }

        var doorStaff = await dbContext.ConferenceDoorStaff
            .Where(d => d.ConferenceId == query.ConferenceId)
            .OrderBy(d => d.CreatedAt)
            .Select(d => new ConferenceDoorStaffResponse(
                d.UserId,
                d.User.FirstName,
                d.User.LastName,
                d.User.Email!,
                d.CreatedAt))
            .ToListAsync(cancellationToken);

        return Result.Success(doorStaff);
    }
}
