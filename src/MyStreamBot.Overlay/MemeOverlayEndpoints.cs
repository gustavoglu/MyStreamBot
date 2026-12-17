using Microsoft.EntityFrameworkCore;
using MyStreamBot.Infrastructure.Persistence;

namespace MyStreamBot.Overlay;

public static class MemeOverlayEndpoints
{
    public static void MapMemeOverlay(this WebApplication app)
    {
        app.MapGet("/meme", () => Results.Content(Html(), "text/html; charset=utf-8"));

        app.MapGet("/api/memes", async (IDbContextFactory<MyStreamBotDbContext> factory, CancellationToken ct) =>
        {
            await using var db = await factory.CreateDbContextAsync(ct);
            var memes = await db.Memes.AsNoTracking().OrderBy(x => x.Id)
                .Select(x => new { x.Id, x.AudioFileName, x.ImageFileName })
                .ToListAsync(ct);
            return Results.Ok(memes);
        });

        app.MapGet("/api/memes/next", async (IDbContextFactory<MyStreamBotDbContext> factory, CancellationToken ct) =>
        {
            await using var db = await factory.CreateDbContextAsync(ct);
            var item = await db.MemeOverlayEvents.AsNoTracking().Where(x => !x.IsPlayed)
                .OrderBy(x => x.Id).FirstOrDefaultAsync(ct);
            if (item is null) return Results.NoContent();
            return Results.Ok(new { item.Id, item.MemeId, item.AudioFileName, item.ImageFileName });
        });

        app.MapPost("/api/memes/{id:long}/played", async (long id, IDbContextFactory<MyStreamBotDbContext> factory, CancellationToken ct) =>
        {
            await using var db = await factory.CreateDbContextAsync(ct);
            var item = await db.MemeOverlayEvents.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (item is null) return Results.NotFound();
            item.IsPlayed = true;
            await db.SaveChangesAsync(ct);
            return Results.Ok();
        });

        app.MapGet("/api/memes/audio/{fileName}", (string fileName) =>
            ServeMemeFile(fileName, "audio/mpeg", ".mp3"));

        app.MapGet("/api/memes/image/{fileName}", (string fileName) =>
        {
            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            if (extension is not (".jpg" or ".jpeg" or ".png" or ".webp")) return Results.BadRequest();
            return ServeMemeFile(fileName, extension switch
            {
                ".png" => "image/png",
                ".webp" => "image/webp",
                _ => "image/jpeg"
            }, extension);
        });
    }

    private static IResult ServeMemeFile(string fileName, string contentType, string expectedExtension)
    {
        var safeName = Path.GetFileName(fileName);
        if (!string.Equals(safeName, fileName, StringComparison.Ordinal) ||
            !string.Equals(Path.GetExtension(safeName), expectedExtension, StringComparison.OrdinalIgnoreCase))
            return Results.BadRequest();
        var path = Path.Combine(AppContext.BaseDirectory, "memes", safeName);
        return File.Exists(path) ? Results.File(path, contentType, enableRangeProcessing: true) : Results.NotFound();
    }

    private static string Html() => """
<!doctype html>
<html lang="pt-BR"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>MyStreamBot - Memes</title>
<style>
*{box-sizing:border-box}html,body{margin:0;width:100%;height:100%;overflow:hidden;background:transparent}
#image{display:none;max-width:100%;max-height:100%;object-fit:contain;opacity:0;transform:scale(.94);transition:opacity .25s ease,transform .25s ease}
#image.show{display:block;opacity:1;transform:scale(1)}
</style></head><body><img id="image" alt=""><audio id="audio" preload="auto"></audio>
<script>
const image=document.getElementById('image'),audio=document.getElementById('audio');
let active=false;
async function acknowledge(id){try{await fetch('/api/memes/'+id+'/played',{method:'POST'})}catch(e){console.warn('[MEME-OVERLAY] ACK_ERROR',e)}}
async function play(item){
 active=true;image.className='';image.style.display='';image.removeAttribute('src');
 if(item.imageFileName){image.src='/api/memes/image/'+encodeURIComponent(item.imageFileName)+'?v='+item.id;image.onload=()=>image.className='show';image.onerror=()=>{image.style.display='none'}}
 audio.src='/api/memes/audio/'+encodeURIComponent(item.audioFileName)+'?v='+item.id;audio.load();
 try{
  await new Promise((resolve,reject)=>{const ready=()=>{cleanup();resolve()};const fail=()=>{cleanup();reject(new Error('Falha ao carregar áudio'))};const cleanup=()=>{audio.removeEventListener('canplay',ready);audio.removeEventListener('error',fail)};audio.addEventListener('canplay',ready,{once:true});audio.addEventListener('error',fail,{once:true});setTimeout(()=>{cleanup();reject(new Error('Timeout ao carregar áudio'))},10000)});
  await audio.play();
  await new Promise(resolve=>{audio.addEventListener('ended',resolve,{once:true});audio.addEventListener('error',resolve,{once:true})});
 }catch(error){console.error('[MEME-OVERLAY] PLAY_ERROR',item,error)}
 finally{await acknowledge(item.id);image.className='';image.removeAttribute('src');audio.pause();audio.removeAttribute('src');audio.load();active=false}
}
async function poll(){
 if(!active){try{const response=await fetch('/api/memes/next?ts='+Date.now(),{cache:'no-store'});if(response.ok){const item=await response.json();if(item)await play(item)}}catch(error){console.warn('[MEME-OVERLAY] POLL_ERROR',error)}}
 setTimeout(poll,700);
}
poll();
</script></body></html>
""";
}