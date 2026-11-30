using System.Security.Claims;
using CampusOne.Application.DTOs;
using CampusOne.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusOne.API.Controllers;

[ApiController]
[Route("[controller]")]
[Authorize]
public class EventsController : ControllerBase
{
    private const string ManagerRoles = "Admin,Staff,Prof";

    private readonly IEventsService _events;

    public EventsController(IEventsService events) => _events = events;

    private bool IsAdmin => User.IsInRole("Admin");

    private Guid UserId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : throw new UnauthorizedAccessException("User id claim is missing.");

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EventListItemDto>>> GetAll(
        [FromQuery] EventFilterDto filter, CancellationToken ct)
        => Ok(await _events.GetEventsAsync(filter, ct));

    [HttpGet("manage")]
    [Authorize(Roles = ManagerRoles)]
    public async Task<ActionResult<IReadOnlyList<EventListItemDto>>> GetManaged(
        [FromQuery] EventFilterDto filter, CancellationToken ct)
        => Ok(await _events.GetManagedEventsAsync(filter, UserId, IsAdmin, ct));

    [HttpGet("my")]
    public async Task<ActionResult<IReadOnlyList<EventListItemDto>>> GetMine(CancellationToken ct)
        => Ok(await _events.GetMyEventsAsync(UserId, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<EventDto>> GetById(Guid id, CancellationToken ct)
    {
        var ev = await _events.GetByIdAsync(id, UserId, IsAdmin, ct);
        return ev is null ? NotFound() : Ok(ev);
    }

    [HttpPost]
    [Authorize(Roles = ManagerRoles)]
    public Task<IActionResult> Create([FromBody] CreateEventDto dto, CancellationToken ct)
        => Handle(async () =>
        {
            var created = await _events.CreateAsync(dto, UserId, ct);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        });

    [HttpPut("{id:guid}")]
    [Authorize(Roles = ManagerRoles)]
    public Task<IActionResult> Update(Guid id, [FromBody] UpdateEventDto dto, CancellationToken ct)
        => Handle(async () => Ok(await _events.UpdateAsync(id, dto, UserId, IsAdmin, ct)));

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = ManagerRoles)]
    public Task<IActionResult> Delete(Guid id, CancellationToken ct)
        => Handle(async () =>
        {
            await _events.DeleteAsync(id, UserId, IsAdmin, ct);
            return NoContent();
        });

    [HttpPost("{id:guid}/publish")]
    [Authorize(Roles = ManagerRoles)]
    public Task<IActionResult> Publish(Guid id, CancellationToken ct)
        => Handle(async () => Ok(await _events.PublishAsync(id, UserId, IsAdmin, ct)));

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = ManagerRoles)]
    public Task<IActionResult> CancelEvent(Guid id, CancellationToken ct)
        => Handle(async () => Ok(await _events.CancelEventAsync(id, UserId, IsAdmin, ct)));

    [HttpGet("{id:guid}/attendees")]
    [Authorize(Roles = ManagerRoles)]
    public Task<IActionResult> GetAttendees(Guid id, CancellationToken ct)
        => Handle(async () => Ok(await _events.GetAttendeesAsync(id, UserId, IsAdmin, ct)));

    [HttpPost("{id:guid}/register")]
    public Task<IActionResult> Register(Guid id, CancellationToken ct)
        => Handle(async () => Ok(await _events.RegisterAsync(id, UserId, ct)));

    [HttpDelete("{id:guid}/register")]
    public Task<IActionResult> CancelRegistration(Guid id, CancellationToken ct)
        => Handle(async () =>
        {
            await _events.CancelRegistrationAsync(id, UserId, ct);
            return NoContent();
        });

    private async Task<IActionResult> Handle(Func<Task<IActionResult>> action)
    {
        try
        {
            return await action();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}