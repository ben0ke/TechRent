using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechRent.API.Data;

// A weboldalt (Frontend/TechRent.Web) maga az API szolgálja ki, így egy címen fut minden.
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
        // "$..." kulcs = hibás JSON, "adat" = hiányzó body: ezekhez nincs magyar üzenet
        var uzenet = ctx.ModelState
            .Where(kv => !kv.Key.StartsWith('$') && kv.Key != "adat")
            .SelectMany(kv => kv.Value!.Errors)
            .Select(e => e.ErrorMessage)
            .FirstOrDefault(m => m.Length > 0) ?? "Hibás adatformátum.";
        return new BadRequestObjectResult(new { message = uzenet });
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.Name = "TechRent.Auth";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Lax; // idegen oldalról jövő POST nem viszi a sütit (CSRF ellen)
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;
        // API-nál ne átirányítson a login oldalra, hanem státuszkódot adjon
        o.Events.OnRedirectToLogin = c => { c.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; };
        o.Events.OnRedirectToAccessDenied = c => { c.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; };
    });
builder.Services.AddAuthorization();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TechRentDbContext>();
    // shortcut: EnsureCreated nem frissíti a meglévő sémát; sémaváltozásnál töröld a techrent.db-t (vagy válts EF migrációra)
    db.Database.EnsureCreated();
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
// no-cache: a böngésző mindig ellenőrzi, van-e újabb verzió (frissítés után nem marad régi CSS/JS)
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl = "no-cache"
});
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
