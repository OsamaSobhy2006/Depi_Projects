namespace CampusOne.Application.DTOs;

public class CreateSupportMessageDto
{
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

public class ReplySupportMessageDto
{
    public string Reply { get; set; } = string.Empty;
}

public class SupportMessageDto
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string UserFullName { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? AdminReply { get; set; }
    public string Status { get; set; } = "Open";
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? RepliedAtUtc { get; set; }
}