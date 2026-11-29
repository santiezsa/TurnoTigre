-- =====================================================================
-- TurnoTigre - Datos de PRUEBA (opcional). Ejecutar DESPUÉS de migracion_funcionalidades.sql
-- Crea usuarios de ejemplo (contraseña de todos: Tigre2026), profesionales, pacientes y AGENDAS con turnos disponibles.
--   Administrativo: erika.espeche@tigre.gob.ar
--   Médico:         laura.gomez@tigre.gob.ar
--   Paciente:       ana.perez@mail.com (con 2 familiares a cargo)
-- Las agendas se arman a partir de HOY y duran 90 días, así siempre hay turnos para sacar. Si pasa el tiempo y se agotan,
-- volvé a ejecutar este script: crea de nuevo las agendas vencidas.
-- Quedan SIN agenda a propósito: Ginecología en Don Torcuato, Traumatología en El Talar y Odontología en Benavídez
-- (para probar "No hay turnos disponibles" y la lista de espera).
-- Se puede ejecutar varias veces.
-- =====================================================================
DECLARE @hash VARCHAR(255) = '$2b$11$c/GBkJmJkhBPkJzIadk2huMTFZwBtmA0uZAGdkh.ozgw5rewoU9M2';
DECLARE @clin INT = (SELECT id_especialidad FROM ESPECIALIDAD WHERE codigo = 'CLIN');
DECLARE @card INT = (SELECT id_especialidad FROM ESPECIALIDAD WHERE codigo = 'CARD');
DECLARE @pedi INT = (SELECT id_especialidad FROM ESPECIALIDAD WHERE codigo = 'PEDI');
DECLARE @gine INT = (SELECT id_especialidad FROM ESPECIALIDAD WHERE codigo = 'GINE');
DECLARE @u INT, @p INT;

-- Administrativo
IF NOT EXISTS (SELECT 1 FROM USUARIO WHERE nombre_usuario = 'erika.espeche')
BEGIN
    INSERT INTO USUARIO (nombre_usuario, password_hash, email, rol, debe_cambiar_password)
    VALUES ('erika.espeche', @hash, 'erika.espeche@tigre.gob.ar', 'Administrativo', 0);
    SET @u = SCOPE_IDENTITY();
    INSERT INTO PERSONA (id_usuario, dni, nombre, apellido, telefono) VALUES (@u, '39832220', 'Erika', 'Espeche', '11 5555-0001');
END

-- Médica con usuario
IF NOT EXISTS (SELECT 1 FROM USUARIO WHERE nombre_usuario = 'laura.gomez')
BEGIN
    INSERT INTO USUARIO (nombre_usuario, password_hash, email, rol, debe_cambiar_password)
    VALUES ('laura.gomez', @hash, 'laura.gomez@tigre.gob.ar', 'Medico', 0);
    SET @u = SCOPE_IDENTITY();
    INSERT INTO PERSONA (id_usuario, dni, nombre, apellido, telefono, email) VALUES (@u, '28114520', 'Laura', 'Gómez', '', 'laura.gomez@tigre.gob.ar');
    SET @p = SCOPE_IDENTITY();
    INSERT INTO MEDICO (id_medico, matricula, id_especialidad) VALUES (@p, 'MP 10234', @clin);
    INSERT INTO MEDICO_ESPECIALIDAD (id_medico, id_especialidad) VALUES (@p, @clin);
END

-- Profesionales sin usuario
IF NOT EXISTS (SELECT 1 FROM PERSONA WHERE dni = '30221987')
BEGIN
    INSERT INTO PERSONA (dni, nombre, apellido, telefono) VALUES ('30221987', 'Marta', 'Salas', '11 5555-1201');
    SET @p = SCOPE_IDENTITY();
    INSERT INTO MEDICO (id_medico, matricula, id_especialidad) VALUES (@p, 'MP 11877', @clin);
    INSERT INTO MEDICO_ESPECIALIDAD (id_medico, id_especialidad) VALUES (@p, @clin), (@p, @card);
END
IF NOT EXISTS (SELECT 1 FROM PERSONA WHERE dni = '27665012')
BEGIN
    INSERT INTO PERSONA (dni, nombre, apellido, telefono) VALUES ('27665012', 'Julia', 'Rivas', '');
    SET @p = SCOPE_IDENTITY();
    INSERT INTO MEDICO (id_medico, matricula, id_especialidad) VALUES (@p, 'MP 09541', @card);
    INSERT INTO MEDICO_ESPECIALIDAD (id_medico, id_especialidad) VALUES (@p, @card);
END
IF NOT EXISTS (SELECT 1 FROM PERSONA WHERE dni = '33450871')
BEGIN
    INSERT INTO PERSONA (dni, nombre, apellido, telefono) VALUES ('33450871', 'Sofía', 'Benítez', '');
    SET @p = SCOPE_IDENTITY();
    INSERT INTO MEDICO (id_medico, matricula, id_especialidad) VALUES (@p, 'MP 13112', @pedi);
    INSERT INTO MEDICO_ESPECIALIDAD (id_medico, id_especialidad) VALUES (@p, @pedi);
END
IF NOT EXISTS (SELECT 1 FROM PERSONA WHERE dni = '26771903')
BEGIN
    INSERT INTO PERSONA (dni, nombre, apellido, telefono) VALUES ('26771903', 'Elena', 'Domínguez', '');
    SET @p = SCOPE_IDENTITY();
    INSERT INTO MEDICO (id_medico, matricula, id_especialidad) VALUES (@p, 'MN 08812', @gine);
    INSERT INTO MEDICO_ESPECIALIDAD (id_medico, id_especialidad) VALUES (@p, @gine);
END

-- Paciente titular con usuario y 2 familiares
DECLARE @titular INT;
IF NOT EXISTS (SELECT 1 FROM USUARIO WHERE email = 'ana.perez@mail.com')
BEGIN
    INSERT INTO USUARIO (nombre_usuario, password_hash, email, rol, debe_cambiar_password)
    VALUES ('ana.perez@mail.com', @hash, 'ana.perez@mail.com', 'Paciente', 0);
    SET @u = SCOPE_IDENTITY();
    INSERT INTO PERSONA (id_usuario, dni, nombre, apellido, telefono) VALUES (@u, '32456789', 'Ana', 'Pérez', '11 4567-8900');
    SET @titular = SCOPE_IDENTITY();
    INSERT INTO PACIENTE (id_paciente, fecha_nacimiento, sexo, calle, altura, localidad)
    VALUES (@titular, '1986-05-14', 'Femenino', 'Av. Liniers', '1240', 'Benavídez');

    INSERT INTO PERSONA (dni, nombre, apellido, telefono) VALUES ('55678901', 'Sofía', 'Pérez', '11 4567-8900');
    SET @p = SCOPE_IDENTITY();
    INSERT INTO PACIENTE (id_paciente, fecha_nacimiento, sexo, calle, altura, localidad, id_titular, parentesco)
    VALUES (@p, '2018-04-09', 'Femenino', 'Av. Liniers', '1240', 'Benavídez', @titular, 'Hijo/a');

    INSERT INTO PERSONA (dni, nombre, apellido, telefono) VALUES ('57112233', 'Mateo', 'Pérez', '11 4567-8900');
    SET @p = SCOPE_IDENTITY();
    INSERT INTO PACIENTE (id_paciente, fecha_nacimiento, sexo, calle, altura, localidad, id_titular, parentesco)
    VALUES (@p, '2021-08-22', 'Masculino', 'Av. Liniers', '1240', 'Benavídez', @titular, 'Hijo/a');
END

-- Pacientes cargados por el personal (sin usuario)
DECLARE @pacientes TABLE (dni VARCHAR(15), nombre VARCHAR(100), apellido VARCHAR(100), tel VARCHAR(20), email VARCHAR(100), nac DATE, sexo VARCHAR(15), calle VARCHAR(100), altura VARCHAR(10), loc VARCHAR(100), cp VARCHAR(10));
INSERT INTO @pacientes VALUES
 ('40112233', 'Lucas', 'Fernández', '11 5522-3344', 'lucasf@mail.com', '2001-03-12', 'Masculino', 'Av. Cazón', '1200', 'Tigre', '1648'),
 ('38445566', 'Camila', 'Ruiz', '11 6633-4455', 'camiru@mail.com', '1995-07-30', 'Femenino', 'Italia', '450', 'Tigre', '1648'),
 ('45998877', 'Mateo', 'Sosa', '11 4455-6677', 'sosa.mateo@mail.com', '2012-11-05', 'Masculino', 'Liniers', '88', 'Don Torcuato', '1611'),
 ('36778899', 'Valentina', 'Paz', '11 7788-9900', 'valepaz@mail.com', '1992-01-21', 'Femenino', 'Cazón', '760', 'Tigre', '1648');

DECLARE @d VARCHAR(15), @n VARCHAR(100), @a VARCHAR(100), @t VARCHAR(20), @e VARCHAR(100), @f DATE, @s VARCHAR(15), @c VARCHAR(100), @h VARCHAR(10), @l VARCHAR(100), @cp VARCHAR(10);
DECLARE cur CURSOR LOCAL FAST_FORWARD FOR SELECT dni, nombre, apellido, tel, email, nac, sexo, calle, altura, loc, cp FROM @pacientes;
OPEN cur;
FETCH NEXT FROM cur INTO @d, @n, @a, @t, @e, @f, @s, @c, @h, @l, @cp;
WHILE @@FETCH_STATUS = 0
BEGIN
    IF NOT EXISTS (SELECT 1 FROM PERSONA WHERE dni = @d)
    BEGIN
        INSERT INTO PERSONA (dni, nombre, apellido, telefono, email) VALUES (@d, @n, @a, @t, @e);
        SET @p = SCOPE_IDENTITY();
        INSERT INTO PACIENTE (id_paciente, fecha_nacimiento, sexo, calle, altura, localidad, codigo_postal, provincia)
        VALUES (@p, @f, @s, @c, @h, @l, @cp, 'Buenos Aires');
    END
    FETCH NEXT FROM cur INTO @d, @n, @a, @t, @e, @f, @s, @c, @h, @l, @cp;
END
CLOSE cur;
DEALLOCATE cur;

-- ---------------------------------------------------------------------
-- Más profesionales: Odontología y Traumatología (así hay las 6 especialidades)
-- ---------------------------------------------------------------------
DECLARE @odon INT = (SELECT id_especialidad FROM ESPECIALIDAD WHERE codigo = 'ODON');
DECLARE @trau INT = (SELECT id_especialidad FROM ESPECIALIDAD WHERE codigo = 'TRAU');

IF NOT EXISTS (SELECT 1 FROM PERSONA WHERE dni = '29887412')
BEGIN
    INSERT INTO PERSONA (dni, nombre, apellido, telefono) VALUES ('29887412', 'Pablo', 'Medina', '');
    SET @p = SCOPE_IDENTITY();
    INSERT INTO MEDICO (id_medico, matricula, id_especialidad) VALUES (@p, 'MP 12045', @odon);
    INSERT INTO MEDICO_ESPECIALIDAD (id_medico, id_especialidad) VALUES (@p, @odon);
END
IF NOT EXISTS (SELECT 1 FROM PERSONA WHERE dni = '31225540')
BEGIN
    INSERT INTO PERSONA (dni, nombre, apellido, telefono) VALUES ('31225540', 'Carolina', 'Vega', '');
    SET @p = SCOPE_IDENTITY();
    INSERT INTO MEDICO (id_medico, matricula, id_especialidad) VALUES (@p, 'MP 12990', @trau);
    INSERT INTO MEDICO_ESPECIALIDAD (id_medico, id_especialidad) VALUES (@p, @trau);
END

-- ---------------------------------------------------------------------
-- Agendas de ejemplo (tipo Mensual, 90 días desde hoy) y sus turnos "Disponible"
-- dias: 0 = domingo, 1 = lunes, ... 6 = sábado. cupos = pacientes por franja.
-- Un mismo profesional nunca tiene dos agendas en el mismo día y horario.
-- ---------------------------------------------------------------------
DECLARE @hoy DATE = CAST(dbo.Ahora() AS DATE);
DECLARE @ahora DATETIME = dbo.Ahora();
DECLARE @hasta DATE = DATEADD(DAY, 90, @hoy);

DECLARE @ag TABLE (dni VARCHAR(15), centro VARCHAR(20), esp VARCHAR(20), dias VARCHAR(20), hi VARCHAR(5), hf VARCHAR(5), dur INT, cupos INT);
INSERT INTO @ag VALUES
 -- Laura Gómez (Clínica médica)
 ('28114520', 'DTOR', 'CLIN', '1,3,5', '08:00', '12:00', 20, 1),
 ('28114520', 'BENA', 'CLIN', '2,4',   '14:00', '18:00', 20, 1),
 -- Marta Salas (Clínica médica y Cardiología)
 ('30221987', 'ETAL', 'CLIN', '1,3',   '09:00', '13:00', 30, 1),
 ('30221987', 'BENA', 'CARD', '5',     '09:00', '13:00', 30, 1),
 -- Julia Rivas (Cardiología)
 ('27665012', 'DTOR', 'CARD', '2,4',   '08:00', '12:00', 30, 1),
 ('27665012', 'ETAL', 'CARD', '5',     '14:00', '17:00', 30, 1),
 -- Sofía Benítez (Pediatría, 2 pacientes por franja)
 ('33450871', 'DTOR', 'PEDI', '1,2,3,4,5', '09:00', '13:00', 20, 2),
 ('33450871', 'ETAL', 'PEDI', '2,4',   '14:00', '18:00', 20, 2),
 ('33450871', 'BENA', 'PEDI', '1,3',   '14:00', '18:00', 20, 2),
 -- Elena Domínguez (Ginecología)
 ('26771903', 'BENA', 'GINE', '1,3,5', '08:00', '12:00', 30, 1),
 ('26771903', 'ETAL', 'GINE', '2,4',   '08:00', '12:00', 30, 1),
 -- Pablo Medina (Odontología)
 ('29887412', 'DTOR', 'ODON', '2,4',   '09:00', '13:00', 30, 1),
 ('29887412', 'ETAL', 'ODON', '1,3',   '09:00', '13:00', 30, 1),
 -- Carolina Vega (Traumatología)
 ('31225540', 'BENA', 'TRAU', '2,4',   '09:00', '13:00', 30, 1),
 ('31225540', 'DTOR', 'TRAU', '5',     '14:00', '18:00', 30, 1);

DECLARE @ag_dni VARCHAR(15), @ag_cen VARCHAR(20), @ag_esp VARCHAR(20), @ag_dias VARCHAR(20), @ag_hi VARCHAR(5), @ag_hf VARCHAR(5), @ag_dur INT, @ag_cup INT;
DECLARE @id_med INT, @id_cen INT, @id_esp INT, @id_agenda INT;
DECLARE cur2 CURSOR LOCAL FAST_FORWARD FOR SELECT dni, centro, esp, dias, hi, hf, dur, cupos FROM @ag;
OPEN cur2;
FETCH NEXT FROM cur2 INTO @ag_dni, @ag_cen, @ag_esp, @ag_dias, @ag_hi, @ag_hf, @ag_dur, @ag_cup;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @id_med = (SELECT id_persona FROM PERSONA WHERE dni = @ag_dni);
    SET @id_cen = (SELECT id_centro FROM CENTRO_SALUD WHERE codigo = @ag_cen);
    SET @id_esp = (SELECT id_especialidad FROM ESPECIALIDAD WHERE codigo = @ag_esp);

    -- Solo si ese profesional no tiene ya una agenda vigente en ese centro y especialidad
    IF @id_med IS NOT NULL AND @id_cen IS NOT NULL AND @id_esp IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM AGENDA WHERE id_medico = @id_med AND id_centro = @id_cen AND id_especialidad = @id_esp AND vigencia_hasta >= @hoy)
    BEGIN
        INSERT INTO AGENDA (id_medico, id_centro, id_especialidad, vigencia_desde, vigencia_hasta, duracion_minutos, pacientes_por_franja, tipo, hora_inicio, hora_fin, dias_semana)
        VALUES (@id_med, @id_cen, @id_esp, @hoy, @hasta, @ag_dur, @ag_cup, 'Mensual', @ag_hi, @ag_hf, @ag_dias);
        SET @id_agenda = SCOPE_IDENTITY();

        -- Un turno Disponible por cada cupo de cada franja futura de los días elegidos
        ;WITH dias AS (
            SELECT @hoy AS d
            UNION ALL
            SELECT DATEADD(DAY, 1, d) FROM dias WHERE d < @hasta
        ),
        franjas AS (
            SELECT 0 AS i
            UNION ALL
            SELECT i + 1 FROM franjas WHERE i < 60
        )
        INSERT INTO TURNO (id_agenda, fecha_hora, estado)
        SELECT @id_agenda,
               DATEADD(MINUTE, DATEDIFF(MINUTE, 0, CAST(@ag_hi AS TIME)) + f.i * @ag_dur, CAST(d.d AS DATETIME)),
               'Disponible'
        FROM dias d
        CROSS JOIN franjas f
        JOIN (VALUES (1), (2), (3), (4), (5), (6), (7), (8), (9), (10)) c(k) ON c.k <= @ag_cup
        WHERE CHARINDEX(',' + CAST(DATEDIFF(DAY, CAST('19000107' AS DATE), d.d) % 7 AS VARCHAR(1)) + ',', ',' + @ag_dias + ',') > 0
          AND DATEDIFF(MINUTE, 0, CAST(@ag_hi AS TIME)) + (f.i + 1) * @ag_dur <= DATEDIFF(MINUTE, 0, CAST(@ag_hf AS TIME))
          AND DATEADD(MINUTE, DATEDIFF(MINUTE, 0, CAST(@ag_hi AS TIME)) + f.i * @ag_dur, CAST(d.d AS DATETIME)) > @ahora
        OPTION (MAXRECURSION 200);
    END

    FETCH NEXT FROM cur2 INTO @ag_dni, @ag_cen, @ag_esp, @ag_dias, @ag_hi, @ag_hf, @ag_dur, @ag_cup;
END
CLOSE cur2;
DEALLOCATE cur2;

-- Resumen: cuántos turnos libres quedaron por centro y especialidad
SELECT c.nombre AS centro, e.descripcion AS especialidad, COUNT(*) AS turnos_disponibles
FROM TURNO t
JOIN AGENDA a ON a.id_agenda = t.id_agenda
JOIN CENTRO_SALUD c ON c.id_centro = a.id_centro
JOIN ESPECIALIDAD e ON e.id_especialidad = a.id_especialidad
WHERE t.estado = 'Disponible' AND t.fecha_hora > dbo.Ahora()
GROUP BY c.nombre, e.descripcion
ORDER BY c.nombre, e.descripcion;
