using AccesoDatos;
using Dominio;

namespace Negocio
{
    public class TurnoNegocio
    {
        private readonly TurnoDatos datos = new TurnoDatos();
        private readonly PacienteDatos pacientes = new PacienteDatos();
        private readonly AgendaDatos agendas = new AgendaDatos();
        private readonly ListaEsperaDatos espera = new ListaEsperaDatos();
        private readonly ListaEsperaNegocio listaEspera = new ListaEsperaNegocio();
        private readonly NotificacionDatos avisos = new NotificacionDatos();

        /// <summary>Qué hizo una pasada de <see cref="Mantener"/>.</summary>
        public record ResultadoMantenimiento(int Vencidos, int Reasignados, int Recordatorios, int RecordatoriosCita = 0)
        {
            public bool HuboCambios => Vencidos + Reasignados + Recordatorios + RecordatoriosCita > 0;
        }

        /// <summary>
        /// Motor del sistema: vence esperas y turnos sin confirmar, reasigna los cupos liberados (RF5), avisa que se abrió la ventana de confirmación (RF4)
        /// y recuerda la cita a los turnos confirmados el día anterior.
        /// Lo corre el servicio en segundo plano; los errores se propagan para que quien lo llama los registre.
        /// </summary>
        public ResultadoMantenimiento Mantener()
        {
            espera.VencerAntiguas();
            var liberados = datos.VencerPendientes();
            int reasignados = 0;
            foreach (var (idAgenda, fechaHora, idPaciente) in liberados)
                if (listaEspera.ReasignarPrimerPacienteEnEspera(idAgenda, fechaHora, idPaciente)) reasignados++;
            int recordatorios = datos.GenerarRecordatoriosConfirmacion();
            int recordatoriosCita = datos.GenerarRecordatoriosCita();
            return new ResultadoMantenimiento(liberados.Count, reasignados, recordatorios, recordatoriosCita);
        }

        /// <summary>Misma tarea que <see cref="Mantener"/>, para llamar al abrir una pantalla: no debe impedir mostrarla, así que registra el error y sigue.</summary>
        public void Actualizar()
        {
            try { Mantener(); }
            catch (Exception ex) { RegistroErrores.Informar("Actualizar turnos al abrir una pantalla", ex); }
        }

        // ---------- consultas ----------
        public List<SlotDisponible> Disponibles(int idCentro, int idEspecialidad, DateTime desde, DateTime hasta) => datos.Disponibles(idCentro, idEspecialidad, desde, hasta);

        /// <summary>Hasta cuántos días para adelante se pueden buscar turnos.</summary>
        public const int DiasDeBusqueda = 61;

        /// <summary>
        /// RF3: turnos disponibles de un centro y una especialidad, con rango de fechas y horario preferido opcionales.
        /// Sin fechas busca desde hoy hasta <see cref="DiasDeBusqueda"/> días; las fechas fuera de ese rango se recortan.
        /// </summary>
        /// <param name="horario">"Mañana" (antes de las 13 hs), "Tarde" (desde las 13 hs) o vacío para cualquier horario.</param>
        public List<SlotDisponible> Buscar(int idCentro, int idEspecialidad, DateTime? desde, DateTime? hasta, string? horario)
        {
            if (desde.HasValue && hasta.HasValue && hasta.Value.Date < desde.Value.Date)
                throw new Exception("La fecha \"hasta\" no puede ser anterior a la fecha \"desde\".");
            var hoy = DateTime.Today;
            var tope = hoy.AddDays(DiasDeBusqueda);
            var inicio = desde.HasValue && desde.Value.Date > hoy ? desde.Value.Date : hoy;
            var fin = hasta.HasValue && hasta.Value.Date.AddDays(1) < tope ? hasta.Value.Date.AddDays(1) : tope;
            if (inicio >= fin) return new List<SlotDisponible>();
            return datos.Disponibles(idCentro, idEspecialidad, inicio, fin)
                        .Where(s => EnHorario(s.FechaHora, horario)).ToList();
        }

        /// <summary>Misma división que la lista de espera: mañana antes de las 13 hs, tarde desde las 13 hs.</summary>
        public static bool EnHorario(DateTime fechaHora, string? horario) => horario switch
        {
            "Mañana" => fechaHora.Hour < 13,
            "Tarde" => fechaHora.Hour >= 13,
            _ => true
        };
        public List<TurnoVista> DelDia(DateTime dia, string? texto, int? idMedico, int? idEspecialidad, string? estado) => datos.DelDia(dia, texto, idMedico, idEspecialidad, EstadoInterno(estado));
        public List<TurnoVista> DelMedicoEnDia(int idMedico, DateTime dia) => datos.DelMedicoEnDia(idMedico, dia);
        public HashSet<DateTime> DiasConTurnos(DateTime mes, int? idMedico) => datos.DiasConTurnos(mes, idMedico);
        public List<TurnoVista> DeGrupoFamiliar(int idTitular) => datos.DeGrupoFamiliar(idTitular);
        public List<TurnoVista> DePaciente(int idPaciente) => datos.DePaciente(idPaciente);
        public TurnoVista? Obtener(int id) => datos.Obtener(id);
        public bool TieneTurnoFuturo(int idPaciente) => datos.TieneTurnoFuturo(idPaciente);

        /// <summary>El próximo turno reservado o confirmado del paciente en esa especialidad (null si no tiene).</summary>
        public TurnoVista? TurnoActivoEnEspecialidad(int idPaciente, int idEspecialidad) =>
            datos.DePaciente(idPaciente)
                 .Where(t => t.IdEspecialidad == idEspecialidad && t.Futuro && t.Estado is "PendienteConfirmacion" or "Confirmado")
                 .OrderBy(t => t.FechaHora).FirstOrDefault();

        /// <summary>Convierte el nombre mostrado ("Reservado") al estado guardado.</summary>
        public static string? EstadoInterno(string? visible) => string.IsNullOrWhiteSpace(visible) ? null : visible switch
        {
            "Reservado" => "PendienteConfirmacion",
            "En atención" => "EnAtencion",
            _ => visible
        };

        // ---------- reglas ----------
        private bool Pertenece(TurnoVista t, int idTitular)
        {
            if (!t.IdPaciente.HasValue) return false;
            if (t.IdPaciente.Value == idTitular) return true;
            var f = pacientes.Obtener(t.IdPaciente.Value);
            return f != null && f.IdTitular == idTitular;
        }

        /// <summary>
        /// RF3/RF4: avisa el resultado de una acción sobre el turno. Siempre va por mail; en la app solo si la hizo el personal,
        /// porque si la hizo el propio paciente ya lo vio en pantalla y no hace falta acumularle avisos.
        /// Si no se puede guardar el aviso, la acción ya está hecha: se registra el error y se sigue.
        /// </summary>
        private void Avisar(TurnoVista t, string tipo, string mensaje, bool porPersonal)
        {
            try { avisos.AvisarTurno(t.IdTurno, tipo, mensaje, enApp: porPersonal); }
            catch (Exception ex) { RegistroErrores.Informar($"Avisar {tipo} del turno {t.IdTurno}", ex); }
        }

        /// <param name="idTitular">Paciente que inició sesión (null si reserva el personal).</param>
        /// <param name="aceptaDuplicado">
        /// RF3: si el paciente ya tiene un turno activo de esa especialidad, primero se le informa (<see cref="TurnoDuplicadoException"/>)
        /// y solo se reserva si confirma que quiere otro de todas formas.
        /// </param>
        public TurnoVista Reservar(int? idTitular, int idPaciente, int idAgenda, DateTime fechaHora, bool aceptaDuplicado = false)
        {
            var ficha = pacientes.Obtener(idPaciente) ?? throw new Exception("El paciente no existe.");
            if (idTitular.HasValue && idPaciente != idTitular.Value && ficha.IdTitular != idTitular.Value)
                throw new Exception("Solo podés sacar turnos para vos o para tus familiares.");
            var agenda = agendas.Obtener(idAgenda) ?? throw new Exception("La agenda ya no existe.");
            if (fechaHora <= DateTime.Now) throw new Exception("No se pueden reservar turnos en el pasado.");
            // Aunque acepte un segundo turno de la especialidad, nunca dos turnos a la misma hora
            if (datos.DePaciente(idPaciente).Any(t => t.FechaHora == fechaHora && t.Estado is "PendienteConfirmacion" or "Confirmado"))
                throw new Exception($"{ficha.Nombre} ya tiene un turno a esa misma hora. Elegí otro horario.");
            // Regla estricta: nunca dos turnos de la misma especialidad el mismo día, ni siquiera en otro centro (no se puede aceptar)
            var mismoDia = datos.DePaciente(idPaciente).FirstOrDefault(t => t.IdEspecialidad == agenda.IdEspecialidad
                && t.FechaHora.Date == fechaHora.Date && (t.Estado == "PendienteConfirmacion" || t.Estado == "Confirmado"));
            if (mismoDia != null)
                throw new Exception($"{ficha.Nombre} ya tiene un turno de {agenda.Especialidad} ese mismo día ({mismoDia.Hora} hs en {mismoDia.Centro}). " +
                                    "No se puede sacar otro turno de la misma especialidad el mismo día: elegí otra fecha.");
            if (!aceptaDuplicado)
            {
                var activo = TurnoActivoEnEspecialidad(idPaciente, agenda.IdEspecialidad);
                if (activo != null)
                    throw new TurnoDuplicadoException(
                        $"{ficha.Nombre} ya tiene un turno activo de {agenda.Especialidad}: el {activo.FechaHora:dd'/'MM} a las {activo.Hora} hs " +
                        $"con {activo.Profesional} en {activo.Centro} (turno {activo.Numero}). ¿Querés reservar otro de todas formas?");
            }

            int id = datos.Reservar(idAgenda, fechaHora, idPaciente);
            if (id == 0) throw new Exception("Ese horario ya fue tomado por otra persona. Elegí otro.");
            espera.QuitarDePaciente(idPaciente, agenda.IdEspecialidad);
            var turno = datos.Obtener(id)!;
            Avisar(turno, AvisosTurno.Reservado, AvisosTurno.TextoReservado(turno), porPersonal: !idTitular.HasValue);
            return turno;
        }

        public void Confirmar(int idTurno, int? idTitular)
        {
            var t = datos.Obtener(idTurno) ?? throw new Exception("El turno no existe.");
            if (idTitular.HasValue && !Pertenece(t, idTitular.Value)) throw new Exception("No podés modificar ese turno.");

            if (!t.PuedeConfirmar)
                throw new Exception("La confirmación todavía no está habilitada (se abre 48 horas antes de la cita) o el plazo ya venció.");

            if (!datos.CambiarEstado(idTurno, "Confirmado", new[] { "PendienteConfirmacion" }, "Confirmado por el paciente", false))
                throw new Exception("El turno ya no se puede confirmar (venció o cambió de estado).");
            Avisar(t, AvisosTurno.Confirmado, AvisosTurno.TextoConfirmado(t), porPersonal: !idTitular.HasValue);
        }

        public void Cancelar(int idTurno, int? idTitular, string motivo = "Cancelado")
        {
            var t = datos.Obtener(idTurno) ?? throw new Exception("El turno no existe.");
            if (idTitular.HasValue && !Pertenece(t, idTitular.Value)) throw new Exception("No podés modificar ese turno.");
            // RF4: el paciente puede cancelar en cualquier momento antes del turno, no después (el personal sí, para corregir la agenda)
            if (idTitular.HasValue && !t.Futuro) throw new Exception("El turno ya pasó: la cancelación ya no está disponible.");
            if (!datos.CambiarEstado(idTurno, "Cancelado", new[] { "PendienteConfirmacion", "Confirmado" }, motivo, true))
                throw new Exception("El turno no se puede cancelar en su estado actual.");
            Avisar(t, AvisosTurno.Cancelado, AvisosTurno.TextoCancelado(t, porAdministracion: !idTitular.HasValue), porPersonal: !idTitular.HasValue);
            if (t.FechaHora > DateTime.Now)
                listaEspera.ReasignarPrimerPacienteEnEspera(t.IdAgenda, t.FechaHora, t.IdPaciente ?? 0);
        }

        /// <summary>Recepción: presente / ausente.</summary>
        public void MarcarAsistencia(int idTurno, bool presente)
        {
            var t = datos.Obtener(idTurno) ?? throw new Exception("El turno no existe.");
            if (t.FechaHora.Date > DateTime.Today) throw new Exception("Solo se puede registrar la asistencia el día del turno.");
            string nuevo = presente ? "Presente" : "Ausente";
            if (!datos.CambiarEstado(idTurno, nuevo, new[] { "PendienteConfirmacion", "Confirmado", "Presente", "Ausente" }, "Asistencia registrada por recepción", false))
                throw new Exception("El turno no admite ese cambio de estado.");
        }

        /// <summary>Médico: pasa el paciente a "En atención".</summary>
        public void IniciarAtencion(int idTurno)
        {
            if (!datos.CambiarEstado(idTurno, "EnAtencion", new[] { "Presente" }, "Atención iniciada", false))
                throw new Exception("El paciente tiene que estar presente para iniciar la atención.");
        }
    }
}
