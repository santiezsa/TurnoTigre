using AccesoDatos;
using Dominio;

namespace Negocio
{
    public class NotificacionNegocio
    {
        private readonly NotificacionDatos datos = new NotificacionDatos();

        /// <summary>Mails encolados por la reasignación (RF5) y el recordatorio (RF4) que todavía no salieron. Descarta antes los que ya vencieron.</summary>
        public List<CorreoPendiente> CorreosPendientes()
        {
            datos.DescartarCorreosVencidos();
            return datos.CorreosPendientes();
        }

        public void MarcarCorreoEnviado(int idNotificacion) => datos.MarcarCorreoEnviado(idNotificacion);

        /// <summary>Copia los avisos vigentes a WhatsApp y devuelve los que todavía no salieron (ya sin los vencidos).</summary>
        public List<WhatsAppPendiente> WhatsAppPendientes()
        {
            datos.DescartarCorreosVencidos();
            datos.EncolarWhatsApp();
            return datos.WhatsAppPendientes();
        }

        public void MarcarWhatsAppEnviado(int idNotificacion) => datos.MarcarWhatsApp(idNotificacion, "Enviada");

        /// <summary>El teléfono no sirve: se descarta el aviso para no reintentarlo todo el tiempo.</summary>
        public void DescartarWhatsApp(int idNotificacion) => datos.MarcarWhatsApp(idNotificacion, "Descartada");
    }
}
