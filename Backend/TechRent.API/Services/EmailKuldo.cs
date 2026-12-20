using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;

namespace TechRent.API.Services
{
    // Ha az appsettings-ben nincs Email:Szerver, a levelek .eml fájlként a "levelek" mappába kerülnek
    // (Outlookkal megnyithatók). SMTP adatokkal igazi levél megy ki.
    public class EmailKuldo
    {
        private readonly IConfiguration cfg;
        private readonly ILogger<EmailKuldo> log;

        public string Mappa { get; }

        public EmailKuldo(IConfiguration cfg, IWebHostEnvironment env, ILogger<EmailKuldo> log)
        {
            this.cfg = cfg;
            this.log = log;
            Mappa = Path.Combine(env.ContentRootPath, "levelek");
        }

        public async Task KuldAsync(string cimzett, string targy, string szoveg)
        {
            using var level = new MailMessage(cfg["Email:Felado"] ?? "noreply@techrent.hu", cimzett, targy, szoveg)
            {
                SubjectEncoding = Encoding.UTF8,
                BodyEncoding = Encoding.UTF8,
                BodyTransferEncoding = TransferEncoding.QuotedPrintable
            };

            using var smtp = new SmtpClient();
            var szerver = cfg["Email:Szerver"];
            if (string.IsNullOrWhiteSpace(szerver))
            {
                Directory.CreateDirectory(Mappa);
                smtp.DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory;
                smtp.PickupDirectoryLocation = Mappa;
            }
            else
            {
                smtp.Host = szerver;
                smtp.Port = cfg.GetValue("Email:Port", 587);
                smtp.EnableSsl = true;
                smtp.Credentials = new NetworkCredential(cfg["Email:Felhasznalo"], cfg["Email:Jelszo"]);
            }

            await smtp.SendMailAsync(level);
            log.LogInformation("E-mail elküldve: {Cimzett}, {Targy}", cimzett, targy);
        }
    }
}
