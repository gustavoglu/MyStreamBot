namespace MyStreamBot.Core.Entities;

public sealed class UserAvatar
{
    public long UserId { get; set; }
    public byte[] ImageData { get; set; } = [];
    public string ContentType { get; set; } = "image/jpeg";
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
