namespace MyStreamBot.Core.Entities;

public sealed class Meme
{
    public long Id { get; set; }
    public string AudioFileName { get; set; } = string.Empty;
    public string? ImageFileName { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
