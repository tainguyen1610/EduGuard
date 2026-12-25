namespace EduGuard.Models;

public class Account
{
    public int Id { get; set; }
    public required string UserName { get; set; }
    public required string PasswordHash { get; set; }
    public required string DisplayName { get; set; }
    public required AccountRole Role { get; set; }
}
