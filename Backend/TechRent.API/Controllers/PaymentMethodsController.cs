using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechRent.API.Data;
using TechRent.API.Dtos;
using TechRent.API.Models;

namespace TechRent.API.Controllers
{
    // Mentett fizetési módok (bankkártyák). Mindenki csak a sajátját látja és kezeli.
    [ApiController]
    [Route("api/payment-methods")]
    [Authorize]
    public class PaymentMethodsController : ControllerBase
    {
        private readonly TechRentDbContext db;

        public PaymentMethodsController(TechRentDbContext db) => this.db = db;

        private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpGet]
        public async Task<List<KartyaDto>> GetAll() =>
            (await db.PaymentMethods.Where(p => p.UserId == UserId).OrderBy(p => p.Id).ToListAsync())
                .Select(KartyaDto.From).ToList();

        [HttpPost]
        public async Task<ActionResult<KartyaDto>> Create(KartyaSaveDto adat)
        {
            var szam = adat.Szamjegyek;
            var kartya = new PaymentMethod
            {
                UserId = UserId,
                Birtokos = adat.Birtokos.Trim(),
                Marka = Kartyak.Marka(szam),
                Utolso4 = szam[^4..],
                Lejarat = adat.Lejarat
            };
            db.PaymentMethods.Add(kartya);
            await db.SaveChangesAsync();
            return Created($"/api/payment-methods/{kartya.Id}", KartyaDto.From(kartya));
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            // más kártyájára is 404, hogy ne derüljön ki, létezik-e
            var torolt = await db.PaymentMethods.Where(p => p.Id == id && p.UserId == UserId).ExecuteDeleteAsync();
            return torolt == 0 ? NotFound(new { message = "A kártya nem található." }) : NoContent();
        }
    }
}
