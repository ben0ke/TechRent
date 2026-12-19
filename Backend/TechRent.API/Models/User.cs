namespace TechRent.API.Models
{
    public class User
    {
        public int Id { get; set; }
        public string Nev { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string JelszoHash { get; set; } = string.Empty;
        public string Jogosultsag { get; set; } = Konstansok.Dolgozo;
    }
}
