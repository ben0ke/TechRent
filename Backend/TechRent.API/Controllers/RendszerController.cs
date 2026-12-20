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
    [Route("api/rendszer")]
    public class RendszerController : ControllerBase
    {
        private readonly TechRentDbContext db;

        public RendszerController(TechRentDbContext db) => this.db = db;

        // a weboldal ebből tudja, mutassa-e az online fizetést
        [HttpGet("beallitasok")]
        public object Beallitasok([FromServices] OnlineFizetes online) =>
            new { onlineFizetes = online.Bekapcsolva, kesedelmiSzazalek = Konstansok.KesedelmiSzazalek, maxElore = Konstansok.MaxElore };

        [HttpGet("naplo")]
        [Authorize(Roles = Konstansok.Admin)]
        public async Task<List<NaploDto>> Naplo(int darab = 200) =>
            (await db.Naplo.OrderByDescending(n => n.Id).Take(Math.Clamp(darab, 1, 1000)).ToListAsync()).Select(NaploDto.From).ToList();

        [HttpPost("emlekezteto")]
        [Authorize(Roles = Konstansok.Admin)]
        public async Task<object> EmlekeztetoKuldes([FromServices] Emlekezteto emlekezteto) =>
            new { kuldott = await emlekezteto.FuttatAsync() };
    }
}
