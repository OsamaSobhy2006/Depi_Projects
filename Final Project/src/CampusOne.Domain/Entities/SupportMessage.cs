namespace CampusOne.Domain.Entities;

public class SupportMessage
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? AdminReply { get; set; }
    public string Status { get; set; } = "Open"; 
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? RepliedAtUtc { get; set; }
}