using System;
using System.Drawing;
using System.Windows.Forms;

namespace TechRent.WinForms
{
    public class LoginForm : Form
    {
        private readonly TextBox txtEmail = new TextBox { Width = 280 };
        private readonly TextBox txtJelszo = new TextBox { Width = 280, UseSystemPasswordChar = true };
        private readonly Label lblHiba = new Label { AutoSize = true, Tag = "hiba", MaximumSize = new Size(280, 0), Visible = false };
        private readonly Button btnBelepes = Ui.Gomb("Belépés", true);

        public LoginForm()
        {
            Ui.Urlap(this, "TechRent – Belépés");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            var panel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                AutoSize = true,
                Padding = new Padding(28, 24, 28, 24),
                WrapContents = false
            };
            panel.Controls.Add(new PictureBox
            {
                Tag = "logo.png",   // az Alkalmaz() tölti be a témának megfelelő változatot
                SizeMode = PictureBoxSizeMode.Zoom,
                Size = new Size(140, 108),
                Anchor = AnchorStyles.None,
                Margin = new Padding(0, 0, 0, 16)
            });
            panel.Controls.Add(new Label { Text = "Belépés", Font = Ui.Cim, AutoSize = true, Margin = new Padding(0, 0, 0, 4) });
            panel.Controls.Add(new Label { Text = "Csak rendszergazdai fiókkal.", AutoSize = true, Tag = "halvany", Margin = new Padding(0, 0, 0, 16) });
            panel.Controls.Add(Ui.Felirat("E-mail cím"));
            panel.Controls.Add(txtEmail);
            panel.Controls.Add(Ui.Felirat("Jelszó"));
            panel.Controls.Add(txtJelszo);
            lblHiba.Margin = new Padding(0, 12, 0, 0);
            panel.Controls.Add(lblHiba);
            var gombok = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 16, 0, 0) };
            gombok.Controls.Add(btnBelepes);
            gombok.Controls.Add(Ui.TemaGomb());
            panel.Controls.Add(gombok);
            Controls.Add(panel);

            AcceptButton = btnBelepes;
            btnBelepes.Click += BtnBelepes_Click;
        }

        private void HibaMutat(string szoveg)
        {
            lblHiba.Text = szoveg;
            lblHiba.Visible = true;
        }

        private async void BtnBelepes_Click(object sender, EventArgs e)
        {
            string email = txtEmail.Text.Trim();
            if (email.Length == 0 || txtJelszo.Text.Length == 0)
            {
                HibaMutat("Add meg az e-mail címet és a jelszót.");
                return;
            }

            btnBelepes.Enabled = false;
            lblHiba.Visible = false;
            try
            {
                var me = await ApiClient.LoginAsync(email, txtJelszo.Text);
                if (me.Jogosultsag != Konstansok.Admin)
                {
                    await ApiClient.LogoutAsync();
                    HibaMutat("Ehhez rendszergazdai jogosultság kell.");
                    return;
                }
                DialogResult = DialogResult.OK;
            }
            catch (ApiException ex)
            {
                HibaMutat(ex.Message);
            }
            finally
            {
                btnBelepes.Enabled = true;
            }
        }
    }
}
