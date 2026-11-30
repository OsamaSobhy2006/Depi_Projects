using CampusOne.Application.DTOs;
using CampusOne.Application.Interfaces;
using CampusOne.Domain.Entities;
using CampusOne.Domain.Enums;
using CampusOne.Infrastructure;
using CampusOne.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CampusOne.Services;

public class EventsService : IEventsService
{
    private static readonly TimeSpan PastStartGrace = TimeSpan.FromMinutes(2);
    private readonly ApplicationDbContext _db;

    public EventsService(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<EventListItemDto>> GetEventsAsync(EventFilterDto filter, CancellationToken ct = default)
    {
        var query = _db.Events.AsNoTracking().Where(e => e.Status == EventStatus.Published);
        return await ProjectAsync(ApplyFilter(query, filter), ct);
    }

    public async Task<IReadOnlyList<EventListItemDto>> GetManagedEventsAsync(
        EventFilterDto filter, Guid userId, bool isAdmin, CancellationToken ct = default)
    {
        var query = _db.Events.AsNoTracking().AsQueryable();
        if (!isAdmin) query = query.Where(e => e.OrganizerId == userId);
        return await ProjectAsync(ApplyFilter(query, filter), ct);
    }

    public async Task<EventDto?> GetByIdAsync(Guid id, Guid userId, bool isAdmin, CancellationToken ct = default)
    {
        var ev = await _db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, ct);
        if (ev is null) return null;

        if (ev.Status == EventStatus.Draft && !isAdmin && ev.OrganizerId != userId)
            return null;

        return await BuildDtoAsync(ev, userId, ct);
    }

    public async Task<IReadOnlyList<EventListItemDto>> GetMyEventsAsync(Guid userId, CancellationToken ct = default)
    {
        var query = _db.EventRegistrations.AsNoTracking()
            .Where(r => r.UserId == userId && r.Status != RegistrationStatus.Cancelled)
            .Select(r => r.Event);

        return await ProjectAsync(query, ct);
    }

    public async Task<IReadOnlyList<EventRegistrationDto>> GetAttendeesAsync(
        Guid eventId, Guid userId, bool isAdmin, CancellationToken ct = default)
    {
        var ev = await GetEventOrThrowAsync(eventId, ct, track: false);
        EnsureCanManage(ev, userId, isAdmin);

        return await _db.EventRegistrations.AsNoTracking()
            .Where(r => r.EventId == eventId && r.Status != RegistrationStatus.Cancelled)
            .OrderBy(r => r.RegisteredAt)
            .Select(r => new EventRegistrationDto
            {
                Id = r.Id,
                EventId = r.EventId,
                UserId = r.UserId,
                Status = r.Status,
                RegisteredAt = r.RegisteredAt
            })
            .ToListAsync(ct);
    }

    public async Task<EventDto> CreateAsync(CreateEventDto dto, Guid organizerId, CancellationToken ct = default)
    {
        var startUtc = ToUtc(dto.StartDateTime);
        var endUtc = ToUtc(dto.EndDateTime);
        ValidateSchedule(startUtc, endUtc, requireFutureStart: true);

        var ev = new CampusEvent
        {
            Id = Guid.NewGuid(),
            OrganizerId = organizerId,
            Status = dto.PublishImmediately ? EventStatus.Published : EventStatus.Draft,
            CreatedAt = DateTime.UtcNow
        };
        Apply(ev, dto, startUtc, endUtc);

        _db.Events.Add(ev);
        await _db.SaveChangesAsync(ct);

        return await BuildDtoAsync(ev, organizerId, ct);
    }

    public async Task<EventDto> UpdateAsync(Guid id, UpdateEventDto dto, Guid userId, bool isAdmin, CancellationToken ct = default)
    {
        var ev = await GetEventOrThrowAsync(id, ct);
        EnsureCanManage(ev, userId, isAdmin);

        if (ev.Status is EventStatus.Cancelled or EventStatus.Completed)
            throw new InvalidOperationException("Cancelled or completed events cannot be edited.");

        var startUtc = ToUtc(dto.StartDateTime);
        var endUtc = ToUtc(dto.EndDateTime);
        var startChanged = startUtc != ev.StartDateTime;
        ValidateSchedule(startUtc, endUtc, requireFutureStart: startChanged);

        Apply(ev, dto, startUtc, endUtc);
        ev.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return await BuildDtoAsync(ev, userId, ct);
    }

    public async Task DeleteAsync(Guid id, Guid userId, bool isAdmin, CancellationToken ct = default)
    {
        var ev = await GetEventOrThrowAsync(id, ct);
        EnsureCanManage(ev, userId, isAdmin);

        _db.Events.Remove(ev);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<EventDto> PublishAsync(Guid id, Guid userId, bool isAdmin, CancellationToken ct = default)
    {
        var ev = await GetEventOrThrowAsync(id, ct);
        EnsureCanManage(ev, userId, isAdmin);

        if (ev.Status != EventStatus.Draft)
            throw new InvalidOperationException("Only draft events can be published.");
        if (ev.EndDateTime <= DateTime.UtcNow)
            throw new InvalidOperationException("Cannot publish an event that has already ended.");

        ev.Status = EventStatus.Published;
        ev.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return await BuildDtoAsync(ev, userId, ct);
    }

    public async Task<EventDto> CancelEventAsync(Guid id, Guid userId, bool isAdmin, CancellationToken ct = default)
    {
        var ev = await GetEventOrThrowAsync(id, ct);
        EnsureCanManage(ev, userId, isAdmin);

        if (ev.Status == EventStatus.Cancelled)
            throw new InvalidOperationException("Event is already cancelled.");
        if (ev.Status == EventStatus.Completed)
            throw new InvalidOperationException("A completed event cannot be cancelled.");

        ev.Status = EventStatus.Cancelled;
        ev.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return await BuildDtoAsync(ev, userId, ct);
    }

    public async Task<EventRegistrationDto> RegisterAsync(Guid eventId, Guid userId, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var ev = await GetEventOrThrowAsync(eventId, ct);

        if (ev.Status != EventStatus.Published)
            throw new InvalidOperationException("Registration is only open for published events.");
        if (ev.EndDateTime <= DateTime.UtcNow)
            throw new InvalidOperationException("This event has already ended.");

        var existing = await _db.EventRegistrations
            .FirstOrDefaultAsync(r => r.EventId == eventId && r.UserId == userId, ct);

        if (existing is not null && existing.Status != RegistrationStatus.Cancelled)
            throw new InvalidOperationException("You are already registered for this event.");

        var taken = await _db.EventRegistrations.CountAsync(r =>
            r.EventId == eventId &&
            (r.Status == RegistrationStatus.Registered || r.Status == RegistrationStatus.Attended), ct);

        var status = ev.Capacity.HasValue && taken >= ev.Capacity.Value
            ? RegistrationStatus.Waitlisted
            : RegistrationStatus.Registered;

        if (existing is null)
        {
            existing = new EventRegistration { Id = Guid.NewGuid(), EventId = eventId, UserId = userId };
            _db.EventRegistrations.Add(existing);
        }

        existing.Status = status;
        existing.RegisteredAt = DateTime.UtcNow;
        existing.CancelledAt = null;

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return ToDto(existing);
    }

    public async Task CancelRegistrationAsync(Guid eventId, Guid userId, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var reg = await _db.EventRegistrations
            .FirstOrDefaultAsync(r => r.EventId == eventId && r.UserId == userId
                                      && r.Status != RegistrationStatus.Cancelled, ct)
            ?? throw new KeyNotFoundException("Registration not found.");

        if (reg.Status == RegistrationStatus.Attended)
            throw new InvalidOperationException("Attendance has already been recorded.");

        var freedSeat = reg.Status == RegistrationStatus.Registered;

        reg.Status = RegistrationStatus.Cancelled;
        reg.CancelledAt = DateTime.UtcNow;

        if (freedSeat)
        {
            var next = await _db.EventRegistrations
                .Where(r => r.EventId == eventId && r.Status == RegistrationStatus.Waitlisted)
                .OrderBy(r => r.RegisteredAt)
                .FirstOrDefaultAsync(ct);

            if (next is not null)
                next.Status = RegistrationStatus.Registered;
        }

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    private static DateTime ToUtc(DateTime value) =>
        value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Local).ToUniversalTime();

    private static void ValidateSchedule(DateTime startUtc, DateTime endUtc, bool requireFutureStart)
    {
        var nowUtc = DateTime.UtcNow;

        if (requireFutureStart && startUtc < nowUtc - PastStartGrace)
            throw new ArgumentException("Start time cannot be in the past.");

        if (endUtc <= startUtc)
            throw new ArgumentException("End time must be after start time.");
    }

    private static IQueryable<CampusEvent> ApplyFilter(IQueryable<CampusEvent> query, EventFilterDto filter)
    {
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim();
            query = query.Where(e => e.Title.Contains(s) ||
                                     e.Description.Contains(s) ||
                                     e.Location.Contains(s));
        }

        if (filter.Category.HasValue) query = query.Where(e => e.Category == filter.Category);
        if (filter.Status.HasValue) query = query.Where(e => e.Status == filter.Status);
        if (filter.ClubId.HasValue) query = query.Where(e => e.ClubId == filter.ClubId);
        if (filter.From.HasValue)
        {
            var fromUtc = ToUtc(filter.From.Value);
            query = query.Where(e => e.StartDateTime >= fromUtc);
        }
        if (filter.To.HasValue)
        {
            var toUtc = ToUtc(filter.To.Value);
            query = query.Where(e => e.StartDateTime <= toUtc);
        }
        if (filter.UpcomingOnly) query = query.Where(e => e.EndDateTime >= DateTime.UtcNow);

        return query;
    }

    private static async Task<IReadOnlyList<EventListItemDto>> ProjectAsync(IQueryable<CampusEvent> query, CancellationToken ct)
    {
        return await query
            .OrderBy(e => e.StartDateTime)
            .Select(e => new EventListItemDto
            {
                Id = e.Id,
                Title = e.Title,
                Category = e.Category,
                Status = e.Status,
                StartDateTime = e.StartDateTime,
                EndDateTime = e.EndDateTime,
                Location = e.Location,
                ImageUrl = e.ImageUrl,
                Capacity = e.Capacity,
                RegisteredCount = e.Registrations.Count(r =>
                    r.Status == RegistrationStatus.Registered || r.Status == RegistrationStatus.Attended)
            })
            .ToListAsync(ct);
    }

    private async Task<CampusEvent> GetEventOrThrowAsync(Guid id, CancellationToken ct, bool track = true)
    {
        var q = track ? _db.Events.AsQueryable() : _db.Events.AsNoTracking();
        return await q.FirstOrDefaultAsync(e => e.Id == id, ct)
               ?? throw new KeyNotFoundException("Event not found.");
    }

    private static void EnsureCanManage(CampusEvent ev, Guid userId, bool isAdmin)
    {
        if (!isAdmin && ev.OrganizerId != userId)
            throw new UnauthorizedAccessException("You are not allowed to manage this event.");
    }

    private static void Apply(CampusEvent ev, EventInputDto dto, DateTime startUtc, DateTime endUtc)
    {
        ev.Title = dto.Title.Trim();
        ev.Description = dto.Description.Trim();
        ev.Category = dto.Category;
        ev.StartDateTime = startUtc;
        ev.EndDateTime = endUtc;
        ev.Location = dto.Location.Trim();
        ev.Latitude = dto.Latitude;
        ev.Longitude = dto.Longitude;
        ev.ImageUrl = string.IsNullOrWhiteSpace(dto.ImageUrl) ? null : dto.ImageUrl.Trim();
        ev.Capacity = dto.Capacity;
        ev.ClubId = dto.ClubId;
    }

    private async Task<EventDto> BuildDtoAsync(CampusEvent ev, Guid userId, CancellationToken ct)
    {
        var registered = await _db.EventRegistrations.CountAsync(r => r.EventId == ev.Id &&
            (r.Status == RegistrationStatus.Registered || r.Status == RegistrationStatus.Attended), ct);

        var waitlist = await _db.EventRegistrations.CountAsync(r => r.EventId == ev.Id &&
            r.Status == RegistrationStatus.Waitlisted, ct);

        var mine = await _db.EventRegistrations
            .Where(r => r.EventId == ev.Id && r.UserId == userId && r.Status != RegistrationStatus.Cancelled)
            .Select(r => (RegistrationStatus?)r.Status)
            .FirstOrDefaultAsync(ct);

        return new EventDto
        {
            Id = ev.Id,
            Title = ev.Title,
            Description = ev.Description,
            Category = ev.Category,
            Status = ev.Status,
            StartDateTime = ev.StartDateTime,
            EndDateTime = ev.EndDateTime,
            Location = ev.Location,
            Latitude = ev.Latitude,
            Longitude = ev.Longitude,
            ImageUrl = ev.ImageUrl,
            Capacity = ev.Capacity,
            ClubId = ev.ClubId,
            OrganizerId = ev.OrganizerId,
            CreatedAt = ev.CreatedAt,
            UpdatedAt = ev.UpdatedAt,
            RegisteredCount = registered,
            WaitlistCount = waitlist,
            AvailableSpots = ev.Capacity.HasValue ? Math.Max(0, ev.Capacity.Value - registered) : null,
            MyRegistrationStatus = mine
        };
    }

    private static EventRegistrationDto ToDto(EventRegistration r) => new()
    {
        Id = r.Id,
        EventId = r.EventId,
        UserId = r.UserId,
        Status = r.Status,
        RegisteredAt = r.RegisteredAt
    };
}