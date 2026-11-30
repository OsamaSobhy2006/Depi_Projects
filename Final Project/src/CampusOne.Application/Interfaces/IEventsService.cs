using CampusOne.Application.DTOs;

namespace CampusOne.Application.Interfaces;

public interface IEventsService
{
    Task<IReadOnlyList<EventListItemDto>> GetEventsAsync(EventFilterDto filter, CancellationToken ct = default);
    Task<IReadOnlyList<EventListItemDto>> GetManagedEventsAsync(EventFilterDto filter, Guid userId, bool isAdmin, CancellationToken ct = default);
    Task<EventDto?> GetByIdAsync(Guid id, Guid userId, bool isAdmin, CancellationToken ct = default);
    Task<IReadOnlyList<EventListItemDto>> GetMyEventsAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<EventRegistrationDto>> GetAttendeesAsync(Guid eventId, Guid userId, bool isAdmin, CancellationToken ct = default);

    Task<EventDto> CreateAsync(CreateEventDto dto, Guid organizerId, CancellationToken ct = default);
    Task<EventDto> UpdateAsync(Guid id, UpdateEventDto dto, Guid userId, bool isAdmin, CancellationToken ct = default);
    Task DeleteAsync(Guid id, Guid userId, bool isAdmin, CancellationToken ct = default);
    Task<EventDto> PublishAsync(Guid id, Guid userId, bool isAdmin, CancellationToken ct = default);
    Task<EventDto> CancelEventAsync(Guid id, Guid userId, bool isAdmin, CancellationToken ct = default);

    Task<EventRegistrationDto> RegisterAsync(Guid eventId, Guid userId, CancellationToken ct = default);
    Task CancelRegistrationAsync(Guid eventId, Guid userId, CancellationToken ct = default);
}