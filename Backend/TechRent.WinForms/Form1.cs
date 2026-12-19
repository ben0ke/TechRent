using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TechRent.WinForms
{
    public partial class Form1 : Form
    {
        // Az API címe. Egyezzen a Backend/TechRent.API/Properties/launchSettings.json "https" profiljával.
        private const string ApiBaseUrl = "https://localhost:7275";

        // Egyetlen, újrafelhasznált HttpClient (nem hozunk létre újat minden híváskor).
        private static readonly HttpClient client = new HttpClient
        {
            BaseAddress = new Uri(ApiBaseUrl),
            Timeout = TimeSpan.FromSeconds(10)
        };

        private static readonly JsonSerializerOptions jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        public Form1()
        {
            InitializeComponent();
        }

        private async void btnBetoltes_Click(object sender, EventArgs e)
        {
            btnBetoltes.Enabled = false; // dupla kattintás ellen
            try
            {
                using (HttpResponseMessage response = await client.GetAsync("api/devices"))
                {
                    response.EnsureSuccessStatusCode();

                    string responseBody = await response.Content.ReadAsStringAsync();
                    var devices = JsonSerializer.Deserialize<List<Device>>(responseBody, jsonOptions);

                    dataGridViewEszkozok.DataSource = devices;
                    SetHeader("Id", "Azonosító");
                    SetHeader("Megnevezes", "Megnevezés");
                    SetHeader("Kategoria", "Kategória");
                    SetHeader("Allapot", "Állapot");
                }
            }
            catch (TaskCanceledException)
            {
                MessageBox.Show("Az API nem válaszolt időben. Fut az API projekt?", "Időtúllépés",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (HttpRequestException ex)
            {
                MessageBox.Show("Nem sikerült csatlakozni az API-hoz (" + ApiBaseUrl + ").\n" + ex.Message,
                    "Hiba", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Hiba történt: " + ex.Message, "Hiba", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnBetoltes.Enabled = true;
            }
        }

        private void SetHeader(string columnName, string headerText)
        {
            if (dataGridViewEszkozok.Columns[columnName] != null)
            {
                dataGridViewEszkozok.Columns[columnName].HeaderText = headerText;
            }
        }
    }

    // A modellosztály a bejövő adatokhoz
    public class Device
    {
        public int Id { get; set; }
        public string Megnevezes { get; set; } = string.Empty;
        public string Kategoria { get; set; } = string.Empty;
        public string Allapot { get; set; } = string.Empty;
    }
}
