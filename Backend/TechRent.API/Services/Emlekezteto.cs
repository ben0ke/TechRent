using Microsoft.EntityFrameworkCore;
using TechRent.API.Data;
using TechRent.API.Models;

namespace TechRent.API.Services
{
    // Naponta végignézi az aktív kölcsönzéseket, és akinek 2 napon belül lejár (vagy már lejárt),
    // annak egyszer e-mailt küld (adminnak nem, ő kezeli a rendszert). Az admin a "most" gombbal kézzel is elindíthatja.
    public class Emlekezteto : BackgroundService
    {
        private readonly IServiceScopeFactory scopes;
        private readonly EmailKuldo email;
        private readonly ILogger<Emlekezteto> log;
        private readonly SemaphoreSlim egyszerre = new(1, 1); // az időzített és a kézi futás ne küldjön duplán

        public Emlekezteto(IServiceScopeFactory scopes, EmailKuldo email, ILogger<Emlekezteto> log)
        {
            this.scopes = scopes;
            this.email = email;
            this.log = log;
        }

        protected override async Task ExecuteAsync(CancellationToken stop)
        {
            using var idozito = new PeriodicTimer(TimeSpan.FromDays(1));
            do
            {
                try { await FuttatAsync(); }
                catch (Exception ex) { log.LogError(ex, "Az emlékeztetők küldése nem sikerült."); }
            } while (await idozito.WaitForNextTickAsync(stop));
        }

        public async Task<int> FuttatAsync()
        {
            await egyszerre.WaitAsync();
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<TechRentDbContext>();
                var most = DateTime.UtcNow;

                // shortcut: a határidőt memóriában számoljuk, mert SQLite-ban nincs dátumaritmetika oszlopra; sok ezer aktív kölcsönzésnél SQL-be kell vinni
                var lista = (await db.Rentals.Include(r => r.Device).Include(r => r.User)
                        .Where(r => r.VegDatum == null && !r.EmlekeztetoKuldve && r.User!.Jogosultsag != Konstansok.Admin).ToListAsync())
                    .Where(r => r.Hatarido <= most.AddDays(2)).ToList();

                int kuldott = 0, hibas = 0;
                foreach (var r in lista)
                {
                    var lejart = r.Hatarido < most;
                    var hatarido = r.Hatarido.ToLocalTime().ToString("yyyy. MM. dd. HH:mm");
                    var szoveg = $"Kedves {r.User!.Nev}!\n\n" +
                        (lejart
                            ? $"A(z) {r.Device!.Megnevezes} kölcsönzési határideje lejárt ({hatarido}). Kérjük, mielőbb hozd vissza. " +
                              $"Minden megkezdett késési napra a napi díj {Konstansok.KesedelmiSzazalek}%-át számoljuk fel."
                            : $"A(z) {r.Device!.Megnevezes} kölcsönzési határideje 2 napon belül lejár: {hatarido}. Kérjük, időben hozd vissza.") +
                        "\n\nA kölcsönzéseidet a Fiókom oldalon látod.\n\nTechRent ügyfélszolgálat";
                    try
                    {
                        await email.KuldAsync(r.User.Email, lejart ? "Lejárt kölcsönzési határidő" : "Hamarosan lejár a kölcsönzésed", szoveg);
                    }
                    catch (Exception ex)
                    {
                        // egy rossz cím ne akassza meg a többit; ő a következő futáskor újra próbálkozik
                        log.LogWarning(ex, "Az emlékeztető nem ment ki: {Cim}", r.User.Email);
                        hibas++;
                        continue;
                    }
                    // rögtön mentjük, hogy egy későbbi hiba miatt se kapja meg kétszer
                    r.EmlekeztetoKuldve = true;
                    await db.SaveChangesAsync();
                    kuldott++;
                }

                if (lista.Count > 0)
                {
                    db.Naploz(null, "Rendszer", "Emlékeztető", $"{kuldott} emlékeztető e-mail elküldve" + (hibas > 0 ? $", {hibas} nem sikerült." : "."));
                    await db.SaveChangesAsync();
                }
                return kuldott;
            }
            finally
            {
                egyszerre.Release();
            }
        }
    }
}
