using CampusOne.Domain.Enums;

namespace CampusOne.Application.DTOs;

public class EventListItemDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public EventCategory Category { get; set; }
    public EventStatus Status { get; set; }
    public DateTime StartDateTime { get; set; }
    public DateTime EndDateTime { get; set; }
    public string Location { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public int? Capacity { get; set; }
    public int RegisteredCount { get; set; }
}