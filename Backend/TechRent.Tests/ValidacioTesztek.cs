using System.ComponentModel.DataAnnotations;
using TechRent.API.Dtos;
using TechRent.API.Models;

namespace TechRent.Tests
{
    public class ValidacioTesztek
    {
        private static List<ValidationResult> Hibak(object o)
        {
            var hibak = new List<ValidationResult>();
            Validator.TryValidateObject(o, new ValidationContext(o), hibak, true);
            return hibak;
        }

        [Fact]
        public void Helyes_regisztracio_atmegy()
        {
            Assert.Empty(Hibak(new RegisterDto { Nev = "Teszt Elek", Email = "teszt@techrent.hu", Jelszo = "titok12" }));
        }

        [Theory]
        [InlineData("", "teszt@techrent.hu", "titok12")]
        [InlineData("Teszt Elek", "nem-email", "titok12")]
        [InlineData("Teszt Elek", "teszt@techrent.hu", "rovid")]
        public void Hibas_regisztracio_elbukik(string nev, string email, string jelszo)
        {
            Assert.NotEmpty(Hibak(new RegisterDto { Nev = nev, Email = email, Jelszo = jelszo }));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(31)]
        public void Kolcsonzes_csak_1_es_30_nap_kozott(int napok)
        {
            var dto = new RentalCreateDto { DeviceId = 1, Napok = napok, FizetesiMod = Konstansok.Keszpenz };
            Assert.Contains(Hibak(dto), h => h.MemberNames.Contains(nameof(RentalCreateDto.Napok)));
        }

        [Fact]
        public void Ismeretlen_fizetesi_mod_hibas()
        {
            var dto = new RentalCreateDto { DeviceId = 1, Napok = 3, FizetesiMod = "Bitcoin" };
            Assert.Contains(Hibak(dto), h => h.ErrorMessage == "Válassz fizetési módot.");
        }

        [Fact]
        public void Bankkartyahoz_kartya_kell()
        {
            var dto = new RentalCreateDto { DeviceId = 1, Napok = 3, FizetesiMod = Konstansok.Bankkartya };
            Assert.Contains(Hibak(dto), h => h.ErrorMessage == "Válassz bankkártyát.");
            dto.KartyaId = 5;
            Assert.Empty(Hibak(dto));
        }

        [Fact]
        public void Eszkoz_ismeretlen_kategoriaval_hibas()
        {
            var dto = new DeviceSaveDto { Megnevezes = "Teszt", Kategoria = "Hűtő", NapiDij = 100, Allapot = Konstansok.Elerheto };
            Assert.Contains(Hibak(dto), h => h.ErrorMessage == "Érvénytelen kategória.");
        }

        [Fact]
        public void Eszkoz_negativ_dijjal_hibas()
        {
            var dto = new DeviceSaveDto { Megnevezes = "Teszt", Kategoria = "Laptop", NapiDij = -1, Allapot = Konstansok.Elerheto };
            Assert.NotEmpty(Hibak(dto));
        }

        [Fact]
        public void Elofoglalas_kezdonap_nelkul_hibas()
        {
            Assert.NotEmpty(Hibak(new ReservationCreateDto { DeviceId = 1, Napok = 3 }));
        }

        [Fact]
        public void Jelszobelyeg_valtozik_jelszocserenel()
        {
            var a = User.JelszoBelyeg("hash-1");
            Assert.Equal(16, a.Length);
            Assert.Equal(a, User.JelszoBelyeg("hash-1"));
            Assert.NotEqual(a, User.JelszoBelyeg("hash-2"));
        }
    }
}
