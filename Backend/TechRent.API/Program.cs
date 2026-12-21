using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;
using TechRent.API.Data;
using TechRent.API.Models;
using TechRent.API.Services;

// A weboldalt (Frontend/TechRent.Web) maga az API szolgálja ki, egy címen fut minden.
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    WebRootPath = Path.Combine("..", "..", "Frontend", "TechRent.Web")
});

var dbPath = Path.Combine(builder.Environment.ContentRootPath, "techrent.db");
builder.Services.AddDbContext<TechRentDbContext>(o => o.UseSqlite($"Data Source={dbPath}"));

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = ctx =>
    {
        var uzenet = ctx.ModelState
            .Where(kv => !kv.Key.StartsWith('$') && kv.Key != "adat")
            .SelectMany(kv => kv.Value!.Errors)
            .Select(e => e.ErrorMessage)
            .FirstOrDefault(m => m.Length > 0) ?? "Hibás adatformátum.";
        return new BadRequestObjectResult(new { message = uzenet });
    });

builder.Services.AddSingleton<EmailKuldo>();
builder.Services.AddSingleton<Emlekezteto>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<Emlekezteto>());
builder.Services.AddHttpClient<OnlineFizetes>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.Name = "TechRent.Auth";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Lax;
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;
        // API-nál ne átirányítson a login oldalra, hanem státuszkódot adjon
        o.Events.OnRedirectToLogin = c => { c.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; };
        o.Events.OnRedirectToAccessDenied = c => { c.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; };
        // jelszócsere vagy törölt felhasználó után a régi süti már nem enged be
        o.Events.OnValidatePrincipal = async c =>
        {
            var db = c.HttpContext.RequestServices.GetRequiredService<TechRentDbContext>();
            var id = int.TryParse(c.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var x) ? x : 0;
            var u = await db.Users.Where(x => x.Id == id).Select(x => new { x.JelszoHash, x.UtolsoAktivitas }).FirstOrDefaultAsync();
            if (u == null || c.Principal!.FindFirstValue(User.BelyegClaim) != User.JelszoBelyeg(u.JelszoHash))
            {
                c.RejectPrincipal();
                await c.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }
            // percenként legfeljebb egyszer írunk, nem minden kérésnél
            var most = DateTime.UtcNow;
            if (u.UtolsoAktivitas == null || u.UtolsoAktivitas < most.AddMinutes(-1))
                await db.Users.Where(x => x.Id == id).ExecuteUpdateAsync(s => s.SetProperty(x => x.UtolsoAktivitas, most));
        };
    });
builder.Services.AddAuthorization();

// jelszópróbálgatás ellen: IP-címenként 10 másodpercenként legfeljebb 5 belépési kísérlet
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("belepes", c => RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString() ?? "",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromSeconds(10) }));
    o.AddPolicy("jelszo", c => RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString() ?? "",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromSeconds(10) }));
    o.OnRejected = (c, t) => new ValueTask(c.HttpContext.Response.WriteAsJsonAsync(
        new { message = "Túl sok kísérlet. Várj néhány másodpercet." }, t));
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TechRentDbContext>();
    // shortcut: EnsureCreated nem frissíti a meglévő sémát, ezért régi sémájú adatbázisnál újra létrehozzuk
    // (a bemutató adatok elvesznek); éles rendszerhez EF Core migrációk kellenek
    const int semaVerzio = 3;
    if (File.Exists(dbPath) && SemaVerzio(db) != semaVerzio)
    {
        app.Logger.LogWarning("Régi adatbázis séma, az adatbázis újra létrejön a kezdő adatokkal.");
        db.Database.EnsureDeleted();
    }
    if (db.Database.EnsureCreated())
        db.Database.ExecuteSqlRaw($"PRAGMA user_version = {semaVerzio}");
    DbSeeder.Seed(db);
}

app.UseExceptionHandler(e => e.Run(async c =>
{
    c.Response.StatusCode = StatusCodes.Status500InternalServerError;
    await c.Response.WriteAsJsonAsync(new { message = "Szerverhiba történt." });
}));

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseDefaultFiles();
// no-cache
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl = "no-cache"
});
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();

app.Run();

static long SemaVerzio(TechRentDbContext db)
{
    var con = db.Database.GetDbConnection();
    con.Open();
    using var cmd = con.CreateCommand();
    cmd.CommandText = "PRAGMA user_version";
    var v = (long)cmd.ExecuteScalar()!;
    con.Close();
    return v;
}
