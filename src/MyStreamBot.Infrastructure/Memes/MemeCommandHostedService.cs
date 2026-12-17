using System.Collections.Concurrent;
using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MyStreamBot.Application.Integrations.AxelChat;
using MyStreamBot.Application.Services;
using MyStreamBot.Core.Enums;
using MyStreamBot.Infrastructure.Persistence;

namespace MyStreamBot.Infrastructure.Memes;

public sealed class MemeCommandHostedService(
    IAxelChatClient axelChatClient,
    IServiceScopeFactory scopeFactory,
    IDbContextFactory<MyStreamBotDbContext> dbFactory,
    ILogger<MemeCommandHostedService> logger) : BackgroundService
{
    private const string Command = "!meme";
    private const long MemeCost = 20;
    private readonly Channel<MemeRequest> _queue = Channel.CreateUnbounded<MemeRequest>(
        new UnboundedChannelOptions { SingleReader = true, SingleWriter = false });
    private readonly ConcurrentDictionary<string, byte> _processed = new();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        axelChatClient.EventReceived += OnAxelChatEventAsync;
        logger.LogInformation("[MEME] Serviço iniciado. {Command} custa {Cost} pontos.", Command, MemeCost);
        try
        {
            await foreach (var request in _queue.Reader.ReadAllAsync(stoppingToken))
                await ProcessAsync(request, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
        finally
        {
            axelChatClient.EventReceived -= OnAxelChatEventAsync;
        }
    }

    private Task OnAxelChatEventAsync(AxelChatEvent evt, CancellationToken ct)
    {
        if (ct.IsCancellationRequested ||
            (!string.Equals(evt.Type, "NEW_MESSAGES_RECEIVED", StringComparison.OrdinalIgnoreCase) &&
             !string.Equals(evt.Type, "MESSAGES_CHANGED", StringComparison.OrdinalIgnoreCase)))
            return Task.CompletedTask;

        foreach (var message in evt.Messages)
        {
            if (message.Deleted || string.IsNullOrWhiteSpace(message.Text)) continue;
            var parts = message.Text.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2 || !parts[0].Equals(Command, StringComparison.OrdinalIgnoreCase) ||
                !long.TryParse(parts[1], out var memeId) || memeId <= 0) continue;
            if (!string.IsNullOrWhiteSpace(message.MessageId) && !_processed.TryAdd(message.MessageId, 0)) continue;

            _queue.Writer.TryWrite(new MemeRequest(
                message.MessageId, message.UserId, message.Username, message.AvatarUrl,
                message.Platform, memeId));
        }
        return Task.CompletedTask;
    }

    private async Task ProcessAsync(MemeRequest request, CancellationToken ct)
    {
        try
        {
            var directory = Path.Combine(AppContext.BaseDirectory, "memes");
            await using var db = await dbFactory.CreateDbContextAsync(ct);
            var meme = await db.Memes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.MemeId, ct);
            if (meme is null)
            {
                logger.LogInformation("[MEME] ID inexistente. MemeId={MemeId} User={User}", request.MemeId, request.Username);
                return;
            }

            var audioPath = Path.Combine(directory, meme.AudioFileName);
            if (!File.Exists(audioPath))
            {
                logger.LogWarning("[MEME] Áudio não encontrado. MemeId={MemeId} File={File}", meme.Id, meme.AudioFileName);
                return;
            }

            var imagePath = string.IsNullOrWhiteSpace(meme.ImageFileName) ? null : Path.Combine(directory, meme.ImageFileName);
            var imageFileName = imagePath is not null && File.Exists(imagePath) ? meme.ImageFileName : null;

            await using var scope = scopeFactory.CreateAsyncScope();
            var economy = scope.ServiceProvider.GetRequiredService<EconomyService>();
            var spend = await economy.TrySpendAsync(
                request.Platform, request.PlatformUserId, request.Username, request.AvatarUrl,
                $"meme:{request.MessageId}", MemeCost, PointTransactionType.Meme,
                $"Meme #{meme.Id}: {Path.GetFileNameWithoutExtension(meme.AudioFileName)}", ct);

            if (!spend.Spent)
            {
                logger.LogInformation("[MEME] Resgate recusado. User={User} MemeId={MemeId} Balance={Balance} Cost={Cost}", request.Username, meme.Id, spend.Balance, MemeCost);
                return;
            }

            await using var eventDb = await dbFactory.CreateDbContextAsync(ct);
            eventDb.MemeOverlayEvents.Add(new MyStreamBot.Core.Entities.MemeOverlayEvent
            {
                MemeId = meme.Id,
                AudioFileName = meme.AudioFileName,
                ImageFileName = imageFileName,
                CreatedAtUtc = DateTime.UtcNow
            });
            await eventDb.SaveChangesAsync(ct);
            logger.LogInformation("[MEME] Adicionado à fila. User={User} MemeId={MemeId} Balance={Balance}", request.Username, meme.Id, spend.Balance);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        catch (Exception ex)
        {
            logger.LogError(ex, "[MEME] Falha ao processar comando. User={User} MemeId={MemeId}", request.Username, request.MemeId);
        }
    }

    private sealed record MemeRequest(string MessageId, string PlatformUserId, string Username,
        string? AvatarUrl, Platform Platform, long MemeId);
}
