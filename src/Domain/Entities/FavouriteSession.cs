using Domain.Common;

namespace Domain.Entities;

public sealed class FavouriteSession : AuditableEntity
{
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = default!;
    public Guid SessionId { get; set; }
    public Session Session { get; set; } = default!;
}
