using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using TechRent.API.Data;
using TechRent.API.Dtos;
using TechRent.API.Models;
using TechRent.API.Services;

namespace TechRent.API.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly TechRentDbContext db;
        private readonly EmailKuldo email;
        private readonly IConfiguration cfg;
        private readonly ILogger<AuthController> log;
        private readonly PasswordHasher<User> hasher = new();

        public AuthController(TechRentDbContext db, EmailKuldo email, IConfiguration cfg, ILogger<AuthController> log)
        {
            this.db = db;
            this.email = email;
            this.cfg = cfg;
            this.log = log;
        }

        [HttpPost("register")]
        public async Task<ActionResult<UserDto>> Register(RegisterDto adat)
        {
            var email = adat.Email.Trim().ToLowerInvariant();
            if (await db.Users.AnyAsync(u => u.Email == email))
                return Conflict(new { message = "Ez az e-mail cím már foglalt." });

            var user = new User { Nev = adat.Nev.Trim(), Email = email, Jogosultsag = Konstansok.Dolgozo };
            user.JelszoHash = hasher.HashPassword(user, adat.Jelszo);
            db.Users.Add(user);
            db.Naploz(null, user.Nev, "Regisztráció", user.Email);
            try { await db.SaveChangesAsync(); }
            catch (DbUpdateException) { return Conflict(new { message = "Ez az e-mail cím már foglalt." }); } // két egyidejű regisztráció: az egyedi index fogja meg

            await Bejelentkeztet(user);
            return Created("/api/auth/me", UserDto.From(user));
        }

        [HttpPost("login")]
        [EnableRateLimiting("belepes")]
        public async Task<ActionResult<UserDto>> Login(LoginDto adat)
        {
            var email = adat.Email.Trim().ToLowerInvariant();
            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null || hasher.VerifyHashedPassword(user, user.JelszoHash, adat.Jelszo) == PasswordVerificationResult.Failed)
            {
                db.Naploz(user?.Id, user?.Nev ?? "ismeretlen", "Sikertelen belépés", email.Length > 100 ? email[..100] : email);
                await db.SaveChangesAsync();
                return Unauthorized(new { message = "Hibás e-mail cím vagy jelszó." });
            }

            user.UtolsoAktivitas = DateTime.UtcNow;
            db.Naploz(user.Id, user.Nev, "Belépés", user.Email);
            await db.SaveChangesAsync();
            await Bejelentkeztet(user);
            return UserDto.From(user);
        }

        // Mindig ugyanazt válaszoljuk, hogy ne lehessen kideríteni, kinek van fiókja.
        [HttpPost("elfelejtett-jelszo")]
        [EnableRateLimiting("jelszo")]
        public async Task<IActionResult> ElfelejtettJelszo(ElfelejtettDto adat)
        {
            var cim = adat.Email.Trim().ToLowerInvariant();
            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == cim);
            if (user != null)
            {
                var token = Base64Url(RandomNumberGenerator.GetBytes(32));
                user.JelszoTokenHash = Hash(token);
                user.JelszoTokenLejar = DateTime.UtcNow.AddHours(1);
                db.Naploz(user.Id, user.Nev, "Jelszó-visszaállítás kérése", user.Email);
                await db.SaveChangesAsync();

                // a link címe a beállításból jön, nem a kérés Host fejlécéből (azt a támadó átírhatná)
                var link = cfg["Oldal:Cim"]!.TrimEnd('/') + "/uj-jelszo.html?token=" + token;
                try
                {
                    await email.KuldAsync(user.Email, "Jelszó visszaállítása",
                        $"Kedves {user.Nev}!\n\nÚj jelszót az alábbi linken állíthatsz be (1 óráig érvényes):\n{link}\n\n" +
                        "Ha nem te kérted, hagyd figyelmen kívül ezt a levelet, a jelszavad nem változik.\n\nTechRent ügyfélszolgálat");
                }
                catch (Exception ex)
                {
                    // a válasz ne különbözzön, különben kiderülne, hogy a fiók létezik
                    log.LogError(ex, "A jelszó-visszaállító levél nem ment ki.");
                }
            }
            return Ok(new { message = "Ha ezzel a címmel van fiókod, elküldtük a jelszó-visszaállító linket." });
        }

        [HttpPost("uj-jelszo")]
        [EnableRateLimiting("jelszo")]
        public async Task<IActionResult> UjJelszo(UjJelszoDto adat)
        {
            var hash = Hash(adat.Token.Trim());
            var user = await db.Users.FirstOrDefaultAsync(u => u.JelszoTokenHash == hash);
            if (user == null || user.JelszoTokenLejar < DateTime.UtcNow)
                return BadRequest(new { message = "A link érvénytelen vagy lejárt. Kérj újat." });

            user.JelszoHash = hasher.HashPassword(user, adat.Jelszo);
            user.JelszoTokenHash = null; // egyszer használható
            user.JelszoTokenLejar = null;
            db.Naploz(user.Id, user.Nev, "Jelszó-visszaállítás", user.Email);
            await db.SaveChangesAsync();
            return Ok(new { message = "Az új jelszó beállítva. Most már beléphetsz." });
        }

        private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

        private static string Base64Url(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) && await db.Users.FindAsync(id) is { } user)
            {
                user.UtolsoAktivitas = null;
                db.Naploz(user.Id, user.Nev, "Kijelentkezés", user.Email);
                await db.SaveChangesAsync();
            }
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return NoContent();
        }

        [HttpGet("me")]
        [Authorize]
        public async Task<ActionResult<UserDto>> Me()
        {
            var user = await db.Users.FindAsync(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!));
            if (user == null)
            {
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return Unauthorized(new { message = "A felhasználó nem létezik." });
            }
            return UserDto.From(user);
        }

        private Task Bejelentkeztet(User user)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Name, user.Nev),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Role, user.Jogosultsag),
                new(Models.User.BelyegClaim, Models.User.JelszoBelyeg(user.JelszoHash))
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            return HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
        }
    }
}
