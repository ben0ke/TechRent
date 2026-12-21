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

        // elfelejtett jelszó: csak a token SHA-256 hash-ét tároljuk, 1 óráig érvényes
        public string? JelszoTokenHash { get; set; }
        public DateTime? JelszoTokenLejar { get; set; }

        // mikor használta utoljára a rendszert (kijelentkezéskor null); ebből látszik, ki van bent
        public DateTime? UtolsoAktivitas { get; set; }

        // a belépési sütibe kerül; jelszócsere után eltér, így a régi munkamenetek érvénytelenek lesznek
        public const string BelyegClaim = "jelszo_belyeg";

        public static string JelszoBelyeg(string jelszoHash) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(jelszoHash)))[..16];
    }
}
