using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Web.Servicios
{
    // Envío de avisos por WhatsApp con la API oficial (WhatsApp Cloud API de Meta). Se configura en la sección "WhatsApp" de appsettings.
    // WhatsApp solo deja iniciar una conversación con una plantilla aprobada, así que el aviso se manda como plantilla con un único
    // parámetro {{1}} (el texto del aviso). Si falta el token o el número, no se envía nada y se deja el mensaje en el log (útil en desarrollo).
    public class WhatsAppService
    {
        private static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        private readonly IConfiguration config;
        private readonly ILogger<WhatsAppService> logger;

        public WhatsAppService(IConfiguration config, ILogger<WhatsAppService> logger)
        {
            this.config = config;
            this.logger = logger;
        }

        public bool EstaConfigurado =>
            !string.IsNullOrWhiteSpace(config["WhatsApp:Token"]) && !string.IsNullOrWhiteSpace(config["WhatsApp:NumeroId"]);

        // telefono: ya normalizado (ej. 5491155551234). Devuelve true si WhatsApp aceptó el mensaje.
        public async Task<bool> EnviarAvisoTurnoAsync(string telefono, string mensaje)
        {
            if (!EstaConfigurado)
            {
                logger.LogWarning("WhatsApp no configurado. Aviso NO enviado a {Telefono}: {Mensaje}", telefono, mensaje);
                return false;
            }

            try
            {
                string version = config["WhatsApp:Version"] ?? "v21.0";
                string plantilla = config["WhatsApp:Plantilla"] ?? "aviso_turno";
                string idioma = config["WhatsApp:Idioma"] ?? "es_AR";
                // Los parámetros de plantilla no admiten saltos de línea, tabulaciones ni varios espacios seguidos.
                string texto = Regex.Replace(mensaje.Replace('\n', ' ').Replace('\t', ' '), " {2,}", " ").Trim();

                var cuerpo = new
                {
                    messaging_product = "whatsapp",
                    to = telefono,
                    type = "template",
                    template = new
                    {
                        name = plantilla,
                        language = new { code = idioma },
                        components = new object[]
                        {
                            new { type = "body", parameters = new object[] { new { type = "text", text = texto } } }
                        }
                    }
                };

                using var req = new HttpRequestMessage(HttpMethod.Post, $"https://graph.facebook.com/{version}/{config["WhatsApp:NumeroId"]}/messages")
                {
                    Content = new StringContent(JsonSerializer.Serialize(cuerpo), Encoding.UTF8, "application/json")
                };
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", config["WhatsApp:Token"]);

                using var resp = await http.SendAsync(req);
                if (resp.IsSuccessStatusCode) return true;

                string detalle = await resp.Content.ReadAsStringAsync();
                logger.LogError("WhatsApp rechazó el aviso a {Telefono} ({Codigo}): {Detalle}", telefono, (int)resp.StatusCode, detalle);
                return false;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "No se pudo enviar el WhatsApp a {Telefono}", telefono);
                return false;
            }
        }
    }
}
