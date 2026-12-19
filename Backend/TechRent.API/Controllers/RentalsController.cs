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
    [Route("api/rentals")]
    [Authorize]
    public class RentalsController : ControllerBase
    {
        private readonly TechRentDbContext db;

        public RentalsController(TechRentDbContext db) => this.db = db;

        private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        private bool IsAdmin => User.IsInRole(Konstansok.Admin);

        // admin mindenkiét látja, dolgozó csak a sajátját
        [HttpGet]
        public async Task<List<RentalDto>> GetAll(bool? aktiv)
        {
            var q = db.Rentals.Include(r => r.Device).Include(r => r.User).AsQueryable();
            if (!IsAdmin) q = q.Where(r => r.UserId == UserId);
            if (aktiv == true) q = q.Where(r => r.VegDatum == null);
            if (aktiv == false) q = q.Where(r => r.VegDatum != null);
            var lista = await q.OrderByDescending(r => r.Id).ToListAsync();
            return lista.Select(RentalDto.From).ToList();
        }

        [HttpPost]
        public async Task<ActionResult<RentalDto>> Create(RentalCreateDto adat)
        {
            // fizetési adat: bankkártyánál csak a saját mentett kártya választható
            string fizetesiAdat = adat.FizetesiMod;
            if (adat.FizetesiMod == Konstansok.Bankkartya)
            {
                var kartya = await db.PaymentMethods.FirstOrDefaultAsync(p => p.Id == adat.KartyaId && p.UserId == UserId);
                if (kartya == null) return BadRequest(new { message = "A kiválasztott kártya nem található." });
                if (!Kartyak.LejaratRendben(kartya.Lejarat, DateTime.UtcNow)) return BadRequest(new { message = "A kiválasztott kártya lejárt." });
                fizetesiAdat = KartyaDto.From(kartya).Megjelenites;
            }

            await using var tx = await db.Database.BeginTransactionAsync();

            // feltételes UPDATE: két egyidejű kérésből csak az egyik nyerhet
            var foglalt = await db.Devices
                .Where(d => d.Id == adat.DeviceId && d.Allapot == Konstansok.Elerheto)
                .ExecuteUpdateAsync(s => s.SetProperty(d => d.Allapot, Konstansok.Kolcsonozve));
            if (foglalt == 0)
            {
                return await db.Devices.AnyAsync(d => d.Id == adat.DeviceId)
                    ? Conflict(new { message = "Az eszköz jelenleg nem kölcsönözhető." })
                    : NotFound(new { message = "Az eszköz nem található." });
            }

            var dij = await db.Devices.Where(d => d.Id == adat.DeviceId).Select(d => d.NapiDij).FirstAsync();
            var rental = new Rental
            {
                DeviceId = adat.DeviceId,
                UserId = UserId,
                KezdoDatum = DateTime.UtcNow,
                Napok = adat.Napok,
                Osszeg = dij * adat.Napok,
                FizetesiMod = adat.FizetesiMod,
                FizetesiAdat = fizetesiAdat,
                // shortcut: a kártyás fizetés szimulált (nincs bank), azonnal fizetettnek számít; valódi rendszerben fizetési szolgáltató kell
                Fizetve = adat.FizetesiMod == Konstansok.Bankkartya
            };
            db.Rentals.Add(rental);
            await db.SaveChangesAsync();
            await tx.CommitAsync();

            await db.Entry(rental).Reference(r => r.Device).LoadAsync();
            await db.Entry(rental).Reference(r => r.User).LoadAsync();
            return Created($"/api/rentals/{rental.Id}", RentalDto.From(rental));
        }

        [HttpPut("{id:int}/visszahozas")]
        public async Task<ActionResult<RentalDto>> Return(int id)
        {
            var r = await db.Rentals.Include(x => x.Device).Include(x => x.User).FirstOrDefaultAsync(x => x.Id == id);
            if (r == null) return NotFound(new { message = "A kölcsönzés nem található." });
            if (r.UserId != UserId && !IsAdmin) return StatusCode(403, new { message = "Ez nem a te kölcsönzésed." });
            if (r.VegDatum != null) return Conflict(new { message = "Ez a kölcsönzés már le van zárva." });

            r.VegDatum = DateTime.UtcNow;
            r.Device!.Allapot = Konstansok.Elerheto;
            await db.SaveChangesAsync();
            return RentalDto.From(r);
        }

        // átutalás / készpénz beérkezésének rögzítése
        [HttpPut("{id:int}/fizetve")]
        [Authorize(Roles = Konstansok.Admin)]
        public async Task<ActionResult<RentalDto>> Paid(int id)
        {
            var r = await db.Rentals.Include(x => x.Device).Include(x => x.User).FirstOrDefaultAsync(x => x.Id == id);
            if (r == null) return NotFound(new { message = "A kölcsönzés nem található." });
            if (r.Fizetve) return Conflict(new { message = "Ez a kölcsönzés már ki van fizetve." });

            r.Fizetve = true;
            await db.SaveChangesAsync();
            return RentalDto.From(r);
        }
    }
}
