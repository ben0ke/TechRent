using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace TechRent.API.Services
{
    // Stripe Checkout teszt módban, közvetlenül a REST API-val (nem kell hozzá külön csomag).
    // Csak "sk_test_" kezdetű kulcsot fogadunk el, így igazi pénz nem mozdulhat.
    public class OnlineFizetes
    {
        private readonly HttpClient http;
        private readonly string kulcs;

        public OnlineFizetes(HttpClient http, IConfiguration cfg)
        {
            this.http = http;
            http.BaseAddress = new Uri("https://api.stripe.com/v1/");
            kulcs = cfg["Stripe:TitkosKulcs"] ?? string.Empty;
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", kulcs);
        }

        public bool Bekapcsolva => kulcs.StartsWith("sk_test_");

        public const int MinimumFt = 175; // a Stripe ennél kisebb forintos összeget nem fogad el

        // fizetési oldal létrehozása; visszaadja a Stripe oldal címét
        public async Task<string> FizetesiOldalAsync(int rentalId, int userId, string megnevezes, int osszegFt, string sikerUrl, string megseUrl)
        {
            var mezok = new Dictionary<string, string>
            {
                ["mode"] = "payment",
                ["success_url"] = sikerUrl,
                ["cancel_url"] = megseUrl,
                ["client_reference_id"] = rentalId.ToString(),
                ["metadata[rentalId]"] = rentalId.ToString(),
                ["metadata[userId]"] = userId.ToString(),
                ["metadata[osszeg]"] = osszegFt.ToString(),
                ["line_items[0][quantity]"] = "1",
                ["line_items[0][price_data][currency]"] = "huf",
                // a forintot is fillérben kell megadni
                ["line_items[0][price_data][unit_amount]"] = (osszegFt * 100L).ToString(),
                ["line_items[0][price_data][product_data][name]"] = "TechRent kölcsönzés: " + megnevezes
            };
            using var res = await http.PostAsync("checkout/sessions", new FormUrlEncodedContent(mezok));
            var json = await Valasz(res);
            return json.GetProperty("url").GetString()!;
        }

        public record Eredmeny(bool Fizetve, int RentalId, int UserId, int OsszegFt);

        public async Task<Eredmeny> LekerdezAsync(string sessionId)
        {
            if (!Regex.IsMatch(sessionId, "^cs_test_[A-Za-z0-9]+$"))
                throw new ArgumentException("Érvénytelen fizetési azonosító.");
            using var res = await http.GetAsync("checkout/sessions/" + sessionId);
            var json = await Valasz(res);
            var meta = json.GetProperty("metadata");
            return new Eredmeny(
                json.GetProperty("payment_status").GetString() == "paid",
                int.Parse(meta.GetProperty("rentalId").GetString()!),
                int.Parse(meta.GetProperty("userId").GetString()!),
                int.Parse(meta.GetProperty("osszeg").GetString()!));
        }

        private static async Task<JsonElement> Valasz(HttpResponseMessage res)
        {
            var szoveg = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                throw new HttpRequestException($"Stripe hiba ({(int)res.StatusCode}): {szoveg}");
            return JsonDocument.Parse(szoveg).RootElement;
        }
    }
}
