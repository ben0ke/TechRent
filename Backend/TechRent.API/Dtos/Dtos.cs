using System.ComponentModel.DataAnnotations;
using TechRent.API.Models;

namespace TechRent.API.Dtos
{
    public record DeviceDto(int Id, string Megnevezes, string Kategoria, int NapiDij, string Allapot)
    {
        public static DeviceDto From(Device d) => new(d.Id, d.Megnevezes, d.Kategoria, d.NapiDij, d.Allapot);
    }

    public class DeviceSaveDto : IValidatableObject
    {
        [Required(ErrorMessage = "A megnevezés kötelező (max. 100 karakter).")]
        [StringLength(100, ErrorMessage = "A megnevezés kötelező (max. 100 karakter).")]
        public string Megnevezes { get; set; } = string.Empty;

        [Required(ErrorMessage = "Érvénytelen kategória.")]
        public string Kategoria { get; set; } = string.Empty;

        [Range(0, 1_000_000, ErrorMessage = "A napi díj 0 és 1 000 000 között lehet.")]
        public int NapiDij { get; set; }

        [Required(ErrorMessage = "Érvénytelen állapot.")]
        public string Allapot { get; set; } = Konstansok.Elerheto;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (!Konstansok.Kategoriak.Contains(Kategoria))
                yield return new ValidationResult("Érvénytelen kategória.", new[] { nameof(Kategoria) });
            if (!Konstansok.Allapotok.Contains(Allapot))
                yield return new ValidationResult("Érvénytelen állapot.", new[] { nameof(Allapot) });
        }
    }

    public class RegisterDto
    {
        [Required(ErrorMessage = "A név kötelező.")]
        [StringLength(100, ErrorMessage = "A név legfeljebb 100 karakter lehet.")]
        public string Nev { get; set; } = string.Empty;

        [Required(ErrorMessage = "Érvénytelen e-mail cím.")]
        [EmailAddress(ErrorMessage = "Érvénytelen e-mail cím.")]
        [StringLength(100, ErrorMessage = "Érvénytelen e-mail cím.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "A jelszó legalább 6 karakter legyen.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "A jelszó legalább 6 karakter legyen.")]
        public string Jelszo { get; set; } = string.Empty;
    }

    public class LoginDto
    {
        [Required(ErrorMessage = "Add meg az e-mail címet.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Add meg a jelszót.")]
        public string Jelszo { get; set; } = string.Empty;
    }

    public record UserDto(int Id, string Nev, string Email, string Jogosultsag)
    {
        public static UserDto From(User u) => new(u.Id, u.Nev, u.Email, u.Jogosultsag);
    }

    public record RentalDto(int Id, int DeviceId, string Megnevezes, int UserId, string Nev, DateTime KezdoDatum, DateTime? VegDatum,
        int Napok, DateTime Hatarido, int Osszeg, string FizetesiMod, string FizetesiAdat, bool Fizetve)
    {
        // SQLite nem tárolja a DateTimeKind-ot: UTC-nek jelöljük, hogy a JSON-ban "Z" legyen
        public static RentalDto From(Rental r)
        {
            var kezd = DateTime.SpecifyKind(r.KezdoDatum, DateTimeKind.Utc);
            return new(r.Id, r.DeviceId, r.Device!.Megnevezes, r.UserId, r.User!.Nev, kezd,
                r.VegDatum == null ? null : DateTime.SpecifyKind(r.VegDatum.Value, DateTimeKind.Utc),
                r.Napok, kezd.AddDays(r.Napok), r.Osszeg, r.FizetesiMod, r.FizetesiAdat, r.Fizetve);
        }
    }

    public class RentalCreateDto : IValidatableObject
    {
        [Range(1, int.MaxValue, ErrorMessage = "Válassz eszközt.")]
        public int DeviceId { get; set; }

        [Range(1, Konstansok.MaxNapok, ErrorMessage = "A kölcsönzés 1 és 30 nap között lehet.")]
        public int Napok { get; set; } = 1;

        public string FizetesiMod { get; set; } = string.Empty;

        public int? KartyaId { get; set; } // bankkártyás fizetésnél egy mentett kártya

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (!Konstansok.FizetesiModok.Contains(FizetesiMod))
                yield return new ValidationResult("Válassz fizetési módot.", new[] { nameof(FizetesiMod) });
            else if (FizetesiMod == Konstansok.Bankkartya && KartyaId == null)
                yield return new ValidationResult("Válassz bankkártyát.", new[] { nameof(KartyaId) });
        }
    }

    public record KartyaDto(int Id, string Birtokos, string Marka, string Utolso4, string Lejarat)
    {
        public static KartyaDto From(PaymentMethod p) => new(p.Id, p.Birtokos, p.Marka, p.Utolso4, p.Lejarat);
        public string Megjelenites => $"{Marka} •••• {Utolso4}";
    }

    public class KartyaSaveDto : IValidatableObject
    {
        [Required(ErrorMessage = "A kártyabirtokos neve kötelező.")]
        [StringLength(100, ErrorMessage = "A név legfeljebb 100 karakter lehet.")]
        public string Birtokos { get; set; } = string.Empty;

        [Required(ErrorMessage = "Érvénytelen kártyaszám.")]
        public string Kartyaszam { get; set; } = string.Empty;

        [Required(ErrorMessage = "A lejárat formátuma HH/ÉÉ.")]
        public string Lejarat { get; set; } = string.Empty;

        // csak számjegyek (szóköz, kötőjel nélkül)
        public string Szamjegyek => new string(Kartyaszam.Where(char.IsDigit).ToArray());

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (!Kartyak.Ervenyes(Kartyaszam))
                yield return new ValidationResult("Érvénytelen kártyaszám.", new[] { nameof(Kartyaszam) });
            if (!Kartyak.LejaratRendben(Lejarat, DateTime.UtcNow))
                yield return new ValidationResult("A kártya lejárt, vagy a lejárat formátuma nem HH/ÉÉ.", new[] { nameof(Lejarat) });
        }
    }

    public static class Kartyak
    {
        // 13–19 számjegy + Luhn ellenőrző összeg (a kártyaszámok utolsó jegye ellenőrző szám)
        public static bool Ervenyes(string szam)
        {
            if (szam.Any(c => !char.IsDigit(c) && c != ' ' && c != '-')) return false;
            var d = szam.Where(char.IsDigit).Select(c => c - '0').ToArray();
            if (d.Length < 13 || d.Length > 19) return false;
            int osszeg = 0;
            for (int i = 0; i < d.Length; i++)
            {
                int x = d[d.Length - 1 - i];
                if (i % 2 == 1) { x *= 2; if (x > 9) x -= 9; }
                osszeg += x;
            }
            return osszeg % 10 == 0;
        }

        public static string Marka(string szamjegyek) =>
            szamjegyek[0] == '4' ? "Visa" :
            szamjegyek[0] == '5' || szamjegyek[0] == '2' ? "Mastercard" :
            szamjegyek.StartsWith("34") || szamjegyek.StartsWith("37") ? "Amex" : "Kártya";

        // "HH/ÉÉ", a megadott hónap végéig érvényes
        public static bool LejaratRendben(string lejarat, DateTime most)
        {
            var r = System.Text.RegularExpressions.Regex.Match(lejarat ?? "", @"^(0[1-9]|1[0-2])/(\d{2})$");
            if (!r.Success) return false;
            int ho = int.Parse(r.Groups[1].Value), ev = 2000 + int.Parse(r.Groups[2].Value);
            return new DateTime(ev, ho, 1).AddMonths(1) > most;
        }
    }
}
