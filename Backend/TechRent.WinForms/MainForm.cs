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

        private readonly DataGridView gridFoglalas = Ui.Racs();
        private readonly DataGridView gridNaplo = Ui.Racs();
        private readonly DataGridView gridBent = Ui.Racs();

        public bool Kijelentkezett { get; private set; }

        public MainForm()
        {
            Ui.Urlap(this, "TechRent – Eszközkezelés");
            Size = new Size(1120, 660);
            MinimumSize = new Size(1080, 480);

            // saját fülsor a TabControl helyett: az sötét módban nem színezhető
            var lapok = new[]
            {
                (Gomb: Ui.Gomb("Eszközök", true), Lap: EszkozFul(), Betolt: (Func<System.Threading.Tasks.Task>)EszkozokBetolt),
                (Gomb: Ui.Gomb("Kölcsönzések"), Lap: KolcsonzesFul(), Betolt: (Func<System.Threading.Tasks.Task>)KolcsonzesekBetolt),
                (Gomb: Ui.Gomb("Előfoglalások"), Lap: FoglalasFul(), Betolt: (Func<System.Threading.Tasks.Task>)FoglalasokBetolt),
                (Gomb: Ui.Gomb("Napló"), Lap: NaploFul(), Betolt: (Func<System.Threading.Tasks.Task>)NaploBetolt),
                (Gomb: Ui.Gomb("Bejelentkezve"), Lap: BentFul(), Betolt: (Func<System.Threading.Tasks.Task>)BentBetolt)
            };
            var tartalom = new Panel { Dock = DockStyle.Fill };
            var fulek = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(12, 10, 0, 0), WrapContents = false };
            async System.Threading.Tasks.Task Valt(int melyik)
            {
                for (int i = 0; i < lapok.Length; i++)
                {
                    lapok[i].Lap.Visible = i == melyik;
                    lapok[i].Gomb.Tag = i == melyik ? "kiemelt" : null;
                    Ui.Alkalmaz(lapok[i].Gomb);
                }
                await lapok[melyik].Betolt();
            }
            for (int i = 0; i < lapok.Length; i++)
            {
                int index = i;
                tartalom.Controls.Add(lapok[i].Lap);
                fulek.Controls.Add(lapok[i].Gomb);
                lapok[i].Gomb.Click += async (s, e) => await Valt(index);
            }

            Controls.Add(tartalom);
            Controls.Add(fulek);
            Controls.Add(Fejlec());
            Load += async (s, e) => await Valt(0);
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
            var kes = Ui.Oszlop(gridKolcsonzes, "KesedelmiDij", "Késedelmi díj", 85, "#,0' Ft';;'–'");
            kes.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            Ui.Oszlop(gridKolcsonzes, "FizetveSzoveg", "Fizetve?", 75);
            // lejárt határidő pirossal, fizetési állapot zöld / narancs
            gridKolcsonzes.CellFormatting += (s, e) =>
            {
                if (!(gridKolcsonzes.Rows[e.RowIndex].DataBoundItem is Rental r)) return;
                var nev = gridKolcsonzes.Columns[e.ColumnIndex].Name;
                Color? szin = null;
                if ((nev == "Hatarido" && r.Lejart) || (nev == "KesedelmiDij" && r.KesedelmiDij > 0)) szin = Ui.Piros;
                if (nev == "FizetveSzoveg") szin = r.Fizetve ? Ui.Zold : Ui.Narancs;
                if (szin != null) e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = szin.Value;
            };

            var btnVissza = Ui.Gomb("Visszavétel", true);
            var btnFizetve = Ui.Gomb("Befizetés rögzítése");
            var btnFrissit = Ui.Gomb("Frissítés");
            var btnEmlekezteto = Ui.Gomb("Emlékeztetők küldése");
            btnEmlekezteto.Click += async (s, e) => await Emlekeztetok();
            chkAktiv.CheckedChanged += async (s, e) => await KolcsonzesekBetolt();
            btnFrissit.Click += async (s, e) => await KolcsonzesekBetolt();
            btnVissza.Click += async (s, e) => await Visszavetel();
            btnFizetve.Click += async (s, e) => await Befizetes();

            var eszkoztar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, WrapContents = false };
            eszkoztar.Controls.AddRange(new Control[] { chkAktiv, btnVissza, btnFizetve, btnEmlekezteto, btnFrissit });

            lap.Controls.Add(gridKolcsonzes);
            lap.Controls.Add(eszkoztar);
            return lap;
        }

        private Panel FoglalasFul()
        {
            var lap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 4, 12, 12) };
            Ui.Oszlop(gridFoglalas, "Megnevezes", "Eszköz", 180);
            Ui.Oszlop(gridFoglalas, "Nev", "Felhasználó", 130);
            Ui.Oszlop(gridFoglalas, "KezdoDatum", "Kezdő nap", 100, "d");
            Ui.Oszlop(gridFoglalas, "UtolsoNap", "Utolsó nap", 100, "d");
            Ui.Oszlop(gridFoglalas, "Napok", "Nap", 50);

            var btnLemond = Ui.Gomb("Lemondás");
            btnLemond.Tag = "veszely";
            var btnFrissit = Ui.Gomb("Frissítés");
            btnLemond.Click += async (s, e) => await FoglalasLemondas();
            btnFrissit.Click += async (s, e) => await FoglalasokBetolt();

            var eszkoztar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, WrapContents = false };
            eszkoztar.Controls.AddRange(new Control[] { btnLemond, btnFrissit });
            lap.Controls.Add(gridFoglalas);
            lap.Controls.Add(eszkoztar);
            return lap;
        }

        private Panel NaploFul()
        {
            var lap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 4, 12, 12) };
            Ui.Oszlop(gridNaplo, "Idopont", "Időpont", 110, "g");
            Ui.Oszlop(gridNaplo, "Nev", "Felhasználó", 110);
            Ui.Oszlop(gridNaplo, "Muvelet", "Művelet", 120);
            Ui.Oszlop(gridNaplo, "Leiras", "Részletek", 330);

            var btnFrissit = Ui.Gomb("Frissítés");
            btnFrissit.Click += async (s, e) => await NaploBetolt();
            var eszkoztar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, WrapContents = false };
            eszkoztar.Controls.AddRange(new Control[] { btnFrissit, Ui.Felirat("Az utolsó 200 bejegyzés") });
            lap.Controls.Add(gridNaplo);
            lap.Controls.Add(eszkoztar);
            return lap;
        }

        private Panel BentFul()
        {
            var lap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 4, 12, 12) };
            Ui.Oszlop(gridBent, "Nev", "Név", 180);
            Ui.Oszlop(gridBent, "Email", "E-mail", 220);
            Ui.Oszlop(gridBent, "UtolsoAktivitas", "Utoljára aktív", 140, "g");

            var btnFrissit = Ui.Gomb("Frissítés");
            btnFrissit.Click += async (s, e) => await BentBetolt();
            var eszkoztar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, WrapContents = false };
            eszkoztar.Controls.AddRange(new Control[] { btnFrissit, Ui.Felirat("Az utolsó 10 percben aktív rendszergazdák") });
            lap.Controls.Add(gridBent);
            lap.Controls.Add(eszkoztar);
            return lap;
        }

        private async System.Threading.Tasks.Task BentBetolt()
        {
            try
            {
                var lista = await ApiClient.GetBejelentkezveAsync();
                foreach (var b in lista) b.UtolsoAktivitas = b.UtolsoAktivitas.ToLocalTime();
                gridBent.DataSource = lista;
            }
            catch (ApiException ex)
            {
                HibaKezel(ex);
            }
        }

        private async System.Threading.Tasks.Task FoglalasokBetolt()
        {
            try
            {
                var lista = await ApiClient.GetReservationsAsync();
                foreach (var f in lista)
                {
                    f.KezdoDatum = f.KezdoDatum.ToLocalTime();
                    f.VegDatum = f.VegDatum.ToLocalTime();
                }
                gridFoglalas.DataSource = lista;
            }
            catch (ApiException ex)
            {
                HibaKezel(ex);
            }
        }

        private async System.Threading.Tasks.Task FoglalasLemondas()
        {
            if (!(gridFoglalas.CurrentRow?.DataBoundItem is Foglalas f)) return;
            if (MessageBox.Show(this, $"Lemondod az előfoglalást?\n{f.Megnevezes} ({f.Nev}), {f.KezdoDatum:d}", "Lemondás",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                await ApiClient.DeleteReservationAsync(f.Id);
                await FoglalasokBetolt();
            }
            catch (ApiException ex)
            {
                HibaKezel(ex);
            }
        }

        private async System.Threading.Tasks.Task NaploBetolt()
        {
            try
            {
                var lista = await ApiClient.GetNaploAsync();
                foreach (var n in lista) n.Idopont = n.Idopont.ToLocalTime();
                gridNaplo.DataSource = lista;
            }
            catch (ApiException ex)
            {
                HibaKezel(ex);
            }
        }

        private async System.Threading.Tasks.Task Emlekeztetok()
        {
            try
            {
                var v = await ApiClient.SendRemindersAsync();
                MessageBox.Show(this, v.Kuldott == 0 ? "Nincs kiküldendő emlékeztető." : v.Kuldott + " emlékeztető e-mail elküldve.",
                    "Emlékeztetők", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (ApiException ex)
            {
                HibaKezel(ex);
            }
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
            if (r.Rogzitheto <= 0)
            {
                Ui.Hiba(this, r.Fizetve ? "Ez a kölcsönzés már ki van fizetve." : "Az alapdíj ki van fizetve. A késedelmi díj a visszavétel után rögzíthető.");
                return;
            }
            if (MessageBox.Show(this, $"Rögzíted a befizetést?\n{r.Nev}: {r.Rogzitheto:#,0} Ft ({r.FizetesiMod})", "Befizetés",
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
