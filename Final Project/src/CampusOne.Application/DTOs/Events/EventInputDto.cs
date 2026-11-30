using System.ComponentModel.DataAnnotations;
using CampusOne.Domain.Enums;

namespace CampusOne.Application.DTOs;

public abstract class EventInputDto : IValidatableObject
{
    [Required, StringLength(200, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(4000)]
    public string Description { get; set; } = string.Empty;

    public EventCategory Category { get; set; } = EventCategory.Other;

    [Required]
    public DateTime StartDateTime { get; set; }

    [Required]
    public DateTime EndDateTime { get; set; }

    [Required, StringLength(300)]
    public string Location { get; set; } = string.Empty;

    [Range(-90, 90)]
    public double? Latitude { get; set; }

    [Range(-180, 180)]
    public double? Longitude { get; set; }

    [Url, StringLength(1000)]
    public string? ImageUrl { get; set; }

    [Range(1, 100000)]
    public int? Capacity { get; set; }

    public Guid? ClubId { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndDateTime <= StartDateTime)
            yield return new ValidationResult("End date must be after start date.",
                new[] { nameof(EndDateTime) });
    }
}