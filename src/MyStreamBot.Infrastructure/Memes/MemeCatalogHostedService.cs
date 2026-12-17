using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MyStreamBot.Core.Entities;
using MyStreamBot.Infrastructure.Persistence;

namespace MyStreamBot.Infrastructure.Memes;

public sealed class MemeCatalogHostedService(
    IDbContextFactory<MyStreamBotDbContext> dbFactory,
    ILogger<MemeCatalogHostedService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "memes");
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        await db.Database.ExecuteSqlRawAsync(
            "CREATE TABLE IF NOT EXISTS Memes (Id INTEGER NOT NULL CONSTRAINT PK_Memes PRIMARY KEY AUTOINCREMENT, AudioFileName TEXT NOT NULL, ImageFileName TEXT NULL, UpdatedAtUtc TEXT NOT NULL); CREATE UNIQUE INDEX IF NOT EXISTS IX_Memes_AudioFileName ON Memes (AudioFileName); CREATE TABLE IF NOT EXISTS MemeOverlayEvents (Id INTEGER NOT NULL CONSTRAINT PK_MemeOverlayEvents PRIMARY KEY AUTOINCREMENT, MemeId INTEGER NOT NULL, AudioFileName TEXT NOT NULL, ImageFileName TEXT NULL, CreatedAtUtc TEXT NOT NULL, IsPlayed INTEGER NOT NULL DEFAULT 0); CREATE INDEX IF NOT EXISTS IX_MemeOverlayEvents_IsPlayed_Id ON MemeOverlayEvents (IsPlayed, Id);",
            cancellationToken);

        if (!Directory.Exists(directory))
        {
            logger.LogWarning("[MEME] Pasta não encontrada: {Directory}", directory);
            return;
        }

        var audioFiles = Directory.EnumerateFiles(directory, "*.mp3", SearchOption.TopDirectoryOnly)
            .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var existing = await db.Memes.ToDictionaryAsync(x => x.AudioFileName, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var added = 0;
        var updated = 0;

        foreach (var audioPath in audioFiles)
        {
            var audioFileName = Path.GetFileName(audioPath);
            var stem = Path.GetFileNameWithoutExtension(audioPath);
            var imagePath = Directory.EnumerateFiles(directory, stem + "_img.*", SearchOption.TopDirectoryOnly)
                .FirstOrDefault(path => new[] { ".png", ".jpg", ".jpeg", ".webp" }.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase));
            var imageFileName = imagePath is null ? null : Path.GetFileName(imagePath);

            if (existing.TryGetValue(audioFileName, out var meme))
            {
                if (!string.Equals(meme.ImageFileName, imageFileName, StringComparison.Ordinal))
                {
                    meme.ImageFileName = imageFileName;
                    meme.UpdatedAtUtc = DateTime.UtcNow;
                    updated++;
                }
                continue;
            }

            db.Memes.Add(new Meme { AudioFileName = audioFileName, ImageFileName = imageFileName, UpdatedAtUtc = DateTime.UtcNow });
            added++;
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("[MEME] Catálogo sincronizado. Encontrados={Found} Novos={Added} Atualizados={Updated}", audioFiles.Length, added, updated);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}