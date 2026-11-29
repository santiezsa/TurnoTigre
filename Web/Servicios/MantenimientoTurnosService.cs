using Negocio;

namespace Web.Servicios
{
    // Corre el motor del sistema (vencimientos, reasignación RF5 y recordatorios RF4) cada pocos minutos,
    // sin depender de que alguien abra una pantalla, y después manda por mail y por WhatsApp los avisos que quedaron encolados.
    // Intervalo en appsettings: "Mantenimiento:IntervaloMinutos" (5 por defecto).
    public class MantenimientoTurnosService : BackgroundService
    {
        private readonly ILogger<MantenimientoTurnosService> logger;
        private readonly CorreoService correo;
        private readonly WhatsAppService whatsApp;
        private readonly TimeSpan intervalo;

        public MantenimientoTurnosService(IConfiguration config, CorreoService correo, WhatsAppService whatsApp, ILogger<MantenimientoTurnosService> logger)
        {
            this.logger = logger;
            this.correo = correo;
            this.whatsApp = whatsApp;
            int minutos = int.TryParse(config["Mantenimiento:IntervaloMinutos"], out int m) && m > 0 ? m : 5;
            intervalo = TimeSpan.FromMinutes(minutos);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            logger.LogInformation("Mantenimiento de turnos iniciado (cada {Intervalo}).", intervalo);
            using var timer = new PeriodicTimer(intervalo);
            bool datosClinicosCifrados = false;
            do
            {
                // Una vez por arranque: cifra los datos clínicos que hayan quedado sin cifrar de antes (si falla, se reintenta en la próxima pasada).
                if (!datosClinicosCifrados)
                {
                    try
                    {
                        int n = await Task.Run(() => new HistoriaClinicaNegocio().CifrarDatosExistentes(), stoppingToken);
                        if (n > 0) logger.LogInformation("Se cifraron {Filas} registros clínicos que estaban sin cifrar.", n);
                        datosClinicosCifrados = true;
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                    catch (Exception ex) { logger.LogError(ex, "No se pudieron cifrar los datos clínicos existentes; se reintenta en {Intervalo}.", intervalo); }
                }

                try
                {
                    var r = await Task.Run(() => new TurnoNegocio().Mantener(), stoppingToken);
                    if (r.HuboCambios)
                        logger.LogInformation("Mantenimiento de turnos: {Vencidos} vencidos, {Reasignados} reasignados, {Recordatorios} recordatorios de confirmación, {RecordatoriosCita} recordatorios de cita.", r.Vencidos, r.Reasignados, r.Recordatorios, r.RecordatoriosCita);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Falló el mantenimiento de turnos; se reintenta en {Intervalo}.", intervalo);
                }

                try { await EnviarCorreosPendientesAsync(stoppingToken); }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                catch (Exception ex) { logger.LogError(ex, "Falló el envío de avisos por mail; se reintenta en {Intervalo}.", intervalo); }

                try { await EnviarWhatsAppPendientesAsync(stoppingToken); }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                catch (Exception ex) { logger.LogError(ex, "Falló el envío de avisos por WhatsApp; se reintenta en {Intervalo}.", intervalo); }
            }
            while (await WaitAsync(timer, stoppingToken));
        }

        // Sin SMTP configurado no se toca la cola: los avisos quedan pendientes (y se descartan solos al vencer su plazo).
        // Si un envío falla, queda pendiente y se reintenta en la próxima pasada.
        private async Task EnviarCorreosPendientesAsync(CancellationToken ct)
        {
            if (!correo.EstaConfigurado) return;
            var negocio = new NotificacionNegocio();
            var pendientes = await Task.Run(() => negocio.CorreosPendientes(), ct);
            int enviados = 0;
            foreach (var c in pendientes)
            {
                ct.ThrowIfCancellationRequested();
                if (!await correo.EnviarAvisoTurnoAsync(c.Destino, c.Tipo, c.Mensaje)) continue;
                negocio.MarcarCorreoEnviado(c.IdNotificacion);
                enviados++;
            }
            if (pendientes.Count > 0)
                logger.LogInformation("Avisos por mail: {Enviados} enviados, {Fallidos} para reintentar.", enviados, pendientes.Count - enviados);
        }

        // Igual que el mail: sin WhatsApp configurado no se toca la cola; si un envío falla queda pendiente y se reintenta (hasta que vence el plazo del aviso).
        // Si el teléfono de la persona no se puede interpretar como celular argentino, el aviso se descarta: reintentar no lo arreglaría.
        private async Task EnviarWhatsAppPendientesAsync(CancellationToken ct)
        {
            if (!whatsApp.EstaConfigurado) return;
            var negocio = new NotificacionNegocio();
            var pendientes = await Task.Run(() => negocio.WhatsAppPendientes(), ct);
            int enviados = 0, descartados = 0;
            foreach (var w in pendientes)
            {
                ct.ThrowIfCancellationRequested();
                string? telefono = TelefonoWhatsApp.Normalizar(w.Telefono);
                if (telefono == null) { negocio.DescartarWhatsApp(w.IdNotificacion); descartados++; continue; }
                if (!await whatsApp.EnviarAvisoTurnoAsync(telefono, w.Mensaje)) continue;
                negocio.MarcarWhatsAppEnviado(w.IdNotificacion);
                enviados++;
            }
            if (pendientes.Count > 0)
                logger.LogInformation("Avisos por WhatsApp: {Enviados} enviados, {Descartados} descartados por teléfono inválido, {Fallidos} para reintentar.", enviados, descartados, pendientes.Count - enviados - descartados);
        }

        private static async Task<bool> WaitAsync(PeriodicTimer timer, CancellationToken ct)
        {
            try { return await timer.WaitForNextTickAsync(ct); }
            catch (OperationCanceledException) { return false; }
        }
    }
}
