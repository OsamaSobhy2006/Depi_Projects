using CampusOne.Domain.Enums;

namespace CampusOne.Application.DTOs;

public class EventFilterDto
{
    public string? Search { get; set; }
    public EventCategory? Category { get; set; }
    public EventStatus? Status { get; set; }
    public Guid? ClubId { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public bool UpcomingOnly { get; set; } = true;
}