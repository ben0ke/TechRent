using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace TechRent.WinForms
{
    public static class Ui
    {
        private static readonly string TemaFajl = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TechRent", "tema.txt");

        public static bool Sotet { get; private set; } = TemaBetolt();

        public static readonly Font Betu = new Font("Segoe UI", 9.75f);
        public static readonly Font Cim = new Font("Segoe UI Semibold", 12f);
        public static readonly Icon Ikon = new Icon(typeof(Ui).Assembly.GetManifestResourceStream("TechRent.ico"));

        private static Color C(string vilagos, string sotet) => ColorTranslator.FromHtml(Sotet ? sotet : vilagos);

        public static Color Hatter => C("#ffffff", "#15181d");
        public static Color Hatter2 => C("#eef0f3", "#1d2128");
        public static Color Mezo => C("#ffffff", "#0f1115");
        public static Color Szoveg => C("#192846", "#dcdfe5");
        public static Color Masodlagos => C("#4b5565", "#a3a9b6");
        public static Color Halvany => C("#6b7280", "#858c99");
        public static Color Keret => C("#e3e5ea", "#2a2e35");
        public static Color GombHatter => C("#192846", "#eceef2");
        public static Color GombHover => C("#24396a", "#ffffff");
        public static Color GombSzoveg => C("#ffffff", "#0f1115");
        public static Color Kijeloles => C("#e3f7fd", "#0f2e3a");
        public static Color Akcent => C("#0277a0", "#4fdcff");
        public static Color Zold => C("#15803d", "#4cc38a");
        public static Color Narancs => C("#b45309", "#f0b456");
        public static Color Piros => C("#dc2626", "#ef5f62");
        public static readonly Color Cian = ColorTranslator.FromHtml("#03cefd");
        public static readonly Font Mono = new Font("Consolas", 9.75f);

        public static Image Kep(string nev)
        {
            var asm = typeof(Ui).Assembly;
            var s = Sotet ? asm.GetManifestResourceStream(nev.Replace(".png", "_sotet.png")) : null;
            return Image.FromStream(s ?? asm.GetManifestResourceStream(nev));
        }

        private static bool TemaBetolt()
        {
            try
            {
                if (File.Exists(TemaFajl)) return File.ReadAllText(TemaFajl).Trim() == "sotet";
                return Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is int v && v == 0;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.SecurityException)
            {
                return false;
            }
        }

        public static void TemaValt()
        {
            Sotet = !Sotet;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(TemaFajl));
                File.WriteAllText(TemaFajl, Sotet ? "sotet" : "vilagos");
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
            }
            foreach (Form f in Application.OpenForms)
            {
                Alkalmaz(f);
                f.Invalidate(true);
            }
        }

        public static Button TemaGomb()
        {
            var b = Gomb(Sotet ? "Világos mód" : "Sötét mód");
            b.Click += (s, e) =>
            {
                TemaValt();
                b.Text = Sotet ? "Világos mód" : "Sötét mód";
            };
            return b;
        }

        public static void Urlap(Form f, string cim)
        {
            f.Text = cim;
            f.Font = Betu;
            f.AutoScaleMode = AutoScaleMode.Font;
            f.StartPosition = FormStartPosition.CenterScreen;
            f.Icon = Ikon;
            f.Load += (s, e) => Alkalmaz(f);

            f.Opacity = 0;
            var idozito = new Timer { Interval = 15 };
            idozito.Tick += (s, e) =>
            {
                f.Opacity = Math.Min(1, f.Opacity + 0.1);
                if (f.Opacity >= 1) { idozito.Stop(); idozito.Dispose(); }
            };
            f.Shown += (s, e) => idozito.Start();
        }

        public static void Alkalmaz(Control c)
        {
            string tag = c.Tag as string;
            switch (c)
            {
                case Form f:
                    f.BackColor = Hatter;
                    f.ForeColor = Szoveg;
                    SotetCimsor(f);
                    break;
                case Button b when tag == "ful" || tag == "ful-aktiv":
                    b.BackColor = Hatter;
                    b.ForeColor = tag == "ful-aktiv" ? Szoveg : Masodlagos;
                    b.FlatAppearance.BorderSize = 0;
                    b.FlatAppearance.MouseOverBackColor = Hatter;
                    b.FlatAppearance.MouseDownBackColor = Hatter;
                    b.Invalidate();
                    break;
                case Button b:
                    bool kiemelt = tag == "kiemelt";
                    b.BackColor = kiemelt ? GombHatter : Hatter;
                    b.ForeColor = kiemelt ? GombSzoveg : tag == "veszely" ? Piros : Szoveg;
                    b.FlatAppearance.BorderColor = kiemelt ? GombHatter : Keret;
                    b.FlatAppearance.MouseOverBackColor = kiemelt ? GombHover : Hatter2;
                    b.FlatAppearance.MouseDownBackColor = kiemelt ? GombHatter : Kijeloles;
                    break;
                case TextBox _:
                case NumericUpDown _:
                case ComboBox _:
                    c.BackColor = Mezo;
                    c.ForeColor = Szoveg;
                    break;
                case DataGridView g:
                    RacsSzinez(g);
                    break;
                case Label l:
                    l.ForeColor = tag == "halvany" ? Halvany : tag == "hiba" ? Piros : Szoveg;
                    break;
                case PictureBox p when tag != null:
                    p.Image = Kep(tag);
                    break;
                case Panel _:
                case CheckBox _:
                    c.BackColor = Hatter;
                    c.ForeColor = Szoveg;
                    break;
            }
            foreach (Control x in c.Controls) Alkalmaz(x);
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        private static void SotetCimsor(Form f)
        {
            if (!f.IsHandleCreated) return;
            int v = Sotet ? 1 : 0;
            DwmSetWindowAttribute(f.Handle, 20, ref v, sizeof(int));
        }

        public static Button Gomb(string szoveg, bool kiemelt = false)
        {
            var b = new Button
            {
                Text = szoveg,
                AutoSize = true,
                Padding = new Padding(8, 2, 8, 2),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 6, 0),
                Tag = kiemelt ? "kiemelt" : null
            };
            Alkalmaz(b);
            return b;
        }

        public static Button Ful(string szoveg)
        {
            var b = new Button
            {
                Text = szoveg,
                AutoSize = true,
                Padding = new Padding(4, 6, 4, 8),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 4, 0),
                Tag = "ful"
            };
            b.Paint += (s, e) =>
            {
                if ((string)b.Tag != "ful-aktiv") return;
                using (var vonal = new SolidBrush(Cian)) e.Graphics.FillRectangle(vonal, 0, b.Height - 2, b.Width, 2);
            };
            Alkalmaz(b);
            return b;
        }

        public static Label Felirat(string szoveg) =>
            new Label { Text = szoveg, AutoSize = true, Tag = "halvany", ForeColor = Halvany, Margin = new Padding(0, 8, 4, 0) };

        public static ComboBox Lista(object[] elemek, int szelesseg = 130)
        {
            var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = szelesseg, FlatStyle = FlatStyle.Flat, Margin = new Padding(0, 4, 12, 0) };
            c.Items.AddRange(elemek);
            return c;
        }

        public static DataGridView Racs()
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                RowHeadersVisible = false,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                EnableHeadersVisualStyles = false,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
                ColumnHeadersHeight = 34,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            g.RowTemplate.Height = 30;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9f);
            g.DefaultCellStyle.Padding = new Padding(4, 0, 4, 0);
            RacsSzinez(g);
            return g;
        }

        private static void RacsSzinez(DataGridView g)
        {
            g.BackgroundColor = Hatter;
            g.GridColor = Keret;
            g.ColumnHeadersDefaultCellStyle.BackColor = Hatter;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Halvany;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Hatter;
            g.DefaultCellStyle.BackColor = Hatter;
            g.DefaultCellStyle.ForeColor = Szoveg;
            g.DefaultCellStyle.SelectionBackColor = Kijeloles;
            g.DefaultCellStyle.SelectionForeColor = Szoveg;
            g.AlternatingRowsDefaultCellStyle.BackColor = Hatter;
        }

        public static DataGridViewTextBoxColumn Oszlop(DataGridView g, string mezo, string fejlec, float suly = 100, string formatum = null)
        {
            var c = new DataGridViewTextBoxColumn { DataPropertyName = mezo, Name = mezo, HeaderText = fejlec, FillWeight = suly };
            if (formatum != null) c.DefaultCellStyle.Format = formatum;
            g.Columns.Add(c);
            return c;
        }

        public static Color AllapotSzin(string allapot)
        {
            switch (allapot)
            {
                case Konstansok.Elerheto: return Zold;
                case Konstansok.Kolcsonozve: return Piros;
                case Konstansok.Szervizben: return Narancs;
                default: return Szoveg;
            }
        }

        public static void Hiba(IWin32Window owner, string szoveg) =>
            MessageBox.Show(owner, szoveg, "Hiba", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
