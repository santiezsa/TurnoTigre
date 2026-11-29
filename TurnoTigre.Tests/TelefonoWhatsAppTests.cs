using Negocio;
using Xunit;

namespace TurnoTigre.Tests
{
    public class TelefonoWhatsAppTests
    {
        [Theory]
        [InlineData("11 5555-1234", "5491155551234")]
        [InlineData("1155551234", "5491155551234")]
        [InlineData("011 15 5555-1234", "5491155551234")]
        [InlineData("+54 9 11 5555-1234", "5491155551234")]
        [InlineData("(0351) 15-612-3456", "5493516123456")]
        [InlineData("5491155551234", "5491155551234")]
        public void Normaliza_formatos_comunes_de_celular_argentino(string entrada, string esperado) =>
            Assert.Equal(esperado, TelefonoWhatsApp.Normalizar(entrada));

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("123")]
        [InlineData("sin telefono")]
        public void Devuelve_null_si_no_se_puede_interpretar(string entrada) =>
            Assert.Null(TelefonoWhatsApp.Normalizar(entrada));
    }
}
