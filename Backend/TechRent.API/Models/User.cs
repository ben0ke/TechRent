using System.Security.Cryptography;
using System.Text;

namespace TechRent.API.Models
{
    public class User
    {
        public int Id { get; set; }
        public string Nev { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string JelszoHash { get; set; } = string.Empty;
        public string Jogosultsag { get; set; } = Konstansok.Dolgozo;

        public string? JelszoTokenHash { get; set; }
        public DateTime? JelszoTokenLejar { get; set; }

        public DateTime? UtolsoAktivitas { get; set; }

        public const string BelyegClaim = "jelszo_belyeg";

        public static string JelszoBelyeg(string jelszoHash) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(jelszoHash)))[..16];
    }
}
