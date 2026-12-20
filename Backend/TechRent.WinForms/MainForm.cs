using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace TechRent.WinForms
{
    public class MainForm : Form
    {
        private const string Osszes = "Összes";

        // Eszközök fül
        private readonly DataGridView gridEszkoz = Ui.Racs();
        private readonly TextBox txtKereso = new TextBox { Width = 180, Margin = new Padding(0, 4, 12, 0) };
        private readonly ComboBox cmbKategoria = Ui.Lista(new object[] { Osszes }.Concat(Konstansok.Kategoriak).ToArray());
        private readonly ComboBox cmbAllapot = Ui.Lista(new object[] { Osszes }.Concat(Konstansok.Allapotok).ToArray());
        private readonly Label lblDarab = new Label { Dock = DockStyle.Bottom, Height = 28, Tag = "halvany", TextAlign = ContentAlignment.MiddleLeft };
        private List<Device> eszkozok = new List<Device>();

        // Kölcsönzések fül
        private readonly DataGridView gridKolcsonzes = Ui.Racs();
        private readonly CheckBox chkAktiv = new CheckBox { Text = "Csak aktív", Checked = true, AutoSize = true, Margin = new Padding(0, 7, 16, 0) };

        public bool Kijelentkezett { get; private set; }

        public MainForm()
        {
            Ui.Urlap(this, "TechRent – Eszközkezelés");
            Size = new Size(1120, 660);
            MinimumSize = new Size(1080, 480);

            // saját fülsor a TabControl helyett: az sötét módban nem színezhető
            var eszkozLap = EszkozFul();
            var kolcsonzesLap = KolcsonzesFul();
            var tartalom = new Panel { Dock = DockStyle.Fill };
            tartalom.Controls.Add(eszkozLap);
            tartalom.Controls.Add(kolcsonzesLap);

            var btnEszkozok = Ui.Gomb("Eszközök", true);
            var btnKolcsonzesek = Ui.Gomb("Kölcsönzések");
            async System.Threading.Tasks.Task Valt(bool eszkozok)
            {
                eszkozLap.Visible = eszkozok;
                kolcsonzesLap.Visible = !eszkozok;
                btnEszkozok.Tag = eszkozok ? "kiemelt" : null;
                btnKolcsonzesek.Tag = eszkozok ? null : "kiemelt";
                Ui.Alkalmaz(btnEszkozok);
                Ui.Alkalmaz(btnKolcsonzesek);
                if (eszkozok) await EszkozokBetolt();
                else await KolcsonzesekBetolt();
            }
            btnEszkozok.Click += async (s, e) => await Valt(true);
            btnKolcsonzesek.Click += async (s, e) => await Valt(false);
            var fulek = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(12, 10, 0, 0), WrapContents = false };
            fulek.Controls.Add(btnEszkozok);
            fulek.Controls.Add(btnKolcsonzesek);

            Controls.Add(tartalom);
            Controls.Add(fulek);
            Controls.Add(Fejlec());
            Load += async (s, e) => await Valt(true);
        }

        private Control Fejlec()
        {
            var fejlec = new Panel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(16, 0, 16, 2) }; // alul 2 px a cián vonalnak
            Image ikon = null;
            bool ikonSotet = false;
            var logoBetu = new Font("Segoe UI", 14f, FontStyle.Bold);
            // logó + kétszínű "TechRent" felirat, alul cián vonal, mint a weben
            fejlec.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                if (ikon == null || ikonSotet != Ui.Sotet) { ikon = Ui.Kep("ikon64.png"); ikonSotet = Ui.Sotet; }
                g.DrawImage(ikon, 16, 10, 32, 32);
                const TextFormatFlags f = TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter;
                var tech = TextRenderer.MeasureText(g, "Tech", logoBetu, Size.Empty, f);
                TextRenderer.DrawText(g, "Tech", logoBetu, new Rectangle(56, 0, tech.Width, fejlec.Height - 2), Ui.Szoveg, f);
                TextRenderer.DrawText(g, "Rent", logoBetu, new Rectangle(56 + tech.Width, 0, 100, fejlec.Height - 2), Ui.Cian, f);
                using (var cian = new Pen(Ui.Cian, 2)) g.DrawLine(cian, 0, fejlec.Height - 1, fejlec.Width, fejlec.Height - 1);
            };
            fejlec.Resize += (s, e) => fejlec.Invalidate();
            var jobb = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, Padding = new Padding(0, 12, 0, 0), WrapContents = false };
            var nev = new Label { Text = ApiClient.Me?.Nev ?? "", AutoSize = true, Tag = "halvany", Margin = new Padding(0, 6, 12, 0) };
            var kilep = Ui.Gomb("Kijelentkezés");
            kilep.Click += async (s, e) =>
            {
                try { await ApiClient.LogoutAsync(); } catch (ApiException) { /* a süti úgyis eldobódik */ }
                Kijelentkezett = true;
                Close();
            };
            jobb.Controls.Add(nev);
            jobb.Controls.Add(Ui.TemaGomb());
            jobb.Controls.Add(kilep);
            fejlec.Controls.Add(jobb);
            return fejlec;
        }

        private Panel EszkozFul()
        {
            var lap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 4, 12, 12) };

            Ui.Oszlop(gridEszkoz, "Id", "#", 30);
            Ui.Oszlop(gridEszkoz, "Megnevezes", "Megnevezés", 220);
            Ui.Oszlop(gridEszkoz, "Kategoria", "Kategória", 110);
            Ui.Oszlop(gridEszkoz, "NapiDij", "Napi díj", 90, "#,0' Ft'").DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            Ui.Oszlop(gridEszkoz, "Allapot", "Állapot", 100);
            gridEszkoz.CellFormatting += (s, e) =>
            {
                if (gridEszkoz.Columns[e.ColumnIndex].Name == "Allapot" && e.Value is string allapot)
                {
                    e.CellStyle.ForeColor = Ui.AllapotSzin(allapot);
                    e.CellStyle.SelectionForeColor = Ui.AllapotSzin(allapot);
                }
            };
            gridEszkoz.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) Szerkesztes(); };

            cmbKategoria.SelectedIndex = 0;
            cmbAllapot.SelectedIndex = 0;
            txtKereso.TextChanged += (s, e) => Szures();
            cmbKategoria.SelectedIndexChanged += (s, e) => Szures();
            cmbAllapot.SelectedIndexChanged += (s, e) => Szures();

            var btnUj = Ui.Gomb("Új eszköz", true);
            var btnSzerk = Ui.Gomb("Szerkesztés");
            var btnTorol = Ui.Gomb("Törlés");
            var btnFrissit = Ui.Gomb("Frissítés");
            btnTorol.Tag = "veszely";
            btnUj.Click += async (s, e) =>
            {
                using (var f = new DeviceForm())
                {
                    if (f.ShowDialog(this) == DialogResult.OK) await EszkozokBetolt();
                }
            };
            btnSzerk.Click += (s, e) => Szerkesztes();
            btnTorol.Click += async (s, e) => await Torles();
            btnFrissit.Click += async (s, e) => await EszkozokBetolt();

            var eszkoztar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, WrapContents = false };
            eszkoztar.Controls.AddRange(new Control[]
            {
                Ui.Felirat("Keresés"), txtKereso,
                Ui.Felirat("Kategória"), cmbKategoria,
                Ui.Felirat("Állapot"), cmbAllapot,
                btnUj, btnSzerk, btnTorol, btnFrissit
            });

            lap.Controls.Add(gridEszkoz);
            lap.Controls.Add(lblDarab);
            lap.Controls.Add(eszkoztar);
            return lap;
        }

        private Panel KolcsonzesFul()
        {
            var lap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 4, 12, 12) };

            Ui.Oszlop(gridKolcsonzes, "Megnevezes", "Eszköz", 170);
            Ui.Oszlop(gridKolcsonzes, "Nev", "Felhasználó", 120);
            Ui.Oszlop(gridKolcsonzes, "KezdoDatum", "Kezdete", 110, "g");
            Ui.Oszlop(gridKolcsonzes, "Hatarido", "Határidő", 110, "g");
            Ui.Oszlop(gridKolcsonzes, "VegDatum", "Vége", 110, "g").DefaultCellStyle.NullValue = "–";
            Ui.Oszlop(gridKolcsonzes, "FizetesiAdat", "Fizetés", 110);
            Ui.Oszlop(gridKolcsonzes, "Osszeg", "Összeg", 80, "#,0' Ft'").DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            Ui.Oszlop(gridKolcsonzes, "FizetveSzoveg", "Fizetve?", 75);
            // lejárt határidő pirossal, fizetési állapot zöld / narancs
            gridKolcsonzes.CellFormatting += (s, e) =>
            {
                if (!(gridKolcsonzes.Rows[e.RowIndex].DataBoundItem is Rental r)) return;
                var nev = gridKolcsonzes.Columns[e.ColumnIndex].Name;
                Color? szin = null;
                if (nev == "Hatarido" && r.Lejart) szin = Ui.Piros;
                if (nev == "FizetveSzoveg") szin = r.Fizetve ? Ui.Zold : Ui.Narancs;
                if (szin != null) e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = szin.Value;
            };

            var btnVissza = Ui.Gomb("Visszavétel", true);
            var btnFizetve = Ui.Gomb("Befizetés rögzítése");
            var btnFrissit = Ui.Gomb("Frissítés");
            chkAktiv.CheckedChanged += async (s, e) => await KolcsonzesekBetolt();
            btnFrissit.Click += async (s, e) => await KolcsonzesekBetolt();
            btnVissza.Click += async (s, e) => await Visszavetel();
            btnFizetve.Click += async (s, e) => await Befizetes();

            var eszkoztar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, WrapContents = false };
            eszkoztar.Controls.AddRange(new Control[] { chkAktiv, btnVissza, btnFizetve, btnFrissit });

            lap.Controls.Add(gridKolcsonzes);
            lap.Controls.Add(eszkoztar);
            return lap;
        }

        private async System.Threading.Tasks.Task EszkozokBetolt()
        {
            try
            {
                eszkozok = await ApiClient.GetDevicesAsync();
                Szures();
            }
            catch (ApiException ex)
            {
                HibaKezel(ex);
            }
        }

        private void Szures()
        {
            string szoveg = txtKereso.Text.Trim();
            string kat = (string)cmbKategoria.SelectedItem;
            string all = (string)cmbAllapot.SelectedItem;

            var lista = eszkozok.Where(d =>
                d.Megnevezes.IndexOf(szoveg, StringComparison.CurrentCultureIgnoreCase) >= 0 &&
                (kat == Osszes || d.Kategoria == kat) &&
                (all == Osszes || d.Allapot == all)).ToList();

            gridEszkoz.DataSource = lista;
            lblDarab.Text = lista.Count + " / " + eszkozok.Count + " eszköz";
        }

        private Device KivalasztottEszkoz() => gridEszkoz.CurrentRow?.DataBoundItem as Device;

        private async void Szerkesztes()
        {
            var d = KivalasztottEszkoz();
            if (d == null) return;
            using (var f = new DeviceForm(d))
            {
                if (f.ShowDialog(this) == DialogResult.OK) await EszkozokBetolt();
            }
        }

        private async System.Threading.Tasks.Task Torles()
        {
            var d = KivalasztottEszkoz();
            if (d == null) return;
            if (MessageBox.Show(this, "Biztosan törlöd ezt az eszközt?\n" + d.Megnevezes, "Törlés",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                await ApiClient.DeleteDeviceAsync(d.Id);
                await EszkozokBetolt();
            }
            catch (ApiException ex)
            {
                HibaKezel(ex);
            }
        }

        private async System.Threading.Tasks.Task KolcsonzesekBetolt()
        {
            try
            {
                var lista = await ApiClient.GetRentalsAsync(chkAktiv.Checked);
                foreach (var r in lista)
                {
                    r.KezdoDatum = r.KezdoDatum.ToLocalTime();
                    r.VegDatum = r.VegDatum?.ToLocalTime();
                    r.Hatarido = r.Hatarido.ToLocalTime();
                }
                gridKolcsonzes.DataSource = lista;
            }
            catch (ApiException ex)
            {
                HibaKezel(ex);
            }
        }

        private async System.Threading.Tasks.Task Visszavetel()
        {
            if (!(gridKolcsonzes.CurrentRow?.DataBoundItem is Rental r)) return;
            if (r.VegDatum != null)
            {
                Ui.Hiba(this, "Ez a kölcsönzés már le van zárva.");
                return;
            }
            if (MessageBox.Show(this, $"Visszaveszed az eszközt?\n{r.Megnevezes} ({r.Nev})", "Visszavétel",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                await ApiClient.ReturnRentalAsync(r.Id);
                await KolcsonzesekBetolt();
            }
            catch (ApiException ex)
            {
                HibaKezel(ex);
            }
        }

        private async System.Threading.Tasks.Task Befizetes()
        {
            if (!(gridKolcsonzes.CurrentRow?.DataBoundItem is Rental r)) return;
            if (r.Fizetve)
            {
                Ui.Hiba(this, "Ez a kölcsönzés már ki van fizetve.");
                return;
            }
            if (MessageBox.Show(this, $"Rögzíted a befizetést?\n{r.Nev}: {r.Osszeg:#,0} Ft ({r.FizetesiMod})", "Befizetés",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                await ApiClient.MarkPaidAsync(r.Id);
                await KolcsonzesekBetolt();
            }
            catch (ApiException ex)
            {
                HibaKezel(ex);
            }
        }

        // lejárt süti esetén vissza a belépéshez
        private void HibaKezel(ApiException ex)
        {
            Ui.Hiba(this, ex.Message);
            if (ex.StatusCode == 401)
            {
                Kijelentkezett = true;
                Close();
            }
        }
    }
}
