namespace TechRent.API.Models
{
    // ki, mikor, mit csinált; a felhasználó nevét is eltesszük, hogy törlés után is olvasható maradjon
    public class NaploBejegyzes
    {
        public int Id { get; set; }
        public DateTime Idopont { get; set; }
        public int? UserId { get; set; }
        public string Nev { get; set; } = string.Empty;
        public string Muvelet { get; set; } = string.Empty;
        public string Leiras { get; set; } = string.Empty;
    }
}
