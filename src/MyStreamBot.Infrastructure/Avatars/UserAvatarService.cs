using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MyStreamBot.Application.Integrations.AxelChat;
using MyStreamBot.Core.Entities;
using MyStreamBot.Core.Enums;
using MyStreamBot.Infrastructure.Persistence;

namespace MyStreamBot.Infrastructure.Avatars;

public sealed class UserAvatarService(
    HttpClient httpClient,
    IDbContextFactory<MyStreamBotDbContext> dbFactory,
    IOptions<AxelChatOptions> options,
    ILogger<UserAvatarService> logger)
{
    private const int MaxImageBytes = 2 * 1024 * 1024;
    private static readonly ConcurrentDictionary<string, (string Url, DateTime CheckedAtUtc)> RecentChecks = new();
    private readonly AxelChatOptions _options = options.Value;

    public async Task RefreshAsync(Platform platform, string platformUserId, string? avatarUrl, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(platformUserId) || string.IsNullOrWhiteSpace(avatarUrl))
            return;

        try
        {
            var uri = ResolveAvatarUri(avatarUrl);
            if (uri is null)
            {
                logger.LogWarning("[AVATAR] URL inválida ignorada: {AvatarUrl}", avatarUrl);
                return;
            }

            var cacheKey = $"{platform}:{platformUserId}";
            if (RecentChecks.TryGetValue(cacheKey, out var previous) &&
                previous.Url == uri.AbsoluteUri &&
                DateTime.UtcNow - previous.CheckedAtUtc < TimeSpan.FromMinutes(5))
                return;

            using var response = await httpClient.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("[AVATAR] Download falhou: HTTP {StatusCode} em {Url}", (int)response.StatusCode, uri);
                return;
            }

            var contentType = response.Content.Headers.ContentType?.MediaType?.ToLowerInvariant();
            if (contentType is not ("image/jpeg" or "image/png" or "image/webp" or "image/gif"))
            {
                logger.LogWarning("[AVATAR] Tipo de imagem não suportado: {ContentType}", contentType);
                return;
            }

            if (response.Content.Headers.ContentLength is > MaxImageBytes)
            {
                logger.LogWarning("[AVATAR] Imagem excede o limite de {MaxBytes} bytes.", MaxImageBytes);
                return;
            }

            await using var input = await response.Content.ReadAsStreamAsync(ct);
            await using var output = new MemoryStream();
            var buffer = new byte[81920];
            int read;
            while ((read = await input.ReadAsync(buffer, ct)) > 0)
            {
                if (output.Length + read > MaxImageBytes)
                {
                    logger.LogWarning("[AVATAR] Imagem excede o limite de {MaxBytes} bytes.", MaxImageBytes);
                    return;
                }
                await output.WriteAsync(buffer.AsMemory(0, read), ct);
            }

            var imageData = output.ToArray();
            if (imageData.Length == 0)
                return;

            await using var db = await dbFactory.CreateDbContextAsync(ct);
            var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(
                x => x.Platform == platform && x.PlatformUserId == platformUserId, ct);
            if (user is null)
                return;

            var stored = await db.UserAvatars.SingleOrDefaultAsync(x => x.UserId == user.Id, ct);
            if (stored is not null &&
                stored.ContentType == contentType &&
                stored.ImageData.AsSpan().SequenceEqual(imageData))
            {
                RecentChecks[cacheKey] = (uri.AbsoluteUri, DateTime.UtcNow);
                logger.LogDebug("[AVATAR] Imagem sem alterações para {Username}.", user.Username);
                return;
            }

            var action = stored is null ? "salva" : "atualizada";
            if (stored is null)
            {
                db.UserAvatars.Add(new UserAvatar
                {
                    UserId = user.Id,
                    ImageData = imageData,
                    ContentType = contentType!,
                    UpdatedAtUtc = DateTime.UtcNow
                });
            }
            else
            {
                stored.ImageData = imageData;
                stored.ContentType = contentType!;
                stored.UpdatedAtUtc = DateTime.UtcNow;
            }

            await db.SaveChangesAsync(ct);
            RecentChecks[cacheKey] = (uri.AbsoluteUri, DateTime.UtcNow);
            logger.LogInformation("[AVATAR] Imagem {Action} para {Username} ({Bytes} bytes).", action, user.Username, imageData.Length);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "[AVATAR] Não foi possível atualizar a imagem do usuário {UserId}.", platformUserId);
        }
    }

    private Uri? ResolveAvatarUri(string avatarUrl)
    {
        if (Uri.TryCreate(avatarUrl, UriKind.Absolute, out var absolute))
            return absolute.Scheme is "http" or "https" ? absolute : null;

        if (!Uri.TryCreate(avatarUrl, UriKind.Relative, out var relative))
            return null;

        var baseUrl = _options.Url.TrimEnd('/');
        if (baseUrl.StartsWith("ws://", StringComparison.OrdinalIgnoreCase))
            baseUrl = "http://" + baseUrl[5..];
        else if (baseUrl.StartsWith("wss://", StringComparison.OrdinalIgnoreCase))
            baseUrl = "https://" + baseUrl[6..];

        if (!Uri.TryCreate(baseUrl + "/", UriKind.Absolute, out var baseUri) ||
            baseUri.Scheme is not ("http" or "https"))
            return null;

        return new Uri(baseUri, relative);
    }
}
