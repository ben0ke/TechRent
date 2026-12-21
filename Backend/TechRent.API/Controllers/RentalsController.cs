using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechRent.API.Data;
using TechRent.API.Dtos;
using TechRent.API.Models;
using TechRent.API.Services;

namespace TechRent.API.Controllers
{
    [ApiController]
    [Route("api/rentals")]
    [Authorize]
    public class RentalsController : ControllerBase
    {
        private readonly TechRentDbContext db;
        private readonly OnlineFizetes online;
        private readonly IConfiguration cfg;

        public RentalsController(TechRentDbContext db, OnlineFizetes online, IConfiguration cfg)
        {
            this.db = db;
            this.online = online;
            this.cfg = cfg;
        }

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
            string fizetesiAdat = adat.FizetesiMod;
            if (adat.FizetesiMod == Konstansok.Bankkartya)
            {
                var kartya = await db.PaymentMethods.FirstOrDefaultAsync(p => p.Id == adat.KartyaId && p.UserId == UserId);
                if (kartya == null) return BadRequest(new { message = "A kiválasztott kártya nem található." });
                if (!Kartyak.LejaratRendben(kartya.Lejarat, DateTime.UtcNow)) return BadRequest(new { message = "A kiválasztott kártya lejárt." });
                fizetesiAdat = KartyaDto.From(kartya).Megjelenites;
            }
            if (adat.FizetesiMod == Konstansok.Online)
            {
                if (!online.Bekapcsolva) return BadRequest(new { message = "Az online fizetés nincs beállítva." });
                var napiDij = await db.Devices.Where(d => d.Id == adat.DeviceId).Select(d => d.NapiDij).FirstOrDefaultAsync();
                if (napiDij > 0 && napiDij * adat.Napok < Services.OnlineFizetes.MinimumFt)
                    return BadRequest(new { message = $"Online csak {Services.OnlineFizetes.MinimumFt} Ft feletti összeg fizethető." });
                fizetesiAdat = "Online (Stripe)";
            }

            // SQLite-ban a tranzakció rögtön írási zárat kap, így a foglalások ellenőrzése és a kölcsönzés nem keveredhet
            await using var tx = await db.Database.BeginTransactionAsync();

            var foglalt = await db.Devices
                .Where(d => d.Id == adat.DeviceId && d.Allapot == Konstansok.Elerheto)
                .ExecuteUpdateAsync(s => s.SetProperty(d => d.Allapot, Konstansok.Kolcsonozve));
            if (foglalt == 0)
            {
                return await db.Devices.AnyAsync(d => d.Id == adat.DeviceId)
                    ? Conflict(new { message = "Az eszköz jelenleg nem kölcsönözhető." })
                    : NotFound(new { message = "Az eszköz nem található." });
            }

            // más előfoglalásába nem lóghat bele; a return a tranzakciót visszagörgeti, az eszköz Elérhető marad
            var most = DateTime.UtcNow;
            var veg = most.AddDays(adat.Napok);
            var masik = await db.Reservations
                .Where(f => f.DeviceId == adat.DeviceId && f.UserId != UserId && f.KezdoDatum < veg && f.VegDatum > most)
                .OrderBy(f => f.KezdoDatum).FirstOrDefaultAsync();
            if (masik != null)
            {
                var maxNap = (int)(masik.KezdoDatum - most).TotalDays;
                return Conflict(new
                {
                    message = maxNap >= 1
                        ? $"Az eszköz {masik.KezdoDatum:yyyy. MM. dd.}-tól előre le van foglalva, legfeljebb {maxNap} napra kölcsönözhető."
                        : "Az eszköz erre az időszakra előre le van foglalva."
                });
            }

            var dij = await db.Devices.Where(d => d.Id == adat.DeviceId).Select(d => d.NapiDij).FirstAsync();
            var rental = new Rental
            {
                DeviceId = adat.DeviceId,
                UserId = UserId,
                KezdoDatum = most,
                Napok = adat.Napok,
                Osszeg = dij * adat.Napok,
                FizetesiMod = adat.FizetesiMod,
                FizetesiAdat = fizetesiAdat,
                Fizetve = adat.FizetesiMod == Konstansok.Bankkartya
            };
            db.Rentals.Add(rental);

            // a saját, most induló előfoglalás ezzel átvéve
            var sajat = await db.Reservations
                .Where(f => f.DeviceId == adat.DeviceId && f.UserId == UserId && f.KezdoDatum < veg && f.VegDatum > most).ToListAsync();
            db.Reservations.RemoveRange(sajat);

            var megnevezes = await db.Devices.Where(d => d.Id == adat.DeviceId).Select(d => d.Megnevezes).FirstAsync();
            db.Naploz(User, "Kölcsönzés", $"{megnevezes}, {adat.Napok} nap, {rental.Osszeg} Ft, {fizetesiAdat}" +
                (sajat.Count > 0 ? " (előfoglalás átvéve)" : ""));
            await db.SaveChangesAsync();
            await tx.CommitAsync();

            await db.Entry(rental).Reference(r => r.Device).LoadAsync();
            await db.Entry(rental).Reference(r => r.User).LoadAsync();
            return Created($"/api/rentals/{rental.Id}", RentalDto.From(rental));
        }

        [HttpPut("{id:int}/visszahozas")]
        public async Task<ActionResult<RentalDto>> Return(int id)
        {
            // a zár az olvasás előtt kell: két egyidejű visszahozásból a második már lezártnak látja
            await using var tx = await db.Database.BeginTransactionAsync();
            var r = await db.Rentals.Include(x => x.Device).Include(x => x.User).FirstOrDefaultAsync(x => x.Id == id);
            if (r == null) return NotFound(new { message = "A kölcsönzés nem található." });
            if (r.UserId != UserId && !IsAdmin) return StatusCode(403, new { message = "Ez nem a te kölcsönzésed." });
            if (r.VegDatum != null) return Conflict(new { message = "Ez a kölcsönzés már le van zárva." });

            var most = DateTime.UtcNow;
            r.KesedelmiDij = r.AktualisKesedelmiDij(most);
            r.VegDatum = most;
            r.Device!.Allapot = Konstansok.Elerheto;
            db.Naploz(User, "Visszahozás", $"{r.Device.Megnevezes} ({r.User!.Nev})" +
                (r.KesedelmiDij > 0 ? $", {r.KesoNapok(most)} nap késés, késedelmi díj: {r.KesedelmiDij} Ft" : ""));
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return RentalDto.From(r);
        }

        [HttpPut("{id:int}/fizetve")]
        [Authorize(Roles = Konstansok.Admin)]
        public async Task<ActionResult<RentalDto>> Paid(int id)
        {
            var r = await db.Rentals.Include(x => x.Device).Include(x => x.User).FirstOrDefaultAsync(x => x.Id == id);
            if (r == null) return NotFound(new { message = "A kölcsönzés nem található." });
            var fizetendo = r.Fizetendo(DateTime.UtcNow);
            if (fizetendo == 0) return Conflict(new { message = "Ez a kölcsönzés már ki van fizetve." });
            if (r.Fizetve && r.VegDatum == null)
                return Conflict(new { message = "Az alapdíj ki van fizetve. A késedelmi díj a visszavétel után rögzíthető." });

            var rogzitett = r.VegDatum == null ? r.Osszeg : fizetendo;
            r.Fizetve = true;
            if (r.VegDatum != null) r.KesedelmiFizetve = true;
            db.Naploz(User, "Befizetés", $"{r.Device!.Megnevezes} ({r.User!.Nev}): {rogzitett} Ft, {r.FizetesiMod}");
            await db.SaveChangesAsync();
            return RentalDto.From(r);
        }

        // Stripe fizetési oldal a saját, még nem fizetett kölcsönzéshez
        [HttpPost("{id:int}/online-fizetes")]
        public async Task<IActionResult> OnlineFizetesInditas(int id)
        {
            if (!online.Bekapcsolva) return BadRequest(new { message = "Az online fizetés nincs beállítva." });
            var r = await db.Rentals.Include(x => x.Device).FirstOrDefaultAsync(x => x.Id == id);
            if (r == null) return NotFound(new { message = "A kölcsönzés nem található." });
            if (r.UserId != UserId) return StatusCode(403, new { message = "Ez nem a te kölcsönzésed." });

            var osszeg = r.OnlineFizetheto();
            if (osszeg == 0)
                return Conflict(new { message = r.VegDatum == null && r.Fizetendo(DateTime.UtcNow) > 0
                    ? "A késedelmi díj a visszahozás után fizethető."
                    : "Ennél a kölcsönzésnél nincs fizetendő összeg." });
            if (osszeg < Services.OnlineFizetes.MinimumFt)
                return BadRequest(new { message = $"Online csak {Services.OnlineFizetes.MinimumFt} Ft feletti összeg fizethető." });

            var oldal = cfg["Oldal:Cim"]!.TrimEnd('/');
            try
            {
                var url = await online.FizetesiOldalAsync(r.Id, UserId, r.Device!.Megnevezes, osszeg,
                    oldal + "/fiok.html?session_id={CHECKOUT_SESSION_ID}", oldal + "/fiok.html?fizetes=megszakitva");
                return Ok(new { url });
            }
            catch (HttpRequestException)
            {
                return StatusCode(502, new { message = "Az online fizetés most nem érhető el." });
            }
        }

        // a Stripe oldalról visszatérve ellenőrizzük a fizetést (helyi gépen webhook nem érne el minket)
        [HttpPost("online-ellenorzes")]
        public async Task<ActionResult<RentalDto>> OnlineEllenorzes(OnlineEllenorzesDto adat)
        {
            if (!online.Bekapcsolva) return BadRequest(new { message = "Az online fizetés nincs beállítva." });
            Services.OnlineFizetes.Eredmeny e;
            try { e = await online.LekerdezAsync(adat.SessionId); }
            catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
            catch (HttpRequestException) { return StatusCode(502, new { message = "Az online fizetés most nem érhető el." }); }

            if (e.UserId != UserId) return StatusCode(403, new { message = "Ez nem a te fizetésed." });
            var r = await db.Rentals.Include(x => x.Device).Include(x => x.User).FirstOrDefaultAsync(x => x.Id == e.RentalId);
            if (r == null) return NotFound(new { message = "A kölcsönzés nem található." });
            if (!e.Fizetve) return BadRequest(new { message = "A fizetés nem fejeződött be." });

            if (r.OnlineFizetesId != adat.SessionId)
            {
                var maradek = e.OsszegFt;
                if (!r.Fizetve && maradek >= r.Osszeg) { r.Fizetve = true; maradek -= r.Osszeg; }
                if (r.VegDatum != null && !r.KesedelmiFizetve && maradek >= r.KesedelmiDij) r.KesedelmiFizetve = true;
                r.OnlineFizetesId = adat.SessionId;
                db.Naploz(User, "Online fizetés", $"{r.Device!.Megnevezes}: {e.OsszegFt} Ft (Stripe)");
                await db.SaveChangesAsync();
            }
            return RentalDto.From(r);
        }
    }
}
