using System.Security.Claims;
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

namespace TechRent.API.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly TechRentDbContext db;
        private readonly PasswordHasher<User> hasher = new();

        public AuthController(TechRentDbContext db) => this.db = db;

        [HttpPost("register")]
        public async Task<ActionResult<UserDto>> Register(RegisterDto adat)
        {
            var email = adat.Email.Trim().ToLowerInvariant();
            if (await db.Users.AnyAsync(u => u.Email == email))
                return Conflict(new { message = "Ez az e-mail cím már foglalt." });

            var user = new User { Nev = adat.Nev.Trim(), Email = email, Jogosultsag = Konstansok.Dolgozo };
            user.JelszoHash = hasher.HashPassword(user, adat.Jelszo);
            db.Users.Add(user);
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
                return Unauthorized(new { message = "Hibás e-mail cím vagy jelszó." });

            await Bejelentkeztet(user);
            return UserDto.From(user);
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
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
                new(ClaimTypes.Role, user.Jogosultsag)
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            return HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
        }
    }
}
