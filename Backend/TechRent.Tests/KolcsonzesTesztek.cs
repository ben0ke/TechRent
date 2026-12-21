using TechRent.API.Models;

namespace TechRent.Tests
{
    public class KolcsonzesTesztek
    {
        private static readonly DateTime Kezdet = new(2026, 12, 1, 10, 0, 0);

        private static Rental Uj(int napok = 3, int napiDij = 1000) =>
            new() { KezdoDatum = Kezdet, Napok = napok, Osszeg = napok * napiDij };

        [Fact]
        public void Hatarido_a_kezdet_plusz_a_napok()
        {
            Assert.Equal(new DateTime(2026, 12, 4, 10, 0, 0), Uj(3).Hatarido);
        }

        [Fact]
        public void Hatarido_elott_nincs_keses()
        {
            var r = Uj();
            Assert.Equal(0, r.KesoNapok(r.Hatarido.AddHours(-1)));
            Assert.Equal(0, r.AktualisKesedelmiDij(r.Hatarido.AddHours(-1)));
        }

        [Fact]
        public void Pont_a_hataridokor_nincs_keses()
        {
            var r = Uj();
            Assert.Equal(0, r.KesoNapok(r.Hatarido));
        }

        [Theory]
        [InlineData(1, 1)]
        [InlineData(24, 1)]
        [InlineData(25, 2)]
        [InlineData(72, 3)]
        public void Megkezdett_nap_egesz_napnak_szamit(int kesoOrak, int vartNapok)
        {
            var r = Uj();
            Assert.Equal(vartNapok, r.KesoNapok(r.Hatarido.AddHours(kesoOrak)));
        }

        [Fact]
        public void Kesedelmi_dij_a_napi_dij_150_szazaleka_naponta()
        {
            var r = Uj(napok: 3, napiDij: 1000);
            Assert.Equal(1500, r.AktualisKesedelmiDij(r.Hatarido.AddHours(1)));
            Assert.Equal(3000, r.AktualisKesedelmiDij(r.Hatarido.AddDays(2)));
        }

        [Fact]
        public void Visszahozott_eszkoznel_a_rogzitett_dij_marad()
        {
            var r = Uj();
            r.VegDatum = r.Hatarido.AddDays(1);
            r.KesedelmiDij = 1500;
            Assert.Equal(1500, r.AktualisKesedelmiDij(r.Hatarido.AddDays(10)));
        }

        [Fact]
        public void Nagy_kesesnel_sem_csordul_tul()
        {
            var r = Uj(napok: 30, napiDij: 1_000_000);
            Assert.Equal(int.MaxValue, r.AktualisKesedelmiDij(r.Hatarido.AddDays(100_000)));
        }

        [Fact]
        public void Fizetendo_az_osszeg_es_a_kesedelmi_dij()
        {
            var r = Uj(napok: 3, napiDij: 1000);
            Assert.Equal(3000, r.Fizetendo(r.Hatarido.AddHours(-1)));
            Assert.Equal(4500, r.Fizetendo(r.Hatarido.AddHours(1)));
        }

        [Fact]
        public void Fizetett_kolcsonzesnel_csak_a_kesedelmi_dij_marad()
        {
            var r = Uj(napok: 3, napiDij: 1000);
            r.Fizetve = true;
            Assert.Equal(0, r.Fizetendo(r.Hatarido.AddHours(-1)));
            Assert.Equal(1500, r.Fizetendo(r.Hatarido.AddHours(1)));
            r.KesedelmiFizetve = true;
            Assert.Equal(0, r.Fizetendo(r.Hatarido.AddHours(1)));
        }

        [Fact]
        public void Online_csak_a_rogzitett_tartozast_lehet_fizetni()
        {
            var r = Uj(napok: 3, napiDij: 1000);
            Assert.Equal(3000, r.OnlineFizetheto());
            r.Fizetve = true;
            r.VegDatum = r.Hatarido.AddDays(1);
            r.KesedelmiDij = 1500;
            Assert.Equal(1500, r.OnlineFizetheto());
        }
    }
}
