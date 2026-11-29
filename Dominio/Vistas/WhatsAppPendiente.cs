namespace Dominio
{
    /// <summary>Aviso por WhatsApp encolado (NOTIFICACION con canal WhatsApp) que todavía no se envió.</summary>
    public class WhatsAppPendiente
    {
        public int IdNotificacion { get; set; }
        public string Telefono { get; set; } = "";
        public string Tipo { get; set; } = "";
        public string Mensaje { get; set; } = "";
    }
}
