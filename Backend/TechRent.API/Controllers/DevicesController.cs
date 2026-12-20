using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechRent.API.Data;
using TechRent.API.Dtos;
using TechRent.API.Models;

namespace TechRent.API.Controllers
{
    [ApiController]
    [Route("api/devices")]
    public class DevicesController : ControllerBase
    {
        private readonly TechRentDbContext db;

        public DevicesController(TechRentDbContext db) => this.db = db;

        [HttpGet]
        public async Task<List<DeviceDto>> GetAll(string? allapot, string? kategoria)
        {
            var q = db.Devices.AsQueryable();
            if (!string.IsNullOrEmpty(allapot)) q = q.Where(d => d.Allapot == allapot);
            if (!string.IsNullOrEmpty(kategoria)) q = q.Where(d => d.Kategoria == kategoria);
            return await q.OrderBy(d => d.Id).Select(d => DeviceDto.From(d)).ToListAsync();
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<DeviceDto>> Get(int id)
        {
            var d = await db.Devices.FindAsync(id);
            return d == null ? NotFound(new { message = "Az eszköz nem található." }) : DeviceDto.From(d);
        }

        [HttpPost]
        [Authorize(Roles = Konstansok.Admin)]
        public async Task<ActionResult<DeviceDto>> Create(DeviceSaveDto adat)
        {
            if (adat.Allapot == Konstansok.Kolcsonozve)
                return BadRequest(new { message = "Új eszköz nem lehet Kölcsönözve állapotú." });

            var d = new Device();
            Masol(adat, d);
            db.Devices.Add(d);
            db.Naploz(User, "Új eszköz", $"{d.Megnevezes} ({d.Kategoria}, {d.NapiDij} Ft/nap)");
            await db.SaveChangesAsync();
            return CreatedAtAction(nameof(Get), new { id = d.Id }, DeviceDto.From(d));
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = Konstansok.Admin)]
        public async Task<ActionResult<DeviceDto>> Update(int id, DeviceSaveDto adat)
        {
            var d = await db.Devices.FindAsync(id);
            if (d == null) return NotFound(new { message = "Az eszköz nem található." });

            if (d.Allapot == Konstansok.Kolcsonozve && adat.Allapot != Konstansok.Kolcsonozve)
                return Conflict(new { message = "Az eszköz ki van kölcsönözve. Előbb vissza kell venni." });
            if (d.Allapot != Konstansok.Kolcsonozve && adat.Allapot == Konstansok.Kolcsonozve)
                return BadRequest(new { message = "Kölcsönözve állapotot csak kölcsönzéssel kaphat az eszköz." });

            Masol(adat, d);
            db.Naploz(User, "Eszköz módosítása", $"#{d.Id} {d.Megnevezes} ({d.Kategoria}, {d.NapiDij} Ft/nap, {d.Allapot})");
            try { await db.SaveChangesAsync(); }
            catch (DbUpdateConcurrencyException) { return Conflict(new { message = "Az eszköz állapota közben megváltozott. Frissítsd a listát." }); }
            return DeviceDto.From(d);
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = Konstansok.Admin)]
        public async Task<IActionResult> Delete(int id)
        {
            var d = await db.Devices.FindAsync(id);
            if (d == null) return NotFound(new { message = "Az eszköz nem található." });
            if (await db.Rentals.AnyAsync(r => r.DeviceId == id && r.VegDatum == null))
                return Conflict(new { message = "Az eszköz ki van kölcsönözve, ezért nem törölhető." });

            db.Devices.Remove(d);
            db.Naploz(User, "Eszköz törlése", $"#{d.Id} {d.Megnevezes}");
            try { await db.SaveChangesAsync(); }
            catch (DbUpdateConcurrencyException) { return Conflict(new { message = "Az eszköz állapota közben megváltozott. Frissítsd a listát." }); }
            return NoContent();
        }

        private static void Masol(DeviceSaveDto adat, Device d)
        {
            d.Megnevezes = adat.Megnevezes.Trim();
            d.Kategoria = adat.Kategoria;
            d.NapiDij = adat.NapiDij;
            d.Allapot = adat.Allapot;
        }
    }
}
