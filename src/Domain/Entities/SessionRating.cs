using Domain.Common;

namespace Domain.Entities;

public sealed class SessionRating : AuditableEntity
{
    public Guid RegistrationId { get; set; }
    public Registration Registration { get; set; } = default!;
    public Guid SessionId { get; set; }
    public Session Session { get; set; } = default!;
    public int Value { get; set; }
}
