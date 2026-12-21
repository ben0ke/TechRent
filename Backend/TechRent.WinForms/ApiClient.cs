using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace TechRent.WinForms
{
    public class ApiException : Exception
    {
        public int StatusCode { get; }
        public ApiException(string message, int statusCode = 0) : base(message) => StatusCode = statusCode;
    }

    // Minden API hívás itt megy
    public static class ApiClient
    {
        public const string BaseUrl = "https://localhost:7275/";

        private static readonly HttpClient http = new HttpClient(new HttpClientHandler { CookieContainer = new CookieContainer() })
        {
            BaseAddress = new Uri(BaseUrl),
            Timeout = TimeSpan.FromSeconds(10)
        };

        // camelCase JSON
        private static readonly JsonSerializerOptions json = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        public static User Me { get; private set; }

        public static async Task<User> LoginAsync(string email, string jelszo)
        {
            Me = await SendAsync<User>(HttpMethod.Post, "api/auth/login", new { email, jelszo });
            return Me;
        }

        public static async Task LogoutAsync()
        {
            Me = null;
            await SendAsync<object>(HttpMethod.Post, "api/auth/logout");
        }

        public static Task<List<Device>> GetDevicesAsync() =>
            SendAsync<List<Device>>(HttpMethod.Get, "api/devices");

        public static Task<Device> CreateDeviceAsync(Device d) =>
            SendAsync<Device>(HttpMethod.Post, "api/devices", d);

        public static Task<Device> UpdateDeviceAsync(Device d) =>
            SendAsync<Device>(HttpMethod.Put, "api/devices/" + d.Id, d);

        public static Task DeleteDeviceAsync(int id) =>
            SendAsync<object>(HttpMethod.Delete, "api/devices/" + id);

        public static Task<List<Rental>> GetRentalsAsync(bool csakAktiv) =>
            SendAsync<List<Rental>>(HttpMethod.Get, csakAktiv ? "api/rentals?aktiv=true" : "api/rentals");

        public static Task ReturnRentalAsync(int id) =>
            SendAsync<object>(HttpMethod.Put, "api/rentals/" + id + "/visszahozas");

        public static Task MarkPaidAsync(int id) =>
            SendAsync<object>(HttpMethod.Put, "api/rentals/" + id + "/fizetve");

        public static Task<List<Foglalas>> GetReservationsAsync() =>
            SendAsync<List<Foglalas>>(HttpMethod.Get, "api/reservations");

        public static Task DeleteReservationAsync(int id) =>
            SendAsync<object>(HttpMethod.Delete, "api/reservations/" + id);

        public static Task<List<NaploBejegyzes>> GetNaploAsync() =>
            SendAsync<List<NaploBejegyzes>>(HttpMethod.Get, "api/rendszer/naplo");

        public static Task<List<Bejelentkezett>> GetBejelentkezveAsync() =>
            SendAsync<List<Bejelentkezett>>(HttpMethod.Get, "api/rendszer/bejelentkezve");

        public static Task<EmlekeztetoValasz> SendRemindersAsync() =>
            SendAsync<EmlekeztetoValasz>(HttpMethod.Post, "api/rendszer/emlekezteto");

        private static async Task<T> SendAsync<T>(HttpMethod method, string url, object body = null)
        {
            var req = new HttpRequestMessage(method, url);
            if (body != null)
                req.Content = new StringContent(JsonSerializer.Serialize(body, json), Encoding.UTF8, "application/json");

            HttpResponseMessage res;
            try
            {
                res = await http.SendAsync(req);
            }
            catch (HttpRequestException)
            {
                throw new ApiException("Nem sikerült csatlakozni az API-hoz (" + BaseUrl + "). Fut az API projekt?");
            }
            catch (TaskCanceledException)
            {
                throw new ApiException("Az API nem válaszolt időben.");
            }

            using (res)
            {
                string text = await res.Content.ReadAsStringAsync();
                if (!res.IsSuccessStatusCode)
                    throw new ApiException(HibaUzenet((int)res.StatusCode, text), (int)res.StatusCode);
                if (text.Length == 0 || typeof(T) == typeof(object)) return default(T);
                return JsonSerializer.Deserialize<T>(text, json);
            }
        }

        private static string HibaUzenet(int status, string text)
        {
            try
            {
                using (var doc = JsonDocument.Parse(text))
                {
                    if (doc.RootElement.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.String)
                        return m.GetString();
                }
            }
            catch (JsonException)
            {
            }

            switch (status)
            {
                case 401: return "Lejárt a bejelentkezés, lépj be újra.";
                case 403: return "Ehhez nincs jogosultságod.";
                case 404: return "Nem található.";
                default: return "Hiba történt (" + status + ").";
            }
        }
    }
}
