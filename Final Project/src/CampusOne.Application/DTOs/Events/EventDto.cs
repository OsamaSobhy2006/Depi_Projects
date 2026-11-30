using CampusOne.Domain.Enums;

namespace CampusOne.Application.DTOs;

public class EventDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public EventCategory Category { get; set; }
    public EventStatus Status { get; set; }
    public DateTime StartDateTime { get; set; }
    public DateTime EndDateTime { get; set; }
    public string Location { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string? ImageUrl { get; set; }
    public int? Capacity { get; set; }
    public Guid? ClubId { get; set; }
    public Guid OrganizerId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int RegisteredCount { get; set; }
    public int WaitlistCount { get; set; }
    public int? AvailableSpots { get; set; }
    public RegistrationStatus? MyRegistrationStatus { get; set; }
}