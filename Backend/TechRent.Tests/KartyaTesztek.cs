using TechRent.API.Dtos;

namespace TechRent.Tests
{
    public class KartyaTesztek
    {
        [Theory]
        [InlineData("4242 4242 4242 4242")]
        [InlineData("4242-4242-4242-4242")]
        [InlineData("5555555555554444")]
        [InlineData("378282246310005")]
        public void Ervenyes_kartyaszamok(string szam)
        {
            Assert.True(Kartyak.Ervenyes(szam));
        }

        [Theory]
        [InlineData("4242 4242 4242 4241")]
        [InlineData("1234")]
        [InlineData("4242a4242424242")]
        [InlineData("")]
        [InlineData("42424242424242424242")]
        public void Ervenytelen_kartyaszamok(string szam)
        {
            Assert.False(Kartyak.Ervenyes(szam));
        }

        [Theory]
        [InlineData("4242424242424242", "Visa")]
        [InlineData("5555555555554444", "Mastercard")]
        [InlineData("2223003122003222", "Mastercard")]
        [InlineData("378282246310005", "Amex")]
        [InlineData("6011111111111117", "Kártya")]
        public void Marka_felismerese(string szam, string vart)
        {
            Assert.Equal(vart, Kartyak.Marka(szam));
        }

        [Theory]
        [InlineData("12/26", true)]
        [InlineData("01/27", true)]
        [InlineData("11/26", false)]
        [InlineData("13/27", false)]
        [InlineData("1/27", false)]
        [InlineData("12-26", false)]
        public void Lejarat_ellenorzese(string lejarat, bool vart)
        {
            var most = new DateTime(2026, 12, 21);
            Assert.Equal(vart, Kartyak.LejaratRendben(lejarat, most));
        }
    }
}
