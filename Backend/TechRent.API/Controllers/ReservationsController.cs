using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechRent.API.Data;
using TechRent.API.Dtos;
using TechRent.API.Models;

namespace TechRent.API.Controllers
{
    [ApiController]
    [Authorize]
    public class ReservationsController : ControllerBase
    {
        private readonly TechRentDbContext db;

        public ReservationsController(TechRentDbContext db) => this.db = db;

        private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        private bool IsAdmin => User.IsInRole(Konstansok.Admin);

        // a még le nem járt előfoglalások; admin mindenkiét látja
        [HttpGet("api/reservations")]
        public async Task<List<ReservationDto>> GetAll()
        {
            var q = db.Reservations.Include(f => f.Device).Include(f => f.User).Where(f => f.VegDatum > DateTime.UtcNow);
            if (!IsAdmin) q = q.Where(f => f.UserId == UserId);
            return (await q.OrderBy(f => f.KezdoDatum).ToListAsync()).Select(ReservationDto.From).ToList();
        }

        // mikor nem szabad az eszköz: a futó kölcsönzés és az előfoglalások (név nélkül)
        [HttpGet("api/devices/{id:int}/foglaltsag")]
        [AllowAnonymous]
        public async Task<ActionResult<List<FoglaltsagDto>>> Foglaltsag(int id)
        {
            if (!await db.Devices.AnyAsync(d => d.Id == id)) return NotFound(new { message = "Az eszköz nem található." });
            var most = DateTime.UtcNow;
            var lista = (await db.Rentals.Where(r => r.DeviceId == id && r.VegDatum == null).ToListAsync())
                .Select(r => new FoglaltsagDto(RentalDto.Utc(r.KezdoDatum)!.Value, RentalDto.Utc(r.Hatarido)!.Value, "Kölcsönözve"))
                .Concat((await db.Reservations.Where(f => f.DeviceId == id && f.VegDatum > most).ToListAsync())
                    .Select(f => new FoglaltsagDto(RentalDto.Utc(f.KezdoDatum)!.Value, RentalDto.Utc(f.VegDatum)!.Value, "Előfoglalva")))
                .OrderBy(f => f.KezdoDatum).ToList();
            return lista;
        }

        [HttpPost("api/reservations")]
        public async Task<ActionResult<ReservationDto>> Create(ReservationCreateDto adat)
        {
            var ma = DateOnly.FromDateTime(DateTime.UtcNow);
            var nap = adat.KezdoDatum!.Value;
            if (nap <= ma) return BadRequest(new { message = "Előfoglalni legkorábban holnaptól lehet." });
            if (nap > ma.AddDays(Konstansok.MaxElore)) return BadRequest(new { message = $"Legfeljebb {Konstansok.MaxElore} nappal előre lehet foglalni." });

            var kezd = nap.ToDateTime(TimeOnly.MinValue);
            var veg = kezd.AddDays(adat.Napok);

            // SQLite-ban a tranzakció rögtön írási zárat kap: két egyidejű foglalás nem kerülheti el egymást
            await using var tx = await db.Database.BeginTransactionAsync();

            var d = await db.Devices.FindAsync(adat.DeviceId);
            if (d == null) return NotFound(new { message = "Az eszköz nem található." });
            if (d.Allapot == Konstansok.Szervizben) return Conflict(new { message = "Szervizben lévő eszköz nem foglalható." });

            var kolcsonzes = (await db.Rentals.Where(r => r.DeviceId == d.Id && r.VegDatum == null).ToListAsync()).FirstOrDefault();
            if (kolcsonzes != null && kolcsonzes.Hatarido > kezd)
                return Conflict(new { message = $"Az eszköz {kolcsonzes.Hatarido:yyyy. MM. dd.}-ig ki van kölcsönözve." });

            var utkozes = await db.Reservations
                .Where(f => f.DeviceId == d.Id && f.KezdoDatum < veg && f.VegDatum > kezd)
                .OrderBy(f => f.KezdoDatum).FirstOrDefaultAsync();
            if (utkozes != null)
                return Conflict(new { message = $"Erre az időszakra már van előfoglalás ({utkozes.KezdoDatum:yyyy. MM. dd.} – {utkozes.VegDatum.AddDays(-1):yyyy. MM. dd.})." });

            var f = new Reservation { DeviceId = d.Id, UserId = UserId, KezdoDatum = kezd, VegDatum = veg, Letrehozva = DateTime.UtcNow };
            db.Reservations.Add(f);
            db.Naploz(User, "Előfoglalás", $"{d.Megnevezes}, {nap:yyyy. MM. dd.}, {adat.Napok} nap");
            await db.SaveChangesAsync();
            await tx.CommitAsync();

            await db.Entry(f).Reference(x => x.Device).LoadAsync();
            await db.Entry(f).Reference(x => x.User).LoadAsync();
            return Created($"/api/reservations/{f.Id}", ReservationDto.From(f));
        }

        [HttpDelete("api/reservations/{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var f = await db.Reservations.Include(x => x.Device).Include(x => x.User).FirstOrDefaultAsync(x => x.Id == id);
            if (f == null) return NotFound(new { message = "Az előfoglalás nem található." });
            if (f.UserId != UserId && !IsAdmin) return StatusCode(403, new { message = "Ez nem a te előfoglalásod." });

            db.Reservations.Remove(f);
            db.Naploz(User, "Előfoglalás lemondása", $"{f.Device!.Megnevezes} ({f.User!.Nev}), {f.KezdoDatum:yyyy. MM. dd.}");
            await db.SaveChangesAsync();
            return NoContent();
        }
    }
}
