using CampusOne.Application.DTOs;
using CampusOne.Application.DTOs;
using CampusOne.Domain.Entities;
using CampusOne.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CampusOne.API.Controllers;

[ApiController]
[Route("[controller]")]
[Authorize]
public class SupportController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public SupportController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSupportMessageDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Subject) || string.IsNullOrWhiteSpace(dto.Message))
            return BadRequest(new { message = "Subject and message are required." });

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? User.FindFirstValue("sub");

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var item = new SupportMessage
        {
            UserId = userId,
            Subject = dto.Subject.Trim(),
            Message = dto.Message.Trim(),
            Status = "Open",
            CreatedAtUtc = DateTime.UtcNow
        };

        _context.SupportMessages.Add(item);
        await _context.SaveChangesAsync(ct);

        return Ok(new SupportMessageDto
        {
            Id = item.Id,
            UserId = item.UserId,
            Subject = item.Subject,
            Message = item.Message,
            AdminReply = item.AdminReply,
            Status = item.Status,
            CreatedAtUtc = item.CreatedAtUtc,
            RepliedAtUtc = item.RepliedAtUtc
        });
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMyMessages(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? User.FindFirstValue("sub");

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var items = await _context.SupportMessages
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new SupportMessageDto
            {
                Id = x.Id,
                UserId = x.UserId,
                Subject = x.Subject,
                Message = x.Message,
                AdminReply = x.AdminReply,
                Status = x.Status,
                CreatedAtUtc = x.CreatedAtUtc,
                RepliedAtUtc = x.RepliedAtUtc
            })
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var items = await (
            from s in _context.SupportMessages.AsNoTracking()
            join u in _context.Users.AsNoTracking() on s.UserId equals u.Id into userJoin
            from u in userJoin.DefaultIfEmpty()
            orderby s.Status == "Open" descending, s.CreatedAtUtc descending
            select new SupportMessageDto
            {
                Id = s.Id,
                UserId = s.UserId,
                UserFullName = u != null ? (u.FirstName + " " + u.LastName).Trim() : "User",
                UserEmail = u != null ? (u.Email ?? "") : "",
                Subject = s.Subject,
                Message = s.Message,
                AdminReply = s.AdminReply,
                Status = s.Status,
                CreatedAtUtc = s.CreatedAtUtc,
                RepliedAtUtc = s.RepliedAtUtc
            }
        ).ToListAsync(ct);

        return Ok(items);
    }

    [HttpPost("{id:int}/reply")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Reply(int id, [FromBody] ReplySupportMessageDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Reply))
            return BadRequest(new { message = "Reply cannot be empty." });

        var item = await _context.SupportMessages.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (item == null)
            return NotFound(new { message = "Support message not found." });

        item.AdminReply = dto.Reply.Trim();
        item.Status = "Replied";
        item.RepliedAtUtc = DateTime.UtcNow;

        await _context.SaveChangesAsync(ct);

        return Ok(new SupportMessageDto
        {
            Id = item.Id,
            UserId = item.UserId,
            Subject = item.Subject,
            Message = item.Message,
            AdminReply = item.AdminReply,
            Status = item.Status,
            CreatedAtUtc = item.CreatedAtUtc,
            RepliedAtUtc = item.RepliedAtUtc
        });
    }
}