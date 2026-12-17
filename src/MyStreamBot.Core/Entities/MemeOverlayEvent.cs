namespace MyStreamBot.Core.Entities;

public sealed class MemeOverlayEvent
{
    public long Id { get; set; }
    public long MemeId { get; set; }
    public string AudioFileName { get; set; } = string.Empty;
    public string? ImageFileName { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public bool IsPlayed { get; set; }
}
