using System;
using System.Linq;
using System.Windows.Forms;

namespace TechRent.WinForms
{
    // Új eszköz felvétele vagy meglévő szerkesztése. Mentés után a Device tulajdonságban van az eredmény.
    public class DeviceForm : Form
    {
        private readonly TextBox txtMegnevezes = new TextBox { Width = 300, MaxLength = 100 };
        private readonly ComboBox cmbKategoria = Ui.Lista(Konstansok.Kategoriak, 300);
        private readonly NumericUpDown numDij = new NumericUpDown { Width = 300, Maximum = 1000000, ThousandsSeparator = true };
        private readonly ComboBox cmbAllapot;
        private readonly Button btnMentes = Ui.Gomb("Mentés", true);
        private readonly Button btnMegse = Ui.Gomb("Mégse");
        private readonly Device eredeti;

        public Device Device { get; private set; }

        public DeviceForm(Device szerkesztendo = null)
        {
            eredeti = szerkesztendo;
            bool kolcsonozve = szerkesztendo?.Allapot == Konstansok.Kolcsonozve;

            Ui.Urlap(this, szerkesztendo == null ? "Új eszköz" : "Eszköz szerkesztése (#" + szerkesztendo.Id + ")");
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            // "Kölcsönözve" állapotot csak kölcsönzés adhat, kézzel nem választható
            cmbAllapot = Ui.Lista(kolcsonozve
                ? new object[] { Konstansok.Kolcsonozve }
                : Konstansok.Allapotok.Where(a => a != Konstansok.Kolcsonozve).ToArray<object>(), 300);
            cmbAllapot.Enabled = !kolcsonozve;

            var panel = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Padding = new Padding(24, 20, 24, 20) };
            panel.Controls.Add(Ui.Felirat("Megnevezés"));
            panel.Controls.Add(txtMegnevezes);
            panel.Controls.Add(Ui.Felirat("Kategória"));
            panel.Controls.Add(cmbKategoria);
            panel.Controls.Add(Ui.Felirat("Napi díj (Ft)"));
            panel.Controls.Add(numDij);
            panel.Controls.Add(Ui.Felirat("Állapot"));
            panel.Controls.Add(cmbAllapot);
            if (kolcsonozve)
                panel.Controls.Add(new Label { Text = "Kikölcsönzött eszköz állapota csak visszavétellel változik.", AutoSize = true, Tag = "halvany", Margin = new Padding(0, 6, 0, 0) });

            var gombok = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 18, 0, 0) };
            gombok.Controls.Add(btnMentes);
            gombok.Controls.Add(btnMegse);
            panel.Controls.Add(gombok);
            Controls.Add(panel);

            AcceptButton = btnMentes;
            CancelButton = btnMegse;
            btnMegse.DialogResult = DialogResult.Cancel;
            btnMentes.Click += BtnMentes_Click;

            if (szerkesztendo != null)
            {
                txtMegnevezes.Text = szerkesztendo.Megnevezes;
                cmbKategoria.SelectedItem = szerkesztendo.Kategoria;
                numDij.Value = Math.Min(Math.Max(szerkesztendo.NapiDij, 0), 1000000);
                cmbAllapot.SelectedItem = szerkesztendo.Allapot;
            }
            if (cmbKategoria.SelectedIndex < 0) cmbKategoria.SelectedIndex = 0;
            if (cmbAllapot.SelectedIndex < 0) cmbAllapot.SelectedIndex = 0;
        }

        private async void BtnMentes_Click(object sender, EventArgs e)
        {
            string nev = txtMegnevezes.Text.Trim();
            if (nev.Length == 0)
            {
                Ui.Hiba(this, "A megnevezés kötelező (max. 100 karakter).");
                txtMegnevezes.Focus();
                return;
            }

            var d = new Device
            {
                Id = eredeti?.Id ?? 0,
                Megnevezes = nev,
                Kategoria = (string)cmbKategoria.SelectedItem,
                NapiDij = (int)numDij.Value,
                Allapot = (string)cmbAllapot.SelectedItem
            };

            btnMentes.Enabled = false;
            try
            {
                Device = eredeti == null ? await ApiClient.CreateDeviceAsync(d) : await ApiClient.UpdateDeviceAsync(d);
                DialogResult = DialogResult.OK;
            }
            catch (ApiException ex)
            {
                Ui.Hiba(this, ex.Message);
            }
            finally
            {
                btnMentes.Enabled = true;
            }
        }
    }
}
