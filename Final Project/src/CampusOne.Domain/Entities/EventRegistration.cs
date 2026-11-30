using CampusOne.Domain.Enums;

namespace CampusOne.Domain.Entities;

public class EventRegistration
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public CampusEvent Event { get; set; } = null!;
    public Guid UserId { get; set; }
    public RegistrationStatus Status { get; set; } = RegistrationStatus.Registered;
    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;
    public DateTime? CancelledAt { get; set; }
}