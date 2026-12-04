namespace CampusOne.Application.Settings;

public class EmailSettings
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public string SenderName { get; set; } = "CampusOne";
    public string SenderEmail { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FrontendResetUrl { get; set; } = "http://localhost:5173/reset-password";
    public string ResetTemplatePath { get; set; } = "EmailTemplates/PasswordResetEmail.html";
}