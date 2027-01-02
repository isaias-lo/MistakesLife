using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Life;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Seeds;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Puente entre una partida y cualquier pantalla (Unity, pruebas).
    /// La pantalla pide una <see cref="LifeSnapshot"/> para dibujar y llama a los comandos
    /// (avanzar, elegir, seguir con un hijo). Toda la lógica queda en el núcleo.
    /// Los textos salen de las tablas de idioma (claves ui.*), nunca del código.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>
        /// Al avanzar, el tiempo corre hasta que pasa algo, pero nunca más de un año
        /// seguido, para que el jugador vea pasar su vida (cada cumpleaños, cada cambio en la casa).
        /// Para ir más lento está <see cref="AdvanceWeek"/>.
        /// </summary>
        public const int MaxYearsPerStep = 1;

        /// <summary>Claves de texto que usa la pantalla; deben existir en el idioma base.</summary>
        public static readonly IReadOnlyList<string> TextKeys = new[]
        {
            "ui.edad.semanas", "ui.edad.un_ano", "ui.edad.anos", "ui.fecha.hoy", "ui.fecha.dia", "ui.fecha.otro_ano",
            "ui.horario.titulo", "ui.horario.libre", "ui.horario.tarde", "ui.horario.noche", "ui.horario.sube", "ui.horario.baja", "ui.horario.igual", "ui.horario.nuevo", "ui.horario.nuevo_ano",
            "ui.horario.dia.0", "ui.horario.dia.1", "ui.horario.dia.2", "ui.horario.dia.3", "ui.horario.dia.4", "ui.horario.dia.5", "ui.horario.dia.6",
            "ui.momento.con", "ui.momento.madre", "ui.momento.padre", "ui.regla.siempre",
            "ui.momento.profe.f", "ui.momento.profe.m", "ui.momento.jefe.f", "ui.momento.jefe.m", "ui.curso.titulo", "ui.curso.profe_jefe",
            "ui.paes.puntajes", "ui.paes.prueba",
            "ui.jefa.vista.0", "ui.jefa.vista.1", "ui.jefa.vista.2", "ui.jefa.vista.3", "ui.jefa.vista.4", "ui.jefa.vista.5",
            "ui.tarea.estado.pendiente", "ui.tarea.estado.atrasada", "ui.tarea.estado.hecha", "ui.tarea.estado.con_ayuda", "ui.tarea.estado.mal", "ui.tarea.esta_semana",
            "ui.tarea.titulo", "ui.jefa.titulo.f", "ui.jefa.titulo.m",
            "ui.tarea.saber.puntaje", "ui.tarea.saber.todas", "ui.tarea.saber.mayoria", "ui.tarea.saber.alguna", "ui.tarea.saber.ninguna", "ui.tarea.saber.preguntas", "ui.tarea.saber.titulo",
            "ui.notas.titulo", "ui.notas.promedio", "ui.notas.sin_notas", "ui.notas.fin_ano",
            "ui.deseo.titulo", "ui.deseo.cumplido", "ui.deseo.perdido", "ui.deseo.paso",
            "ui.mes.1", "ui.mes.2", "ui.mes.3", "ui.mes.4", "ui.mes.5", "ui.mes.6", "ui.mes.7", "ui.mes.8", "ui.mes.9", "ui.mes.10", "ui.mes.11", "ui.mes.12",
            "ui.dinero", "ui.separador_miles",
            "ui.relacion.madre", "ui.relacion.padre", "ui.relacion.pareja", "ui.relacion.hija", "ui.relacion.hijo",
            "ui.boton.seguir_viviendo", "ui.boton.seguir_con", "ui.boton.nueva_vida", "ui.salud", "ui.felicidad", "ui.inteligencia",
            "ui.dinero_titulo", "ui.diario", "ui.familia", "ui.generacion", "ui.partida", "ui.legado", "ui.fin", "ui.fallecido",
            "ui.vista.casa", "ui.vista.barrio", "ui.vista.trabajo", "ui.trabajo.cargo", "ui.oficio.meta", "ui.pega.te_vas", "ui.pega.vacaciones.habiles", "ui.pega.vacaciones.corridos", "ui.pega.decides_tu", "ui.dinero.decides_tu", "ui.busqueda.una_empresa", "ui.lugar.casa", "ui.lugar.colegio", "ui.lugar.estudios", "ui.lugar.trabajo", "ui.lugar.licencia",
            "ui.boton.volver_pasado", "ui.boton.cancelar", "ui.pasado.titulo", "ui.pasado.cargas", "ui.pasado.etapa", "ui.pasado.decision", "ui.intuicion",
            "ui.gente", "ui.relacion.amistad", "ui.relacion.colega", "ui.relacion.rival", "ui.relacion.ex",
            "ui.sentir.muy_unidos", "ui.sentir.buena", "ui.sentir.tibia", "ui.sentir.distanciados", "ui.sentir.rencor",
            "ui.trabajo.empresa", "ui.trabajo.empresa_sin_nombre",
            "ui.paso.una_semana", "ui.paso.semanas", "ui.paso.un_ano", "ui.paso.anos", "ui.paso.un_ano_semanas", "ui.paso.anos_semanas",
            "ui.paso.titulo", "ui.paso.sin_cambios", "ui.momento_clave",
            "ui.nacer.nina", "ui.nacer.nino", "ui.hogar.justo", "ui.hogar.medio", "ui.hogar.acomodado",
            "ui.inicio.nombre_1", "ui.inicio.nombre_2", "ui.inicio.nacer", "ui.inicio.nacer_de_nuevo", "ui.inicio.seguir", "ui.portada.decide", "ui.portada.mes", "ui.primera.tocar", "ui.inicio.lema", "ui.inicio.como_jugar",
            "ui.inicio.continuar_detalle", 
            "ui.inicio.tienda", "ui.inicio.configuracion", 
            "ui.inicio.reemplazar", "ui.inicio.reemplazar_si", "ui.nacer.titulo", "ui.nacer.ayuda", "ui.nacer.elegir", "ui.nacer.otras",
            "ui.nacer.registro", "ui.nacer.registro.pais.chile", "ui.nacer.registro.pais.argentina",
            "ui.nacer.familia.ambos", "ui.nacer.familia.solo_mama", "ui.nacer.familia.solo_papa", "ui.nacer.familia.abuela",
            "ui.nacer.familia.residencia", "ui.nacer.familia.con_abuelos", "ui.nacer.familia.un_hermano", "ui.nacer.familia.una_hermana",
            "ui.nacer.familia.hermanos",
            "ui.nacer.paso", "ui.nacer.siguiente", "ui.nacer.nacer", "ui.nacer.volver", "ui.nacer.como_naces", "ui.nacer.desde_cuando", "ui.nacer.como_vives", "ui.nacer.fila.pais", "ui.nacer.fila.pais_azar", "ui.nacer.fila.comuna", "ui.nacer.fila.comuna_azar", "ui.nacer.fila.familia", "ui.nacer.fila.familia_azar", "ui.nacer.fila.nombre", "ui.nacer.fila.empieza", "ui.nacer.fila.empieza_nacer", "ui.nacer.al_azar", "ui.nacer.al_azar_linea", "ui.nacer.crear", "ui.nacer.crear_linea", "ui.nacer.desde_nace", "ui.nacer.desde_nace_linea", "ui.nacer.desde_18", "ui.nacer.desde_18_linea", "ui.nacer.intensa", "ui.nacer.intensa_linea", "ui.nacer.agil", "ui.nacer.agil_linea", "ui.nacer.pronto", "ui.nacer.elegida",
            "ui.crear.titulo", "ui.crear.inscripcion", "ui.crear.ciudad", "ui.crear.sexo", "ui.crear.mujer", "ui.crear.hombre", "ui.crear.familia.ambos", "ui.crear.familia.solo_mama", "ui.crear.familia.solo_papa", "ui.crear.familia.familia", "ui.crear.familia.residencia", "ui.crear.clase.justo", "ui.crear.clase.medio", "ui.crear.clase.acomodado", "ui.crear.nota.hogar_uno", "ui.crear.nota.hogares", "ui.crear.nota.apellidos", "ui.crear.nota.familia", "ui.crear.dado", "ui.crear.cara", "ui.crear.cara_linea", "ui.crear.cara_lista", "ui.crear.talento", "ui.crear.talento_pronto", "ui.crear.cerrar", "ui.costumbre.como_la_ultima_vez", "ui.costumbre.por_como_eres", "ui.costumbre.titulo", "ui.costumbre.mas", "ui.costumbre.nota", "ui.costumbre.recorte", "ui.boton.una_semana", "ui.boton.mes_corto", "ui.costumbre.ano.kicker", "ui.costumbre.ano.total", "ui.costumbre.ano.total.uno", "ui.costumbre.ano.con", "ui.costumbre.ano.solo", "ui.costumbre.ano.gente", "ui.costumbre.ano.repetiste", "ui.costumbre.ano.por_que", "ui.costumbre.vez", "ui.costumbre.veces", "ui.costumbre.racha.veces", "ui.costumbre.racha.anos", "ui.costumbre.racha.titulo", "ui.costumbre.racha.nota", "ui.costumbre.aviso.app", "ui.costumbre.aviso.tu", "ui.costumbre.aviso.cuenta", "ui.costumbre.lista.veces", "ui.costumbre.lista.ultima", "ui.costumbre.lista.titulo", "ui.costumbre.lista.nota", "ui.costumbre.lista.decido_yo", "ui.costumbre.lista.vuelve", "ui.costumbre.lista.timbre_yo", "ui.costumbre.lista.vacia", "ui.costumbre.estrella.poner", "ui.costumbre.estrella.quitar", "ui.costumbre.estrella.nota", "ui.costumbre.estrella.timbre", "ui.costumbre.ano.rasgo", "ui.costumbre.foto", "ui.costumbre.rasgo.apertura.alto", "ui.costumbre.rasgo.apertura.bajo", "ui.costumbre.rasgo.responsabilidad.alto", "ui.costumbre.rasgo.responsabilidad.bajo", "ui.costumbre.rasgo.extraversion.alto", "ui.costumbre.rasgo.extraversion.bajo", "ui.costumbre.rasgo.amabilidad.alto", "ui.costumbre.rasgo.amabilidad.bajo", "ui.costumbre.rasgo.neuroticismo.alto", "ui.costumbre.rasgo.neuroticismo.bajo",
            "ui.boton.menu", "ui.boton.una_semana", "ui.boton.siguiente", "ui.boton.entendido",
            "ui.tutorial.1", "ui.tutorial.2", "ui.tutorial.3", "ui.tutorial.4", "ui.tutorial.5",
            "ui.dinero.titulo", "ui.dinero.tienes", "ui.dinero.movimientos", "ui.dinero.sin_movimientos", "ui.dinero.sueldo", "ui.dinero.cuotas",
            "ui.dinero.salio", "ui.dinero.mes_en_sueldo", "ui.dinero.porcentaje", "ui.dinero.porcentaje.poco", "ui.dinero.debes", "ui.dinero.atrasada",
            "ui.cosas.tu_gente", "ui.cosas.volver", "ui.vista.girar",
            "ui.boton.vivir_mes", "ui.principal.quien", "ui.noticia.leer", "ui.noticia.ver", "ui.salud.cuidarte", "ui.enfermo.mes", "ui.enfermo.meses", "ui.enfermo.grave", "ui.enfermo.ir", "ui.enfermo.titulo", "ui.enfermo.donde", "ui.lugar.cama", "ui.consulta.etiqueta", "ui.consulta.segun", "ui.consulta.tratar", "ui.consulta.entendido", "ui.ajustes.titulo", "ui.ajustes.salir", "ui.ajustes.salir_linea", "ui.ajustes.mas",
            "ui.ajustes.mas_linea", "ui.ajustes.si", "ui.ajustes.no", "ui.ajustes.terminar_linea", "ui.porque.plata.abrir", "ui.guia.gasto", "ui.guia.gasto.linea", "ui.guia.cerrar", "ui.guia.entendido",
            "ui.barra.corta.felicidad", "ui.barra.corta.salud", "ui.barra.corta.inteligencia", "ui.barra.corta.apariencia", "ui.barra.corta.energia",
            "ui.origen.titulo", "ui.origen.elegiste",
            "ui.pasado.confirmar", "ui.pasado.confirmar_ultima", "ui.pasado.confirmar_si", "ui.pasado.confirmar_no",
            "ui.capitulo.nacer", "ui.capitulo.cumpli", "ui.capitulo.titulo", "ui.capitulo.abierto",
        };

        /// <summary>
        /// Cuánto tiene que cambiar el dinero (en pesos del juego) en un paso para mostrarlo
        /// en el resumen: los cambios de centavos no se cuentan.
        /// </summary>
        public const decimal MinVisibleMoneyChange = 1m;

        /// <summary>Desde qué nivel del hogar (0 a 100) se considera de clase media, y desde cuál acomodado.</summary>
        public const int MiddleHomeLevel = 35;

        public const int WealthyHomeLevel = 70;

        /// <summary>Cuántas personas fuera de la familia se muestran como máximo, para que la lista se pueda leer.</summary>
        public const int MaxPeople = 8;

        public LifePresenter(LifeSession session, string language = ContentDatabase.BaseLanguage)
        {
            Session = session ?? throw new ArgumentNullException(nameof(session));
            Language = language;
        }

        public LifeSession Session { get; }

        /// <summary>Idioma de los textos (por ejemplo "es").</summary>
        public string Language { get; set; }

        /// <summary>En qué momento está la partida.</summary>
        public LifePhase Phase
        {
            get
            {
                if (!Session.World.Player.IsAlive)
                {
                    return Session.IsOver ? LifePhase.Over : LifePhase.ChoosingHeir;
                }

                return Session.Pending != null ? LifePhase.Choosing : LifePhase.Living;
            }
        }

        /// <summary>Foto actual de la partida, lista para dibujar.</summary>
        public LifeSnapshot Snapshot()
        {
            World world = Session.World;
            Character player = world.Player;
            LifePhase phase = Phase;
            return new LifeSnapshot(
                phase,
                FullName(player),
                Session.PlayerAgeInYears,
                AgeLabel(player, world.Date),
                Today(world.Date),
                Place(player),
                player.Stats.Health,
                player.Stats.Happiness,
                player.Stats.Smarts,
                player.Money,
                MoneyLabel(player.Money),
                world.Generation,
                world.Seed,
                phase == LifePhase.Choosing ? EventOf(Session.Pending!) : null,
                Family(player),
                Session.Heirs.Select(h => Person(h, ChildRelation(h))).ToList(),
                Home(player),
                PlaceOf(player, Session.World.Date),
                PlaceLabel(player),
                Workplace(player),
                People(player));
        }

        /// <summary>
        /// Adónde va el jugador en una semana normal: el trabajo manda sobre los estudios,
        /// y los estudios de una carrera sobre el colegio.
        /// </summary>
        public static DailyPlace PlaceOf(Character player)
        {
            if (player.Job != null)
            {
                return DailyPlace.Work;
            }

            if (player.Studies != null)
            {
                return DailyPlace.Studies;
            }

            return player.EducationStageId != null ? DailyPlace.School : DailyPlace.Home;
        }

        /// <summary>
        /// Adónde va el jugador esa semana: con licencia médica se queda en casa haciendo reposo
        /// (D8-2b), aunque tenga trabajo; si no, como <see cref="PlaceOf(Character)"/>.
        /// </summary>
        public static DailyPlace PlaceOf(Character player, GameDate date) =>
            Health.SickLeaveRules.OnLeave(player, date) ? DailyPlace.Home : PlaceOf(player);

        /// <summary>
        /// La frase de adónde va esta semana. En el colegio usa el nombre de la etapa del
        /// país ("Sala cuna", "Educación básica"), así una guagua no "va al colegio".
        /// </summary>
        private string PlaceLabel(Character player)
        {
            if (Health.SickLeaveRules.OnLeave(player, Session.World.Date))
            {
                return T("ui.lugar.licencia");
            }

            if (InBed())
            {
                return T("ui.lugar.cama");
            }

            switch (PlaceOf(player))
            {
                case DailyPlace.Work:
                    return T("ui.lugar.trabajo");
                case DailyPlace.Studies:
                    return T("ui.lugar.estudios");
                case DailyPlace.School:
                    return Text("ui.lugar.colegio", T(player.EducationStageId!));
                default:
                    return T("ui.lugar.casa");
            }
        }

        /// <summary>Etapa de la vida para una edad en años.</summary>
        public static LifeStage StageOf(int ageInYears)
        {
            if (ageInYears < 2)
            {
                return LifeStage.Baby;
            }

            if (ageInYears < 12)
            {
                return LifeStage.Child;
            }

            if (ageInYears < 18)
            {
                return LifeStage.Teen;
            }

            return ageInYears < 65 ? LifeStage.Adult : LifeStage.Elder;
        }

        /// <summary>
        /// Vive <see cref="MaxYearsPerStep"/> año completo: los momentos que pasen se juntan y salen
        /// seguidos al final (solo la muerte lo corta antes). Devuelve las semanas que pasaron.
        /// </summary>
        public int AdvanceUntilSomething() => Advance(MaxYearsPerStep * GameDate.WeeksPerYear);

        /// <summary>
        /// Responde el evento pendiente y deja una regla propia ("hacer esto siempre"): si
        /// vuelve a pasar, se elige lo mismo sin detener el tiempo. Solo si <see cref="EventView.AllowsRule"/>.
        /// </summary>
        public void ChooseAlways(int optionPosition)
        {
            PendingEvent pending = Session.Pending ?? throw new InvalidOperationException("No hay un evento pendiente.");
            if (optionPosition < 0 || optionPosition >= pending.AvailableOptions.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(optionPosition), $"El evento tiene {pending.AvailableOptions.Count} opciones.");
            }

            Session.ChooseAlways(pending.AvailableOptions[optionPosition]);
        }

        /// <summary>Las reglas propias del jugador, en el orden en que las hizo.</summary>
        public IReadOnlyList<RuleView> Rules()
        {
            var views = new List<RuleView>();
            foreach (OwnRule rule in Session.World.Player.OwnRules)
            {
                EventDefinition? sample = Session.Content.Events.FirstOrDefault(e => e.RuleKey == rule.Key);
                EventOptionDefinition? option = sample == null ? null : Session.Content.Events
                    .Where(e => e.RuleKey == rule.Key)
                    .SelectMany(e => e.Options)
                    .FirstOrDefault(o => o.RuleKey == rule.Choice);
                if (sample == null || option == null)
                {
                    continue;
                }

                string situation = sample.RuleGroup != null ? T(sample.RuleGroup) : T(sample.ResolvedTextKey);
                views.Add(new RuleView(rule.Key, situation, T(option.TextKey), rule.TimesUsed));
            }

            return views;
        }

        /// <summary>Borra una regla propia: la próxima vez se vuelve a preguntar.</summary>
        public void RemoveRule(string key) => Session.RemoveRule(key);

        /// <summary>
        /// Lo que quiere en esta etapa (la nota "lo que quiero"): lo abierto y lo que ya se
        /// cumplió o se perdió en la misma etapa, en orden.
        /// </summary>
        public IReadOnlyList<WishView> Wishes()
        {
            Character player = Session.World.Player;
            string? stage = player.Routine?.StageKey;
            var views = new List<WishView>();
            for (int i = 0; i < player.Wishes.Count; i++)
            {
                Wish wish = player.Wishes[i];
                WishDefinition? definition = Session.Content.Wish(wish.WishId);
                if (definition == null || wish.StageKey != stage)
                {
                    continue;
                }

                string? state = wish.State switch
                {
                    WishState.Done => T("ui.deseo.cumplido"),
                    WishState.Lost => T("ui.deseo.perdido"),
                    WishState.Faded => T("ui.deseo.paso"),
                    _ => null,
                };
                views.Add(new WishView(i, WithPerson(T(definition.Id), WishSystem.PersonOf(Session.World, wish)), wish.Highlighted, wish.State == WishState.Open, state));
            }

            return views;
        }

        /// <summary>Tu libreta de notas; null si nunca has tenido notas.</summary>
        public ReportCardView? ReportCard()
        {
            Character player = Session.World.Player;
            Education.SchoolRecord? record = player.SchoolRecord;
            GradeScaleDefinition? scale = player.Residence == null ? null : Session.Content.GetCountry(player.Residence.CountryId).GradeScale;
            if (player.Studies != null && scale != null)
            {
                return SemesterReportCard(player.Studies, scale);
            }

            if (record == null || scale == null)
            {
                return null;
            }

            bool finals = record.Marks.Count == 0;
            SortedDictionary<string, double> averages = finals ? record.LastFinals : Education.GradeRules.Finals(record, scale);
            var order = Session.Content.GetCountry(player.Residence!.CountryId).EducationStages
                .SelectMany(st => st.Subjects).Select(sub => sub.Id).Distinct().ToList();
            var subjects = averages
                .OrderBy(a => order.IndexOf(a.Key))
                .Select(a => new SubjectGradesView(
                    T(a.Key),
                    finals || !record.Marks.TryGetValue(a.Key, out List<double>? marks) ? new List<string>() : marks.Select(MarkText).ToList(),
                    MarkText(a.Value),
                    a.Value < scale.Pass) { SubjectId = a.Key })
                .ToList();
            double? general = Education.GradeRules.General(averages, scale);
            var card = new ReportCardView(subjects, general.HasValue ? MarkText(general.Value) : null, finals, record.RepeatedYears);
            if (!finals)
            {
                YearInCourse(card, player, record, averages, scale);
            }

            if (finals && YearClosing(player) is string closing)
            {
                bool passed = closing == "diario.notas.paso" || closing == "diario.notas.excelente";
                Stamp(card, passed, passed ? "ui.notas.timbre.aprobado" : "ui.notas.timbre.repitio", passed ? "ui.notas.paso_de_curso" : "ui.notas.repite_curso");
            }

            return card;
        }

        /// <summary>
        /// Cómo cerró su último año de colegio, según lo que quedó escrito en su diario ese día
        /// (pasó, pasó con excelencia, repitió por notas o por inasistencia); null si nunca cerró uno.
        /// </summary>
        private string? YearClosing(Character player)
        {
            IReadOnlyList<JournalEntry> journal = Session.World.Journal;
            for (int i = journal.Count - 1; i >= 0; i--)
            {
                JournalEntry entry = journal[i];
                if (entry.CharacterId == player.Id
                    && (entry.TextKey == "diario.notas.paso" || entry.TextKey == "diario.notas.excelente"
                        || entry.TextKey == "diario.notas.repitio" || entry.TextKey == "diario.notas.repitio_asistencia"))
                {
                    return entry.TextKey;
                }
            }

            return null;
        }

        private void Stamp(ReportCardView card, bool good, string verdictKey, string noteKey)
        {
            card.Verdict = T(verdictKey);
            card.VerdictGood = good;
            card.VerdictNote = T(noteKey);
        }

        /// <summary>
        /// La libreta de la universidad, el CFT o el instituto: las notas finales del último
        /// semestre cerrado o, si todavía no cierra ninguno, los ramos del semestre que cursa.
        /// </summary>
        private ReportCardView SemesterReportCard(CareerStudies studies, GradeScaleDefinition scale)
        {
            if (studies.LastMarks.Count > 0)
            {
                CareerDefinition career = Session.Content.GetCareer(studies.CareerId);
                var order = career.Courses.Select(c => c.Id).ToList();
                var finals = studies.LastMarks
                    .OrderBy(m => order.IndexOf(m.Key))
                    .Select(m => new SubjectGradesView(CourseName(studies, m.Key, studies.LastMarksSemester), new List<string>(), MarkText(m.Value), m.Value < scale.Pass))
                    .ToList();
                string? last = studies.SemesterAverages.Count == 0 ? null : MarkText(studies.SemesterAverages[studies.SemesterAverages.Count - 1]);
                var closed = new ReportCardView(finals, last, true, 0, semester: true);
                bool passed = !finals.Any(f => f.Failing);
                Stamp(closed, passed, passed ? "ui.notas.timbre.aprobado" : "ui.notas.timbre.reprobado", passed ? "ui.notas.semestre_aprobado" : "ui.notas.semestre_repite");
                return closed;
            }

            int semester = studies.CompletedSemesters + 1;
            var courses = Education.UniversityRules.Courses(Session.Content, studies, semester)
                .Select(c => new SubjectGradesView(CourseName(studies, c.Id, semester), new List<string>(), string.Empty, false))
                .ToList();
            return new ReportCardView(courses, null, false, 0, semester: true);
        }

        /// <summary>El nombre del ramo que se estudia: "Matemática" en el colegio, "Cálculo II" en la carrera.</summary>
        private string StudySubjectName(QuestionSetDefinition set) =>
            Session.World.Player.Studies is CareerStudies studies && studies.CareerId == set.StageId
                ? CourseName(studies, set.SubjectId, set.Level)
                : T(set.SubjectId);

        /// <summary>El nombre de un ramo con su número, como en la malla: "Cálculo II".</summary>
        private string CourseName(CareerStudies studies, string courseId, int semester)
        {
            CourseDefinition? course = Session.Content.GetCareer(studies.CareerId).Courses.FirstOrDefault(c => c.Id == courseId);
            int number = course?.Number(semester) ?? 0;
            return number > 0 ? T(courseId) + " " + Education.UniversityRules.Roman(number) : T(courseId);
        }

        /// <summary>El último momento que el jugador vivió con cada persona (por id).</summary>
        private static IReadOnlyDictionary<int, Events.EventRecord> LastMomentWith(World world, Character player)
        {
            var last = new Dictionary<int, Events.EventRecord>();
            foreach (Events.EventRecord record in world.EventHistory)
            {
                if (record.CharacterId == player.Id && record.PersonId.HasValue && record.ChosenOption.HasValue)
                {
                    last[record.PersonId.Value] = record;
                }
            }

            return last;
        }

        /// <summary>
        /// Un momento vivido con alguien, en una línea: la línea del diario que dejó lo que elegiste
        /// o, si no dejó ninguna, "Elegiste: «...»". Nada inventado: sale de lo que pasó.
        /// </summary>
        private string? Memory(Events.EventRecord record, Character person)
        {
            if (!Session.Content.TryGetEvent(record.EventId, out EventDefinition? definition) || record.ChosenOption!.Value >= definition!.Options.Count)
            {
                return null;
            }

            EventOptionDefinition option = definition.Options[record.ChosenOption.Value];
            foreach (string effect in option.Effects)
            {
                System.Text.RegularExpressions.Match journal = System.Text.RegularExpressions.Regex.Match(effect, @"^\s*diario\(\s*'([^']+)'\s*\)\s*$");
                if (journal.Success)
                {
                    return WithPerson(T(journal.Groups[1].Value), person);
                }
            }

            return Text("ui.origen.elegiste", WithPerson(T(option.TextKey), person));
        }

        /// <summary>
        /// Tu malla: todos los semestres del plan que estudias, con los aprobados, el que cursas
        /// (o repites, con los ramos que quedaron rojos) y los que faltan. Null si no estudias una carrera.
        /// </summary>
        public StudyPlanView? StudyPlan()
        {
            Character player = Session.World.Player;
            CareerStudies? studies = player.Studies;
            if (studies == null)
            {
                return null;
            }

            GradeScaleDefinition? scale = player.Residence == null ? null : Session.Content.GetCountry(player.Residence.CountryId).GradeScale;
            int current = studies.CompletedSemesters + 1;
            bool retaking = studies.LastMarksSemester == current && scale != null && studies.LastMarks.Values.Any(m => m < scale.Pass);
            var semesters = new List<PlanSemesterView>();
            for (int semester = 1; semester <= studies.RequiredSemesters; semester++)
            {
                int number = semester;
                var courses = Education.UniversityRules.Courses(Session.Content, studies, number)
                    .Select(c => CourseName(studies, c.Id, number))
                    .ToList();
                PlanSemesterState state = semester < current ? PlanSemesterState.Approved
                    : semester > current ? PlanSemesterState.Future
                    : retaking ? PlanSemesterState.Retaking
                    : PlanSemesterState.Current;
                var failed = state == PlanSemesterState.Retaking
                    ? studies.LastMarks.Where(m => m.Value < scale!.Pass).Select(m => CourseName(studies, m.Key, number) + " · " + MarkText(m.Value)).ToList()
                    : new List<string>();
                semesters.Add(new PlanSemesterView(semester, Text("ui.malla.semestre", Education.UniversityRules.Roman(semester)), state, courses, failed));
            }

            string progress = Text("ui.malla.progreso", Math.Min(current, studies.RequiredSemesters), studies.RequiredSemesters, studies.SemestersTaken);
            return new StudyPlanView(T(studies.CareerId), progress, semesters);
        }

        /// <summary>Tu equipo del trabajo; null si no trabajas con equipo.</summary>
        public TeamView? Team()
        {
            World world = Session.World;
            Character player = world.Player;
            if (!Work.WorkRules.InTeam(player))
            {
                return null;
            }

            IReadOnlyDictionary<int, Events.EventRecord> lastMoments = LastMomentWith(world, player);
            ClassmateView Person(Character c, string? bond) => new ClassmateView(
                c.Id,
                c.FirstName + " " + c.LastName.Split(' ')[0],
                bond,
                RelationshipRules.Feelings(world, player, c).Affection,
                lastMoments.TryGetValue(c.Id, out Events.EventRecord? moment) ? Memory(moment, c) : null);
            string? BondWord(Character c) =>
                RelationshipRules.Feelings(world, player, c).Bond is RelationshipBond b && b != RelationshipBond.Colleague && RelationshipRules.BondKey(b) is string key
                    ? T("ui.relacion." + key)
                    : null;

            Character? boss = Work.WorkRules.Boss(world, player);
            var colleagues = Work.WorkRules.Colleagues(world, player)
                .OrderByDescending(c => RelationshipRules.Feelings(world, player, c).Affection)
                .ThenBy(c => c.Id)
                .Select(c => WithFeeling(Person(c, BondWord(c)), c))
                .ToList();
            var left = player.Team!.LeftIds
                .Where(id => world.TryGetCharacter(id, out Character? _))
                .Select(id => Person(world.GetCharacter(id), T("ui.relacion.se_fue")))
                .ToList();
            string? bossKey = Work.OccupationRules.CareerOf(Session.Content, player.Job)?.Occupation!.BossKey;
            string bossTag = bossKey != null
                ? T(bossKey + (boss?.Gender == Gender.Female ? ".f" : ".m"))
                : T(boss?.Gender == Gender.Female ? "ui.pega.jefa" : "ui.pega.jefe_m");
            var actions = Session.Requestable()
                .Where(e => e.Place == WorkplacePlace)
                .Select(WorkDecision)
                .ToList();
            int? bossView = player.Job?.Position == null ? (int?)null : player.Job.Performance;
            string? bossPhrase = bossView == null ? null : T(Work.WorkTaskRules.PhraseKey(bossView.Value));
            string? bossTitle = bossView == null ? null : T(boss?.Gender == Gender.Male ? "ui.jefa.titulo.m" : "ui.jefa.titulo.f");
            var tasks = (player.Job?.Tasks ?? new List<Work.WorkTask>()).Select(TaskRow).ToList();
            return new TeamView(boss == null ? null : Person(boss, bossTag), colleagues, left, actions, ContractStatus(player), bossView, bossTitle, bossPhrase, tasks) { NextStep = NextStep(player) };
        }

        /// <summary>Cuánta gente cabe en tu sala o tu aula además de ti (los puestos que se dibujan).</summary>
        public const int MaxPlacePeople = 11;

        /// <summary>
        /// El lugar de una sección (D5c, "cada sección es un lugar que se toca"): para
        /// "estudios", tu sala del colegio o tu aula de la u con tu curso y tu profe; para
        /// "trabajo", tu pega con tu equipo y tu jefa. Trae solo gente real y solo las cosas que
        /// tienen algo que ver (tu libreta si hay notas, la pizarra si viene una prueba, tu agenda
        /// si tu pega trae tareas). Null si no tienes ese lugar.
        /// </summary>
        public PlaceView? Place(string group)
        {
            World world = Session.World;
            Character player = world.Player;
            HomeMemberView me = Member(player, string.Empty, isPlayer: true);
            if (group == "estudios")
            {
                SchoolClassView? cls = SchoolClass();
                if (cls == null)
                {
                    return null;
                }

                Character? teacher = Education.SchoolRules.Teacher(world, player);
                PlacePersonView? lead = teacher == null ? null : new PlacePersonView(
                    Member(teacher, string.Empty, isPlayer: false),
                    Text(teacher.Gender == Gender.Female ? "ui.lugar.profe.f" : "ui.lugar.profe.m", teacher.FirstName),
                    T(cls.Section ? (teacher.Gender == Gender.Female ? "ui.lugar.rol.profesora" : "ui.lugar.rol.profesor") : (teacher.Gender == Gender.Female ? "ui.lugar.rol.profe_jefe.f" : "ui.lugar.rol.profe_jefe.m")),
                    true);
                string mateRole = cls.Section ? "ui.lugar.rol.seccion" : "ui.lugar.rol.curso";
                var people = cls.Classmates
                    .Take(MaxPlacePeople)
                    .Select(c => world.GetCharacter(c.Id))
                    .Select(c => new PlacePersonView(Member(c, string.Empty, isPlayer: false), c.FirstName, PlaceRole(c, mateRole), false))
                    .ToList();
                var things = new List<PlaceThingView>();
                if (ReportCard() != null)
                {
                    things.Add(new PlaceThingView(PlaceView.Notebook, T("ui.lugar.libreta")));
                }

                StudySubjectView? test = StudySubjects().FirstOrDefault(s => s.Upcoming != null);
                if (test != null)
                {
                    things.Add(new PlaceThingView(PlaceView.Board, Text("ui.lugar.pizarra", test.Name, test.Upcoming!)));
                }

                // Lo que hace cada uno (D16b): quien hace la clase, explica; el curso, según cómo es cada persona.
                (PlaceActivity own, IReadOnlyList<PlaceActivity> doing) = ClassActivityRules.For(world, people.Select(p => world.GetCharacter(p.Id)).ToList(), test != null);
                for (int i = 0; i < people.Count; i++)
                {
                    people[i].Activity = doing[i];
                }

                if (lead != null)
                {
                    lead.Activity = PlaceActivity.Teach;
                }

                string id = cls.Section ? "lugar.sala_u" : "lugar.sala";
                string title = Text(cls.Section ? "ui.lugar.titulo.aula" : "ui.lugar.titulo.sala", cls.Name);
                var place = new PlaceView(id, title, T(cls.Section ? "ui.lugar.toca.aula" : "ui.lugar.toca.sala"), me, lead, people, things, new List<ActionView>(), null) { PlayerActivity = own };
                if (cls.Section && player.Studies != null && Session.Content.TryGetCareer(player.Studies.CareerId, out CareerDefinition? career) && career!.Icon != null)
                {
                    place.Icon = career.Icon;
                    place.IconLabel = T(career.Id);
                }

                return place;
            }

            if (group == "trabajo")
            {
                TeamView? team = Team();
                WorkplaceView? workplace = Workplace(player);
                if (team == null || workplace == null)
                {
                    return null;
                }

                Character? boss = Work.WorkRules.Boss(world, player);
                PlacePersonView? lead = boss == null || team.Boss == null ? null : new PlacePersonView(
                    Member(boss, string.Empty, isPlayer: false),
                    Text("ui.lugar.jefe", boss.FirstName, (team.Boss.Bond ?? string.Empty).ToLowerInvariant()),
                    team.Boss.Bond ?? string.Empty,
                    true);
                const string mateRole = "ui.lugar.rol.colega";
                var people = team.Colleagues
                    .Select(c => world.GetCharacter(c.Id))
                    .Select(c => new PlacePersonView(Member(c, string.Empty, isPlayer: false), c.FirstName, PlaceRole(c, mateRole), false))
                    .ToList();
                var things = new List<PlaceThingView>();
                if (team.Tasks.Count > 0)
                {
                    int pending = team.Tasks.Count(t => !t.Done);
                    things.Add(new PlaceThingView(PlaceView.Agenda, pending == 0 ? T("ui.lugar.agenda.al_dia")
                        : pending == 1 ? T("ui.lugar.agenda.una") : Text("ui.lugar.agenda.varias", pending)));
                }

                var place = new PlaceView(WorkplacePlace, T("ui.lugar.titulo.pega"), T("ui.lugar.toca.pega"), me, lead, people, things, team.Actions, workplace);
                (string? icon, string? _) = JobSeal(player);
                Company? company = world.CompanyById(player.Job?.CompanyId);
                if (icon != null && player.Job?.Position != null)
                {
                    place.Icon = icon;
                    string position = T(player.Job.Position.PositionId);
                    place.IconLabel = company?.NameId == null ? position : position + " · " + T(company.NameId);
                }

                return place;
            }

            return null;
        }

        /// <summary>Qué es tuyo alguien de tu sala o tu pega: el lazo si lo hay ("Amistad", "Rival"); si no, compañera o compañero, o colega.</summary>
        private string PlaceRole(Character person, string otherwiseKey) =>
            RelationshipRules.Feelings(Session.World, Session.World.Player, person).Bond is RelationshipBond bond
                && bond != RelationshipBond.Colleague
                && RelationshipRules.BondKey(bond) is string key
                ? T("ui.relacion." + key)
                : T(otherwiseKey + (person.Gender == Gender.Female ? ".f" : ".m"));

        /// <summary>Cuántas personas cercanas salen abajo del mapa de tu barrio.</summary>
        public const int MaxClosest = 4;

        /// <summary>Cuántos sugeridos salen al elegir con quién ir (boceto BLugar).</summary>
        public const int MaxSuggested = 3;

        /// <summary>"Hace 5 meses que no salen"; desde un año, en años.</summary>
        private string ApartReason(int weeks)
        {
            int years = weeks / GameDate.WeeksPerYear;
            return years == 0 ? Text("ui.barrio.motivo.meses", ((weeks * 12) + (GameDate.WeeksPerYear / 2)) / GameDate.WeeksPerYear)
                : years == 1 ? T("ui.barrio.motivo.un_ano")
                : Text("ui.barrio.motivo.anos", years);
        }

        /// <summary>Desde cuántas semanas sin salir juntos es motivo para invitarlo ("Hace 2 meses que no salen").</summary>
        public const int LongTimeWeeks = 8;

        /// <summary>
        /// El mapa chico de tu barrio (D5c2, boceto BMapa): los lugares que hay ahora para ti (los de
        /// base y los del paquete de tu país, como la fonda en septiembre en Chile), tus tardes y tu
        /// gente más cercana. Null si todavía no tienes horario (antes de los 6 años) o no vives en ninguna parte.
        /// </summary>
        public NeighborhoodView? Neighborhood()
        {
            World world = Session.World;
            Character player = world.Player;
            if (player.Routine == null || player.Residence == null || !player.IsAlive)
            {
                return null;
            }

            var places = new List<MapPlaceView>();
            foreach (MapPlaceDefinition place in VisiblePlaces(player))
            {
                string name = T(place.Id);
                if (place.Open == MapPlaceDefinition.OpensStudies && player.Studies != null && Education.UniversityRules.InSection(player))
                {
                    name = T(place.Id + ".u");
                }

                string? note = place.CountryId == null ? null : Text("ui.barrio.solo_en", T(place.CountryId));
                places.Add(new MapPlaceView(place.Id, name, T(place.DescriptionKey), place.Shape, place.Open, note));
            }

            Dictionary<int, PersonRowView> rows = PeopleRows();
            var closest = rows.Values
                .Where(r => r.IsAlive)
                .OrderByDescending(r => r.Closeness)
                .ThenBy(r => r.Id)
                .Take(MaxClosest)
                .Select(r => Companion(world.GetCharacter(r.Id), r, null))
                .ToList();
            return new NeighborhoodView(Text("ui.barrio.titulo", T(player.Residence.CommuneId)), T("ui.barrio.toca"), T("ui.barrio.toca_gente"), FreeTime(), places, closest);
        }

        /// <summary>
        /// Lo que puedes hacer ahora en ese lugar del barrio (D5c2, boceto BLugar): lo que cuesta y lo
        /// que trae. Vacío si el lugar no está, si abre otra pantalla o si hay un momento esperando.
        /// </summary>
        public IReadOnlyList<PlaceActivityView> PlaceActivities(string placeId)
        {
            World world = Session.World;
            Character player = world.Player;
            var views = new List<PlaceActivityView>();
            MapPlaceDefinition? place = VisiblePlaces(player).FirstOrDefault(p => p.Id == placeId);
            if (place == null || place.Open != null && place.ActionIds.Count == 0 || Session.Pending != null)
            {
                return views;
            }

            IReadOnlyList<ActionOption> options = ActionRules.Available(world, Session.Content, player, null);
            int left = FreeTimeRules.Left(world, Session.Content, player);
            foreach (ActionDefinition action in ActionsAt(place))
            {
                List<ActionOption> mine = options.Where(o => o.Definition == action).ToList();
                if (mine.Count == 0)
                {
                    continue;
                }

                var costs = new List<string> { action.Afternoons == 1 ? T("ui.tardes.costo_una") : Text("ui.tardes.costo", action.Afternoons) };
                costs.AddRange(action.Effects.Where(e => e.Value < 0).Select(e => Change(e.Key, e.Value, null).Label));
                decimal price = ActionRules.ListPrice(world, player, action);
                if (price > 0)
                {
                    costs.Add(ActionRules.Price(world, player, action) > 0 ? MoneyLabel(price) : T("ui.barrio.costo.tu_casa"));
                }
                else
                {
                    costs.Add(T("ui.barrio.costo.gratis"));
                }

                var gives = action.Effects.Where(e => e.Value > 0)
                    .Select(e => e.Key == "carino" ? T("ui.barrio.relacion") : Change(e.Key, e.Value, null).Label)
                    .ToList();
                bool canAfford = ActionRules.CanAfford(world, Session.Content, player, action);
                string? blocked = canAfford ? null : left < action.Afternoons ? T("ui.barrio.no_alcanza.tardes") : T("ui.barrio.no_alcanza.plata");
                bool alone = mine.Any(o => o.Person == null);
                int people = mine.Count(o => o.Person != null);
                views.Add(new PlaceActivityView(action.Id, WithPerson(T(action.Id), (string?)null), T(action.WhyKey), costs, gives, canAfford, blocked, alone, action.With != null, people)
                {
                    FreeTimeCost = action.Afternoons,
                });
            }

            return views;
        }

        /// <summary>
        /// Con quién hacer algo de un lugar del barrio (D5c2, bocetos BLugar y BElegir): los
        /// <see cref="MaxSuggested"/> sugeridos con un motivo real y, para elegir a otra persona,
        /// todas por pestaña (pareja, familia, amigos, curso, pega, conocidos), primero los más cercanos.
        /// </summary>
        public CompanionsView Companions(string actionId)
        {
            World world = Session.World;
            Character player = world.Player;
            ActionDefinition action = Session.Content.Action(actionId)
                ?? throw new InvalidOperationException($"No existe la acción '{actionId}'.");
            var people = ActionRules.Available(world, Session.Content, player, null)
                .Where(o => o.Definition == action && o.Person != null)
                .Select(o => o.Person!)
                .ToList();
            bool alone = ActionRules.Available(world, Session.Content, player, null).Any(o => o.Definition == action && o.Person == null);
            Dictionary<int, PersonRowView> rows = PeopleRows();
            IReadOnlyDictionary<int, Events.EventRecord> lastMoments = LastMomentWith(world, player);
            var family = new HashSet<int>(FamilyIds(player));
            var all = new List<(CompanionView View, int Score)>();
            foreach (Character person in people)
            {
                PersonRowView row = rows.TryGetValue(person.Id, out PersonRowView? known) ? known : Row(person, AcquaintanceRelation(person));
                bool likes = action.CompiledLikes != null
                    && action.CompiledLikes.Evaluate(new EventScope(world, Session.Content, player, null, true, person)).AsBool(action.Id);
                int? weeks = WeeksSinceTogether(player, person, lastMoments);
                string? reason = likes ? T(action.LikesKey)
                    : weeks == null ? (family.Contains(person.Id) ? null : T("ui.barrio.motivo.nunca"))
                    : weeks.Value < 4 ? T("ui.barrio.motivo.reciente")
                    : weeks.Value < LongTimeWeeks ? Text("ui.barrio.motivo.semanas", weeks.Value)
                    : ApartReason(weeks.Value);
                int score = row.Closeness + (likes ? 15 : 0) + (weeks == null || weeks.Value >= LongTimeWeeks ? 8 : 0);
                all.Add((Companion(person, row, reason, Tab(player, person, family)), score));
            }

            var suggested = all.OrderByDescending(c => c.Score).ThenBy(c => c.View.Id).Take(MaxSuggested).Select(c => c.View).ToList();
            var tabs = new List<CompanionTabView>();
            foreach (string tab in CompanionTabs)
            {
                var inTab = all.Select(c => c.View).Where(v => v.Tab == tab).OrderByDescending(v => v.Closeness).ThenBy(v => v.Id).ToList();
                if (inTab.Count > 0)
                {
                    tabs.Add(new CompanionTabView(tab, T("ui.barrio.pestana." + tab), inTab));
                }
            }

            string? aloneLabel = alone ? T(player.Gender == Gender.Female ? "ui.barrio.solo.f" : "ui.barrio.solo.m") : null;
            return new CompanionsView(action.Id, T(action.Id), suggested, tabs, all.Count, Text("ui.barrio.elegir_otra", all.Count), aloneLabel);
        }

        /// <summary>
        /// La salida en la escena (D5c2, boceto BSalida): el lugar del barrio donde se hace esa acción,
        /// el jugador y con quien va (null: sin nadie). Null si la acción no es de un lugar del barrio.
        /// </summary>
        public OutingView? Outing(string actionId, int? personId)
        {
            World world = Session.World;
            Character player = world.Player;
            ActionDefinition? action = Session.Content.Action(actionId);
            if (action == null)
            {
                return null;
            }

            MapPlaceDefinition? place = action.Place != null ? Session.Content.MapPlace(action.Place)
                : Session.Content.MapPlaces.FirstOrDefault(p => p.ActionIds.Contains(actionId));
            if (place == null)
            {
                return null;
            }

            Character? person = personId.HasValue && world.TryGetCharacter(personId.Value, out Character? found) ? found : null;
            string name = T(place.Id);
            string title = person == null ? name : name + " · " + Text("ui.barrio.con", person.FirstName);
            HomeMemberView? companion = person == null ? null : Member(person, PeopleRows().TryGetValue(person.Id, out PersonRowView? row) ? row.Relation : string.Empty, false);
            return new OutingView(place.Id, place.Shape, title, Member(player, string.Empty, true), companion);
        }

        /// <summary>
        /// Adónde va la escena mientras un momento detiene el tiempo (D5c3, docs/diseno-juego.md,
        /// "La escena sigue lo que te pasa"): el lugar del barrio que nombra el <c>"lugar"</c> del
        /// momento (barrio/, <c>momentos</c>), con la persona del momento. Tu casa, tu colegio y tu
        /// pega se ven con su gente; los demás lugares, de cerca, contigo y esa persona. Null si no
        /// hay momento, si el momento no dice dónde pasa o si ese lugar todavía no tiene escena
        /// (tu banco, un casino).
        /// </summary>
        public MomentSceneView? MomentScene()
        {
            PendingEvent? pending = Session.Pending;
            if (pending == null || !Session.Content.TryGetEvent(pending.EventId, out EventDefinition? definition)
                || definition?.Place == null)
            {
                return null;
            }

            return SceneOf(definition.Place, EventSystem.PersonOf(Session.World, pending), null);
        }

        /// <summary>
        /// Al cerrar un mes o un año (D5c3, "la escena sigue lo que te pasa", punto 2): el lugar del
        /// momento más importante que viviste en esas <paramref name="weeks"/> semanas, con su persona,
        /// para que la escena quede ahí junto al resumen. Pesa más un día clave; entre iguales, el más
        /// nuevo. Null si no pasó nada con lugar (la escena se queda donde estaba).
        /// </summary>
        public MomentSceneView? MonthScene(int weeks)
        {
            if (weeks <= 0)
            {
                return null;
            }

            World world = Session.World;
            int from = world.Date.TotalWeeks - weeks;
            var lived = world.EventHistory
                .Where(r => r.CharacterId == world.PlayerId && r.Date.TotalWeeks > from)
                .Select(r => (Record: r, Definition: Session.Content.TryGetEvent(r.EventId, out EventDefinition? d) ? d : null))
                .Where(x => x.Definition?.Place != null && Session.Content.MapPlaceOfMoment(x.Definition.Place) != null)
                .OrderByDescending(x => x.Definition!.KeyDay)
                .ThenByDescending(x => x.Record.Date.TotalWeeks)
                .ToList();
            foreach (var (record, definition) in lived)
            {
                Character? person = record.PersonId.HasValue && world.TryGetCharacter(record.PersonId.Value, out Character? found) ? found : null;
                MomentSceneView? scene = SceneOf(definition!.Place!, person, "ui.escena.lo_que_marco");
                if (scene != null)
                {
                    return scene;
                }
            }

            return null;
        }

        /// <summary>La escena de un lugar de momento con esa persona; null si ese lugar no tiene escena ahora.</summary>
        private MomentSceneView? SceneOf(string momentPlace, Character? person, string? captionKey)
        {
            if (momentPlace == HomeVisitRules.VisitPlace)
            {
                return VisitScene(person, captionKey);
            }

            if (momentPlace == JobMeetingRules.MeetingPlace)
            {
                return MeetingScene(person, captionKey);
            }

            if (momentPlace == PaperworkRules.NotaryPlace)
            {
                return NotaryScene(person, captionKey);
            }

            if (momentPlace == Life.ProposalRules.RegistryPlace)
            {
                return RegistryScene(person, captionKey);
            }

            if (momentPlace == Health.DisabilityRules.BoardPlace)
            {
                return BoardScene(captionKey);
            }

            if (momentPlace == Health.TherapyRules.Place)
            {
                return TherapyScene(person, captionKey);
            }

            if (momentPlace == Night.FraudRules.CourtPlace)
            {
                return CourtScene(captionKey);
            }

            if (momentPlace == StockMeetingRules.MeetingPlace)
            {
                return StockMeetingScene(person, captionKey);
            }

            if (momentPlace == ManagerSuccessionRules.InterviewPlace)
            {
                return BoardInterviewScene(person, captionKey);
            }

            MapPlaceDefinition? place = Session.Content.MapPlaceOfMoment(momentPlace);
            if (place == null)
            {
                return null;
            }

            World world = Session.World;
            if (person != null && (person.Id == world.PlayerId || !person.IsAlive))
            {
                person = null;
            }

            string where = person == null ? T(momentPlace) : T(momentPlace) + " · " + Text("ui.barrio.con", person.FirstName);
            string caption = captionKey == null ? where : Text(captionKey, where);
            switch (place.Open)
            {
                case MapPlaceDefinition.OpensHome:
                    return new MomentSceneView(MomentSceneView.Home, null, null, person?.Id, caption);
                case MapPlaceDefinition.OpensStudies:
                case MapPlaceDefinition.OpensWork:
                    PlaceView? section = Place(place.Open);
                    return section == null ? null : new MomentSceneView(MomentSceneView.Section, section, null, person?.Id, caption);
                default:
                    HomeMemberView? companion = person == null ? null
                        : Member(person, PeopleRows().TryGetValue(person.Id, out PersonRowView? row) ? row.Relation : string.Empty, false);
                    var outing = new OutingView(place.Id, place.Shape, where, Member(world.Player, string.Empty, true), companion);
                    return new MomentSceneView(MomentSceneView.Out, null, outing, person?.Id, caption);
            }
        }

        /// <summary>
        /// D15-3f: la escena de la entrevista en persona: la sala de reuniones de la empresa, contigo
        /// y quien te entrevista (que sería tu jefa o jefe), destacada.
        /// </summary>
        private MomentSceneView? MeetingScene(Character? person, string? captionKey)
        {
            World world = Session.World;
            Character player = world.Player;
            Character? interviewer = person ?? JobMeetingRules.Interviewer(world, player);
            string company = player.JobSearch?.CompanyNameId is string name ? T(name) : T(JobMeetingRules.MeetingPlace);
            string where = interviewer == null ? company : company + " · " + Text("ui.barrio.con", interviewer.FirstName);
            string caption = captionKey == null ? where : Text(captionKey, where);
            HomeMemberView? companion = interviewer == null ? null
                : Member(interviewer, T("ui.entrevista.seria_tu_jefatura." + (interviewer.Sex == Sex.Female ? "f" : "m")), false);
            var outing = new OutingView(JobMeetingRules.MeetingPlace, JobMeetingRules.MeetingShape, where, Member(player, string.Empty, true), companion);
            return new MomentSceneView(MomentSceneView.Out, null, outing, interviewer?.Id, caption);
        }

        /// <summary>
        /// D8-3b parte 2: la sala de la comisión médica. Tú en la silla sola al frente y, de pie para
        /// saludarte, quien preside la comisión; detrás, la mesa de los tres médicos con tu carpeta.
        /// </summary>
        private MomentSceneView BoardScene(string? captionKey)
        {
            World world = Session.World;
            Character player = world.Player;
            Character? president = player.Disability?.BoardDoctorId is int id && world.TryGetCharacter(id, out Character? found) && found.IsAlive ? found : null;
            string place = T(Health.DisabilityRules.BoardPlace);
            string where = president == null ? place : place + " · " + Text("ui.barrio.con", president.FirstName);
            string caption = captionKey == null ? where : Text(captionKey, where);
            HomeMemberView? companion = president == null ? null
                : Member(president, T("ui.invalidez.preside." + (president.Sex == Sex.Female ? "f" : "m")), false);
            var outing = new OutingView(Health.DisabilityRules.BoardPlace, Health.DisabilityRules.BoardShape, where, Member(player, string.Empty, true), companion);
            return new MomentSceneView(MomentSceneView.Out, null, outing, president?.Id, caption);
        }

        /// <summary>
        /// Mercado 4b: el salón del hotel donde se hace la junta de accionistas a la que fuiste en
        /// persona. Tú en una de las sillas y, de pie junto a la mesa del directorio, quien la preside.
        /// </summary>
        private MomentSceneView StockMeetingScene(Character? person, string? captionKey)
        {
            World world = Session.World;
            Character player = world.Player;
            Character? chair = person ?? StockMeetingRules.Chair(world, player);
            StockMeeting? meeting = StockMeetingRules.InPersonMoment(world, player);
            string place = meeting == null ? T(StockMeetingRules.MeetingPlace)
                : T(StockMeetingRules.MeetingPlace) + " · " + Text("ui.mercado.junta.de", T(meeting.InstrumentId));
            string where = chair == null ? place : place + " · " + Text("ui.barrio.con", chair.FirstName);
            string caption = captionKey == null ? where : Text(captionKey, where);
            HomeMemberView? companion = chair == null ? null
                : Member(chair, T("ui.mercado.junta.preside." + (chair.Sex == Sex.Female ? "f" : "m")), false);
            var outing = new OutingView(StockMeetingRules.MeetingPlace, StockMeetingRules.MeetingShape, where, Member(player, string.Empty, true), companion);
            return new MomentSceneView(MomentSceneView.Out, null, outing, chair?.Id, caption);
        }

        /// <summary>
        /// Mercado 4c: la sala del directorio, en el último piso, donde te entrevistan por la gerencia
        /// general. Tú en la silla de la punta y, frente a ti, quien preside el directorio.
        /// </summary>
        private MomentSceneView BoardInterviewScene(Character? person, string? captionKey)
        {
            World world = Session.World;
            Character player = world.Player;
            Character? chair = person ?? ManagerSuccessionRules.Chair(world, player);
            StockQuote? quote = ManagerSuccessionRules.QuoteOfOpen(world, player) ?? ManagerSuccessionRules.QuoteOfLast(world, player);
            string place = quote == null ? T(ManagerSuccessionRules.InterviewPlace)
                : T(ManagerSuccessionRules.InterviewPlace) + " · " + T(quote.InstrumentId);
            string where = chair == null ? place : place + " · " + Text("ui.barrio.con", chair.FirstName);
            string caption = captionKey == null ? where : Text(captionKey, where);
            HomeMemberView? companion = chair == null ? null
                : Member(chair, T("ui.mercado.junta.preside." + (chair.Sex == Sex.Female ? "f" : "m")), false);
            var outing = new OutingView(ManagerSuccessionRules.InterviewPlace, ManagerSuccessionRules.InterviewShape, where, Member(player, string.Empty, true), companion);
            return new MomentSceneView(MomentSceneView.Out, null, outing, chair?.Id, caption);
        }

        /// <summary>
        /// D7b-2: la escena de la notaría, contigo y el corredor (o quien esté en el momento), con los
        /// papeles de la promesa sobre el escritorio del notario.
        /// </summary>
        private MomentSceneView NotaryScene(Character? person, string? captionKey)
        {
            World world = Session.World;
            Character player = world.Player;
            Character? agent = person;
            if (agent == null && player.HomePurchase != null && world.TryGetCharacter(player.HomePurchase.AgentId, out Character? found) && found.IsAlive)
            {
                agent = found;
            }

            string where = agent == null ? T(PaperworkRules.NotaryPlace) : T(PaperworkRules.NotaryPlace) + " · " + Text("ui.barrio.con", agent.FirstName);
            string caption = captionKey == null ? where : Text(captionKey, where);
            HomeMemberView? companion = agent == null ? null
                : Member(agent, T("ui.mitecho.corredor." + (agent.Sex == Sex.Female ? "f" : "m")), false);
            var outing = new OutingView(PaperworkRules.NotaryPlace, PaperworkRules.NotaryShape, where, Member(player, string.Empty, true), companion);
            return new MomentSceneView(MomentSceneView.Out, null, outing, agent?.Id, caption);
        }

        /// <summary>
        /// El Registro Civil (JD2a), contigo y tu pareja. Mientras no exista su modelo propio, la oficina usa
        /// la forma de la notaría.
        /// </summary>
        private MomentSceneView RegistryScene(Character? person, string? captionKey)
        {
            string place = T(Life.ProposalRules.RegistryPlace);
            string where = person == null ? place : place + " · " + Text("ui.barrio.con", person.FirstName);
            string caption = captionKey == null ? where : Text(captionKey, where);
            HomeMemberView? companion = person == null ? null
                : Member(person, PeopleRows().TryGetValue(person.Id, out PersonRowView? row) ? row.Relation : string.Empty, false);
            var outing = new OutingView(Life.ProposalRules.RegistryPlace, PaperworkRules.NotaryShape, where, Member(Session.World.Player, string.Empty, true), companion);
            return new MomentSceneView(MomentSceneView.Out, null, outing, person?.Id, caption);
        }

        /// <summary>
        /// La escena de la visita a una casa en venta (D7b-1b): la casa del aviso por dentro, vacía,
        /// contigo, tu pareja si tienes y el corredor. Null si ya no estás viendo ninguna casa.
        /// </summary>
        private MomentSceneView? VisitScene(Character? person, string? captionKey)
        {
            World world = Session.World;
            Character player = world.Player;
            HomePurchase? purchase = player.HomePurchase ?? player.Home?.Purchase;
            if (purchase == null)
            {
                return null;
            }

            var members = new List<HomeMemberView> { Member(player, string.Empty, isPlayer: true) };
            AddIfAlive(members, player.PartnerId, T("ui.relacion.pareja"));
            if (world.TryGetCharacter(purchase.AgentId, out Character? agent) && agent.IsAlive)
            {
                members.Add(Member(agent, T("ui.mitecho.corredor." + (agent.Sex == Sex.Female ? "f" : "m")), isPlayer: false));
            }

            int age = player.AgeInYears(world.Date);
            CommuneDefinition? commune = ListingRules.Commune(Session.Content, player, purchase.CommuneId);
            var home = new HomeView(purchase.CommuneId, player.HouseholdLevel, StageOf(age), members, Array.Empty<string>(),
                HousingRules.FormOf(Session.Content, player, purchase.TypeId), StreetView.For(commune, purchase.TypeId), purchase.TypeId);
            string where = T(HomeVisitRules.VisitPlace) + " · " + T(purchase.CommuneId);
            string caption = captionKey == null ? where : Text(captionKey, where);
            return new MomentSceneView(home, person?.Id ?? purchase.AgentId, caption);
        }

        /// <summary>Las pestañas al elegir con quién, en su orden.</summary>
        public static readonly string[] CompanionTabs = { "pareja", "familia", "amigos", "curso", "pega", "conocidos" };

        /// <summary>Los lugares del barrio que hay ahora para el jugador: su edad, sus condiciones y su país.</summary>
        private IEnumerable<MapPlaceDefinition> VisiblePlaces(Character player)
        {
            World world = Session.World;
            int age = player.AgeInYears(world.Date);
            string? country = player.Residence?.CountryId;
            var scope = new EventScope(world, Session.Content, player, null, readOnly: true);
            foreach (MapPlaceDefinition place in Session.Content.MapPlaces)
            {
                if (age < place.MinAge || age > place.MaxAge || (place.CountryId != null && place.CountryId != country)
                    || (place.CompiledConditions != null && !place.CompiledConditions.Evaluate(scope).AsBool(place.Id)))
                {
                    continue;
                }

                if ((place.Open == MapPlaceDefinition.OpensStudies && Place("estudios") == null)
                    || (place.Open == MapPlaceDefinition.OpensWork && Place("trabajo") == null))
                {
                    continue;
                }

                yield return place;
            }
        }

        /// <summary>Lo que se hace en un lugar: las acciones que dicen ese lugar y las que el lugar nombra.</summary>
        private IEnumerable<ActionDefinition> ActionsAt(MapPlaceDefinition place)
        {
            foreach (ActionDefinition action in Session.Content.Actions.Where(a => a.Place == place.Id))
            {
                yield return action;
            }

            foreach (string id in place.ActionIds)
            {
                if (Session.Content.Action(id) is ActionDefinition named && named.Place != place.Id)
                {
                    yield return named;
                }
            }
        }

        /// <summary>Las filas de Tu gente (cercanos y conocidos), por id.</summary>
        private Dictionary<int, PersonRowView> PeopleRows()
        {
            PeopleView people = People();
            var rows = new Dictionary<int, PersonRowView>();
            foreach (PersonRowView row in people.Close.Concat(people.Acquaintances))
            {
                if (!rows.ContainsKey(row.Id))
                {
                    rows.Add(row.Id, row);
                }
            }

            return rows;
        }

        private CompanionView Companion(Character person, PersonRowView row, string? reason, string tab = "conocidos") =>
            new CompanionView(person.Id, row.Name, row.Initials, row.Relation, row.Feeling, row.Level, row.Closeness, reason, tab);

        /// <summary>
        /// Semanas desde la última vez que hicieron algo juntos (una salida con el tiempo parado o un
        /// momento vivido con esa persona); null si nunca.
        /// </summary>
        private int? WeeksSinceTogether(Character player, Character person, IReadOnlyDictionary<int, Events.EventRecord> lastMoments)
        {
            int now = Session.World.Date.TotalWeeks;
            int? last = player.RelationshipWith(person.Id)?.LastTogetherWeek;
            if (lastMoments.TryGetValue(person.Id, out Events.EventRecord? moment))
            {
                last = Math.Max(last ?? int.MinValue, moment.Date.TotalWeeks);
            }

            return last.HasValue ? Math.Max(0, now - last.Value) : (int?)null;
        }

        /// <summary>La familia del jugador: papás, hijos, hermanos y abuelos.</summary>
        private IEnumerable<int> FamilyIds(Character player)
        {
            World world = Session.World;
            foreach (int? id in new[] { player.MotherId, player.FatherId, player.SecondParentId })
            {
                if (Find(id) is Character parent)
                {
                    yield return parent.Id;
                    foreach (int? grand in new[] { parent.MotherId, parent.FatherId, parent.SecondParentId })
                    {
                        if (grand.HasValue)
                        {
                            yield return grand.Value;
                        }
                    }
                }
            }

            foreach (Character other in world.Characters.Where(c => c.Id != player.Id && RelationshipRules.IsFamily(world, player, c)))
            {
                yield return other.Id;
            }
        }

        /// <summary>La pestaña de una persona al elegir con quién.</summary>
        private string Tab(Character player, Character person, HashSet<int> family)
        {
            World world = Session.World;
            if (player.PartnerId == person.Id)
            {
                return "pareja";
            }

            if (family.Contains(person.Id))
            {
                return "familia";
            }

            if (RelationshipRules.Feelings(world, player, person).Bond == RelationshipBond.Friend)
            {
                return "amigos";
            }

            if (player.SchoolClass != null && Education.SchoolRules.Classmates(world, player).Any(c => c.Id == person.Id))
            {
                return "curso";
            }

            if (Work.WorkRules.InTeam(player) && (Work.WorkRules.Boss(world, player)?.Id == person.Id || Work.WorkRules.Colleagues(world, player).Any(c => c.Id == person.Id)))
            {
                return "pega";
            }

            return "conocidos";
        }

        /// <summary>Una tarea del mes como línea de la agenda.</summary>
        private WorkTaskView TaskRow(Work.WorkTask task)
        {
            string state = task.Result switch
            {
                null when task.Postponed => T("ui.tarea.estado.atrasada"),
                null => T("ui.tarea.estado.pendiente"),
                int r when r < 0 => T("ui.tarea.estado.mal"),
                int r when r < Work.WorkTaskRules.Calm => T("ui.tarea.estado.con_ayuda"),
                _ => T("ui.tarea.estado.hecha"),
            };
            return new WorkTaskView(task.Id, T(task.Id), TaskDue(task), state, task.Done, task.Postponed && !task.Done);
        }

        /// <summary>
        /// El plazo de una tarea dentro de una frase, sin días: "esta semana", "la próxima semana" o
        /// "la semana 2 de marzo" (los textos dicen "para {plazo}", "antes de que termine {plazo}").
        /// </summary>
        private string DuePhrase(Work.WorkTask task)
        {
            int weeks = task.DueWeek - Session.World.Date.TotalWeeks;
            if (weeks <= 0)
            {
                return T("ui.tarea.esta_semana");
            }

            if (weeks == 1)
            {
                return T("ui.tarea.proxima_semana");
            }

            var due = new GameDate(task.DueWeek);
            return Text("ui.tarea.semana_de", WeekOfMonthLabel(due), T("ui.mes." + due.Month));
        }

        /// <summary>"marzo · semana 2": el plazo de una tarea (la semana en que vence, sin días).</summary>
        private string TaskDue(Work.WorkTask task)
        {
            var due = new GameDate(task.DueWeek);
            return Text("ui.fecha.dia", WeekOfMonthLabel(due), T("ui.mes." + due.Month));
        }

        /// <summary>
        /// Lo que puedes pedir ahora con esa persona (recomendarla en tu pega, proponerle vivir
        /// juntos...): los botones de su línea en "Tu gente". Los de la pega con tu jefe van en el equipo.
        /// </summary>
        public IReadOnlyList<ActionView> PersonActions(int personId) =>
            Session.RequestableWith(personId)
                .Where(e => e.Place != WorkplacePlace && !IsStudyPlace(e.Place))
                .Select(e => new ActionView(e.Id, T(e.OnRequest!.TextKey), icon: e.OnRequest.Icon))
                .ToList();

        /// <summary>El lugar de los momentos de la pega: sus botones van en la pantalla del equipo.</summary>
        public const string WorkplacePlace = "lugar.trabajo";

        /// <summary>
        /// Lo que puedes decidir ahora sobre tu plata (revisar la compra, el plan, el transporte,
        /// repactar una deuda, irte de la casa...): los botones de "Tu dinero". Antes llegaban
        /// solos cada año; ahora los pides tú cuando quieres (regla de repeticiones, R7b).
        /// </summary>
        public IReadOnlyList<ActionView> MoneyActions() =>
            Session.Requestable()
                .Where(e => e.Place == WalletPlace)
                .Select(e => new ActionView(e.Id, T(e.OnRequest!.TextKey), OpensBank(e), icon: e.OnRequest.Icon))
                .ToList();

        private static bool OpensBank(EventDefinition definition) =>
            definition.Options.Any(o => o.Effects.Any(e => e.Contains("." + CharacterObject.OpenAccountMethod + "(")));

        /// <summary>El lugar de las decisiones de plata: sus botones van en Tu dinero.</summary>
        public const string WalletPlace = "lugar.dinero";

        /// <summary>
        /// Lo que puedes hacer en el colegio o la u por tu cuenta (copiar en la prueba que
        /// viene, hacer la cimarra...): los botones de Estudios, en "Lo que decides tú" (D5a3).
        /// Son los momentos a pedido que pasan en la sala o el colegio.
        /// </summary>
        public IReadOnlyList<ActionView> StudyActions() =>
            Session.Requestable()
                .Where(e => IsStudyPlace(e.Place))
                .Select(e => new ActionView(e.Id, T(e.OnRequest!.TextKey), icon: e.OnRequest.Icon))
                .ToList();

        /// <summary>Los lugares de los momentos del colegio y la u: sus botones van en Estudios.</summary>
        public static readonly string[] StudyPlaces = { "lugar.sala", "lugar.colegio", "lugar.sala_u" };

        private static bool IsStudyPlace(string? place) => place != null && Array.IndexOf(StudyPlaces, place) >= 0;

        /// <summary>
        /// "Te vas en 3 semanas" si renunciaste con aviso; "Plazo fijo: vence en junio" con un contrato a plazo
        /// fijo; si no, los días de vacaciones ganados.
        /// </summary>
        private string? ContractStatus(Character player)
        {
            Job? job = player.Job;
            if (job == null)
            {
                return null;
            }

            if (job.LeavingWeek.HasValue)
            {
                return Text("ui.pega.te_vas", Math.Max(0, job.LeavingWeek.Value - Session.World.Date.TotalWeeks));
            }

            // Paso 1b: con plazo fijo, lo que importa es cuándo vence (el aviso llega un mes antes).
            if (Work.ContractRules.MonthsLeft(job) is int monthsLeft)
            {
                GameDate end = Session.World.Date.AddWeeks((int)Math.Round(monthsLeft * GameDate.WeeksPerYear / 12.0));
                return Text("ui.pega.plazo_fijo", MonthLabel(end));
            }

            VacationsDefinition? vacations = player.Residence == null ? null : Session.Content.GetCountry(player.Residence.CountryId).Economy?.Vacations;
            if (job.Kind != JobKind.Employee || vacations == null)
            {
                return null;
            }

            return Text("ui.pega.vacaciones." + vacations.Unit, (int)Math.Floor(job.VacationDays));
        }

        /// <summary>Tu curso del colegio; null si no vas a un curso.</summary>
        public SchoolClassView? SchoolClass()
        {
            World world = Session.World;
            Character player = world.Player;
            Education.SchoolClass? cls = player.SchoolClass;
            if (cls == null)
            {
                return null;
            }

            Character? teacher = Education.SchoolRules.Teacher(world, player);
            string? teacherName = teacher == null ? null
                : Text(teacher.Gender == Gender.Female ? "ui.momento.profe.f" : "ui.momento.profe.m", teacher.FirstName + " " + teacher.LastName.Split(' ')[0]);
            IReadOnlyDictionary<int, Events.EventRecord> lastMoments = LastMomentWith(world, player);
            var mates = Education.SchoolRules.Classmates(world, player)
                .Select(c => (Person: c, Feelings: RelationshipRules.Feelings(world, player, c)))
                .OrderByDescending(x => x.Feelings.Affection)
                .ThenBy(x => x.Person.Id)
                .Select(x => new ClassmateView(
                    x.Person.Id,
                    x.Person.FirstName + " " + x.Person.LastName.Split(' ')[0],
                    RelationshipRules.BondKey(x.Feelings.Bond) is string bond ? T("ui.relacion." + bond) : null,
                    x.Feelings.Affection,
                    lastMoments.TryGetValue(x.Person.Id, out Events.EventRecord? moment) ? Memory(moment, x.Person) : null))
                .ToList();
            var left = cls.LeftIds
                .Where(id => world.TryGetCharacter(id, out Character? _))
                .Select(id => world.GetCharacter(id))
                .Select(c => new ClassmateView(
                    c.Id,
                    c.FirstName + " " + c.LastName.Split(' ')[0],
                    T("ui.relacion.se_fue"),
                    RelationshipRules.Feelings(world, player, c).Affection,
                    lastMoments.TryGetValue(c.Id, out Events.EventRecord? moment) ? Memory(moment, c) : null))
                .ToList();
            bool section = player.Studies != null && Education.UniversityRules.InSection(player);
            string name = section
                ? Text("ui.seccion", cls.Level, cls.Letter, T(player.Studies!.CareerId))
                : Text("curso." + cls.StageId, cls.Level, cls.Letter);
            return new SchoolClassView(name, cls.Students, teacherName, mates, section, left);
        }

        /// <summary>Marca (o desmarca) con destacador algo que quiere (posición de <see cref="WishView.Index"/>).</summary>
        public void HighlightWish(int index, bool highlighted) => Session.HighlightWish(index, highlighted);

        /// <summary>Avanza una sola semana (o nada, si hay que decidir algo primero).</summary>
        public int AdvanceWeek() => Advance(1);

        /// <summary>
        /// "Seguir un mes": vive el mes completo, hasta el comienzo del mes que viene; los momentos
        /// del mes salen juntos al final, el clave primero (solo la muerte lo corta antes).
        /// Devuelve las semanas que pasaron.
        /// </summary>
        public int AdvanceMonth() => Advance(Session.World.Date.WeeksToNextMonth);

        /// <summary>
        /// "Un año": vive un año completo y los momentos salen juntos al final. Es lo mismo que
        /// <see cref="AdvanceUntilSomething"/> (como mucho <see cref="MaxYearsPerStep"/> año).
        /// </summary>
        public int AdvanceYear() => AdvanceUntilSomething();

        /// <summary>
        /// La semana del mes, sin contar días: "semana 1", "semana 2", ... y "última semana" para la
        /// que cierra el mes (así nunca aparece una rara "semana 5").
        /// </summary>
        public string WeekOfMonthLabel(GameDate date) =>
            date.WeeksToNextMonth == 1 ? T("ui.cabecera.ultima_semana") : Text("ui.cabecera.dia", ((date.DayOfMonth - 1) / 7) + 1);

        /// <summary>
        /// El plazo de un depósito en meses o años, no en días (regla de Isaias del 05-12-2026): 30 días
        /// es "1 mes", 90 son "3 meses" y 365 es "1 año". El banco lo cuenta en días por dentro.
        /// </summary>
        public string TermLabel(int days)
        {
            if (days >= 365 && days % 365 == 0)
            {
                int years = days / 365;
                return years == 1 ? T("ui.ahorro.plazo.ano") : Text("ui.ahorro.plazo.anos", years);
            }

            int months = Math.Max(1, (int)Math.Round(days / 30.0));
            return months == 1 ? T("ui.ahorro.plazo.mes") : Text("ui.ahorro.plazo.meses", months);
        }

        /// <summary>
        /// La parte del día de un momento ("en la mañana", "en la noche") a partir de la hora del
        /// paquete ("03:00"): da ambiente sin mostrar la hora exacta. Null si no hay hora.
        /// </summary>
        public string? DayPartLabel(string? hour)
        {
            if (hour == null || hour.Length < 2 || !int.TryParse(hour.Substring(0, 2), NumberStyles.Integer, CultureInfo.InvariantCulture, out int h))
            {
                return null;
            }

            string part = h >= 6 && h < 12 ? "manana" : h >= 12 && h < 15 ? "mediodia" : h >= 15 && h < 20 ? "tarde" : "noche";
            return T("ui.franja." + part);
        }

        /// <summary>
        /// Lo de arriba de la pantalla principal (docs/diseno-juego.md): el mes y el día, y en
        /// qué estás (tu curso, tu carrera o tu pega) y en qué comuna vives.
        /// </summary>
        public HeaderView Header()
        {
            World world = Session.World;
            Character player = world.Player;
            GameDate date = world.Date;
            string month = T("ui.mes." + date.Month);
            month = month.Length > 0 ? char.ToUpperInvariant(month[0]) + month.Substring(1) : month;
            // Sin días (regla de Isaias del 05-12-2026): la semana del mes, y la que cierra el mes es la "última".
            string day = WeekOfMonthLabel(date);
            string commune = player.Residence == null ? string.Empty : T(player.Residence.CommuneId);
            string shortDate = Text("ui.cabecera.semana", month, day);
            string year = Text("ui.cabecera.ano", date.Year);
            bool belowZero = player.Money < 0;
            string money = belowZero ? "-" + MoneyLabel(-player.Money) : MoneyLabel(player.Money);
            return new HeaderView(month, day, RoleLabel(player), commune, shortDate, year, money, belowZero, IsCash(player), Income().TotalLabel);
        }

        /// <summary>Hasta los 18, sin pega, la plata es efectivo (monedas); después vive en una cuenta.</summary>
        public const int CashUntilAge = 18;

        /// <summary>
        /// Si tu plata es efectivo y no está en una cuenta (D6-1b: hasta que abres tu cuenta en el
        /// banco). En un país sin bancos cargados, cuenta como efectivo hasta los 18 si no tienes pega.
        /// </summary>
        private bool IsCash(Character player) =>
            Economy.BankRules.UsesCash(Session.Content, player, Session.World.Date);

        /// <summary>
        /// Lo que te entró el último mes (D6-1a), línea por línea: sueldo líquido, propinas,
        /// pensión, Seguro de Cesantía, pensión de alimentos y lo que te dejó tu negocio. Solo lo
        /// que de verdad llegó: lo que ya terminó (un seguro que se acabó, una pega que dejaste) no
        /// se cuenta.
        /// </summary>
        public IncomeView Income()
        {
            World world = Session.World;
            Character player = world.Player;
            var lines = new List<(string Id, decimal Amount)>();
            if (player.Job != null && player.LastPayslip != null && player.LastPayslip.Net > 0)
            {
                lines.Add(("ui.dinero.sueldo", player.LastPayslip.Net));
            }

            if (player.Job != null && player.Job.Tips > 0)
            {
                lines.Add(("ui.dinero.propinas", player.Job.Tips));
            }

            if ((player.Pension.HasValue || player.ReceivesUniversalPension) && player.LastPensionPayment > 0)
            {
                lines.Add(("ui.dinero.pension", player.LastPensionPayment));
            }

            UnemploymentClaim? claim = player.UnemploymentClaim;
            if (claim != null && !claim.Finished && claim.Payments.Count > 0
                && world.Date.WeeksSince(claim.Payments[claim.Payments.Count - 1].Date) < IncomeWeeks)
            {
                lines.Add(("ui.dinero.seguro_cesantia", claim.Payments[claim.Payments.Count - 1].Amount));
            }

            foreach (PayslipLine line in player.LastExpenses.Where(l => l.Amount < 0))
            {
                // Plata que te pagan otros cada mes (la pensión de alimentos).
                lines.Add((line.Id, -line.Amount));
            }

            if (player.Venture != null && player.Venture.LastShare > 0)
            {
                lines.Add(("ui.dinero.negocio", player.Venture.LastShare));
            }

            decimal total = lines.Sum(l => l.Amount);
            IReadOnlyList<MoneyLineView> views = lines
                .OrderByDescending(l => l.Amount)
                .Select(l => new MoneyLineView(l.Id, T(l.Id), "+" + MoneyLabel(l.Amount), true, string.Empty))
                .ToList();
            return new IncomeView(total, total > 0 ? "+" + MoneyLabel(total) : string.Empty, views);
        }

        /// <summary>Un pago que llegó hace menos de estas semanas cuenta como ingreso del mes.</summary>
        private const int IncomeWeeks = 6;

        /// <summary>
        /// Tu ficha (D6-1a): tu nombre completo, tu edad y cumpleaños, y lo que eres hoy. Solo van
        /// las filas que existen en tu vida: de niño tu curso y con quién vives; de grande tus
        /// estudios, tu pega, dónde vives, tu pareja, tus hijos y tu previsión de salud.
        /// </summary>
        public ProfileView Profile()
        {
            World world = Session.World;
            Character player = world.Player;
            int age = player.AgeInYears(world.Date);
            string ageLine = Text("ui.ficha.edad", AgeLabel(player, world.Date),
                Text("ui.cabecera.fecha", WeekOfMonthLabel(player.BirthDate), T("ui.mes." + player.BirthDate.Month)));
            var rows = new List<ProfileRowView>();

            SchoolClassView? cls = player.Studies == null ? SchoolClass() : null;
            if (cls != null)
            {
                rows.Add(Row("colegio", cls.Name, string.Empty));
            }

            if (player.Studies != null)
            {
                CareerStudies studies = player.Studies;
                string semester = Text("ui.ficha.semestre", Math.Min(studies.CompletedSemesters + 1, studies.RequiredSemesters));
                rows.Add(Row("estudios", T(studies.CareerId), T("ui.ficha.institucion." + studies.Institution) + " · " + semester));
            }
            else if (player.Degrees.Count > 0)
            {
                string best = player.Degrees
                    .OrderByDescending(d => Session.Content.GetCareerLevel(d).SalaryRelative)
                    .First();
                rows.Add(Row("estudios", T(best + ".titulo"), T("ui.ficha.titulado")));
            }

            if (player.Job != null)
            {
                string title = player.Job.Position != null ? T(player.Job.Position.PositionId) : T("ui.ficha.trabajas");
                WorkplaceView? work = Workplace(player);
                string time = Duration(player.Job.MonthsInJob);
                string detail = string.IsNullOrEmpty(work?.Caption) ? time : work!.Caption + " · " + time;
                rows.Add(Row("trabajo", title, detail));
            }
            else if (age >= CashUntilAge && player.Studies == null)
            {
                rows.Add(Row("trabajo", T("ui.ficha.sin_pega"), string.Empty));
            }

            if (player.Residence != null)
            {
                string how = player.Lease != null ? T("ui.ficha.arriendas")
                    : HomeKeysRules.LivesInOwnHome(player) ? T("ui.ficha.casa_propia")
                    : player.Flags.Contains(IndependentFlag) ? string.Empty
                    : T("ui.ficha.con_tu_familia");
                rows.Add(Row("vive", T(player.Residence.CommuneId), how));
            }

            Character? partner = Find(player.PartnerId);
            if (partner != null && partner.IsAlive)
            {
                rows.Add(Row("pareja", FullName(partner), CoupleLine(player)));
            }

            IReadOnlyList<Character> children = world.ChildrenOf(player.Id).Where(c => c.IsAlive).ToList();
            if (children.Count > 0)
            {
                string names = string.Join(", ", children.Select(c => c.FirstName + " (" + c.AgeInYears(world.Date) + ")"));
                rows.Add(Row("hijos", children.Count == 1 ? T("ui.ficha.un_hijo") : Text("ui.ficha.hijos_n", children.Count), names));
            }
            else if (age >= CashUntilAge)
            {
                rows.Add(Row("hijos", T("ui.ficha.sin_hijos"), string.Empty));
            }

            if (player.HealthPlanId != null)
            {
                rows.Add(Row("salud", T(player.HealthPlanId), string.Empty));
            }

            return new ProfileView(FullName(player), ageLine, rows);
        }

        /// <summary>La marca de quien ya vive por su cuenta (no con su familia).</summary>
        private const string IndependentFlag = Life.HouseholdRules.IndependentFlag;

        private ProfileRowView Row(string id, string value, string detail) =>
            new ProfileRowView(id, T("ui.ficha." + id), value, detail);

        /// <summary>"3 meses", "un año", "4 años".</summary>
        private string Duration(int months)
        {
            if (months < 12)
            {
                return months <= 1 ? T("ui.ficha.un_mes") : Text("ui.ficha.meses", months);
            }

            int years = months / 12;
            return years == 1 ? T("ui.ficha.un_ano") : Text("ui.ficha.anos", years);
        }

        /// <summary>
        /// Las tardes libres del mes que le quedan para hacer cosas con el tiempo parado (D3),
        /// o null si todavía no tiene horario (antes de los 6 años).
        /// </summary>
        public FreeTimeView? FreeTime()
        {
            World world = Session.World;
            Character player = world.Player;
            if (player.Routine == null || !player.IsAlive)
            {
                return null;
            }

            int total = Life.FreeTimeRules.Total(Session.World, Session.Content, player);
            int left = Life.FreeTimeRules.Left(world, Session.Content, player);
            string month = T("ui.mes." + world.Date.Month);
            string label = left == 1 ? Text("ui.tardes.una", month) : Text("ui.tardes.varias", left, month);
            string note = total == 0 ? T("ui.tardes.sin_horario_libre")
                : left == 0 ? T("ui.tardes.no_quedan")
                : Text("ui.tardes.deja", total);
            return new FreeTimeView(left, total, label, note);
        }

        /// <summary>
        /// Lo que puede hacer ahora con el tiempo parado en un grupo (gente, estudios, trabajo,
        /// salud, dinero; ver <see cref="Content.ActionDefinition.Groups"/>). Vacío si hay un evento
        /// esperando: primero se decide el momento.
        /// </summary>
        public IReadOnlyList<DoableActionView> Actions(string group) => Actions(group, cardOnly: false);

        /// <summary>
        /// Lo que puede hacer ahora en ese grupo: con <paramref name="cardOnly"/>, también lo que va
        /// solo en la ficha de cada persona (conversar, invitar).
        /// </summary>
        private IReadOnlyList<DoableActionView> Actions(string group, bool cardOnly)
        {
            World world = Session.World;
            Character player = world.Player;
            if (Session.Pending != null)
            {
                return new List<DoableActionView>();
            }

            // Lo que se hace en un lugar del barrio se elige tocando el lugar (D5c2), no en la lista.
            return Life.ActionRules.Available(world, Session.Content, player, group)
                .Where(o => o.Definition.Place == null && (cardOnly || !o.Definition.CardOnly))
                .Select(o => new DoableActionView(
                    o.Definition.Id,
                    o.Person?.Id,
                    WithPerson(T(o.Definition.Id), o.Person),
                    WithPerson(T(o.Definition.WhyKey), o.Person),
                    o.Definition.Effects.Select(p => Change(p.Key, p.Value, o.Person)).ToList(),
                    o.Definition.Afternoons == 1 ? T("ui.tardes.costo_una") : Text("ui.tardes.costo", o.Definition.Afternoons),
                    Life.ActionRules.CanAfford(world, Session.Content, player, o.Definition))
                {
                    FreeTimeCost = o.Definition.Afternoons,
                })
                .ToList();
        }

        /// <summary>Hace la acción (con esa persona, si es con alguien) y cuenta lo que pasó, al tiro.</summary>
        public ActionResultView DoAction(string actionId, int? personId)
        {
            World world = Session.World;
            Content.ActionDefinition action = Session.Content.Action(actionId)
                ?? throw new InvalidOperationException($"No existe la acción '{actionId}'.");
            Character? person = personId.HasValue ? world.GetCharacter(personId.Value) : null;
            Life.ActionOutcome outcome = Session.DoAction(actionId, personId);
            return new ActionResultView(
                Text("ui.fecha.dia", WeekOfMonthLabel(world.Date), T("ui.mes." + world.Date.Month)),
                WithPerson(T(action.Id), person),
                WithPerson(T(person == null && action.Alone ? action.AloneResultKey : outcome.Accepted ? action.ResultKey : action.DeclinedKey), person),
                outcome.Changes.Select(c => Change(c.Key, c.Delta, person)).ToList(),
                FreeTime()!,
                outcome.Tired ? T("ui.tiempo_libre.a_medias") : null);
        }

        /// <summary>
        /// Tus ramos con preguntas en tu curso (D5a, boceto D5aRamosA), en el orden de la libreta:
        /// lo que se pasa ahora, cuánto lo dominas, tu promedio y la prueba que viene. Vacío si
        /// tu curso no tiene ramos con preguntas (ahí se estudia como antes, en Qué puedes hacer).
        /// </summary>
        public IReadOnlyList<StudySubjectView> StudySubjects()
        {
            World world = Session.World;
            Character player = world.Player;
            var views = new List<StudySubjectView>();
            if (player.Residence == null)
            {
                return views;
            }

            CountryDefinition country = Session.Content.GetCountry(player.Residence.CountryId);
            GradeScaleDefinition? scale = country.GradeScale;
            Education.SchoolRecord? record = player.SchoolRecord;
            foreach (QuestionSetDefinition set in Education.StudyRules.Sets(world, Session.Content, player))
            {
                int mastery = Education.StudyRules.Mastery(player, set.SubjectId)
                    ?? Education.StudyRules.Start(null, Education.StudyRules.ClassLevel(world, Session.Content, player));
                string? average = null;
                if (scale != null && record != null && record.Marks.TryGetValue(set.SubjectId, out List<double>? marks) && marks.Count > 0)
                {
                    average = Text("ui.estudio.promedio", MarkText(Education.GradeRules.Round(marks.Average(), scale)));
                }

                bool test = record != null && record.TestPending && record.TestSubjectId == set.SubjectId;
                string? upcoming = test ? Text(record!.TestMakeup ? "ui.estudio.recuperativa_el" : "ui.estudio.prueba_el", TestDay(country, record)) : null;
                views.Add(new StudySubjectView(
                    set.SubjectId,
                    StudySubjectName(set),
                    Text("ui.estudio.ahora", T(Education.StudyRules.CurrentUnit(world, Session.Content, player, set).Id)),
                    mastery,
                    Text("ui.estudio.dominio", mastery, T("ui.estudio.palabra." + MasteryWord(mastery))),
                    LifeBarView.LevelOf(mastery),
                    average,
                    upcoming,
                    test && record!.TestMakeup,
                    Session.Pending == null && Education.StudyRules.CanStudy(world, Session.Content, player, set.SubjectId)));
            }

            return views;
        }

        /// <summary>
        /// Tus ramos más urgentes (D15-3b, entrada de Estudios): primero el que tiene prueba
        /// anunciada y después los que menos dominas. A lo más <paramref name="count"/>.
        /// </summary>
        public IReadOnlyList<StudySubjectView> UrgentStudySubjects(int count) =>
            StudySubjects()
                .Select((subject, index) => (subject, index))
                .OrderBy(x => x.subject.Upcoming == null ? 1 : 0)
                .ThenBy(x => x.subject.Mastery)
                .ThenBy(x => x.index)
                .Take(count)
                .Select(x => x.subject)
                .ToList();

        /// <summary>Antes de estudiar un ramo: el texto breve de la unidad que va y con quién puedes estudiar (boceto D5aTexto).</summary>
        public StudyIntroView StudyIntro(string subjectId)
        {
            World world = Session.World;
            Character player = world.Player;
            QuestionSetDefinition set = Education.StudyRules.Set(world, Session.Content, player, subjectId)
                ?? throw new InvalidOperationException($"'{subjectId}' no se estudia con preguntas en tu curso.");
            CountryDefinition country = Session.Content.GetCountry(player.Residence!.CountryId);
            QuestionUnitDefinition unit = Education.StudyRules.CurrentUnit(world, Session.Content, player, set);
            int mastery = Education.StudyRules.Mastery(player, subjectId)
                ?? Education.StudyRules.Start(null, Education.StudyRules.ClassLevel(world, Session.Content, player));
            bool female = player.Gender == Gender.Female;
            var partners = new List<StudyPartnerView>
            {
                new StudyPartnerView(null, false, T(female ? "ui.estudio.sola" : "ui.estudio.solo"), T("ui.estudio.solo_tu"), Initials(player)),
            };
            foreach (Character mate in Education.StudyRules.Companions(world, player))
            {
                RelationshipBond bond = RelationshipRules.Feelings(world, player, mate).Bond;
                string role = T(mate.Gender == Gender.Female ? "ui.estudio.companera" : "ui.estudio.companero");
                string caption = RelationshipRules.BondKey(bond) is string bondKey ? role + " · " + T("ui.relacion." + bondKey).ToLowerInvariant() : role;
                partners.Add(new StudyPartnerView(mate.Id, false, mate.FirstName, caption, Initials(mate)));
            }

            if (Education.StudyRules.Teacher(world, player) is Character teacher)
            {
                partners.Add(new StudyPartnerView(null, true, Capitalized(TeacherName(teacher)), T("ui.estudio.profe_explica"), Initials(teacher)));
            }

            bool career = Session.Content.HasCareer(set.StageId);
            string level = career ? Text("ui.estudio.semestre", set.Level) : Text("curso." + set.StageId, set.Level, string.Empty).Trim();
            string source = career ? T("ui.estudio.fuente.carrera") : T("ui.estudio.fuente." + country.Id);
            return new StudyIntroView(
                subjectId,
                StudySubjectName(set),
                level + " · " + T(unit.Id),
                T(unit.ReadingKey),
                mastery,
                LifeBarView.LevelOf(mastery),
                partners,
                Text("ui.estudio.nota_preguntas", Education.StudyRules.QuestionsPerSession, level, source));
        }

        /// <summary>
        /// Empieza la tarde de estudio (gasta una tarde libre) y muestra la primera pregunta. Con
        /// <paramref name="personId"/> estudia con alguien de su curso; con <paramref name="teacher"/>, con su profe jefe.
        /// </summary>
        public StudyQuestionView StartStudy(string subjectId, int? personId, bool teacher)
        {
            Session.StartStudy(subjectId, personId, teacher);
            return StudyQuestion()!;
        }

        /// <summary>La pregunta que toca en la tarde de estudio que va; null si ya respondió todas o no está estudiando.</summary>
        public StudyQuestionView? StudyQuestion()
        {
            Education.StudySession? study = Session.Study;
            Education.StudyQuestion? question = study?.Current;
            if (study == null || question == null || study.Finished)
            {
                return null;
            }

            int number = study.Answers.Count + 1;
            int mastery = Education.StudyRules.Mastery(Session.World.Player, study.SubjectId) ?? 0;
            return new StudyQuestionView(
                number,
                study.Questions.Count,
                Text("ui.estudio.pregunta_de", number, study.Questions.Count) + " · " + StudyCompany(study),
                T(question.Definition.Id),
                question.Order.Select(i => T(question.Definition.OptionKey(i))).ToList(),
                mastery,
                LifeBarView.LevelOf(mastery));
        }

        /// <summary>Responde la pregunta que va con la alternativa de esa posición y cuenta si acertó y por qué.</summary>
        public StudyAnswerView AnswerStudy(int position)
        {
            Education.StudySession study = Session.Study ?? throw new InvalidOperationException("No está estudiando.");
            Education.StudyQuestion question = study.Current ?? throw new InvalidOperationException("Ya respondió todas las preguntas de la tarde.");
            Education.StudyAnswer answer = Session.AnswerStudy(position);
            World world = Session.World;
            string why = T(question.Definition.WhyKey);
            if (!answer.Correct && study.WithTeacher && Education.SchoolRules.Teacher(world, world.Player) is Character teacher)
            {
                why = Text("ui.estudio.profe_te_explica", Capitalized(TeacherName(teacher))) + " " + why;
            }

            string? partnerLine = null;
            if (study.CompanionId.HasValue && world.TryGetCharacter(study.CompanionId.Value, out Character? mate) && answer.CompanionCorrect.HasValue)
            {
                string key = answer.CompanionCorrect.Value
                    ? (answer.Correct ? "ui.estudio.companero.los_dos" : "ui.estudio.companero.te_explica")
                    : (answer.Correct ? "ui.estudio.companero.le_explicas" : "ui.estudio.companero.ninguno");
                partnerLine = Text(key, mate.FirstName);
            }

            int mastery = Education.StudyRules.Mastery(world.Player, study.SubjectId) ?? 0;
            return new StudyAnswerView(
                answer.Correct,
                answer.Chosen,
                answer.CorrectPosition,
                T(answer.Correct ? "ui.estudio.bien" : "ui.estudio.casi"),
                why,
                partnerLine,
                mastery,
                LifeBarView.LevelOf(mastery),
                answer.MasteryGain,
                study.Current != null);
        }

        /// <summary>
        /// Resuelve con lo que sabes la tarea del momento pendiente (D5b2, la opción en
        /// <see cref="EventView.QuizOption"/>): devuelve la primera de sus tres preguntas.
        /// </summary>
        public StudyQuestionView StartTaskQuiz()
        {
            Session.StartTaskQuiz();
            return TaskQuizQuestion()!;
        }

        /// <summary>La pregunta que toca de la tarea que está resolviendo; null si ya respondió todas o no está resolviendo una.</summary>
        public StudyQuestionView? TaskQuizQuestion()
        {
            Work.WorkQuiz? quiz = Session.TaskQuiz;
            Education.StudyQuestion? question = quiz?.Current;
            if (quiz == null || question == null)
            {
                return null;
            }

            int number = quiz.Answers.Count + 1;
            int performance = Session.World.Player.Job?.Performance ?? 0;
            return new StudyQuestionView(
                number,
                quiz.Questions.Count,
                Text("ui.estudio.pregunta_de", number, quiz.Questions.Count) + " · " + T(quiz.TaskId),
                T(question.Definition.Id),
                question.Order.Select(i => T(question.Definition.OptionKey(i))).ToList(),
                performance,
                LifeBarView.LevelOf(performance));
        }

        /// <summary>Responde la pregunta que va de la tarea y cuenta si acertó y por qué.</summary>
        public StudyAnswerView AnswerTaskQuiz(int position)
        {
            Work.WorkQuiz quiz = Session.TaskQuiz ?? throw new InvalidOperationException("No está resolviendo una tarea.");
            Education.StudyQuestion question = quiz.Current ?? throw new InvalidOperationException("Ya respondió las tres preguntas.");
            Education.StudyAnswer answer = Session.AnswerTaskQuiz(position);
            int performance = Session.World.Player.Job?.Performance ?? 0;
            return new StudyAnswerView(
                answer.Correct,
                answer.Chosen,
                answer.CorrectPosition,
                T(answer.Correct ? "ui.estudio.bien" : "ui.estudio.casi"),
                T(question.Definition.WhyKey),
                null,
                performance,
                LifeBarView.LevelOf(performance),
                0,
                quiz.Current != null);
        }

        /// <summary>Termina las preguntas de la tarea: la tarea sale según los aciertos y el momento queda respondido.</summary>
        public TaskQuizResultView FinishTaskQuiz()
        {
            Work.WorkQuiz quiz = Session.TaskQuiz ?? throw new InvalidOperationException("No está resolviendo una tarea.");
            int correct = quiz.Answers.Count(a => a.Correct);
            string title = T(quiz.TaskId);
            Character player = Session.World.Player;
            Character? boss = Work.WorkRules.Boss(Session.World, player);
            int change = Session.FinishTaskQuiz();
            int performance = player.Job?.Performance ?? 0;
            string verdict = correct >= Work.WorkTaskRules.QuizQuestions ? "ui.tarea.saber.todas"
                : correct == Work.WorkTaskRules.QuizQuestions - 1 ? "ui.tarea.saber.mayoria"
                : correct > 0 ? "ui.tarea.saber.alguna" : "ui.tarea.saber.ninguna";
            return new TaskQuizResultView(
                title,
                Text("ui.tarea.saber.puntaje", correct, quiz.Questions.Count),
                T(verdict),
                change,
                performance,
                T(boss?.Gender == Gender.Male ? "ui.jefa.titulo.m" : "ui.jefa.titulo.f"),
                T(Work.WorkTaskRules.PhraseKey(performance)));
        }

        /// <summary>Termina la tarde de estudio: cuánto subió el ramo, cómo te podría ir en la prueba y lo demás que cambió (boceto D5aFin).</summary>
        public StudyResultView FinishStudy()
        {
            Education.StudySession study = Session.Study ?? throw new InvalidOperationException("No está estudiando.");
            Education.StudyOutcome outcome = Session.FinishStudy();
            World world = Session.World;
            Character player = world.Player;
            CountryDefinition country = Session.Content.GetCountry(player.Residence!.CountryId);
            Character? mate = study.CompanionId.HasValue && world.TryGetCharacter(study.CompanionId.Value, out Character? m) ? m : null;
            string topic = T(study.Unit.Id);
            string title = mate != null ? Text("ui.estudio.titulo_con", topic, mate.FirstName)
                : study.WithTeacher && Education.SchoolRules.Teacher(world, player) is Character teacher ? Text("ui.estudio.titulo_con", topic, TeacherName(teacher))
                : Text("ui.estudio.titulo", topic);
            string masteryText = outcome.MasteryAfter > outcome.MasteryBefore
                ? Text("ui.estudio.subio", outcome.MasteryBefore, outcome.MasteryAfter)
                : Text("ui.estudio.igual", outcome.MasteryAfter);
            Education.SchoolRecord record = player.SchoolRecord!;
            string? testTitle = null;
            string? testText = null;
            if (record.TestPending && record.TestSubjectId == study.SubjectId && country.GradeScale != null)
            {
                testTitle = Text(record.TestMakeup ? "ui.estudio.recuperativa_del" : "ui.estudio.prueba_del", TestDay(country, record));
                double expected = Education.GradeRules.Expected(world, Session.Content, player, country.GradeScale, study.SubjectId, record.TestPreparation);
                testText = Text(player.Stats.Energy < Education.GradeRules.TiredEnergy ? "ui.estudio.te_iria_cansado" : "ui.estudio.te_iria", MarkText(expected));
            }

            var notes = new List<StudyNoteView>();
            for (int i = 0; i < study.Answers.Count && i < study.Questions.Count; i++)
            {
                Education.StudyQuestion asked = study.Questions[i];
                Education.StudyAnswer given = study.Answers[i];
                notes.Add(new StudyNoteView(
                    T(asked.Definition.Id),
                    T(asked.Definition.OptionKey(asked.Order[given.Chosen])),
                    T(asked.Definition.OptionKey(asked.Order[given.CorrectPosition])),
                    given.Correct));
            }

            return new StudyResultView(
                title,
                Text("ui.estudio.correctas", outcome.Correct, outcome.Total),
                outcome.MasteryBefore,
                outcome.MasteryAfter,
                LifeBarView.LevelOf(outcome.MasteryAfter),
                masteryText,
                testTitle,
                testText,
                outcome.Changes.Select(c => Change(c.Key, c.Delta, mate)).ToList(),
                Text("ui.estudio.nota_rinde", player.FirstName),
                FreeTime()!)
            {
                Notes = notes,
                PartnerId = mate?.Id,
            };
        }

        /// <summary>"estudias sola", "con Javiera Soto", "con la profe Carolina".</summary>
        private string StudyCompany(Education.StudySession study)
        {
            World world = Session.World;
            if (study.CompanionId.HasValue && world.TryGetCharacter(study.CompanionId.Value, out Character? mate))
            {
                return Text("ui.estudio.con", mate.FirstName + " " + mate.LastName.Split(' ')[0]);
            }

            if (study.WithTeacher && Education.SchoolRules.Teacher(world, world.Player) is Character teacher)
            {
                return Text("ui.estudio.con", TeacherName(teacher));
            }

            return T(world.Player.Gender == Gender.Female ? "ui.estudio.estudias_sola" : "ui.estudio.estudias_solo");
        }

        /// <summary>"marzo · semana 2": la semana de la prueba anunciada, sin días.</summary>
        private string TestDay(CountryDefinition country, Education.SchoolRecord record)
        {
            var week = new GameDate(record.TestWeek);
            return Text("ui.fecha.dia", WeekOfMonthLabel(week), T("ui.mes." + week.Month));
        }

        /// <summary>"la profe Carolina" o "el profe Juan".</summary>
        private string TeacherName(Character teacher) =>
            Text(teacher.Gender == Gender.Female ? "ui.momento.profe.f" : "ui.momento.profe.m", teacher.FirstName);

        /// <summary>Un nombre dentro de una frase, con minúscula: "Cuenta de ahorro" → "cuenta de ahorro".</summary>
        private static string InSentence(string text) => text.Length == 0 ? text : char.ToLowerInvariant(text[0]) + text.Substring(1);

        private static string Capitalized(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);

        private static string Initials(Character person) =>
            (person.FirstName.Length > 0 ? person.FirstName.Substring(0, 1) : string.Empty)
            + (person.LastName.Length > 0 ? person.LastName.Substring(0, 1) : string.Empty);

        /// <summary>La palabra del dominio: te cuesta, a medias, vas bien, lo dominas.</summary>
        private static string MasteryWord(int mastery) =>
            mastery >= 75 ? "dominas" : mastery >= 60 ? "bien" : mastery >= 40 ? "medias" : "cuesta";

        /// <summary>Cómo se lee un cambio de una acción: "Inteligencia +2", "Energía −3", "La Javiera te quiere más".</summary>
        private ChangeView Change(string key, int delta, Character? person)
        {
            bool good = delta > 0;
            switch (key)
            {
                case "carino":
                    // Tu jefatura no te quiere: te valora.
                    bool boss = person != null && Work.WorkRules.Boss(Session.World, Session.World.Player)?.Id == person.Id;
                    string mood = boss ? "ui.accion.valora_" : "ui.accion.carino_";
                    return new ChangeView(Text(mood + (good ? "sube" : "baja"), person?.FirstName ?? string.Empty), good);
                case "preparar_prueba":
                    return new ChangeView(T("ui.accion.prueba_preparada"), good);
                default:
                    string amount = delta > 0 ? "+" + delta.ToString(CultureInfo.InvariantCulture) : "\u2212" + (-delta).ToString(CultureInfo.InvariantCulture);
                    return new ChangeView(T("ui.barra." + key) + " " + amount, good);
            }
        }

        /// <summary>En qué estás: el curso del colegio, la carrera que estudias o tu pega; vacío si nada.</summary>
        private string RoleLabel(Character player)
        {
            SchoolClassView? cls = SchoolClass();
            if (cls != null)
            {
                return cls.Name;
            }

            if (player.Studies != null)
            {
                return T(player.Studies.CareerId);
            }

            WorkplaceView? work = Workplace(player);
            return work?.Caption ?? string.Empty;
        }

        /// <summary>
        /// Las barras de la vida de la pantalla principal, en su orden, con su porcentaje y su
        /// nivel (verde, amarillo o rojo): Felicidad, Salud, Inteligencia, Apariencia y Energía.
        /// </summary>
        public IReadOnlyList<LifeBarView> LifeBars()
        {
            Stats stats = Session.World.Player.Stats;
            return new List<LifeBarView>
            {
                Bar("felicidad", stats.Happiness),
                Bar("salud", stats.Health),
                Bar("inteligencia", stats.Smarts),
                Bar("apariencia", stats.Looks),
                Bar("energia", stats.Energy),
            };
        }

        private LifeBarView Bar(string id, int value)
        {
            var bar = new LifeBarView(id, Text("ui.barra." + id), value, LifeBarView.LevelOf(value));
            // Desde la última vez que avanzaste; en una partida vieja que todavía no avanza, desde que empezó el mes.
            LifeLedger? ledger = Session.World.Player.Ledger;
            if ((ledger != null && ledger.Before.TryGetValue(id, out int previous)) || Session.World.Player.BarsLastMonth.TryGetValue(id, out previous))
            {
                bar.Previous = previous;
                if (bar.Change != 0)
                {
                    string span = ledger == null ? "mes" : LedgerSpan(ledger);
                    bar.ChangeLabel = Text((bar.Change > 0 ? "ui.barra.cambio.sube." : "ui.barra.cambio.baja.") + span, Math.Abs(bar.Change));
                }
            }

            return bar;
        }

        /// <summary>Responde el evento pendiente con la opción en esa posición de <see cref="EventView.Options"/>.</summary>
        public void Choose(int optionPosition)
        {
            PendingEvent pending = Session.Pending ?? throw new InvalidOperationException("No hay un evento pendiente.");
            if (optionPosition < 0 || optionPosition >= pending.AvailableOptions.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(optionPosition), $"El evento tiene {pending.AvailableOptions.Count} opciones.");
            }

            Session.Choose(pending.AvailableOptions[optionPosition]);
        }

        /// <summary>
        /// Volver al pasado: cargas que quedan y los momentos a los que se puede volver
        /// ahora (fotos del mundo permitidas por <see cref="TimeMachine.CanGoBackTo"/>).
        /// </summary>
        public TimeTravelView TimeTravel()
        {
            TimeMachine machine = Session.TimeMachine;
            // Frente a una decisión no se vuelve al pasado: se decide (ver LifeSession.CanGoBackNow).
            var moments = machine.Snapshots
                .Where(s => Session.CanGoBackNow && machine.CanGoBackTo(s))
                .Select(s => new MomentView(s.Id, s.PlayerAgeInYears, MomentLabel(s), MomentConfirmation(s, machine.Charges)))
                .ToList();
            return new TimeTravelView(machine.Charges, Text("ui.pasado.cargas", machine.Charges), moments);
        }

        /// <summary>
        /// Vuelve al pasado, al momento en esa posición de <see cref="TimeTravelView.Moments"/>.
        /// Gasta una carga. Después conviene pedir el diario completo de nuevo
        /// (<see cref="FullJournal"/>): ese futuro ya no pasó.
        /// </summary>
        public void GoBack(int momentPosition)
        {
            IReadOnlyList<MomentView> moments = TimeTravel().Moments;
            if (momentPosition < 0 || momentPosition >= moments.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(momentPosition), $"Hay {moments.Count} momentos a los que volver.");
            }

            Session.GoBack(moments[momentPosition].SnapshotId);
        }

        /// <summary>Legado: sigue jugando con el hijo en esa posición de <see cref="LifeSnapshot.Heirs"/>.</summary>
        public void ContinueWith(int heirPosition)
        {
            IReadOnlyList<Character> heirs = Session.Heirs;
            if (heirPosition < 0 || heirPosition >= heirs.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(heirPosition), $"Hay {heirs.Count} hijos para elegir.");
            }

            Session.ContinueWith(heirs[heirPosition].Id);
        }

        /// <summary>Si en Pausa se puede terminar esta vida ahora (vivo y sin decisión pendiente).</summary>
        public bool CanEndLife => Session.CanEndLife;

        /// <summary>
        /// Terminar esta vida desde Pausa: muere aquí, sin causa, y la pantalla pasa al legado
        /// (seguir con un hijo) o al final (empezar otra vida); en ambos se puede volver al pasado.
        /// </summary>
        public void EndLife() => Session.EndLife();

        /// <summary>Líneas nuevas del diario desde la última vez que se pidieron.</summary>
        public IReadOnlyList<JournalLine> TakeNewJournal() =>
            Session.TakeNewJournalEntries().Select(Line).ToList();

        /// <summary>El diario completo del jugador actual.</summary>
        public IReadOnlyList<JournalLine> FullJournal() =>
            Session.World.Journal.Where(e => e.CharacterId == Session.World.PlayerId).Select(Line).ToList();

        /// <summary>
        /// El diario de noticias: lo último que salió en el país del jugador (y en su
        /// ciudad), de la más nueva a la más vieja, como mucho <paramref name="max"/>.
        /// </summary>
        public IReadOnlyList<NewsView> News(int max = 12)
        {
            World world = Session.World;
            Residence? residence = world.Player.Residence;
            var views = new List<NewsView>();
            if (residence == null)
            {
                return views;
            }

            for (int i = world.News.Count - 1; i >= 0 && views.Count < max; i--)
            {
                NewsRecord record = world.News[i];
                if (record.CountryId == residence.CountryId && (record.CityId == null || record.CityId == residence.CityId))
                {
                    views.Add(NewsOf(record));
                }
            }

            return views;
        }

        /// <summary>
        /// Las noticias que salieron desde la última vez que se pidieron (para "Lo que
        /// pasó"), de la más vieja a la más nueva, solo las del país y la ciudad del jugador.
        /// </summary>
        public IReadOnlyList<NewsView> TakeNewNews()
        {
            World world = Session.World;
            Residence? residence = world.Player.Residence;
            int from = Math.Min(_newsRead, world.News.Count);
            _newsRead = world.News.Count;
            return world.News.Skip(from)
                .Where(n => residence != null && n.CountryId == residence.CountryId && (n.CityId == null || n.CityId == residence.CityId))
                .Select(NewsOf)
                .ToList();
        }

        private int _newsRead;

        /// <summary>
        /// La carpeta del juzgado: las causas del jugador, primero las abiertas y después
        /// las que terminaron, de la más nueva a la más vieja.
        /// </summary>
        public IReadOnlyList<CourtCaseView> CourtCases()
        {
            World world = Session.World;
            var views = new List<CourtCaseView>();
            foreach (Courts.CourtCase courtCase in world.CourtCases.Where(c => c.OwnerId == world.PlayerId).OrderByDescending(c => c.IsOpen).ThenByDescending(c => c.Id))
            {
                if (!Session.Content.TryGetCourtCase(courtCase.TypeId, out CourtCaseDefinition? definition))
                {
                    continue;
                }

                var stages = new List<CourtStageView>();
                for (int i = 0; i < definition!.Stages.Count; i++)
                {
                    CourtStageDefinition stage = definition.Stages[i];
                    bool done = !courtCase.IsOpen ? i <= courtCase.StageIndex : i < courtCase.StageIndex;
                    stages.Add(new CourtStageView(stage.Id, T(stage.TextKey(definition.Id)), stage.Weeks, done, courtCase.IsOpen && i == courtCase.StageIndex));
                }

                views.Add(new CourtCaseView(
                    courtCase.TypeId,
                    courtCase.Rit,
                    T(definition.Id),
                    T(definition.CourtKey),
                    DateLabel(courtCase.Opened),
                    courtCase.IsOpen,
                    courtCase.Outcome == null ? null : T(definition.OutcomeTextKey(courtCase.Outcome)),
                    stages,
                    courtCase.IsOpen ? world.Date.WeeksSince(courtCase.StageStarted) : 0));
            }

            return views;
        }

        /// <summary>El celular del jugador: si tiene, sus apps y los correos sin leer.</summary>
        public PhoneView Phone()
        {
            Character player = Session.World.Player;
            int unread = player.Mail?.UnreadCount ?? 0;
            var apps = new List<AppView>();
            var installed = new List<string>(player.Phone?.Apps ?? (IReadOnlyList<string>)Array.Empty<string>());

            // Vitrina (parte 2, 13-12-2026): el celular muestra solo lo que bajaste; nada aparece solo.
            // Una app que ya no sirve se esconde: la del banco sin cuenta y Mercado en un país sin bolsa.
            JobPortalDefinition? jobPortal = JobPortalRules.Definition(Session.Content, player);
            PurchaseTermsDefinition? purchase = PurchaseRules.Terms(Session.Content, player);
            installed.RemoveAll(appId =>
                (appId == AppView.BankAppId && player.Account == null)
                || (appId == StockMarketRules.AppId && !StockMarketRules.HasApp(Session.World, Session.Content, player)));
            int vitrinaNew = Devices.AppStoreRules.Suggestions(Session.World, Session.Content, player).Count(s => s.FromLife);

            // Ordenar tu celular (idea 10 de los logos): las apps van en el orden que dejó el jugador;
            // las que llegaron después, al final, en el orden de siempre.
            IReadOnlyList<string> order = player.Phone?.Order ?? (IReadOnlyList<string>)Array.Empty<string>();
            if (order.Count > 0)
            {
                installed = installed
                    .Select((id, i) => new { Id = id, At = IndexOf(order, id), I = i })
                    .OrderBy(a => a.At < 0 ? int.MaxValue : a.At).ThenBy(a => a.I)
                    .Select(a => a.Id).ToList();
            }

            // Descargar apps (idea 7): la primera vez que se mira este celular, lo que tiene cuenta como
            // conocido; lo que llega después sale "Nueva" hasta que la abres.
            // Vitrina no cuenta: en tu primer celular sale "Nueva" con su carta de bienvenida hasta que la abres
            // (apps del celular, PR 1, 27-12-2026).
            if (player.Phone != null && player.Phone.Known == null)
            {
                player.Phone.Know(installed.Where(id => id != Devices.AppStoreRules.AppId));
            }

            IReadOnlyList<string>? known = player.Phone?.Known;
            foreach (string appId in installed)
            {
                int appUnread = appId == AppView.MailAppId ? unread
                    : appId == Devices.ChatSystem.AppId ? player.Chats?.UnreadCount ?? 0
                    : appId == AppView.BankAppId ? player.Account?.UnreadNotices ?? 0
                    : appId == Devices.InstanteSystem.AppId ? (player.Instante?.UnseenLikes ?? 0) + (player.Instante?.Offers.Count ?? 0)
                    : appId == JobCallRules.AppId ? (JobCallRules.CanCallBack(Session.World, player) ? 1 : 0)
                    : appId == Devices.FlechazoRules.AppId ? player.Flechazo?.UnseenMatches ?? 0
                    : appId == Devices.AppStoreRules.AppId ? vitrinaNew
                    : appId == Devices.MiTuboRules.AppId ? Devices.MiTuboRules.NewVideos(Session.World, player) + Devices.MiTuboAfterRules.Unseen(player)
                    : 0;
                // Las apps que cambian por país llevan su marca, para su logo (07-12-2026). La del banco
                // lleva el nombre de tu banco bajo el ícono ("Tapp"), como en un celular de verdad.
                string brand = appId == AppView.BankAppId ? player.Account?.BankId ?? string.Empty
                    : jobPortal != null && appId == jobPortal.AppId ? jobPortal.Brand
                    : purchase != null && appId == purchase.AppId ? purchase.Brand
                    : string.Empty;
                string name = appId == AppView.BankAppId && brand.Length > 0 ? T(brand) : T(appId);
                apps.Add(new AppView(appId, name, appUnread, brand)
                {
                    // El timbre ATRASADA sobre el ícono del banco (idea 6 de los logos, 07-12-2026).
                    Late = appId == AppView.BankAppId && CreditScoreRules.MonthsLate(player) > 0,
                    IsNew = known != null && !known.Contains(appId),
                });
            }

            return new PhoneView(player.Phone != null, player.Mail != null, unread, apps, player.Chats?.UnreadCount ?? 0);
        }

        /// <summary>
        /// Ordenar tu celular (idea 10 de los logos, aprobada por Isaias el 07-12-2026): cambia de lugar
        /// dos apps, como al moverlas en la pantalla de inicio. Las primeras cuatro van al dock, abajo.
        /// Sin celular, o si alguna no está, no pasa nada.
        /// </summary>
        public void SwapApps(string first, string second)
        {
            Devices.Phone? phone = Session.World.Player.Phone;
            List<string> ids = Phone().Apps.Select(a => a.AppId).ToList();
            int a = ids.IndexOf(first);
            int b = ids.IndexOf(second);
            if (phone == null || a < 0 || b < 0 || a == b)
            {
                return;
            }

            ids[a] = second;
            ids[b] = first;
            // Las que el jugador ya había ordenado y ahora no se ven (el portal, que solo está mientras
            // buscas trabajo) guardan su lugar al final.
            phone.SetOrder(ids.Concat(phone.Order.Where(id => !ids.Contains(id))).ToList());
        }

        /// <summary>Abriste una app (idea 7 de los logos): deja de verse "Nueva".</summary>
        public void OpenedApp(string appId) => Session.World.Player.Phone?.Know(new[] { appId });

        private static int IndexOf(IReadOnlyList<string> list, string value)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == value)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>
        /// Tu dinero (docs/diseno-app.md): lo que tienes, la cartola del último mes y lo que debes.
        /// Solo se lee lo que el núcleo ya cobró y pagó (la liquidación, los gastos del mes y las
        /// cuotas de las deudas); nada se calcula aparte ni se inventa.
        /// </summary>
        public MoneyView Money()
        {
            Character player = Session.World.Player;
            decimal net = player.Job != null && player.LastPayslip != null ? Math.Max(0, player.LastPayslip.Net) : 0;
            var lines = new List<MoneyLineView>();
            if (net > 0)
            {
                lines.Add(new MoneyLineView("ui.dinero.sueldo", T("ui.dinero.sueldo"), "+" + MoneyLabel(net), true, string.Empty));
            }

            foreach (PayslipLine line in player.LastExpenses.Where(l => l.Amount < 0))
            {
                // Plata que recibió en el mes (la pensión de alimentos que le pagan).
                lines.Add(new MoneyLineView(line.Id, T(line.Id), "+" + MoneyLabel(-line.Amount), true, string.Empty));
            }

            decimal spent = 0;
            foreach (PayslipLine line in player.LastExpenses)
            {
                if (line.Amount > 0)
                {
                    lines.Add(Outgoing(line.Id, T(line.Id), line.Amount, net));
                    spent += line.Amount;
                }
            }

            if (player.LastDebtPayment > 0)
            {
                lines.Add(Outgoing("ui.dinero.cuotas", T("ui.dinero.cuotas"), player.LastDebtPayment, net));
                spent += player.LastDebtPayment;
            }

            var debts = player.Debts
                .Where(d => d.Balance > 0)
                .Select(d => new MoneyLineView(d.TypeId, T(d.TypeId), MoneyLabel(d.Balance), false, d.MonthsLate > 0 ? Text("ui.dinero.atrasada", d.MonthsLate) : string.Empty))
                .ToList();

            var view = new MoneyView(
                MoneyLabel(player.Money),
                lines,
                spent > 0 ? "-" + MoneyLabel(spent) : string.Empty,
                MonthInSalary(spent, net),
                debts);
            DressMoney(view, player, net, spent);
            PlanMoney(view, player, spent);
            return view;
        }

        /// <summary>
        /// Tu banco (D6-1b): la cuenta, la cartola mes a mes (del más nuevo al más viejo) y lo que
        /// tienes en el Seguro de Cesantía. Null si todavía manejas efectivo.
        /// </summary>
        public BankView? Bank()
        {
            Character player = Session.World.Player;
            Economy.BankAccount? account = player.Account;
            if (account == null)
            {
                return null;
            }

            Content.BankDefinition? bank = Economy.BankRules.BankOf(Session.Content, player);
            var months = new List<BankMonthView>();
            ISet<string> changeable = ChangeableGroups();
            foreach (IGrouping<int, Economy.BankMovement> month in account.Movements
                .Reverse()
                .GroupBy(m => (m.Date.Year * 100) + m.Date.Month))
            {
                Economy.BankMovement first = month.First();
                decimal income = month.Where(m => m.Amount > 0).Sum(m => m.Amount);
                decimal outgoing = -month.Where(m => m.Amount < 0).Sum(m => m.Amount);
                months.Add(new BankMonthView(
                    Capitalized(T("ui.mes." + first.Date.Month)) + " · " + Text("ui.cabecera.ano", first.Date.Year),
                    income > 0 ? "+" + MoneyLabel(income) : string.Empty,
                    outgoing > 0 ? "-" + MoneyLabel(outgoing) : string.Empty,
                    month.Select(MovementLine).ToList())
                {
                    InShare = (float)(income / Math.Max(1m, Math.Max(income, outgoing))),
                    OutShare = (float)(outgoing / Math.Max(1m, Math.Max(income, outgoing))),
                    Groups = StatementGroupsOf(month, changeable),
                });
            }

            // Lo que te entró en el año: cada causa con su total, de la más grande a la más chica.
            int yearAgo = Session.World.Date.TotalWeeks - GameDate.WeeksPerYear;
            var year = account.Movements
                .Where(m => m.Amount > 0 && m.Date.TotalWeeks > yearAgo && !NotIncome.Contains(m.Id))
                .GroupBy(m => MovementLine(m).Label)
                .Select(g => (Label: g.Key, Id: g.First().Id, Total: g.Sum(m => m.Amount)))
                .OrderByDescending(g => g.Total)
                .ToList();
            decimal yearTotal = year.Sum(g => g.Total);

            double index = Session.World.EconomyOf(player.Residence?.CountryId ?? string.Empty)?.PriceIndex ?? 1;
            decimal fund = PayrollCalculator.ToToday(player.UnemploymentFund, index);
            var view = new BankView(
                bank?.Kind ?? string.Empty,
                BankInitials(T(account.BankId)),
                T(account.BankId),
                bank == null ? string.Empty : T(bank.AccountKind),
                Text("ui.banco.abierta", WeekOfMonthLabel(account.Opened), T("ui.mes." + account.Opened.Month), account.Opened.Year),
                BalanceOf(player.Money),
                months,
                fund > 0 ? MoneyLabel(fund) : string.Empty,
                year.Select(g => new MoneyLineView(g.Id, g.Label, "+" + MoneyLabel(g.Total), true, string.Empty)).ToList(),
                yearTotal > 0 ? "+" + MoneyLabel(yearTotal) : string.Empty);

            // La tarjeta de arriba (D15-3h3): tu nombre, tu tarjeta de crédito con su nivel y si está bloqueada.
            view.BankId = account.BankId;
            view.HolderName = player.FirstName + " " + player.LastName;
            Content.CreditCardsDefinition? cards = Economy.BankRules.BanksFor(Session.Content, player)?.Cards;
            Content.CreditCardDefinition? card = account.Card == null ? null : cards?.Card(account.Card);
            if (account.Card != null)
            {
                view.CardName = T(account.Card);
                view.CardTier = card == null ? 0 : cards!.Cards.IndexOf(card);
                view.CardBlocked = Economy.CreditCardRules.Blocked(player);
            }

            view.Doors = BankDoors(player, months);
            view.Actions = BankActions(player, account, months);
            view.Highlight = BankHighlight(player, account);
            return view;
        }

        /// <summary>
        /// Las puertas del banco (D15-3h3), cada una con un dato de hoy: lo que entró y salió, la
        /// cartola, el puntaje, lo que debes y tu ahorro. Solo las que tu país y tu banco tienen.
        /// </summary>
        private List<BankDoorView> BankDoors(Character player, IReadOnlyList<BankMonthView> months)
        {
            var doors = new List<BankDoorView>();

            IncomeView income = Income();
            MoneyView money = Money();
            var moved = new List<string>();
            if (income.TotalLabel.Length > 0)
            {
                moved.Add(Text("ui.banco.puerta.entro", income.TotalLabel));
            }

            if (money.SpentLabel.Length > 0)
            {
                moved.Add(Text("ui.banco.puerta.salio", money.SpentLabel));
            }

            doors.Add(new BankDoorView(BankDoorView.Movements, T("ui.banco.puerta.movimientos"),
                moved.Count > 0 ? string.Join(" · ", moved) : T("ui.banco.puerta.sin_movimientos"), false));

            doors.Add(new BankDoorView(BankDoorView.Statement, T("ui.banco.cartola"),
                months.Count > 0 ? Text(months[0].Lines.Count == 1 ? "ui.banco.puerta.cartola_dato_uno" : "ui.banco.puerta.cartola_dato", months[0].Title, months[0].Lines.Count) : T("ui.banco.puerta.sin_movimientos"), false));

            CreditScoreView? score = CreditScore();
            if (score != null)
            {
                // En el registro de morosos lo dice con su nombre ("en DICOM"), no solo con el rojo.
                string? registry = player.Delinquent && player.Residence != null ? Session.Content.GetCountry(player.Residence.CountryId).Economy?.Banks?.Score?.Registry : null;
                string fact = score.Score + " · " + score.Phrase + (registry != null ? " · " + Text("ui.banco.puerta.en_registro", T(registry)) : string.Empty);
                doors.Add(new BankDoorView(BankDoorView.Score, T("ui.puntaje.titulo"), fact, score.Band == 0 || player.Delinquent));
            }

            if (Loan() != null || Cards() != null)
            {
                decimal owed = player.Debts.Where(d => d.Balance > 0).Sum(d => d.Balance);
                bool late = player.Debts.Any(d => d.Balance > 0 && d.MonthsLate > 0);
                string fact = late ? Text("ui.banco.puerta.debes_atrasado", MoneyLabel(owed))
                    : owed > 0 ? Text("ui.banco.puerta.debes", MoneyLabel(owed))
                    : T("ui.banco.puerta.sin_deudas");
                if (player.Account?.Card != null)
                {
                    fact += " · " + Text("ui.banco.puerta.tarjeta", T(player.Account.Card));
                }

                doors.Add(new BankDoorView(BankDoorView.Credit, T("ui.banco.puerta.credito"), fact, late || player.Delinquent));
            }

            if (DividendDoor(player) is BankDoorView dividend)
            {
                doors.Add(dividend);
            }

            SavingsView? savings = Savings();
            if (savings != null)
            {
                doors.Add(new BankDoorView(BankDoorView.Savings, T("ui.banco.ahorro"), savings.TotalLabel, false));
            }

            return doors;
        }

        /// <summary>Los grupos de tu presupuesto, en el orden en que se muestran (D6-3b).</summary>
        public static readonly string[] BudgetGroups = { "casa", "comida", "moverte", "tu", "otros", "ahorro" };

        /// <summary>
        /// Tu presupuesto (D6-3b): en qué se va tu sueldo cada mes, por grupos (casa, comida,
        /// moverte, tú y lo demás), con lo que pagas hoy en cada gasto y, en los que se cambian
        /// aquí, sus opciones con lo que ganas y lo que pierdes con cada una. Los montos son los
        /// que de verdad se cobran (ver Economy.ExpenseSystem). Null antes de la edad en que pagas
        /// tus gastos, o si tu país no tiene gastos.
        /// </summary>
        public BudgetView? Budget()
        {
            World world = Session.World;
            Character player = world.Player;
            ExpensesDefinition? rules = player.Residence == null ? null : Session.Content.GetCountry(player.Residence.CountryId).Economy?.Expenses;
            CountryEconomy? economy = player.Residence == null ? null : world.EconomyOf(player.Residence.CountryId);
            if (rules == null || economy == null || player.AgeInYears(world.Date) < rules.FromAge)
            {
                return null;
            }

            double index = economy.PriceIndex;
            var scope = new EventScope(world, Session.Content, player, null, readOnly: true);
            var groups = BudgetGroups.ToDictionary(g => g, g => new List<BudgetItemView>());
            var spentBy = BudgetGroups.ToDictionary(g => g, g => 0m);
            decimal income = player.Job != null && player.LastPayslip != null ? player.LastPayslip.Net : 0;
            decimal total = 0;

            decimal rent = ExpenseSystem.RentShare(world, Session.Content, player, index);
            if (player.Lease != null && rent > 0)
            {
                groups["casa"].Add(new BudgetItemView(player.Lease.TypeId, T(player.Lease.TypeId), MoneyLabel(rent), T("ui.presupuesto.arriendo_nota"), Array.Empty<BudgetOptionView>()));
                total += rent;
                spentBy["casa"] += rent;
            }

            // El dividendo de su casa (D7b-2a-3), con sus seguros: sale solo cada mes.
            decimal dividend = HomeKeysRules.Dividend(world, Session.Content, player);
            if (dividend > 0)
            {
                groups["casa"].Add(new BudgetItemView(HomeKeysRules.Mortgage(Session.Content, player)!.TypeId, T("ui.tramites.dividendo"), MoneyLabel(dividend),
                    T("ui.presupuesto.dividendo_nota"), Array.Empty<BudgetOptionView>()));
                total += dividend;
                spentBy["casa"] += dividend;
            }

            decimal commonFees = ExpenseSystem.CommonFeesShare(world, player, index);
            if (commonFees > 0)
            {
                groups["casa"].Add(new BudgetItemView(ExpenseSystem.CommonFeesLine, T(ExpenseSystem.CommonFeesLine), MoneyLabel(commonFees), T("ui.presupuesto.gastos_comunes_nota"), Array.Empty<BudgetOptionView>()));
                total += commonFees;
                spentBy["casa"] += commonFees;
            }

            GroceriesDefinition? groceries = GroceryRules.RulesFor(Session.Content, player);
            if (groceries != null && player.HasFlag(HousingRules.LivesOnOwnFlag))
            {
                var prices = groceries.Baskets.ToDictionary(b => b.Id, b => ExpenseSystem.GroceryShare(world, Session.Content, player, b.Id, index));
                string? chosen = player.GroceryBasketId != null && prices.ContainsKey(player.GroceryBasketId) ? player.GroceryBasketId : null;
                groups["comida"].Add(BudgetItem(GroceryItemId, T("ui.presupuesto.super"), groceries.Baskets.Select(b => b.Id).ToList(), prices, chosen, income, groceries.Icon));
                total += chosen == null ? 0 : prices[chosen];
                spentBy["comida"] += chosen == null ? 0 : prices[chosen];
            }

            foreach (ServiceDefinition service in ServiceRules.ServicesFor(Session.Content, player))
            {
                if (!ExpenseSystem.IsCharged(service, scope))
                {
                    continue;
                }

                var prices = service.Options.ToDictionary(o => o.Id, o => ExpenseSystem.ServiceFee(world, player, service, o.Id, scope, index));
                string? chosen = player.Services.TryGetValue(service.Id, out string? id) && prices.ContainsKey(id) ? id : null;
                decimal fee = chosen == null ? 0 : prices[chosen];
                if (service.BudgetGroup != null)
                {
                    groups[service.BudgetGroup].Add(BudgetItem(service.Id, T(service.Id), service.Options.Select(o => o.Id).ToList(), prices, chosen, income, service.Icon));
                }
                else if (fee > 0)
                {
                    // Lo que se cambia en otra parte (el colegio de los hijos, el arancel): aquí solo se ve.
                    groups["otros"].Add(new BudgetItemView(service.Id, T(chosen!), MoneyLabel(fee), T("ui.presupuesto.otra_parte"), Array.Empty<BudgetOptionView>()));
                }

                total += fee;
                spentBy[service.BudgetGroup ?? "otros"] += fee;
            }

            // Lo que apartas del sueldo apenas llega (D6-3c) no se gasta, pero tampoco te queda
            // para el mes: se ve aparte y se resta de lo que te queda.
            double asideRate = player.Account?.AsideRate ?? 0;
            decimal aside = Math.Round(income * (decimal)asideRate, MidpointRounding.AwayFromZero);
            if (aside > 0)
            {
                groups["ahorro"].Add(new BudgetItemView(AsideItemId, Text("ui.presupuesto.apartado", Percent(asideRate)), MoneyLabel(aside), T("ui.presupuesto.apartado_nota"), Array.Empty<BudgetOptionView>()));
            }

            spentBy["ahorro"] = aside;
            decimal left = income - total - aside;
            var view = new BudgetView(
                income > 0 ? Text("ui.presupuesto.sueldo", MoneyLabel(income)) : string.Empty,
                income > 0 ? (int)Math.Round(total * 100 / income, MidpointRounding.AwayFromZero) : -1,
                left < 0 ? "-" + MoneyLabel(-left) : MoneyLabel(left),
                left < 0,
                BudgetGroups.Where(g => groups[g].Count > 0)
                    .Select(g => new BudgetGroupView(T("ui.presupuesto.grupo." + g), groups[g]) { Id = g, AmountLabel = spentBy[g] > 0 ? MoneyLabel(spentBy[g]) : string.Empty })
                    .ToList());
            view.Spent = total + aside;
            DressBudget(view, spentBy, income, left);
            return view;
        }

        // ---------- Dónde vives (D7a-3) ----------

        /// <summary>
        /// El mapa de la ciudad para buscar dónde vivir (D7a-3, boceto 1): las comunas de tu ciudad
        /// con su clase y el arriendo más barato de sus avisos de este mes, de la más cara a la más
        /// barata. Null si eres menor de edad o tu país todavía no tiene avisos.
        /// </summary>
        public CityMapView? HousingSearch()
        {
            World world = Session.World;
            Character player = world.Player;
            IReadOnlyList<CommuneDefinition> communes = ListingRules.MapCommunes(Session.Content, player);
            if (communes.Count == 0 || player.AgeInYears(world.Date) < CustodyRules.AdultAge)
            {
                return null;
            }

            CityDefinition? city = ListingRules.CityOf(Session.Content, player, communes[0].Id);
            var rows = new List<(decimal Cheapest, CommuneRowView Row)>();
            foreach (CommuneDefinition commune in communes)
            {
                IReadOnlyList<RentalListing> listings = ListingRules.Listings(world, Session.Content, player, commune.Id);
                decimal cheapest = listings.Count == 0 ? 0 : listings.Min(l => ListingRules.Today(world, player, l.BaseRent));
                rows.Add((cheapest, new CommuneRowView(
                    commune.Id,
                    T(commune.Id),
                    T("ui.vivienda.clase." + commune.Class),
                    commune.Class ?? string.Empty,
                    listings.Count == 0 ? string.Empty : Text("ui.vivienda.desde", MoneyLabel(cheapest)),
                    player.Residence?.CommuneId == commune.Id)));
            }

            return new CityMapView(
                Text("ui.vivienda.buscar", city == null ? string.Empty : T(city.Id)),
                rows.OrderByDescending(r => r.Cheapest).Select(r => r.Row).ToList(),
                city?.Id ?? string.Empty);
        }

        /// <summary>La ficha de una comuna (D7a-3, boceto 2): el viaje a tu pega y sus arriendos. Null si no está en el mapa.</summary>
        public CommuneProfileView? CommuneProfile(string communeId)
        {
            World world = Session.World;
            Character player = world.Player;
            CommuneDefinition? commune = ListingRules.Commune(Session.Content, player, communeId);
            if (commune == null || commune.Class == null)
            {
                return null;
            }

            IReadOnlyList<RentalListing> listings = ListingRules.Listings(world, Session.Content, player, communeId);
            string commute = commune.CommuteMinutes > 0
                ? Text("ui.vivienda.traslado", commune.CommuteHow == null ? string.Empty : T(commune.CommuteHow), commune.CommuteMinutes)
                : string.Empty;
            bool travels = player.Job != null || player.Studies != null;
            string note = !travels ? string.Empty
                : commune.CommuteAfternoons == 0 ? T("ui.vivienda.traslado_sin_tardes")
                : Text(commune.CommuteAfternoons == 1 ? "ui.vivienda.traslado_tarde" : "ui.vivienda.traslado_tardes", commune.CommuteAfternoons);
            string range = listings.Count == 0 ? string.Empty
                : Text("ui.vivienda.rango", MoneyLabel(listings.Min(l => ListingRules.Today(world, player, l.BaseRent))), MoneyLabel(listings.Max(l => ListingRules.Today(world, player, l.BaseRent))));
            return new CommuneProfileView(
                commune.Id,
                T(commune.Id),
                T("ui.vivienda.clase." + commune.Class),
                commute,
                note,
                Text("ui.vivienda.avisos_resumen", listings.Select(l => l.TypeId).Distinct().Count(), listings.Count),
                range,
                player.Residence?.CommuneId == commune.Id,
                listings.Count == 0 ? string.Empty : MoneyLabel(listings.Min(l => ListingRules.Today(world, player, l.BaseRent))),
                CommuneFacts(commune.Facts));
        }

        /// <summary>Los datos reales de la ficha de una comuna (D7a-5b), cada uno con su año. Lo que no se sabe no sale.</summary>
        private IReadOnlyList<ProfileRowView> CommuneFacts(CommuneFactsDefinition? facts)
        {
            var rows = new List<ProfileRowView>();
            if (facts == null)
            {
                return rows;
            }

            if (facts.CrimeReportsPer100k is double crime)
            {
                rows.Add(new ProfileRowView("delitos", T("ui.vivienda.ficha.delitos"), Text("ui.vivienda.ficha.delitos_valor", Number(crime)), Text("ui.vivienda.ficha.delitos_nota", facts.CrimeReportsYear ?? 0)));
            }

            int? schools = facts.PublicSchools + facts.SubsidizedSchools + facts.PrivateSchools;
            if (schools != null)
            {
                rows.Add(new ProfileRowView("colegios", T("ui.vivienda.ficha.colegios"), Number(schools.Value),
                    Text("ui.vivienda.ficha.colegios_nota", facts.PublicSchools ?? 0, facts.SubsidizedSchools ?? 0, facts.PrivateSchools ?? 0, facts.SchoolsYear ?? 0)));
            }

            if (facts.Clinics is int clinics)
            {
                rows.Add(new ProfileRowView("consultorios", T("ui.vivienda.ficha.consultorios"), Number(clinics), Text("ui.vivienda.ficha.consultorios_nota", facts.ClinicsYear ?? 0)));
            }

            return rows;
        }

        /// <summary>Un número entero con el separador de miles del idioma ("1.612").</summary>
        private string Number(double value)
        {
            var format = new NumberFormatInfo { NumberGroupSeparator = T("ui.separador_miles"), NumberDecimalDigits = 0 };
            return Math.Round(value, 0, MidpointRounding.AwayFromZero).ToString("N0", format);
        }

        /// <summary>
        /// Los avisos de este mes en una comuna (D7a-3, boceto 3 A), del más barato al más caro. El
        /// filtro es "todos", "pieza", "departamento", "casa" (por la forma) o "alcanza" (los que te
        /// arriendan solo hoy).
        /// </summary>
        public IReadOnlyList<ListingRowView> Listings(string communeId, string filter = "todos")
        {
            World world = Session.World;
            Character player = world.Player;
            var rows = new List<ListingRowView>();
            foreach (RentalListing listing in ListingRules.Listings(world, Session.Content, player, communeId))
            {
                string form = HousingRules.FormOf(Session.Content, player, listing.TypeId);
                ListingRules.Refusal why = ListingRules.Why(world, Session.Content, player, listing, null);
                bool affordable = why == ListingRules.Refusal.None;
                if ((filter == "alcanza" && !affordable) || (filter != "todos" && filter != "alcanza" && form != "vivienda." + filter))
                {
                    continue;
                }

                string fees = listing.BaseCommonFees > 0 ? Text("ui.vivienda.mas_gastos_comunes", MoneyLabel(ListingRules.Today(world, player, listing.BaseCommonFees))) : string.Empty;
                string by = T(listing.ByAgency ? "ui.vivienda.corredora" : "ui.vivienda.dueno");
                rows.Add(new ListingRowView(
                    listing.Id,
                    listing.TypeId,
                    form,
                    T(listing.TypeId + ".titulo"),
                    ListingDetails(player, listing, withExtras: false),
                    fees.Length == 0 ? by : fees + " · " + by,
                    MoneyLabel(ListingRules.Today(world, player, listing.BaseRent)),
                    affordable,
                    affordable ? string.Empty : ShortRefusal(player, listing, why),
                    HousingClass(player, listing.TypeId)));
            }

            return rows;
        }

        /// <summary>El aviso abierto (D7a-3, boceto 4): lo que cuesta, lo que te piden y, si no te lo arriendan solo, las salidas reales.</summary>
        public ListingDetailView? Listing(string listingId)
        {
            World world = Session.World;
            Character player = world.Player;
            RentalListing? listing = ListingRules.Find(world, Session.Content, player, listingId);
            if (listing == null)
            {
                return null;
            }

            RentalTermsDefinition terms = HousingRules.RulesFor(Session.Content, player)!.Terms!;
            EntryCost cost = ListingRules.CostToEnter(world, Session.Content, player, listing);
            decimal needed = ListingRules.IncomeNeeded(world, Session.Content, player, listing);
            double times = listing.ByAgency ? terms.IncomeTimes : terms.OwnerIncomeTimes;
            var requirements = new List<RequirementView>();
            foreach (KeyValuePair<ListingRules.Requirement, bool> requirement in ListingRules.Check(world, Session.Content, player, listing, null))
            {
                string label;
                switch (requirement.Key)
                {
                    case ListingRules.Requirement.Documents:
                        label = listing.ByAgency ? Text("ui.vivienda.pide.papeles", terms.MonthsInJob) : T("ui.vivienda.pide.ingreso");
                        break;
                    case ListingRules.Requirement.Income:
                        label = Text("ui.vivienda.pide.renta", times.ToString("0.#", CultureInfo.InvariantCulture), MoneyLabel(needed), MoneyLabel(ListingRules.NetIncome(player)));
                        break;
                    case ListingRules.Requirement.Registry:
                        label = T(listing.ByAgency ? "ui.vivienda.pide.dicom" : "ui.vivienda.pide.dicom_dueno");
                        break;
                    default:
                        label = Text("ui.vivienda.pide.entrada", MoneyLabel(cost.Total));
                        break;
                }

                requirements.Add(new RequirementView(label, requirement.Value));
            }

            ListingRules.Refusal why = ListingRules.Why(world, Session.Content, player, listing, null);
            var outs = new List<HousingOutView>();
            if (why == ListingRules.Refusal.Income || why == ListingRules.Refusal.Documents)
            {
                foreach (Character parent in ListingRules.GuarantorCandidates(world, player))
                {
                    string relation = ContactRelation(player, parent);
                    bool accepts = ListingRules.AcceptsToGuarantee(Session.Content, parent, player);
                    outs.Add(new HousingOutView("aval", parent.Id, Text("ui.vivienda.salida.aval", relation.ToLowerInvariant()),
                        Text(accepts ? "ui.vivienda.salida.aval_si" : "ui.vivienda.salida.aval_no", MoneyLabel(ListingRules.HouseholdIncome(world, Session.Content, parent)))));
                }

                if (RoommateRules.MaxRoommates(Session.Content, player, listing.TypeId) > 0)
                {
                    outs.Add(new HousingOutView("roomie", null, T("ui.vivienda.salida.roomie"), Text("ui.vivienda.salida.roomie_nota", MoneyLabel(Math.Max(0, needed - ListingRules.NetIncome(player))))));
                }
            }

            if (listing.ByAgency && why != ListingRules.Refusal.None && why != ListingRules.Refusal.Money && why != ListingRules.Refusal.Minor)
            {
                outs.Add(new HousingOutView("dueno", null, T("ui.vivienda.salida.dueno"), T("ui.vivienda.salida.dueno_nota")));
            }

            string commune = T(listing.CommuneId);
            return new ListingDetailView(
                listing.Id,
                listing.TypeId,
                HousingRules.FormOf(Session.Content, player, listing.TypeId),
                T(listing.TypeId + ".titulo") + " · " + commune,
                ListingDetails(player, listing, withExtras: true),
                MoneyLabel(ListingRules.Today(world, player, listing.BaseRent)),
                listing.BaseCommonFees > 0 ? MoneyLabel(ListingRules.Today(world, player, listing.BaseCommonFees)) : string.Empty,
                MoneyLabel(cost.Total),
                T(cost.AgencyFee > 0 ? "ui.vivienda.entrada_corredora" : "ui.vivienda.entrada_dueno"),
                T(listing.ByAgency ? "ui.vivienda.lo_publica_corredora" : "ui.vivienda.lo_publica_dueno"),
                requirements,
                why == ListingRules.Refusal.None,
                outs,
                HousingClass(player, listing.TypeId),
                ListingRules.Visited(world, player, listing),
                FreeTimeRules.Left(world, Session.Content, player));
        }

        /// <summary>
        /// Postulas a un aviso (D7a-3): solo, con un aval o con roomies que firman contigo. Si te lo
        /// arriendan, pagas la entrada y te mudas.
        /// </summary>
        public HousingAnswerView RentListing(string listingId, int? guarantorId = null, IReadOnlyList<int>? coTenantIds = null)
        {
            World world = Session.World;
            Character player = world.Player;
            Character? guarantor = guarantorId.HasValue && world.TryGetCharacter(guarantorId.Value, out Character? g) ? g : null;
            var others = new List<Character>();
            foreach (int id in coTenantIds ?? Array.Empty<int>())
            {
                if (world.TryGetCharacter(id, out Character? other))
                {
                    others.Add(other);
                }
            }

            RentalListing? listing = ListingRules.Find(world, Session.Content, player, listingId);
            EntryCost? cost = listing == null ? null : ListingRules.CostToEnter(world, Session.Content, player, listing);
            decimal part = listing == null ? 0 : ListingRules.EntryPart(world, Session.Content, player, listing, others.Count);
            ListingRules.Refusal why = ListingRules.Rent(world, Session.Content, player, listingId, guarantor, others);
            if (why == ListingRules.Refusal.None)
            {
                return new HousingAnswerView(true, T("ui.vivienda.respuesta.si"), Text("ui.vivienda.respuesta.si_nota", MoneyLabel(part), T(listing!.CommuneId)));
            }

            string reason = listing == null ? T("ui.vivienda.rechazo.no_esta") : Refusal(player, listing, why);
            return new HousingAnswerView(false, T("ui.vivienda.respuesta.no"), reason);
        }

        /// <summary>
        /// Con quién vivir (D7a-3, boceto 5): tus roomies, tu gente que podría venirse (con lo que te
        /// diría) y el aviso de "busco roomie". Null si no arriendas.
        /// </summary>
        public RoommatesView? Roommates()
        {
            World world = Session.World;
            Character player = world.Player;
            Lease? lease = player.Lease;
            if (lease == null)
            {
                return null;
            }

            int max = RoommateRules.MaxRoommates(Session.Content, player, lease.TypeId);
            IReadOnlyList<Character> current = HousingRules.Roommates(world, player);
            int free = Math.Max(0, max - current.Count);
            double index = world.EconomyOf(player.Residence!.CountryId)?.PriceIndex ?? 1;
            decimal share = ExpenseSystem.RentShare(world, Session.Content, player, index) + ExpenseSystem.CommonFeesShare(world, player, index);
            var currentRows = current.Select(r => new RoommateRowView(r.Id, RoommateName(player, r), RoommateLine(r), string.Empty, true)).ToList();
            var candidates = new List<RoommateRowView>();
            foreach (Character person in RoommateRules.Candidates(world, player))
            {
                RoommateRules.Refusal why = RoommateRules.Why(world, Session.Content, player, person);
                candidates.Add(new RoommateRowView(person.Id, RoommateName(player, person), RoommateLine(person), T("ui.roomies.dice." + RoommateAnswerKey(why)), why == RoommateRules.Refusal.None));
            }

            var applicants = RoommateRules.Applicants(world, player)
                .Select(a =>
                {
                    RoommateRules.Refusal why = RoommateRules.WhyApplicant(world, Session.Content, player, a);
                    return new RoommateRowView(a.Id, FullName(a) + " · " + AgeLabel(a, world.Date), RoommateLine(a), T("ui.roomies.dice." + RoommateAnswerKey(why)), why == RoommateRules.Refusal.None);
                })
                .ToList();
            string adNote = lease.RoommateAdWeek != null ? T("ui.roomies.aviso_esperando")
                : applicants.Count > 0 ? Text("ui.roomies.aviso_respuestas", applicants.Count)
                : T("ui.roomies.aviso_nota");
            return new RoommatesView(
                T(lease.TypeId + ".titulo") + " · " + T(lease.CommuneId),
                max == 0 ? T("ui.roomies.sin_piezas") : free == 0 ? T("ui.roomies.sin_pieza_libre") : Text(free == 1 ? "ui.roomies.pieza_libre" : "ui.roomies.piezas_libres", free),
                Text("ui.roomies.tu_parte", MoneyLabel(share)),
                currentRows,
                candidates,
                applicants,
                free > 0 && lease.RoommateAdWeek == null,
                adNote,
                MoneyLabel(share));
        }

        /// <summary>Le pides a alguien que conoces que se venga a vivir contigo (D7a-3).</summary>
        public HousingAnswerView InviteRoommate(int personId)
        {
            World world = Session.World;
            Character player = world.Player;
            if (!world.TryGetCharacter(personId, out Character? person))
            {
                return new HousingAnswerView(false, T("ui.roomies.respuesta.no"), T("ui.roomies.dice.no_puede"));
            }

            RoommateRules.Refusal why = RoommateRules.Invite(world, Session.Content, player, person);
            return why == RoommateRules.Refusal.None
                ? new HousingAnswerView(true, Text("ui.roomies.respuesta.si", person.FirstName), T("ui.roomies.respuesta.si_nota"))
                : new HousingAnswerView(false, Text("ui.roomies.respuesta.no_nombre", person.FirstName), T("ui.roomies.dice." + RoommateAnswerKey(why)));
        }

        /// <summary>Eliges a alguien que respondió tu aviso de "busco roomie" (D7a-3).</summary>
        public HousingAnswerView AcceptRoommateApplicant(int personId)
        {
            World world = Session.World;
            Character player = world.Player;
            if (!world.TryGetCharacter(personId, out Character? person))
            {
                return new HousingAnswerView(false, T("ui.roomies.respuesta.no"), T("ui.roomies.dice.no_puede"));
            }

            RoommateRules.Refusal why = RoommateRules.AcceptApplicant(world, Session.Content, player, person);
            return why == RoommateRules.Refusal.None
                ? new HousingAnswerView(true, Text("ui.roomies.respuesta.si", person.FirstName), T("ui.roomies.respuesta.si_nota"))
                : new HousingAnswerView(false, Text("ui.roomies.respuesta.no_nombre", person.FirstName), T("ui.roomies.dice." + RoommateAnswerKey(why)));
        }

        /// <summary>Publicas "busco roomie" (D7a-3). Devuelve si se publicó.</summary>
        public bool PostRoommateAd() => RoommateRules.PostAd(Session.World, Session.Content, Session.World.Player);

        /// <summary>Le pides a un roomie que se vaya (D7a-3).</summary>
        public void RemoveRoommate(int personId)
        {
            if (Session.World.TryGetCharacter(personId, out Character? person))
            {
                RoommateRules.Remove(Session.World.Player, person);
            }
        }

        /// <summary>Tu arriendo en Dónde vives (D7a-3, boceto 6). Null si no arriendas.</summary>
        public LeaseView? CurrentLease()
        {
            World world = Session.World;
            Character player = world.Player;
            Lease? lease = player.Lease;
            if (lease == null)
            {
                return null;
            }

            double index = world.EconomyOf(player.Residence!.CountryId)?.PriceIndex ?? 1;
            decimal share = ExpenseSystem.RentShare(world, Session.Content, player, index) + ExpenseSystem.CommonFeesShare(world, player, index);
            int roommates = HousingRules.Roommates(world, player).Count;
            CommuneDefinition? commune = ListingRules.Commune(Session.Content, player, lease.CommuneId);
            string commute = commune == null || commune.CommuteMinutes <= 0 || (player.Job == null && player.Studies == null)
                ? string.Empty
                : Text("ui.vivienda.a_tu_pega", commune.CommuteHow == null ? string.Empty : T(commune.CommuteHow), commune.CommuteMinutes);
            return new LeaseView(
                T(HasText(lease.TypeId + ".titulo") ? lease.TypeId + ".titulo" : lease.TypeId) + " · " + T(lease.CommuneId),
                lease.TypeId,
                lease.MonthsLeft > 0 ? Text(lease.MonthsLeft == 1 ? "ui.vivienda.queda_mes" : "ui.vivienda.quedan_meses", lease.MonthsLeft) : T("ui.vivienda.mes_a_mes"),
                roommates == 0 ? Text("ui.vivienda.tu_parte_solo", MoneyLabel(share)) : Text(roommates == 1 ? "ui.vivienda.tu_parte_roomie" : "ui.vivienda.tu_parte_roomies", MoneyLabel(share), roommates),
                commute,
                lease.MonthsLeft > 0 ? Text("ui.vivienda.irte_pierdes", MoneyLabel(lease.Deposit)) : Text("ui.vivienda.irte_devuelven", MoneyLabel(lease.Deposit)),
                HousingRules.FormOf(Session.Content, player, lease.TypeId),
                HousingClass(player, lease.TypeId),
                MoneyLabel(share),
                NeighborRules.Neighbors(world, player).Select(n => new ProfileRowView(
                    n.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    n.FirstName + " " + n.LastName.Split(' ')[0],
                    Text("ui.edad.anos", n.AgeInYears(world.Date)),
                    T(world.EventHistory.Any(r => r.CharacterId == player.Id && r.PersonId == n.Id) ? "ui.vivienda.vecino.se_conocen" : "ui.vivienda.vecino.no_se_conocen"))).ToList());
        }

        /// <summary>La clase de una vivienda ("baja", "media" o "alta"), o vacío si no tiene (las viviendas sin aviso).</summary>
        private string HousingClass(Character player, string typeId) => HousingRules.RulesFor(Session.Content, player)?.Type(typeId)?.Class ?? string.Empty;

        /// <summary>"55 m² · 2 dormitorios · 1 baño · 4º piso" y, con los extras, los detalles de la vivienda.</summary>
        private string ListingDetails(Character player, RentalListing listing, bool withExtras) =>
            DwellingDetails(player, listing.TypeId, listing.Floor, withExtras);

        /// <summary>"55 m² · 2 dormitorios · 1 baño · 4º piso" de una vivienda en ese piso (0 si es casa) y, con los extras, sus detalles.</summary>
        private string DwellingDetails(Character player, string typeId, int floor, bool withExtras)
        {
            HousingTypeDefinition? type = HousingRules.RulesFor(Session.Content, player)?.Type(typeId);
            var parts = new List<string>();
            if (type != null)
            {
                parts.Add(Text("ui.vivienda.m2", type.Area));
                if (type.Bedrooms > 0)
                {
                    parts.Add(Text(type.Bedrooms == 1 ? "ui.vivienda.dormitorio" : "ui.vivienda.dormitorios", type.Bedrooms));
                }

                if (type.Bathrooms > 0)
                {
                    parts.Add(Text(type.Bathrooms == 1 ? "ui.vivienda.bano" : "ui.vivienda.banos", type.Bathrooms));
                }
            }

            if (floor > 0)
            {
                parts.Add(Text("ui.vivienda.piso", floor));
            }

            if (withExtras && type != null)
            {
                parts.AddRange(type.Details.Select(T));
            }

            return string.Join(" · ", parts);
        }

        /// <summary>Por qué no te lo arriendan, en corto para la lista: "piden ganar $1.350.000".</summary>
        private string ShortRefusal(Character player, RentalListing listing, ListingRules.Refusal why) => why switch
        {
            ListingRules.Refusal.Income => Text("ui.vivienda.corto.renta", MoneyLabel(ListingRules.IncomeNeeded(Session.World, Session.Content, player, listing))),
            ListingRules.Refusal.Money => Text("ui.vivienda.corto.entrada", MoneyLabel(ListingRules.CostToEnter(Session.World, Session.Content, player, listing).Total)),
            ListingRules.Refusal.AlreadyThere => T("ui.vivienda.corto.ya_vives"),
            _ => T("ui.vivienda.corto." + RefusalKey(why)),
        };

        /// <summary>Por qué no te lo arriendan, con las cifras.</summary>
        private string Refusal(Character player, RentalListing listing, ListingRules.Refusal why) => why switch
        {
            ListingRules.Refusal.Income => Text("ui.vivienda.rechazo.renta", MoneyLabel(ListingRules.IncomeNeeded(Session.World, Session.Content, player, listing)), MoneyLabel(ListingRules.NetIncome(player))),
            ListingRules.Refusal.Money => Text("ui.vivienda.rechazo.entrada", MoneyLabel(ListingRules.CostToEnter(Session.World, Session.Content, player, listing).Total)),
            _ => T("ui.vivienda.rechazo." + RefusalKey(why)),
        };

        private static string RefusalKey(ListingRules.Refusal why) => why switch
        {
            ListingRules.Refusal.NotFound => "no_esta",
            ListingRules.Refusal.Minor => "menor",
            ListingRules.Refusal.Documents => "papeles",
            ListingRules.Refusal.Income => "renta",
            ListingRules.Refusal.Registry => "dicom",
            ListingRules.Refusal.Money => "entrada",
            ListingRules.Refusal.GuarantorRefuses => "aval",
            ListingRules.Refusal.AlreadyThere => "ya_vives",
            ListingRules.Refusal.RoommateRefuses => "roomie",
            ListingRules.Refusal.NoTime => "sin_tarde",
            _ => "muchos",
        };

        private static string RoommateAnswerKey(RoommateRules.Refusal why) => why switch
        {
            RoommateRules.Refusal.None => "si",
            RoommateRules.Refusal.Affection => "carino",
            RoommateRules.Refusal.Money => "plata",
            RoommateRules.Refusal.HasHome => "tiene_casa",
            RoommateRules.Refusal.Full => "sin_pieza",
            RoommateRules.Refusal.AlreadyThere => "ya_vive",
            _ => "no_puede",
        };

        /// <summary>"Camila Soto, tu amiga".</summary>
        private string RoommateName(Character player, Character person)
        {
            string relation = ContactRelation(player, person);
            return relation.Length == 0 ? FullName(person) : FullName(person) + " · " + relation;
        }

        /// <summary>"Trabaja · gana $700.000" o "Estudia": en qué anda y lo que gana (lo que se cuenta para su parte).</summary>
        private string RoommateLine(Character person)
        {
            string work = WorkLine(person);
            decimal income = RoommateRules.Income(Session.World, Session.Content, person);
            string earns = income > 0 ? Text("ui.roomies.gana", MoneyLabel(income)) : string.Empty;
            return work.Length == 0 ? earns : earns.Length == 0 ? work : work + " · " + earns;
        }

        /// <summary>El id del gasto del súper en el presupuesto (no es un servicio: es la compra).</summary>
        public const string GroceryItemId = "compra";

        /// <summary>El id de lo que apartas del sueldo para ahorro en el presupuesto (se cambia en Tu ahorro).</summary>
        public const string AsideItemId = "ahorro.apartado";

        /// <summary>
        /// La línea de crédito de tu cuenta (D6-2d): el cupo, cuánto usaste y cómo funciona. Null sin
        /// cuenta o si no tienes línea.
        /// </summary>
        public CreditLineView? CreditLine()
        {
            Character player = Session.World.Player;
            Content.DebtTypeDefinition? type = Economy.CreditLineRules.Type(Session.Content, player);
            Content.ExpensesDefinition? rules = player.Residence == null ? null : Session.Content.GetCountry(player.Residence.CountryId).Economy?.Expenses;
            if (player.Account == null || type == null || rules == null)
            {
                return null;
            }

            double index = Session.World.EconomyOf(player.Residence!.CountryId)?.PriceIndex ?? 1;
            decimal used = Economy.CreditLineRules.Used(Session.Content, player);
            string late = player.UnpaidBills > 0 ? Text("ui.linea.atrasadas", MoneyLabel(player.UnpaidBills)) : string.Empty;
            string usedLabel = used > 0 ? Text("ui.linea.usaste", MoneyLabel(used)) : T("ui.linea.sin_usar");
            if (!Economy.CreditLineRules.Has(Session.Content, player))
            {
                // Sin línea: lo que debas de una línea de antes se sigue mostrando.
                string withoutNote = rules.LateSurcharge.HasValue ? Text("ui.linea.sin_linea_nota", Percent(rules.LateSurcharge.Value)) : string.Empty;
                return new CreditLineView(false, T("ui.linea.no_tienes"), used > 0 ? usedLabel : string.Empty, string.Empty, used > 0, withoutNote, late);
            }

            decimal? limit = Economy.CreditLineRules.Limit(Session.Content, player, index);
            Economy.Debt? debt = player.Debts.FirstOrDefault(d => d.TypeId == type.Id);
            bool closed = debt != null && Economy.DebtSystem.IsWrittenOff(debt, type);
            string note = closed
                ? T("ui.linea.cerrada")
                : Text("ui.linea.nota", Percent(type.AnnualRate), Percent(type.MinimumPaymentRate ?? 0), MoneyLabel(PayrollCalculator.ToToday(type.MinimumPaymentAmount, index)));
            return new CreditLineView(
                true,
                limit.HasValue ? Text("ui.linea.cupo", MoneyLabel(limit.Value)) : string.Empty,
                usedLabel,
                closed || !limit.HasValue ? string.Empty : Text("ui.linea.queda", MoneyLabel(Math.Max(0, limit.Value - used))),
                used > 0,
                note,
                late);
        }

        /// <summary>
        /// Tu puntaje en el banco (D6-2a): el número de 1 a 999 con su frase, y lo que lo mueve con
        /// tu vida real (si pagas a tiempo, cuánto de tu sueldo se va en cuotas, cuánto llevas con
        /// cuenta y si estás en el registro de morosos). Null sin cuenta o si el país no tiene puntaje.
        /// </summary>
        public CreditScoreView? CreditScore()
        {
            Character player = Session.World.Player;
            Economy.BankAccount? account = player.Account;
            Content.CreditScoreDefinition? rules = player.Residence == null ? null
                : Session.Content.GetCountry(player.Residence.CountryId).Economy?.Banks?.Score;
            if (account == null || rules == null)
            {
                return null;
            }

            int score = account.CreditScore > 0 ? account.CreditScore : rules.Initial;
            Content.CreditBandDefinition band = Economy.CreditScoreRules.Band(rules, score);
            var factors = new List<CreditFactorView>();

            int late = Economy.CreditScoreRules.MonthsLate(player);
            factors.Add(new CreditFactorView(
                T("ui.puntaje.a_tiempo"),
                late > 0 ? Text(late == 1 ? "ui.puntaje.atrasado_uno" : "ui.puntaje.atrasado", late)
                    : account.MonthsOnTime == 0 ? T("ui.puntaje.recien")
                    : Text(account.MonthsOnTime == 1 ? "ui.puntaje.mes_al_dia" : "ui.puntaje.meses_al_dia", account.MonthsOnTime),
                late > 0 ? CreditFactorView.Down : account.MonthsOnTime > 0 ? CreditFactorView.Up : CreditFactorView.Even)
            {
                PointsLabel = late == 0 && rules.PerMonthOnTime > 0 && account.MonthsOnTime < rules.MaxMonthsOnTime ? Text("ui.puntaje.por_mes", rules.PerMonthOnTime) : string.Empty,
            });

            double share = Economy.CreditScoreRules.DebtShare(player);
            bool noSalary = player.LastDebtPayment > 0 && (player.Job == null || player.LastPayslip == null || player.LastPayslip.Net <= 0);
            factors.Add(new CreditFactorView(
                T("ui.puntaje.lo_que_debes"),
                player.LastDebtPayment <= 0 ? T("ui.puntaje.sin_deudas")
                    : noSalary ? T("ui.puntaje.cuotas_sin_sueldo")
                    : Text("ui.puntaje.cuotas", (int)Math.Round(share * 100)),
                player.LastDebtPayment <= 0 ? CreditFactorView.Fine : share > rules.MaxDebtShare ? CreditFactorView.Down : CreditFactorView.Even));

            int weeks = Session.World.Date.WeeksSince(account.Opened);
            int years = weeks / GameDate.WeeksPerYear;
            int months = weeks * 12 / GameDate.WeeksPerYear;
            factors.Add(new CreditFactorView(
                T("ui.puntaje.tiempo"),
                years >= 2 ? Text("ui.puntaje.anos", years) : years == 1 ? T("ui.puntaje.un_ano")
                    : months >= 2 ? Text("ui.puntaje.meses", months) : months == 1 ? T("ui.puntaje.un_mes") : T("ui.puntaje.menos_mes"),
                years > 0 ? CreditFactorView.Up : CreditFactorView.Even)
            {
                PointsLabel = rules.PerYearWithAccount > 0 && years < rules.MaxYearsWithAccount ? Text("ui.puntaje.por_ano", rules.PerYearWithAccount) : string.Empty,
            });

            factors.Add(new CreditFactorView(
                T(rules.Registry),
                T(player.Delinquent ? "ui.puntaje.estas" : "ui.puntaje.no_estas"),
                player.Delinquent ? CreditFactorView.Down : CreditFactorView.Fine));

            string year;
            IReadOnlyList<int> history = account.ScoreHistory;
            if (history.Count >= Economy.BankAccount.ScoreMonthsKept)
            {
                int before = history[0];
                year = score > before ? Text("ui.puntaje.ano_pasado_subio", before, score - before)
                    : score < before ? Text("ui.puntaje.ano_pasado_bajo", before, before - score)
                    : Text("ui.puntaje.ano_pasado_igual", before);
            }
            else
            {
                year = T("ui.puntaje.sin_ano");
            }

            string registry = string.Empty;
            Economy.Debt? worst = player.Debts.Where(d => d.Balance > 0).OrderByDescending(d => d.MonthsLate).FirstOrDefault();
            if (player.Delinquent && worst != null)
            {
                string debt = T(worst.TypeId);
                debt = debt.Length > 0 ? char.ToLowerInvariant(debt[0]) + debt.Substring(1) : debt;
                registry = Text("ui.puntaje.en_registro", T(rules.Registry), debt, worst.MonthsLate, MoneyLabel(worst.Balance));
            }

            int at = rules.Bands.IndexOf(band);
            Content.CreditBandDefinition? next = at + 1 < rules.Bands.Count ? rules.Bands[at + 1] : null;
            return new CreditScoreView(score, Economy.CreditScoreRules.Max, T(band.Phrase), at, factors, year, registry)
            {
                NextLabel = next == null ? string.Empty : Text(next.From - score == 1 ? "ui.puntaje.falta_uno" : "ui.puntaje.faltan", next.From - score, T(next.Phrase)),
                LateCostLabel = rules.MaxDropPerMonth > 0 ? Text("ui.puntaje.atrasarte", rules.MaxDropPerMonth) : string.Empty,
                Opens = ScoreOpens(player, score),
                BandStarts = rules.Bands.Select(b => b.From).ToList(),
                BandPhrases = rules.Bands.Select(b => T(b.Phrase)).ToList(),
            };
        }

        /// <summary>
        /// El crédito de consumo de tu banco (D6-2b): los montos que se pueden pedir (hasta lo que
        /// presta tu banco), los plazos, el interés y el crédito que ya tienes. Null sin cuenta, si
        /// tu país no tiene el crédito cargado o si tu banco no presta.
        /// </summary>
        public LoanView? Loan()
        {
            Character player = Session.World.Player;
            Content.ConsumerLoanDefinition? loan = Economy.BankRules.BanksFor(Session.Content, player)?.Loan;
            BankDefinition? bank = Economy.BankRules.BankOf(Session.Content, player);
            Content.DebtsDefinition? debts = player.Residence == null ? null : Session.Content.GetCountry(player.Residence.CountryId).Economy?.Debts;
            Content.DebtTypeDefinition? type = loan == null ? null : debts?.Type(loan.Debt);
            if (loan == null || bank == null || type == null || bank.LoanMax <= 0)
            {
                return null;
            }

            double index = Session.World.EconomyOf(player.Residence!.CountryId)?.PriceIndex ?? 1;
            decimal max = PayrollCalculator.ToToday(bank.LoanMax, index);
            // Montos redondos, como los que ofrece un banco: con la inflación, $1.000.000 de los paquetes
            // puede ser $1.440.000 de hoy; se muestra $1.400.000.
            List<decimal> amounts = loan.Amounts
                .Select(a => RoundAmount(PayrollCalculator.ToToday(a, index), up: a == loan.Amounts[0]))
                .Where(a => a <= max)
                .Distinct()
                .ToList();
            string current = string.Empty;
            Economy.Debt? debt = player.Debts.FirstOrDefault(d => d.TypeId == type.Id && d.Balance > 0);
            if (debt != null)
            {
                Economy.ConsumerLoanRules.Payments(debt.Balance, type.AnnualRate, debt.RemainingInstallments, out decimal installment);
                current = Text(debt.RemainingInstallments == 1 ? "ui.credito.debes_una" : "ui.credito.debes", MoneyLabel(debt.Balance), debt.RemainingInstallments, MoneyLabel(installment));
            }

            return new LoanView(amounts, amounts.Select(MoneyLabel).ToList(), loan.Terms, Text("ui.credito.interes", Percent(type.AnnualRate)), current);
        }

        /// <summary>Redondea un monto a sus dos primeras cifras: 1.440.000 → 1.400.000; 430.000 → 430.000.</summary>
        private static decimal RoundAmount(decimal amount, bool up = false)
        {
            if (amount <= 0)
            {
                return 0;
            }

            decimal step = 1;
            while (amount / step >= 100)
            {
                step *= 10;
            }

            // El monto más chico se redondea hacia arriba: si no, quedaba bajo el mínimo del banco y el
            // banco rechazaba una opción que él mismo mostraba.
            return (up ? Math.Ceiling(amount / step) : Math.Round(amount / step, MidpointRounding.AwayFromZero)) * step;
        }

        /// <summary>Simulas un crédito de consumo de ese monto (dinero de hoy) en esas cuotas: no cambia nada.</summary>
        public LoanQuoteView? LoanQuote(decimal amount, int months)
        {
            Economy.LoanQuote? quote = Session.QuoteLoan(amount, months);
            return quote == null ? null : LoanQuoteOf(quote);
        }

        /// <summary>
        /// Pides el crédito de consumo (D6-2b). El banco contesta al tiro: si dice que sí, la plata ya
        /// está en tu cuenta y la cuota se cobra desde el mes que viene; si no, por qué.
        /// </summary>
        public BankAnswerView TakeLoan(decimal amount, int months)
        {
            Economy.LoanQuote quote = Session.TakeLoan(amount, months);
            if (!quote.Approved)
            {
                return new BankAnswerView(false, T("ui.credito.no"), LoanRefusal(quote));
            }

            return new BankAnswerView(true, T("ui.credito.si"), Text("ui.credito.si_detalle", MoneyLabel(quote.Amount), quote.Months, MoneyLabel(quote.Installment)));
        }

        private LoanQuoteView LoanQuoteOf(Economy.LoanQuote quote)
        {
            int percent = quote.Net > 0 ? Math.Max(1, PercentOf(quote.Installment, quote.Net)) : 0;

            // Mirar antes de firmar: el último mes cerrado, con esta cuota (y sin la del crédito que se junta).
            (int Month, decimal Left)? left = Session.World.Player.Account == null ? null : LastClosedMonth(Session.World.Player.Account);
            List<BankRequirementView> checks = LoanChecks(quote);
            decimal after = (left?.Left ?? 0) - quote.Installment + PreviousInstallment();
            return new LoanQuoteView(
                MoneyLabel(quote.Installment),
                Text("ui.credito.cuotas", quote.Months),
                percent == 0 ? string.Empty : Text("ui.credito.parte", percent),
                MoneyLabel(quote.Total),
                quote.Tax > 0 ? Text("ui.credito.impuesto", MoneyLabel(quote.Tax)) : string.Empty,
                quote.Previous > 0 ? Text("ui.credito.se_junta", MoneyLabel(quote.Previous)) : string.Empty,
                quote.Approved,
                LoanRefusal(quote),
                quote.Offer,
                quote.Offer > 0 ? Text("ui.credito.oferta", MoneyLabel(quote.Offer)) : string.Empty)
            {
                SharePercent = percent,
                CostLabel = Text("ui.credito.cuesta", MoneyLabel(quote.Total - quote.Previous - quote.Amount)),
                LeftLabel = left == null ? string.Empty : Text(after >= 0 ? "ui.credito.te_quedarian" : "ui.credito.te_faltarian", MoneyLabel(Math.Abs(after))),
                LeftNowLabel = left == null ? string.Empty : Text(left.Value.Left >= 0 ? "ui.credito.te_quedaron" : "ui.credito.te_faltaron", T("ui.mes." + left.Value.Month), MoneyLabel(Math.Abs(left.Value.Left))),
                LeftGood = after >= 0,
                AmountLabel = MoneyLabel(quote.Amount),
                RateLabel = Percent(quote.AnnualRate) + " %",
                PaidShare = quote.Total > 0 ? (float)(quote.Amount / quote.Total) : 0f,
                Months = quote.Months,
                CheaperLabel = CheaperTerm(quote),
                Checks = checks,
                WaitLabel = LoanWait(quote, checks),
            };
        }

        /// <summary>La cuota del crédito de consumo que ya paga (0 si no tiene): al pedir otro, se juntan en una sola.</summary>
        private decimal PreviousInstallment()
        {
            Character player = Session.World.Player;
            string? id = Economy.BankRules.BanksFor(Session.Content, player)?.Loan?.Debt;
            Economy.Debt? debt = player.Debts.FirstOrDefault(d => d.TypeId == id && d.Balance > 0);
            Content.DebtTypeDefinition? type = id == null || player.Residence == null ? null : Session.Content.GetCountry(player.Residence.CountryId).Economy?.Debts?.Type(id);
            return debt == null || type == null ? 0 : Economy.DebtSystem.InstallmentOf(debt, type);
        }

        private string LoanRefusal(Economy.LoanQuote quote)
        {
            Character player = Session.World.Player;
            BanksDefinition? banks = Economy.BankRules.BanksFor(Session.Content, player);
            BankDefinition? bank = Economy.BankRules.BankOf(Session.Content, player);
            Content.ConsumerLoanDefinition? loan = banks?.Loan;
            double index = player.Residence == null ? 1 : Session.World.EconomyOf(player.Residence.CountryId)?.PriceIndex ?? 1;
            switch (quote.Refusal)
            {
                case Economy.ConsumerLoanRules.Refusal.Registry:
                    return Text("ui.credito.no_registro", T(banks?.Score?.Registry ?? "ui.credito.registro"));
                case Economy.ConsumerLoanRules.Refusal.Late:
                    return T("ui.credito.no_atrasado");
                case Economy.ConsumerLoanRules.Refusal.NoIncome:
                    return T("ui.credito.no_sueldo");
                case Economy.ConsumerLoanRules.Refusal.Seniority:
                    return Text("ui.credito.no_antiguedad", loan?.MinMonthsInJob ?? 0, player.Job?.MonthsInJob ?? 0);
                case Economy.ConsumerLoanRules.Refusal.Score:
                    return Text("ui.credito.no_puntaje", player.Account?.CreditScore ?? 0, bank?.LoanMinScore ?? 0);
                case Economy.ConsumerLoanRules.Refusal.NoLoans:
                    return T("ui.credito.no_presta");
                case Economy.ConsumerLoanRules.Refusal.BankLimit:
                    return Text("ui.credito.no_tope", bank == null ? string.Empty : T(bank.Id), MoneyLabel(bank == null ? 0 : PayrollCalculator.ToToday(bank.LoanMax, index)));
                case Economy.ConsumerLoanRules.Refusal.Minimum:
                    return Text("ui.credito.no_minimo", MoneyLabel(loan == null ? 0 : PayrollCalculator.ToToday(loan.Amounts[0], index)));
                case Economy.ConsumerLoanRules.Refusal.Installment:
                    int share = quote.Net <= 0 ? 100 : (int)Math.Round((quote.Installment + quote.OtherDues) / quote.Net * 100);
                    return Text(quote.OtherDues > 0 ? "ui.credito.no_cuota_con_otras" : "ui.credito.no_cuota", share, (int)Math.Round((loan?.MaxDebtShare ?? 0) * 100));
                default:
                    return string.Empty;
            }
        }

        /// <summary>
        /// Las tarjetas de crédito de tu banco (D6-2c): la que tienes y las que da, cada una con su
        /// cupo, lo que pide y si te la daría hoy. Null sin cuenta o si tu país no tiene tarjetas cargadas.
        /// </summary>
        public CardsView? Cards()
        {
            Character player = Session.World.Player;
            IReadOnlyList<Economy.CardOffer>? offers = Session.CardOffers();
            if (offers == null || player.Account == null)
            {
                return null;
            }

            string? current = player.Account.Card;
            string currentLabel = current == null
                ? T("ui.tarjeta.sin")
                : Text("ui.tarjeta.tienes", T(current), MoneyLabel(player.Account.CardLimit));
            bool hasOne = current != null;
            List<CardOfferView> cards = offers.Select((o, tier) =>
            {
                bool yours = o.CardId == current;
                string name = T(o.CardId);
                string request = yours ? T("ui.tarjeta.la_tuya") : Text(hasOne ? "ui.tarjeta.cambiar" : "ui.tarjeta.pedir", name);
                return new CardOfferView(
                    o.CardId,
                    name,
                    Text("ui.tarjeta.cupo", MoneyLabel(yours ? player.Account.CardLimit : o.Limit)),
                    Text("ui.tarjeta.pide", MoneyLabel(o.MinIncome), o.MinScore),
                    yours,
                    o.Approved,
                    CardRefusal(o),
                    request)
                {
                    Tier = tier,
                    StateLabel = T(yours ? "ui.tarjeta.estado.tuya" : o.Approved ? "ui.tarjeta.estado.puedes" : o.Refusal == Economy.CreditCardRules.Refusal.AlreadyHas ? "ui.tarjeta.estado.simple" : o.Refusal == Economy.CreditCardRules.Refusal.NotOffered ? "ui.tarjeta.estado.otro_banco" : "ui.tarjeta.estado.falta"),
                    GainLabel = o.Limit > player.Account.CardLimit ? Text(hasOne ? "ui.tarjeta.mas_cupo" : "ui.tarjeta.cupo_nuevo", MoneyLabel(o.Limit - (hasOne ? player.Account.CardLimit : 0))) : T("ui.tarjeta.otro_nivel"),
                    LossLabel = T("ui.tarjeta.mas_facil_deber"),
                };
            }).ToList();
            return new CardsView(currentLabel, cards, current == null ? null : CardUse(player));
        }

        /// <summary>Cómo usas tu tarjeta: cupo, lo del mes, lo que debes, el último estado de cuenta y qué le cargas.</summary>
        private CardUseView CardUse(Character player)
        {
            Economy.BankAccount account = player.Account!;
            Content.CreditCardsDefinition cards = Economy.BankRules.BanksFor(Session.Content, player)!.Cards!;
            Content.DebtTypeDefinition? type = player.Residence == null ? null : Session.Content.GetCountry(player.Residence.CountryId).Economy?.Debts?.Type(cards.Debt);
            double index = Session.World.EconomyOf(player.Residence!.CountryId)?.PriceIndex ?? 1;
            decimal debt = Economy.CreditCardRules.Debt(Session.Content, player);
            string unbilled = account.CardUnbilled > 0 ? Text("ui.tarjeta.este_mes", MoneyLabel(account.CardUnbilled)) : T("ui.tarjeta.este_mes_nada");
            string debtLabel = debt > 0 && type != null ? Text("ui.tarjeta.debes", MoneyLabel(debt), Percent(type.AnnualRate)) : string.Empty;
            string statement = account.CardStatement <= 0
                ? string.Empty
                : account.CardStatementPaid >= account.CardStatement
                    ? Text("ui.tarjeta.estado_total", MoneyLabel(account.CardStatement))
                    : Text("ui.tarjeta.estado_minimo", MoneyLabel(account.CardStatement));
            string minimumNote = type == null
                ? string.Empty
                : Text("ui.tarjeta.minimo_nota", Percent(type.MinimumPaymentRate ?? 0), MoneyLabel(Economy.PayrollCalculator.ToToday(type.MinimumPaymentAmount, index)), Percent(type.AnnualRate));

            // Los gastos del mes que pagas hoy y se pueden cargar, con lo que costaron el último mes.
            var expenses = new List<CardExpenseView>();
            foreach (PayslipLine line in player.LastExpenses)
            {
                string? key = Economy.CreditCardRules.ExpenseKey(Session.Content, player, line.Id);
                if (key != null && line.Amount > 0 && expenses.All(e => e.Key != key))
                {
                    expenses.Add(new CardExpenseView(key, T(line.Id), MoneyLabel(line.Amount), account.CardExpenses.Contains(key))
                    {
                        Group = ExpenseGroupOf(line.Id),
                        AnswerLabel = T(account.CardExpenses.Contains(key) ? "ui.tarjeta.si_va" : "ui.tarjeta.no_va"),
                    });
                }
            }

            List<MoneyLineView> movements = account.CardMovements
                .Reverse()
                .Take(CardMovementsShown)
                .Select(m => new MoneyLineView(m.Id, T(m.Id), "-" + MoneyLabel(m.Amount), false, Text("ui.cabecera.fecha", WeekOfMonthLabel(m.Date), T("ui.mes." + m.Date.Month))))
                .ToList();
            return new CardUseView(
                Text("ui.tarjeta.cupo_queda", MoneyLabel(Economy.CreditCardRules.Available(Session.Content, player))),
                unbilled,
                debtLabel,
                statement,
                account.CardPaysFull,
                T("ui.tarjeta.pagar_total"),
                T("ui.tarjeta.pagar_minimo"),
                minimumNote,
                expenses,
                expenses.Count == 0 ? T("ui.tarjeta.sin_gastos") : string.Empty,
                movements)
            {
                SpendableLabel = MoneyLabel(Economy.CreditCardRules.Available(Session.Content, player)),
                UsedLabel = Text("ui.tarjeta.usaste", MoneyLabel(debt + account.CardUnbilled), MoneyLabel(account.CardLimit)),
                UsedShare = account.CardLimit <= 0 ? 0f : (float)Math.Min(1m, (debt + account.CardUnbilled) / account.CardLimit),
                Pay = type == null ? null : CardPay(player, type, debt + account.CardUnbilled, index),
            };
        }

        /// <summary>Pagar todo o el mínimo, con lo que llevas hoy en la tarjeta.</summary>
        private CardPayView CardPay(Character player, Content.DebtTypeDefinition type, decimal due, double index)
        {
            string rate = Percent(type.AnnualRate);
            if (due <= 0)
            {
                return new CardPayView
                {
                    FullGain = T("ui.tarjeta.cero_interes"),
                    FullLoss = T("ui.tarjeta.sale_todo"),
                    MinimumGain = T("ui.tarjeta.sale_poco"),
                    MinimumLoss = Text("ui.tarjeta.resto_cobra", rate),
                };
            }

            decimal minimum = Economy.DebtSystem.MinimumPayment(due, type, index);
            decimal owed = due - minimum;
            var view = new CardPayView
            {
                DueLabel = MoneyLabel(due),
                MinimumLabel = MoneyLabel(minimum),
                FullGain = T("ui.tarjeta.cero_interes"),
                FullLoss = player.Money >= due ? Text("ui.tarjeta.te_quedan", MoneyLabel(player.Money - due)) : T("ui.tarjeta.no_alcanza"),
                MinimumGain = player.Money >= minimum ? Text("ui.tarjeta.te_quedan", MoneyLabel(player.Money - minimum)) : T("ui.tarjeta.sale_poco"),
                MinimumLoss = owed > 0 ? Text("ui.tarjeta.quedas_debiendo", MoneyLabel(owed), rate) : T("ui.tarjeta.sale_todo"),
            };

            // Pagando siempre el mínimo y sin usarla más: el interés de cada mes y después el pago, como cobra el banco.
            decimal balance = owed;
            decimal paid = minimum;
            int months = 1;
            while (balance > 0 && months < CardProjectionMonths)
            {
                balance = Math.Round(balance * (1 + (decimal)Economy.DebtSystem.MonthlyRate(type.AnnualRate)), MidpointRounding.AwayFromZero);
                decimal pay = Economy.DebtSystem.MinimumPayment(balance, type, index);
                balance -= pay;
                paid += pay;
                months++;
            }

            if (owed > 0)
            {
                view.Projection = balance > 0 ? T("ui.tarjeta.nunca_terminas") : Text("ui.tarjeta.siempre_minimo", months, MoneyLabel(paid), MoneyLabel(due));
            }

            return view;
        }

        /// <summary>Hasta cuándo se cuenta lo que demoras pagando el mínimo: diez años.</summary>
        private const int CardProjectionMonths = 120;

        /// <summary>Cuántas compras con la tarjeta se muestran (las más nuevas).</summary>
        public const int CardMovementsShown = 8;

        /// <summary>Eliges si ese gasto del mes (su clave) lo pagas con la tarjeta (D6-2c). Se nota desde el mes que viene.</summary>
        public void SetCardExpense(string key, bool onCard) =>
            Economy.CreditCardRules.SetExpense(Session.Content, Session.World.Player, key, onCard);

        /// <summary>Eliges si cada mes pagas el total de la tarjeta o solo el mínimo (D6-2c).</summary>
        public void SetCardPaysFull(bool full) =>
            Economy.CreditCardRules.SetPaysFull(Session.World.Player, full);

        /// <summary>
        /// Pides una tarjeta de crédito (D6-2c). El banco contesta al tiro: si dice que sí, ya es
        /// tuya con su cupo; si no, por qué.
        /// </summary>
        public BankAnswerView RequestCard(string cardId)
        {
            Economy.CardOffer offer = Session.RequestCard(cardId);
            if (!offer.Approved)
            {
                return new BankAnswerView(false, T("ui.credito.no"), CardRefusal(offer));
            }

            return new BankAnswerView(true, T("ui.tarjeta.si"), Text("ui.tarjeta.si_detalle", T(offer.CardId), MoneyLabel(offer.Limit)));
        }

        private string CardRefusal(Economy.CardOffer offer)
        {
            Character player = Session.World.Player;
            BanksDefinition? banks = Economy.BankRules.BanksFor(Session.Content, player);
            BankDefinition? bank = Economy.BankRules.BankOf(Session.Content, player);
            switch (offer.Refusal)
            {
                case Economy.CreditCardRules.Refusal.Registry:
                    return Text("ui.credito.no_registro", T(banks?.Score?.Registry ?? "ui.credito.registro"));
                case Economy.CreditCardRules.Refusal.Late:
                    return T("ui.credito.no_atrasado");
                case Economy.CreditCardRules.Refusal.NoIncome:
                    return T("ui.credito.no_sueldo");
                case Economy.CreditCardRules.Refusal.Income:
                    return Text("ui.tarjeta.no_renta", MoneyLabel(offer.MinIncome), MoneyLabel(offer.Net));
                case Economy.CreditCardRules.Refusal.Score:
                    return Text("ui.tarjeta.no_puntaje", offer.Score, offer.MinScore);
                case Economy.CreditCardRules.Refusal.NotOffered:
                    return Text("ui.tarjeta.no_da", bank == null ? string.Empty : T(bank.Id));
                case Economy.CreditCardRules.Refusal.AlreadyHas:
                    return Text("ui.tarjeta.ya_tienes", T(player.Account?.Card ?? offer.CardId));
                default:
                    return string.Empty;
            }
        }

        /// <summary>Cuántas veces el monto del ejemplo se guarda para comparar los productos (un año).</summary>
        private const int SavingsExampleShare = 10;

        /// <summary>
        /// Tu ahorro (D6-3c): lo que tienes ahorrado, tus metas, las que puedes abrir, dónde se puede
        /// guardar (con cuánto tendrías en un año guardando el 10 % de tu sueldo) y cuánto del
        /// sueldo se aparta apenas llega. Null sin cuenta o si tu país no tiene ahorro cargado.
        /// </summary>
        public SavingsView? Savings()
        {
            World world = Session.World;
            Character player = world.Player;
            Economy.BankAccount? account = player.Account;
            SavingsDefinition? savings = Economy.SavingsRules.For(Session.Content, player);
            if (account == null || savings == null)
            {
                return null;
            }

            double index = world.EconomyOf(player.Residence!.CountryId)?.PriceIndex ?? 1;
            decimal salary = player.Job != null ? player.LastPayslip?.Net ?? 0 : 0;
            decimal example = RoundAmount(salary > 0 ? salary / SavingsExampleShare : PayrollCalculator.ToToday(100000, index));

            // Los productos lado a lado, con cuánto tendrías en un año guardando lo del ejemplo.
            SavingsProductDefinition? basic = savings.Products.FirstOrDefault(p => p.Kind == SavingsProductDefinition.Account);
            decimal basicYear = basic == null ? 0 : Economy.SavingsRules.InAYear(world, player, basic, example);
            decimal bestGain = Math.Max(1, savings.Products.Max(p => Economy.SavingsRules.InAYear(world, player, p, example) - (example * 12)));
            decimal worstGain = savings.Products.Min(p => Economy.SavingsRules.InAYear(world, player, p, example) - (example * 12));
            var products = savings.Products.Select(p =>
            {
                decimal year = Economy.SavingsRules.InAYear(world, player, p, example);
                string more = MoneyLabel(Math.Max(0, year - basicYear));
                return new SavingsProductView(
                    p.Id,
                    T(p.Id),
                    p.Kind == SavingsProductDefinition.Deposit ? Text("ui.ahorro.plazos", string.Join(", ", p.TermsDays.Take(p.TermsDays.Count - 1).Select(TermLabel)), TermLabel(p.TermsDays.Last())) : HasText(p.Id + ".nota") ? T(p.Id + ".nota") : string.Empty,
                    MoneyLabel(year),
                    OptionalTexts(p.Id + ".ganas", more),
                    OptionalTexts(p.Id + ".pierdes", more),
                    p.TermsDays)
                {
                    SaveLabel = Text("ui.ahorro.guardar_en", InSentence(T(p.Id))),
                    GainLabel = "+" + MoneyLabel(Math.Max(0, year - (example * 12))),
                    GainShare = (float)Math.Max(0m, Math.Min(1m, (year - (example * 12)) / bestGain)),
                };
            }).ToList();

            var goals = account.Goals.Select(g => SavingsGoalLine(player, savings, g)).ToList();
            var newGoals = savings.Goals
                .Where(k => account.Goals.All(g => g.KindId != k.Id))
                .Select(k =>
                {
                    decimal target = PayrollCalculator.ToToday(Economy.SavingsRules.TargetFor(world, player, k), index);
                    return new SavingsGoalKindView(k.Id, T(k.Id), HasText(k.Id + ".nota") ? T(k.Id + ".nota") : string.Empty, target > 0 ? MoneyLabel(target) : string.Empty, k.Product, T(k.Product)) { ReachLabel = GoalReach(player, target) };
                }).ToList();

            // Apartar del sueldo: cuánto es hoy y adónde va.
            var aside = savings.AsideRates
                .Select(r => new SavingsAsideView(r, r <= 0 ? T("ui.ahorro.apartar_nada") : Percent(r) + " %", Math.Abs(r - account.AsideRate) < 1e-9))
                .ToList();
            decimal asideAmount = Math.Round(salary * (decimal)account.AsideRate, MidpointRounding.AwayFromZero);
            string asideLabel = account.AsideRate <= 0
                ? string.Empty
                : salary <= 0
                    ? T("ui.ahorro.apartar_sin_sueldo")
                    : Text("ui.ahorro.apartar_monto", MoneyLabel(asideAmount));
            Economy.SavingsGoal? asideGoal = Economy.SavingsRules.AsideGoal(Session.Content, player);
            if (account.AsideRate > 0)
            {
                asideLabel += " " + Text("ui.ahorro.apartar_va", T(asideGoal?.KindId ?? savings.AsideGoal));
            }

            return new SavingsView(
                account.Saved > 0 ? Text("ui.ahorro.tienes", MoneyLabel(account.Saved)) : T("ui.ahorro.nada"),
                goals,
                newGoals,
                Text("ui.ahorro.ejemplo", MoneyLabel(example)),
                products,
                aside,
                asideLabel,
                account.AsideRate > 0 ? new[] { T("ui.ahorro.apartar_ganas") } : Array.Empty<string>(),
                account.AsideRate > 0 && salary > 0 ? new[] { Text("ui.ahorro.apartar_pierdes", MoneyLabel(asideAmount)) } : Array.Empty<string>())
            {
                SavedLabel = account.Saved > 0 ? MoneyLabel(account.Saved) : string.Empty,
                DifferenceLabel = products.Count > 1 ? Text("ui.ahorro.diferencia", MoneyLabel(Math.Max(0, bestGain - worstGain))) : string.Empty,
            };
        }

        /// <summary>Cuándo llegarías a una meta: hoy, o guardando lo que te quedó el último mes cerrado.</summary>
        private string GoalReach(Character player, decimal target)
        {
            if (target <= 0)
            {
                return string.Empty;
            }

            if (player.Money >= target)
            {
                return T("ui.ahorro.te_alcanza");
            }

            if (!(LastClosedMonth(player.Account!) is (int Month, decimal Left) closed) || closed.Left <= 0)
            {
                return string.Empty;
            }

            decimal months = Math.Ceiling((target - player.Money) / closed.Left);
            return months > GoalReachMonths ? string.Empty : Text(months == 1 ? "ui.ahorro.llegas_un_mes" : "ui.ahorro.llegas", T("ui.mes." + closed.Month), months);
        }

        /// <summary>Más lejos que esto no se promete cuándo llegas a una meta: cinco años.</summary>
        private const int GoalReachMonths = 60;

        /// <summary>Cuántos meses de tus gastos cubre la meta de emergencia: "Si pierdes la pega, hoy vives 5 meses con esto."</summary>
        private string GoalMonths(Character player, SavingsDefinition savings, Economy.SavingsGoal goal)
        {
            decimal spent = player.LastExpenses.Sum(l => l.Amount);
            if (goal.Balance <= 0 || spent <= 0 || (savings.Goals.FirstOrDefault(g => g.Id == goal.KindId)?.Salaries ?? 0) <= 0)
            {
                return string.Empty;
            }

            int months = (int)Math.Floor(goal.Balance / spent);
            return months < 1 ? T("ui.ahorro.vives_menos") : Text(months == 1 ? "ui.ahorro.vives_un_mes" : "ui.ahorro.vives", months);
        }

        /// <summary>Una meta tuya, con lo que lleva, dónde está y lo que puedes hacer con ella.</summary>
        private SavingsGoalView SavingsGoalLine(Character player, SavingsDefinition savings, Economy.SavingsGoal goal)
        {
            World world = Session.World;
            SavingsProductDefinition? product = savings.Product(goal.ProductId);
            bool deposit = product?.Kind == SavingsProductDefinition.Deposit;
            bool running = deposit && goal.Maturity.HasValue;
            decimal target = Economy.SavingsRules.TargetToday(world, player, goal);
            int percent = target > 0 ? (int)Math.Min(100, Math.Floor(goal.Balance * 100 / target)) : -1;

            string status = string.Empty;
            if (running)
            {
                GameDate due = goal.Maturity!.Value;
                status = goal.WithdrawAtMaturity
                    ? Text("ui.ahorro.al_vencer", WeekOfMonthLabel(due), T("ui.mes." + due.Month))
                    : Text("ui.ahorro.vence", WeekOfMonthLabel(due), T("ui.mes." + due.Month));
            }
            else if (goal.Met)
            {
                status = T("ui.ahorro.cumplida");
            }

            // Cuánto puedes guardar ahora: lo que falta y partes de tu saldo, sin repetir.
            var deposits = new List<SavingsAmountView>();
            if (!running && player.Money > 0)
            {
                decimal missing = target > 0 ? target - goal.Balance : 0;
                if (missing > 0 && missing <= player.Money)
                {
                    deposits.Add(new SavingsAmountView(missing, Text("ui.ahorro.guardar_falta", MoneyLabel(missing))));
                }

                foreach (decimal share in new[] { 0.1m, 0.25m, 0.5m })
                {
                    decimal amount = RoundAmount(player.Money * share);
                    if (amount > 0 && amount <= player.Money && (missing <= 0 || amount < missing) && deposits.All(d => d.Amount != amount))
                    {
                        deposits.Add(new SavingsAmountView(amount, Text("ui.ahorro.guardar", MoneyLabel(amount))));
                    }
                }
            }

            foreach (SavingsAmountView option in deposits)
            {
                option.GainLabel = Text("ui.ahorro.pones_gana", T(goal.KindId));
                option.LossLabel = Text("ui.ahorro.pones_pierde", MoneyLabel(option.Amount));
            }

            string withdraw = goal.Balance <= 0 || (running && goal.WithdrawAtMaturity)
                ? string.Empty
                : T(running ? "ui.ahorro.sacar_al_vencer" : "ui.ahorro.sacar");
            string where = product == null
                ? string.Empty
                : deposit
                    ? Text("ui.ahorro.en_plazo", InSentence(T(product.Id)), TermLabel(goal.TermDays))
                    : Text("ui.ahorro.en", InSentence(T(product.Id)));
            return new SavingsGoalView(
                goal.Id,
                T(goal.KindId),
                MoneyLabel(goal.Balance),
                target > 0 ? Text("ui.ahorro.de", MoneyLabel(target)) : string.Empty,
                percent,
                where,
                status,
                OptionalTexts(goal.KindId + ".ganas"),
                deposits,
                withdraw,
                goal.Balance <= 0)
            {
                KindId = goal.KindId,
                MonthsLabel = GoalMonths(player, savings, goal),
            };
        }

        /// <summary>Un texto de la tabla de idioma como lista de una línea, o vacía si no existe.</summary>
        private IReadOnlyList<string> OptionalTexts(string key, params object[] values) =>
            HasText(key) ? new[] { Text(key, values) } : Array.Empty<string>();

        /// <summary>Abres una meta de ahorro (D6-3c), guardada en ese producto (y, si es un depósito, a ese plazo).</summary>
        public BankAnswerView OpenSavingsGoal(string kindId, string productId, int termDays = 0)
        {
            Economy.SavingsRules.Refusal refusal = Economy.SavingsRules.Open(Session.World, Session.Content, Session.World.Player, kindId, productId, termDays, out _);
            return refusal == Economy.SavingsRules.Refusal.None
                ? new BankAnswerView(true, Text("ui.ahorro.abierta", T(kindId)), Text("ui.ahorro.abierta_detalle", InSentence(T(productId))))
                : new BankAnswerView(false, T("ui.ahorro.no"), SavingsRefusal(refusal, null));
        }

        /// <summary>Guardas plata de tu saldo en una meta (D6-3c).</summary>
        public BankAnswerView SaveInGoal(int goalId, decimal amount)
        {
            Character player = Session.World.Player;
            Economy.SavingsRules.Refusal refusal = Economy.SavingsRules.Deposit(Session.World, Session.Content, player, goalId, amount);
            Economy.SavingsGoal? goal = player.Account?.Goals.FirstOrDefault(g => g.Id == goalId);
            return refusal == Economy.SavingsRules.Refusal.None
                ? new BankAnswerView(true, Text("ui.ahorro.guardado", MoneyLabel(amount)), Text("ui.ahorro.guardado_detalle", T(goal!.KindId), MoneyLabel(goal.Balance)))
                : new BankAnswerView(false, T("ui.ahorro.no"), SavingsRefusal(refusal, goal));
        }

        /// <summary>
        /// Sacas todo lo de una meta a tu saldo (D6-3c). Un depósito a plazo que no ha vencido no se
        /// puede sacar: queda pedido y te llega el día que vence.
        /// </summary>
        public BankAnswerView WithdrawFromGoal(int goalId)
        {
            Character player = Session.World.Player;
            Economy.SavingsGoal? goal = player.Account?.Goals.FirstOrDefault(g => g.Id == goalId);
            decimal before = goal?.Balance ?? 0;
            Economy.SavingsRules.Refusal refusal = Economy.SavingsRules.Withdraw(Session.World, Session.Content, player, goalId, 0);
            if (refusal == Economy.SavingsRules.Refusal.None)
            {
                return new BankAnswerView(true, Text("ui.ahorro.sacado", MoneyLabel(before)), T("ui.ahorro.sacado_detalle"));
            }

            return new BankAnswerView(false, T(refusal == Economy.SavingsRules.Refusal.Locked ? "ui.ahorro.no_vence" : "ui.ahorro.no"), SavingsRefusal(refusal, goal));
        }

        /// <summary>Cierras una meta vacía (D6-3c).</summary>
        public void CloseSavingsGoal(int goalId) => Economy.SavingsRules.Close(Session.World.Player, goalId);

        /// <summary>Eliges cuánto del sueldo se aparta apenas llega (D6-3c): 0, 0,05, 0,1 o 0,2.</summary>
        public void SetSavingsAside(double rate) => Economy.SavingsRules.SetAside(Session.Content, Session.World.Player, rate);

        private string SavingsRefusal(Economy.SavingsRules.Refusal refusal, Economy.SavingsGoal? goal)
        {
            switch (refusal)
            {
                case Economy.SavingsRules.Refusal.AlreadyHas:
                    return T("ui.ahorro.ya_tienes");
                case Economy.SavingsRules.Refusal.NoMoney:
                    return T("ui.ahorro.sin_plata");
                case Economy.SavingsRules.Refusal.Locked:
                    return goal?.Maturity == null
                        ? string.Empty
                        : Text("ui.ahorro.al_vencer", WeekOfMonthLabel(goal.Maturity.Value), T("ui.mes." + goal.Maturity.Value.Month));
                case Economy.SavingsRules.Refusal.Empty:
                    return T("ui.ahorro.vacia");
                default:
                    return T("ui.ahorro.no_se_puede");
            }
        }

        /// <summary>0,3 → "30"; 0,345 → "34,5".</summary>
        private string Percent(double rate) =>
            Math.Round(rate * 100, 1).ToString("0.#", new NumberFormatInfo { NumberDecimalSeparator = T("ui.separador_decimal") });

        /// <summary>Cuántos avisos de la app del banco se muestran (los más nuevos).</summary>
        public const int BankAppNotices = 30;

        /// <summary>
        /// La app de casas de tu celular (D7b-1a): "Mi Techo" en Chile. Los avisos de venta de este
        /// mes en una comuna (la tuya si ahí se venden casas, o la primera), con el precio en UF y en
        /// pesos, lo que pagarías al mes y si cumples lo que piden los bancos. Null si no tienes la app.
        /// </summary>
        public HomeMarketView? HomeMarket(string? communeId = null)
        {
            World world = Session.World;
            Character player = world.Player;
            PurchaseTermsDefinition? terms = PurchaseRules.Terms(Session.Content, player);
            IReadOnlyList<CommuneDefinition> communes = PurchaseRules.Communes(Session.Content, player);
            if (terms == null || communes.Count == 0 || !PurchaseRules.HasApp(world, Session.Content, player))
            {
                return null;
            }

            CommuneDefinition commune = communes.FirstOrDefault(c => c.Id == communeId)
                ?? communes.FirstOrDefault(c => c.Id == player.Residence?.CommuneId)
                ?? communes[0];
            decimal unitValue = PurchaseRules.UnitValue(world, Session.Content, player);
            var rows = new List<HomeSaleRowView>();
            foreach (SaleListing listing in PurchaseRules.Listings(world, Session.Content, player, commune.Id))
            {
                PurchaseQuote quote = PurchaseRules.ListingQuote(world, Session.Content, player, listing);
                IReadOnlyList<KeyValuePair<PurchaseRules.Requirement, bool>> check = PurchaseRules.Check(Session.Content, player, quote);
                bool meets = check.All(c => c.Value);
                string fit = meets
                    ? T("ui.mitecho.cumples")
                    : T("ui.mitecho.corto." + check.First(c => !c.Value).Key.ToString().ToLowerInvariant());
                rows.Add(new HomeSaleRowView(
                    listing.Id,
                    listing.TypeId,
                    HousingRules.FormOf(Session.Content, player, listing.TypeId),
                    HousingClass(player, listing.TypeId),
                    T(listing.TypeId + ".titulo"),
                    DwellingDetails(player, listing.TypeId, listing.Floor, withExtras: false),
                    UnitLabel(terms, listing.UnitPrice),
                    MoneyLabel(quote.Price),
                    Text("ui.mitecho.al_mes", MoneyLabel(quote.Payment)),
                    meets,
                    fit));
            }

            decimal savings = PurchaseRules.Savings(player);
            return new HomeMarketView(
                terms.AppId,
                T(terms.AppId),
                communes.Select(c => new HomeMarketCommuneView(c.Id, T(c.Id), c.Id == commune.Id)).ToList(),
                commune.Id,
                T(commune.Id),
                rows,
                Text("ui.mitecho.nota", Percent(terms.MinDownPayment), terms.ListingTermYears, Percent(terms.AnnualRate)),
                Text("ui.mitecho.tienes_pie", MoneyLabel(savings), UnitLabel(terms, unitValue > 0 ? Math.Floor(savings / unitValue) : 0)))
            {
                Visit = HomeVisit(),
                Brand = terms.Brand,
            };
        }

        /// <summary>
        /// Un aviso de venta abierto (D7b-1a): la vivienda, el precio, las cuentas del crédito con el
        /// pie mínimo y el plazo del aviso, y lo que piden los bancos con si lo cumples. Null si el
        /// aviso ya no está (los avisos duran el mes).
        /// </summary>
        public HomeSaleDetailView? HomeSale(string listingId)
        {
            World world = Session.World;
            Character player = world.Player;
            PurchaseTermsDefinition? terms = PurchaseRules.Terms(Session.Content, player);
            SaleListing? listing = terms == null ? null : PurchaseRules.Find(world, Session.Content, player, listingId);
            if (terms == null || listing == null)
            {
                return null;
            }

            PurchaseQuote quote = PurchaseRules.ListingQuote(world, Session.Content, player, listing);
            decimal savings = PurchaseRules.Savings(player);
            string scheduleWhyNot = player.HomePurchase?.ListingId == listing.Id ? T("ui.mitecho.ya_la_ves")
                : player.Home != null ? T("ui.mitecho.ya_tienes_casa")
                : !HomeVisitRules.CanSchedule(world, Session.Content, player) ? T("ui.mitecho.viendo_otra")
                : Life.FreeTimeRules.Left(world, Session.Content, player) < 1 ? T("ui.mitecho.sin_tardes")
                : string.Empty;
            var requirements = new List<RequirementView>();
            foreach (KeyValuePair<PurchaseRules.Requirement, bool> requirement in PurchaseRules.Check(Session.Content, player, quote))
            {
                string label = requirement.Key switch
                {
                    PurchaseRules.Requirement.DownPayment => Text("ui.mitecho.pide.pie", UnitLabel(terms, quote.UnitDownPayment), Percent(quote.DownShare), MoneyLabel(savings)),
                    PurchaseRules.Requirement.Income => Text(PartnerLoanRules.PartnerIncome(Session.World, Session.Content, Session.World.Player) > 0 ? "ui.mitecho.pide.renta_pareja" : "ui.mitecho.pide.renta", MoneyLabel(PurchaseRules.IncomeNeeded(Session.Content, player, quote)), MoneyLabel(quote.Net)),
                    _ => Text("ui.mitecho.pide.antiguedad", terms.MonthsInJob, player.Job == null ? 0 : player.Job.MonthsInJob),
                };
                requirements.Add(new RequirementView(label, requirement.Value));
            }

            var lines = new List<HomeSaleLineView>
            {
                new HomeSaleLineView(Text("ui.mitecho.linea.pie", Percent(quote.DownShare)), UnitLabel(terms, quote.UnitDownPayment) + " · " + MoneyLabel(quote.DownPayment)),
                new HomeSaleLineView(T("ui.mitecho.linea.prestamo"), UnitLabel(terms, quote.UnitLoan)),
                new HomeSaleLineView(Text("ui.mitecho.linea.dividendo", quote.Years), UnitLabel(terms, quote.UnitPayment, decimals: 1) + " · " + MoneyLabel(quote.Payment)),
                new HomeSaleLineView(T("ui.mitecho.linea.sueldo"), quote.Net > 0 ? Percent(quote.PaymentShare) : T("ui.mitecho.sin_sueldo")),
                new HomeSaleLineView(T("ui.mitecho.linea.gastos"), MoneyLabel(quote.Costs)),
            };

            return new HomeSaleDetailView(
                listing.Id,
                listing.TypeId,
                HousingRules.FormOf(Session.Content, player, listing.TypeId),
                HousingClass(player, listing.TypeId),
                T(listing.TypeId + ".titulo") + " · " + T(listing.CommuneId),
                DwellingDetails(player, listing.TypeId, listing.Floor, withExtras: true),
                UnitLabel(terms, listing.UnitPrice),
                Text("ui.mitecho.en_pesos", MoneyLabel(quote.Price)),
                listing.BaseCommonFees > 0 ? Text("ui.mitecho.gastos_comunes", MoneyLabel(ListingRules.Today(world, player, listing.BaseCommonFees))) : string.Empty,
                lines,
                requirements,
                Text("ui.mitecho.nota_detalle", Percent(terms.MaxPaymentShare)))
            {
                CanSchedule = scheduleWhyNot.Length == 0,
                ScheduleLabel = scheduleWhyNot.Length == 0 ? T("ui.mitecho.pedir_visita") : scheduleWhyNot,
                Visit = player.HomePurchase?.ListingId == listing.Id ? HomeVisit() : null,
            };
        }

        /// <summary>
        /// La casa que estás viendo para comprar (D7b-1b): cuál, con qué corredor, en qué va y qué
        /// puedes hacer. Null si no estás viendo ninguna.
        /// </summary>
        public HomeVisitView? HomeVisit()
        {
            World world = Session.World;
            Character player = world.Player;
            OwnedHome? owned = player.HomePurchase == null ? player.Home : null;
            HomePurchase? purchase = player.HomePurchase ?? owned?.Purchase;
            PurchaseTermsDefinition? terms = PurchaseRules.Terms(Session.Content, player);
            if (purchase == null || terms == null)
            {
                return null;
            }

            Character? agent = world.TryGetCharacter(purchase.AgentId, out Character? person) ? person : null;
            string agentName = agent == null ? string.Empty : FullName(agent);
            string agentFirst = agent == null ? string.Empty : agent.FirstName;
            string agentJob = T("ui.mitecho.corredor." + (agent?.Sex == Sex.Female ? "f" : "m"));
            string stage;
            string status;
            switch (owned != null ? (HomePurchaseStage?)null : purchase.Stage)
            {
                case null:
                    // Ya es tuya (D7b-2a-3): vives ahí o te mudas cuando se cumpla el aviso del arriendo.
                    stage = "tuya";
                    status = owned!.LivesThere ? T("ui.mitecho.estado.tuya")
                        : owned.MoveDate is GameDate move ? Text("ui.mitecho.estado.te_mudas", DateLabel(move))
                        : T("ui.mitecho.estado.tuya");
                    break;
                case HomePurchaseStage.VisitScheduled:
                    stage = "visita";
                    status = Text("ui.mitecho.estado.visita", DateLabel(purchase.VisitDate), agentFirst, agentJob);
                    break;
                case HomePurchaseStage.Visited:
                    stage = "vista";
                    status = purchase.OfferUnitPrice == null
                        ? T("ui.mitecho.estado.vista")
                        : Text("ui.mitecho.estado.rechazada", UnitLabel(terms, purchase.OfferUnitPrice.Value));
                    break;
                case HomePurchaseStage.OfferSent:
                    stage = "oferta";
                    status = Text("ui.mitecho.estado.oferta", UnitLabel(terms, purchase.OfferUnitPrice ?? purchase.UnitPrice), agentFirst);
                    break;
                case HomePurchaseStage.ReadyToSign:
                    stage = "papeles";
                    status = T("ui.mitecho.estado.listos");
                    break;
                case HomePurchaseStage.Signed:
                    stage = "papeles";
                    status = T("ui.mitecho.estado.firmada");
                    break;
                case HomePurchaseStage.Registered:
                    stage = "papeles";
                    status = T("ui.mitecho.estado.inscrita");
                    break;
                case HomePurchaseStage.Financed when purchase.Paperwork != null:
                    stage = "papeles";
                    status = T("ui.mitecho.estado.papeles");
                    break;
                case HomePurchaseStage.Financed:
                    stage = "decidida";
                    status = purchase.PaidWith == MortgageRules.Cash
                        ? T("ui.mitecho.estado.contado")
                        : Text("ui.mitecho.estado.credito", T(purchase.PaidWith ?? string.Empty), purchase.Years ?? terms.ListingTermYears);
                    break;
                default:
                    stage = "elegida";
                    status = purchase.AgreedUnitPrice < purchase.UnitPrice
                        ? Text("ui.mitecho.estado.elegida_rebaja", UnitLabel(terms, purchase.UnitPrice))
                        : T("ui.mitecho.estado.elegida");
                    int waiting = purchase.Requests.Count(r => r.Result == null);
                    if (waiting > 0)
                    {
                        status = waiting == 1 ? T("ui.mitecho.estado.esperando_banco") : Text("ui.mitecho.estado.esperando_bancos", waiting);
                    }

                    break;
            }

            // Se decide después de verla: antes de la visita, solo esperar.
            bool seen = owned == null && purchase.Stage == HomePurchaseStage.Visited;
            return new HomeVisitView(
                purchase.ListingId,
                purchase.TypeId,
                HousingRules.FormOf(Session.Content, player, purchase.TypeId),
                HousingClass(player, purchase.TypeId),
                T(purchase.TypeId + ".titulo") + " · " + T(purchase.CommuneId),
                UnitLabel(terms, purchase.AgreedUnitPrice),
                agentName,
                purchase.AgentId,
                stage,
                status,
                seen && HomeVisitRules.CanChoose(player),
                seen && HomeVisitRules.CanOffer(player),
                seen && HomeVisitRules.CanOffer(player) ? Text("ui.mitecho.ofrecer", UnitLabel(terms, HomeVisitRules.OfferPrice(Session.Content, player))) : string.Empty)
            {
                CanPay = owned == null && MortgageRules.CanDecide(player),
                HasPaperwork = purchase.Paperwork != null,
            };
        }

        /// <summary>
        /// "Mis trámites" (D7b-2): los pasos de los papeles de la casa que compras, con su símbolo, lo
        /// que pasa en cada uno y los plazos que corren. Null si todavía no decides cómo la pagas.
        /// </summary>
        public HomePaperworkView? HomeProcedures()
        {
            World world = Session.World;
            Character player = world.Player;
            OwnedHome? owned = player.HomePurchase == null ? player.Home : null;
            HomePurchase? purchase = player.HomePurchase ?? owned?.Purchase;
            HomePaperwork? papers = purchase?.Paperwork;
            PurchaseTermsDefinition? terms = PurchaseRules.Terms(Session.Content, player);
            if (purchase == null || papers == null || terms == null)
            {
                return null;
            }

            string agent = world.TryGetCharacter(purchase.AgentId, out Character? person) ? person.FirstName : string.Empty;
            bool loan = PaperworkRules.WithLoan(player);
            string? due = PaperworkRules.Due(world, player);
            var steps = new List<PaperworkStepView>();
            if (loan)
            {
                steps.Add(new PaperworkStepView(PaperworkStepView.Done, T("ui.tramites.preaprobacion"),
                    papers.ApprovalExpires is GameDate expires ? Text("ui.tramites.preaprobacion.vale", T(purchase.PaidWith!), DateLabel(expires)) : T(purchase.PaidWith!)));
            }

            // Lo que te contó el vecino antes de la promesa (D7b-2a-4), si le preguntaste.
            if (purchase.NeighborAsked)
            {
                steps.Add(new PaperworkStepView(PaperworkStepView.Done, T("ui.tramites.vecino"), T("ui.tramites.vecino." + (purchase.Secret ?? "nada"))));
            }

            // La promesa.
            string promiseState;
            string promise;
            if (papers.PromiseSigned)
            {
                promiseState = PaperworkStepView.Done;
                promise = Text("ui.tramites.promesa.firmada", MoneyLabel(papers.Deposit), DateLabel(papers.SigningDeadline!.Value))
                    + (papers.RefundClause ? " " + T("ui.tramites.promesa.con_devolucion") : string.Empty);
            }
            else if (papers.AskedClause != null)
            {
                promiseState = PaperworkStepView.Running;
                promise = Text("ui.tramites.promesa.pediste." + papers.AskedClause, agent);
            }
            else if (due == PaperworkRules.Promise || due == PaperworkRules.ClauseRefusedStep)
            {
                promiseState = PaperworkStepView.Decide;
                promise = due == PaperworkRules.ClauseRefusedStep ? T("ui.tramites.promesa.no_aceptaron") : Text("ui.tramites.promesa.hoy", agent);
            }
            else
            {
                promiseState = PaperworkStepView.Running;
                promise = Text("ui.tramites.promesa.agendada", DateLabel(papers.PromiseDate), agent, UnitLabel(terms, PaperworkRules.DepositUnits(Session.Content, player)));
            }

            steps.Add(new PaperworkStepView(promiseState, T("ui.tramites.promesa"), promise));

            // El certificado de dominio que pediste antes de firmar la promesa (D7b-2a-4), si lo pediste.
            if (papers.DeedChecked)
            {
                string deed = papers.PromiseSigned ? PaperworkRules.DeedOk : PaperworkRules.DeedResult(world, player);
                string deedState = deed == PaperworkRules.DeedAsked ? PaperworkStepView.Running
                    : deed == PaperworkRules.DeedMismatch ? PaperworkStepView.Decide
                    : PaperworkStepView.Done;
                steps.Add(new PaperworkStepView(deedState, T("ui.tramites.dominio"), T("ui.tramites.dominio." + deed)));
            }

            // La tasación (solo con crédito: la pide el banco).
            if (loan)
            {
                string state = PaperworkStepView.Waiting;
                string detail = T("ui.tramites.tasacion.despues");
                if (papers.AppraisalUnit is decimal appraisal)
                {
                    bool low = appraisal < purchase.AgreedUnitPrice;
                    state = due == PaperworkRules.LowAppraisalStep ? PaperworkStepView.Decide : papers.DiscountAsked ? PaperworkStepView.Running : PaperworkStepView.Done;
                    detail = papers.DiscountAsked ? Text("ui.tramites.tasacion.pediste_rebaja", UnitLabel(terms, appraisal), agent)
                        : low ? Text("ui.tramites.tasacion.baja", UnitLabel(terms, appraisal), UnitLabel(terms, purchase.AgreedUnitPrice))
                        : Text("ui.tramites.tasacion.ok", UnitLabel(terms, appraisal));
                }
                else if (papers.AppraisalDate is GameDate when)
                {
                    state = PaperworkStepView.Running;
                    detail = Text("ui.tramites.tasacion.viene", DateLabel(when));
                }

                steps.Add(new PaperworkStepView(state, T("ui.tramites.tasacion"), detail));
            }

            // El estudio de títulos.
            {
                string state = PaperworkStepView.Waiting;
                string detail = T(loan ? "ui.tramites.titulos.banco" : "ui.tramites.titulos.abogado");
                if (papers.TitlesDone)
                {
                    state = PaperworkStepView.Done;
                    detail = papers.TitleProblem == null ? T("ui.tramites.titulos.limpios") : Text("ui.tramites.titulos.con", T("ui.tramites.problema." + papers.TitleProblem));
                }
                else if (due == PaperworkRules.TitlesStep)
                {
                    state = PaperworkStepView.Decide;
                    detail = Text("ui.tramites.titulos.encontro", T("ui.tramites.problema." + papers.TitleProblem));
                }
                else if (papers.WaitingFix && papers.TitlesDate is GameDate fix)
                {
                    state = PaperworkStepView.Running;
                    detail = Text("ui.tramites.titulos.arreglando", T("ui.tramites.problema." + papers.TitleProblem), DateLabel(fix));
                }
                else if (papers.TitlesDate is GameDate end && papers.PromiseSigned)
                {
                    state = PaperworkStepView.Running;
                    detail = Text("ui.tramites.titulos.termina", DateLabel(end));
                }

                steps.Add(new PaperworkStepView(state, T("ui.tramites.titulos"), detail));
            }

            // La plata, la firma y la inscripción (D7b-2a-2).
            bool ready = papers.TitlesDone && !papers.Signed;
            decimal needed = ready ? SigningRules.Needed(world, Session.Content, player) : 0;
            decimal have = ready ? SigningRules.Available(world, Session.Content, player) : 0;
            steps.Add(papers.Signed
                ? new PaperworkStepView(PaperworkStepView.Done, T("ui.tramites.plata"), Text("ui.tramites.plata.pagado", MoneyLabel(papers.CostsPaid)))
                : ready
                    ? new PaperworkStepView(have >= needed ? PaperworkStepView.Done : PaperworkStepView.Running, T("ui.tramites.plata"),
                        have >= needed ? T("ui.tramites.plata.alcanza") : Text("ui.tramites.plata.faltan", MoneyLabel(needed - have)))
                    : new PaperworkStepView(PaperworkStepView.Waiting, T("ui.tramites.plata"), T("ui.tramites.plata.detalle")));
            if (papers.Signed)
            {
                steps.Add(new PaperworkStepView(PaperworkStepView.Done, T("ui.tramites.firma"), T("ui.tramites.firma.firmada")));
            }
            else if (due == SigningRules.SigningStep)
            {
                steps.Add(new PaperworkStepView(PaperworkStepView.Decide, T("ui.tramites.firma"), Text("ui.tramites.promesa.hoy", agent)));
            }
            else if (papers.SigningDate is GameDate signing)
            {
                steps.Add(new PaperworkStepView(PaperworkStepView.Running, T("ui.tramites.firma"), Text("ui.tramites.firma.dia", DateLabel(signing))));
            }
            else
            {
                steps.Add(new PaperworkStepView(PaperworkStepView.Waiting, T("ui.tramites.firma"), T("ui.tramites.firma.detalle")));
            }

            steps.Add(papers.Registered
                ? new PaperworkStepView(PaperworkStepView.Done, T("ui.tramites.inscripcion"), Text("ui.tramites.inscripcion.inscrita", Number(papers.Folio), Number(papers.Number)))
                : papers.Signed && papers.RegistryDate is GameDate registry
                    ? new PaperworkStepView(PaperworkStepView.Running, T("ui.tramites.inscripcion"), Text("ui.tramites.inscripcion.llega", DateLabel(registry)))
                    : new PaperworkStepView(PaperworkStepView.Waiting, T("ui.tramites.inscripcion"), T("ui.tramites.inscripcion.detalle")));

            // Las llaves y la mudanza (D7b-2a-3).
            if (owned != null)
            {
                steps.Add(new PaperworkStepView(PaperworkStepView.Done, T("ui.tramites.llaves"), Text("ui.tramites.llaves.tienes", DateLabel(owned.KeysDate))));
            }
            else if (due == HomeKeysRules.KeysStep)
            {
                steps.Add(new PaperworkStepView(PaperworkStepView.Decide, T("ui.tramites.llaves"), Text("ui.tramites.llaves.hoy", agent)));
            }
            else if (papers.KeysDate is GameDate keys)
            {
                steps.Add(new PaperworkStepView(PaperworkStepView.Running, T("ui.tramites.llaves"), Text("ui.tramites.llaves.dia", DateLabel(keys), agent)));
            }
            else
            {
                steps.Add(new PaperworkStepView(PaperworkStepView.Waiting, T("ui.tramites.llaves"), T("ui.tramites.llaves.detalle")));
            }

            steps.Add(owned?.LivesThere == true
                ? new PaperworkStepView(PaperworkStepView.Done, T("ui.tramites.mudanza"), Text("ui.tramites.mudanza.vives", DateLabel(owned.MovedOn ?? owned.KeysDate)))
                : owned?.MoveDate is GameDate moving
                    ? new PaperworkStepView(PaperworkStepView.Running, T("ui.tramites.mudanza"), Text("ui.tramites.mudanza.dia", DateLabel(moving)))
                    : new PaperworkStepView(PaperworkStepView.Waiting, T("ui.tramites.mudanza"), T("ui.tramites.mudanza.detalle")));

            int done = steps.Count(st => st.State == PaperworkStepView.Done);
            var deadlines = new List<string>();
            if (loan && papers.ApprovalExpires is GameDate approval)
            {
                deadlines.Add(Text("ui.tramites.plazo.preaprobacion", T(purchase.PaidWith!), DateLabel(approval), Math.Max(0, approval.WeeksSince(world.Date))));
            }

            if (papers.SigningDeadline is GameDate deadline && !papers.Signed)
            {
                deadlines.Add(Text("ui.tramites.plazo.firma", DateLabel(deadline), Math.Max(0, deadline.WeeksSince(world.Date))));
            }

            bool keepsDeposit = !papers.PromiseSigned || papers.WaitingFix || (papers.TitleProblem != null && !papers.TitlesDone);
            var lines = new List<HomeSaleLineView>();
            var reading = new List<string>();
            decimal unit = PurchaseRules.UnitValue(world, Session.Content, player);
            if (ready)
            {
                decimal down = SigningRules.DownToPay(world, Session.Content, player);
                lines.Add(new HomeSaleLineView(T(loan ? "ui.tramites.plata.pie" : "ui.tramites.plata.pie_contado"), UnitLabel(terms, down / unit, 1)));
                foreach (KeyValuePair<string, decimal> cost in SigningRules.Costs(world, Session.Content, player))
                {
                    lines.Add(new HomeSaleLineView(T(SigningRules.CostText(cost.Key)), UnitLabel(terms, cost.Value / unit, 1)));
                }

                if (papers.SigningDate != null)
                {
                    reading.Add(Text("ui.tramites.firma.precio", UnitLabel(terms, purchase.AgreedUnitPrice), player.FirstName + " " + player.LastName));
                    if (loan)
                    {
                        MortgageBankDefinition? bank = MortgageRules.Banks(Session.Content, player).FirstOrDefault(b => b.BankId == purchase.PaidWith);
                        double rate = bank == null ? terms.AnnualRate : MortgageRules.RateOf(player, bank);
                        reading.Add(Text("ui.tramites.firma.credito", UnitLabel(terms, SigningRules.LoanUnits(player)), purchase.Years ?? terms.ListingTermYears,
                            (rate * 100).ToString("0.0", CultureInfo.InvariantCulture).Replace(".", T("ui.separador_decimal"))));
                        reading.Add(T("ui.tramites.firma.seguros"));
                    }
                    else
                    {
                        reading.Add(T("ui.tramites.firma.contado"));
                    }
                }
            }

            var documents = new List<HomeSaleLineView>();
            if (papers.PromiseSigned)
            {
                documents.Add(new HomeSaleLineView(T("ui.tramites.papel.promesa"), MoneyLabel(papers.Deposit)));
            }

            if (papers.Signed)
            {
                documents.Add(new HomeSaleLineView(T("ui.tramites.papel.escritura"), UnitLabel(terms, purchase.AgreedUnitPrice)));
            }

            if (papers.Registered)
            {
                documents.Add(new HomeSaleLineView(T("ui.tramites.papel.inscripcion"),
                    Text("ui.tramites.inscripcion.inscrita", Number(papers.Folio), Number(papers.Number))));
            }

            return new HomePaperworkView(
                T(purchase.TypeId + ".titulo") + " · " + T(purchase.CommuneId),
                UnitLabel(terms, purchase.AgreedUnitPrice),
                steps.Count == 0 ? 0 : (double)done / steps.Count,
                Text("ui.tramites.paso", Math.Min(done + 1, steps.Count), steps.Count),
                steps,
                deadlines,
                owned != null ? T("ui.tramites.nota.tuya")
                    : papers.Registered ? T("ui.tramites.siguiente.llaves") : T(loan ? "ui.tramites.nota.credito" : "ui.tramites.nota.contado"))
            {
                DesistLabel = papers.Signed ? string.Empty
                    : keepsDeposit ? T("ui.tramites.echarse_atras") : Text("ui.tramites.echarse_atras.pierdes", MoneyLabel(papers.Deposit)),
                MoneyLines = lines,
                MoneyTotal = ready ? Text("ui.tramites.plata.necesitas", UnitLabel(terms, needed / unit, 1), MoneyLabel(needed)) : string.Empty,
                MoneyHave = ready ? Text("ui.tramites.plata.tienes", MoneyLabel(have)) : string.Empty,
                MoneyGap = !ready ? string.Empty : have >= needed ? T("ui.tramites.plata.alcanza") : Text("ui.tramites.plata.faltan", MoneyLabel(needed - have)),
                MoneyShort = ready && have < needed,
                MoneyProgress = !ready || needed <= 0 ? 0 : Math.Min(1, (double)(have / needed)),
                Reading = reading,
                Papers = documents,
                Lease = LeaseNotice(player, papers),
                NoticeLabel = HomeKeysRules.CanGiveNotice(player) && HomeKeysRules.HasNoticeMonths(Session.Content, player) ? T("ui.tramites.arriendo.avisar") : string.Empty,
                Dividend = DividendLabel(player, terms, unit),
            };
        }

        /// <summary>Tu arriendo mientras compras (D7b-2a-3): el aviso que pide, cuándo avisaste y cuánto pagarías si te vas hoy.</summary>
        private IReadOnlyList<string> LeaseNotice(Character player, HomePaperwork papers)
        {
            var lines = new List<string>();
            if (player.Lease == null || !papers.PromiseSigned || player.Home?.LivesThere == true)
            {
                return lines;
            }

            World world = Session.World;
            int months = PaperworkRules.Definition(Session.Content, player)?.LeaseNoticeMonths ?? 0;
            if (months == 0)
            {
                // Argentina: sin aviso; si te vas antes de que termine el contrato pagas una multa.
                decimal fine = HomeKeysRules.NoticeCost(world, Session.Content, player);
                if (fine > 0)
                {
                    lines.Add(Text("ui.tramites.arriendo.multa", player.Lease.MonthsLeft, MoneyLabel(fine)));
                }

                return lines;
            }

            lines.Add(Text("ui.tramites.arriendo.pide", months));
            if (HomeKeysRules.NoticeEnds(Session.Content, player) is GameDate ends)
            {
                lines.Add(ends.TotalWeeks <= world.Date.TotalWeeks
                    ? T("ui.tramites.arriendo.cumplido")
                    : Text("ui.tramites.arriendo.avisaste", DateLabel(player.Lease.NoticeGivenOn!.Value), DateLabel(ends)));
            }

            int toPay = HomeKeysRules.MonthsToPay(world, Session.Content, player);
            if (toPay > 0)
            {
                lines.Add(Text("ui.tramites.arriendo.pagarias", toPay, MoneyLabel(HomeKeysRules.NoticeCost(world, Session.Content, player))));
            }

            return lines;
        }

        /// <summary>El dividendo de cada mes con sus seguros, en la unidad del país y en pesos (vacío sin crédito).</summary>
        private string DividendLabel(Character player, PurchaseTermsDefinition terms, decimal unit)
        {
            decimal dividend = HomeKeysRules.Dividend(Session.World, Session.Content, player);
            Economy.Debt? mortgage = HomeKeysRules.Mortgage(Session.Content, player);
            return dividend <= 0 || mortgage == null || unit <= 0
                ? string.Empty
                : Text("ui.tramites.dividendo.desde", UnitLabel(terms, dividend / unit, 1), MoneyLabel(dividend), mortgage.RemainingInstallments);
        }

        /// <summary>Los pies que se pueden elegir en "¿Cómo la pagas?", desde el mínimo del país.</summary>
        private static readonly double[] DownSteps = { 0.1, 0.2, 0.3, 0.4, 0.5 };

        /// <summary>
        /// "¿Cómo la pagas?" (D7b-1c) para la casa que eligió: al contado si le alcanza, o con crédito
        /// con ese pie y esos años (si no se dan, los que ya pidió, o el pie mínimo y el plazo del
        /// aviso), con lo que piden los bancos y lo que contestó cada uno. Null si no ha elegido casa.
        /// </summary>
        public HomePayView? HomePay(double? downShare = null, int? years = null)
        {
            World world = Session.World;
            Character player = world.Player;
            HomePurchase? purchase = player.HomePurchase;
            PurchaseTermsDefinition? terms = PurchaseRules.Terms(Session.Content, player);
            if (purchase == null || terms == null || !MortgageRules.CanDecide(player))
            {
                return null;
            }

            double down = downShare ?? purchase.DownShare ?? terms.MinDownPayment;
            int term = years ?? purchase.Years ?? terms.ListingTermYears;
            bool locked = purchase.Requests.Any(r => r.Result == null);
            if (locked)
            {
                // Mientras los bancos revisan, se ve lo que se pidió.
                down = purchase.DownShare ?? down;
                term = purchase.Years ?? term;
            }

            SaleListing listing = MortgageRules.ListingOf(purchase);
            PurchaseQuote quote = PurchaseRules.Quote(world, Session.Content, player, listing, down, term);
            decimal savings = PurchaseRules.Savings(player);
            decimal cash = MortgageRules.CashPrice(world, Session.Content, player);
            bool canCash = MortgageRules.CanPayCash(world, Session.Content, player);
            string cashLabel = canCash
                ? Text("ui.mitecho.pagar.contado", MoneyLabel(cash))
                : Text("ui.mitecho.pagar.contado_falta", MoneyLabel(cash), MoneyLabel(cash - savings));

            var downs = DownSteps.Where(d => d >= terms.MinDownPayment - 1e-9).Select(d => new HomePayChoiceView(d, term, Percent(d) + " %", Math.Abs(d - down) < 1e-9)).ToList();
            var terms2 = terms.TermsYears.Select(y => new HomePayChoiceView(down, y, Text("ui.mitecho.pagar.anos", y), y == term)).ToList();

            var requirements = new List<RequirementView>();
            foreach (KeyValuePair<PurchaseRules.Requirement, bool> requirement in PurchaseRules.Check(Session.Content, player, quote))
            {
                string label = requirement.Key switch
                {
                    PurchaseRules.Requirement.DownPayment => Text("ui.mitecho.pide.pie", UnitLabel(terms, quote.UnitDownPayment), Percent(quote.DownShare), MoneyLabel(savings)),
                    PurchaseRules.Requirement.Income => Text(PartnerLoanRules.PartnerIncome(Session.World, Session.Content, Session.World.Player) > 0 ? "ui.mitecho.pide.renta_pareja" : "ui.mitecho.pide.renta", MoneyLabel(PurchaseRules.IncomeNeeded(Session.Content, player, quote)), MoneyLabel(quote.Net)),
                    _ => Text("ui.mitecho.pide.antiguedad", terms.MonthsInJob, player.Job == null ? 0 : player.Job.MonthsInJob),
                };
                requirements.Add(new RequirementView(label, requirement.Value));
            }

            var banks = new List<HomeBankView>();
            int requestable = 0;
            foreach (MortgageBankDefinition bank in MortgageRules.Banks(Session.Content, player))
            {
                PurchaseQuote bankQuote = MortgageRules.Quote(world, Session.Content, player, bank, down, term);
                MortgageRequest? request = MortgageRules.RequestTo(player, bank.BankId);
                string state = request == null ? "sin_pedir" : request.Result == null ? "revisando" : request.Result == MortgageRules.Approved ? "aprobado" : "rechazado";
                string status = state switch
                {
                    "sin_pedir" => T("ui.mitecho.banco.sin_pedir"),
                    "revisando" => T("ui.mitecho.banco.revisando"),
                    "aprobado" => Text("ui.mitecho.banco.aprobado", Percent(purchase.DownShare ?? down), purchase.Years ?? term),
                    _ => T("ui.mitecho.banco.no." + request!.Result),
                };
                if (state == "sin_pedir" || state == "rechazado")
                {
                    requestable++;
                }

                double rate = MortgageRules.RateOf(player, bank);
                var bankView = new HomeBankView(bank.BankId, T(bank.BankId), Text("ui.mitecho.banco.tasa", Percent(rate)),
                    Text("ui.mitecho.banco.dividendo", MoneyLabel(bankQuote.Payment)), state, status, state == "aprobado");
                if (bank.SalaryRate is double salaryRate)
                {
                    // Lo que rebaja cobrar el sueldo ahí: lo tienes, o lo que pagarías si lo tuvieras.
                    bankView.RateNote = MortgageRules.SalaryIn(player, bank)
                        ? T("ui.mitecho.banco.con_sueldo")
                        : rate <= salaryRate ? string.Empty : Text("ui.mitecho.banco.sin_sueldo", Percent(salaryRate));
                }

                if (bank.LocalRate is double localRate && rate >= localRate && bank.LocalCommunes.Contains(purchase.CommuneId) && !MortgageRules.SalaryIn(player, bank))
                {
                    bankView.RateNote = Text("ui.mitecho.banco.en_comuna", T(purchase.CommuneId));
                }

                if (terms.LaterPaymentYears > 0 && bankQuote.Payment > 0)
                {
                    decimal later = MortgageRules.PaymentLater(world, player, bankQuote.Payment, terms.LaterPaymentYears);
                    bankView.NowLabel = Text("ui.mitecho.banco.cuota_ano", 1, MoneyLabel(bankQuote.Payment));
                    bankView.LaterLabel = Text("ui.mitecho.banco.cuota_ano", terms.LaterPaymentYears + 1, MoneyLabel(later));
                    bankView.LaterRatio = (double)(later / bankQuote.Payment);
                }

                banks.Add(bankView);
            }

            // Donde el crédito se ajusta por inflación (UVA), la nota explica las dos barras de la cuota.
            string laterNote = terms.LaterPaymentYears > 0 && banks.Count > 0
                ? "\n\n" + Text("ui.mitecho.pagar.cuota_sube", terms.LaterPaymentYears + 1,
                    Percent(Math.Max(0, world.EconomyOf(player.Residence!.CountryId)?.InflationLast12Months ?? 0)))
                : string.Empty;
            string requestLabel = locked ? T("ui.mitecho.pagar.esperando")
                : requestable == 0 ? T("ui.mitecho.pagar.todos_pedidos")
                : requestable == 1 ? T("ui.mitecho.pagar.pedir_uno")
                : Text("ui.mitecho.pagar.pedir", requestable);
            var view = new HomePayView(
                T(purchase.TypeId + ".titulo") + " · " + T(purchase.CommuneId),
                UnitLabel(terms, purchase.AgreedUnitPrice) + " · " + Text("ui.mitecho.en_pesos", MoneyLabel(quote.Price)),
                cashLabel,
                canCash,
                downs,
                terms2,
                requirements,
                banks,
                !locked && requestable > 0,
                requestLabel,
                down,
                term,
                T("ui.mitecho.pagar.nota") + laterNote);
            if (PartnerLoanRules.Partner(world, Session.Content, player) is Character partner)
            {
                AddPartnerLoan(view, partner, locked);
            }

            AddDownPaymentHelp(view, down, term);
            return view;
        }

        /// <summary>
        /// Pedir el crédito entre los dos (D7b-1d-4): lo que sumaría el sueldo de tu pareja, en qué va
        /// (sin preguntarle, esperando su respuesta, te dijo que no o firma contigo), lo que el banco
        /// revisa de ella o él y el botón que toca.
        /// </summary>
        private void AddPartnerLoan(HomePayView view, Character partner, bool locked)
        {
            World world = Session.World;
            Character player = world.Player;
            HomePurchase purchase = player.HomePurchase!;
            string name = partner.FirstName;
            string income = MoneyLabel(RoommateRules.Income(world, Session.Content, partner));
            view.WithPartner = purchase.WithPartner;
            if (PartnerLoanRules.Waiting(player))
            {
                view.PartnerLabel = Text("ui.mitecho.pareja.esperando", name);
            }
            else if (purchase.PartnerAgreed == false)
            {
                GameDate? next = PartnerLoanRules.NextAsk(Session.Content, player);
                bool canAsk = PartnerLoanRules.CanAsk(world, Session.Content, player);
                view.PartnerLabel = canAsk ? Text("ui.mitecho.pareja.no_ahora", name) : Text("ui.mitecho.pareja.no", name, next == null ? string.Empty : DateLabel(next.Value));
                if (canAsk)
                {
                    view.PartnerAction = "preguntar";
                    view.PartnerButton = T("ui.mitecho.pareja.volver_a_preguntar");
                }
            }
            else if (purchase.PartnerAgreed == true)
            {
                view.PartnerLabel = purchase.WithPartner ? Text("ui.mitecho.pareja.sumado", name, income) : Text("ui.mitecho.pareja.acepto", name, income);
                if (!locked)
                {
                    view.PartnerAction = purchase.WithPartner ? "quitar" : "sumar";
                    view.PartnerButton = T(purchase.WithPartner ? "ui.mitecho.pareja.quitar" : "ui.mitecho.pareja.boton");
                }
            }
            else
            {
                view.PartnerLabel = Text("ui.mitecho.pareja.sumar", name, income);
                if (PartnerLoanRules.CanAsk(world, Session.Content, player))
                {
                    view.PartnerAction = "preguntar";
                    view.PartnerButton = Text("ui.mitecho.pareja.preguntar", name);
                }
            }

            // Sin matrimonio ni unión civil, donde el banco pide más sueldo: se dice antes de preguntar.
            if (PartnerLoanRules.OwnMinimumWithoutUnion(world, Session.Content, player, partner) is decimal own
                && PartnerLoanRules.MinimumIncome(world, Session.Content, player, partner) is decimal joint)
            {
                view.PartnerNote = Text("ui.mitecho.pareja.sin_union", MoneyLabel(own), MoneyLabel(joint));
            }

            foreach (KeyValuePair<string, bool> check in PartnerLoanRules.Review(world, Session.Content, player))
            {
                string label = check.Key == "renta"
                    ? Text("ui.mitecho.pareja.revisa.renta", MoneyLabel(PartnerLoanRules.MinimumIncome(world, Session.Content, player, partner) ?? 0))
                    : Text("ui.mitecho.pareja.revisa." + check.Key, name);
                view.PartnerReview.Add(new RequirementView(label, check.Value));
            }
        }

        /// <summary>
        /// Si no te alcanza el pie (D7b-1c2): cuánto te falta, a quién de tu familia le puedes pedir
        /// (y lo que te contestó) y la meta de ahorro, con cuánto llevas o en cuántos meses llegas.
        /// </summary>
        private void AddDownPaymentHelp(HomePayView view, double down, int term)
        {
            World world = Session.World;
            Character player = world.Player;
            if (DownPaymentHelpRules.Definition(Session.Content, player) == null)
            {
                return;
            }

            decimal shortfall = DownPaymentHelpRules.Shortfall(world, Session.Content, player, down, term);
            var family = new List<HomeHelpView>();
            foreach (KeyValuePair<string, Character> relative in DownPaymentHelpRules.Relatives(world, Session.Content, player))
            {
                FamilyHelpRequest? request = DownPaymentHelpRules.RequestTo(player, relative.Value.Id);
                string state = request == null ? "sin_pedir" : request.Amount == null ? "pensando" : request.Amount > 0 ? "ayudo" : "no_pudo";
                string status = state switch
                {
                    "sin_pedir" => T("ui.mitecho.ayuda.sin_pedir"),
                    "pensando" => Text("ui.mitecho.ayuda.pensando", MoneyLabel(request!.Asked)),
                    "ayudo" => Text("ui.mitecho.ayuda.ayudo", MoneyLabel(request!.Amount!.Value)),
                    _ => Text("ui.mitecho.ayuda.no_pudo", MoneyLabel(request!.Asked)),
                };
                if (state == "sin_pedir" && shortfall <= 0)
                {
                    continue;
                }

                bool canAsk = DownPaymentHelpRules.CanAsk(world, Session.Content, player, relative.Value.Id, shortfall);
                var asks = canAsk
                    ? DownPaymentHelpRules.AskOptions(Session.Content, player, shortfall)
                        .Select(o => new HomeHelpAskView(o.Key, Text("ui.mitecho.ayuda.pedir_monto", MoneyLabel(o.Value)))).ToList()
                    : new List<HomeHelpAskView>();
                family.Add(new HomeHelpView(relative.Value.Id, Text("ui.mitecho.ayuda." + relative.Key, relative.Value.FirstName), state, status, canAsk) { Asks = asks });
            }

            view.Family = family;
            SavingsGoal? goal = DownPaymentHelpRules.Goal(Session.Content, player);
            if (shortfall <= 0)
            {
                return;
            }

            view.ShortLabel = Text("ui.mitecho.ayuda.falta", MoneyLabel(shortfall));
            view.CanSave = DownPaymentHelpRules.CanSave(Session.Content, player, shortfall);
            int? months = DownPaymentHelpRules.MonthsToSave(Session.Content, player, shortfall);
            view.SaveLabel = goal != null
                ? Text("ui.mitecho.ahorro.llevas", MoneyLabel(goal.Balance))
                : player.Account == null ? T("ui.mitecho.ahorro.sin_cuenta")
                : months == null ? T("ui.mitecho.ahorro.sin_sueldo")
                : Text("ui.mitecho.ahorro.meses", months.Value, Percent(SavingsRules.For(Session.Content, player)!.AsideRates.Max()));
        }

        /// <summary>Le pide a alguien de tu familia esa parte de lo que te falta para el pie, con ese pie y esos años. Ver <see cref="HomeHelpView.Asks"/>.</summary>
        public void AskFamilyForDownPayment(int personId, double share, double downShare, int years) => Session.AskFamilyForDownPayment(personId, share, downShare, years);

        /// <summary>Abre una meta de ahorro por lo que te falta para el pie. Ver <see cref="HomePayView.CanSave"/>.</summary>
        public void SaveForDownPayment(double downShare, int years) => Session.SaveForDownPayment(downShare, years);

        /// <summary>La paga al contado. Ver <see cref="HomePayView.CanPayCash"/>.</summary>
        public void PayHomeCash() => Session.PayHomeCash();

        /// <summary>Pide la preaprobación con ese pie y esos años a los bancos que no se la han aprobado. Ver <see cref="HomePayView.CanRequest"/>.</summary>
        public void RequestMortgage(double downShare, int years) => Session.RequestMortgage(downShare, years);

        /// <summary>Suma o deja de sumar el sueldo de tu pareja, que ya aceptó firmar contigo.</summary>
        public void SetMortgagePartner(bool withPartner) => Session.SetMortgagePartner(withPartner);

        /// <summary>Lo que hace el botón de tu pareja en "¿Cómo la pagas?". Ver <see cref="HomePayView.PartnerAction"/>.</summary>
        public void MortgagePartnerAction(string action)
        {
            if (action == "preguntar")
            {
                Session.AskMortgagePartner();
            }
            else
            {
                Session.SetMortgagePartner(action == "sumar");
            }
        }

        /// <summary>Sigue con el crédito de ese banco. Ver <see cref="HomeBankView.CanAccept"/>.</summary>
        public void AcceptMortgage(string bankId) => Session.AcceptMortgage(bankId);

        /// <summary>Pide una visita a la casa de ese aviso (gasta una tarde libre). Ver <see cref="HomeSaleDetailView.CanSchedule"/>.</summary>
        public void ScheduleHomeVisit(string listingId) => Session.ScheduleHomeVisit(listingId);

        /// <summary>Se queda con la casa que ya vio. Ver <see cref="HomeVisitView.CanChoose"/>.</summary>
        public void ChooseHome() => Session.ChooseHome();

        /// <summary>Ofrece menos por la casa que ya vio; el dueño contesta en días. Ver <see cref="HomeVisitView.CanOffer"/>.</summary>
        public void OfferForHome() => Session.OfferForHome();

        /// <summary>Deja la casa que estaba viendo y sigue buscando.</summary>
        public void KeepLookingForHome() => Session.KeepLookingForHome();

        /// <summary>Se echa atrás con la casa cuyos papeles está haciendo (D7b-2). Ver <see cref="HomePaperworkView.DesistLabel"/>.</summary>
        public void DesistHome() => Session.DesistHome();

        /// <summary>Le avisa al arrendador que te vas (D7b-2a-3). Ver <see cref="HomePaperworkView.NoticeLabel"/>.</summary>
        public void GiveLeaseNotice() => Session.GiveLeaseNotice();

        /// <summary>Un monto en la unidad del país: "UF 2.370" (o "UF 11,9" con un decimal).</summary>
        private string UnitLabel(PurchaseTermsDefinition terms, decimal amount, int decimals = 0)
        {
            var format = new NumberFormatInfo { NumberGroupSeparator = T("ui.separador_miles"), NumberDecimalSeparator = T("ui.separador_decimal"), NumberDecimalDigits = decimals };
            string number = Math.Round(amount, decimals, MidpointRounding.AwayFromZero).ToString("N" + decimals.ToString(CultureInfo.InvariantCulture), format);
            return string.Format(CultureInfo.InvariantCulture, T(terms.Unit), number);
        }

        /// <summary>
        /// Instante, la app de fotos: tus fotos por subir, las que subiste, quién te dio me gusta y
        /// tu huella. Null si no tienes la app o todavía no tienes la edad para tener cuenta.
        /// </summary>
        public InstanteView? Instante()
        {
            World world = Session.World;
            Character player = world.Player;
            if (player.Phone == null || !player.Phone.Has(Devices.InstanteSystem.AppId) || player.AgeInYears(world.Date) < Devices.InstanteSystem.MinAge)
            {
                return null;
            }

            Devices.InstantAccount? account = player.Instante;
            var offers = new List<InstantOfferView>();
            var posts = new List<InstantPostView>();
            var notices = new List<InstantNoticeView>();
            if (account != null)
            {
                for (int i = account.Offers.Count - 1; i >= 0; i--)
                {
                    Devices.InstantOffer offer = account.Offers[i];
                    InstantPhotoDefinition? photo = Session.Content.InstantPhoto(offer.PhotoId);
                    if (photo == null)
                    {
                        continue;
                    }

                    offers.Add(new InstantOfferView(i, photo.Id, T(photo.Id), WhenLabel(world.Date.WeeksSince(offer.Date)),
                        photo.CaptionKeys.Select(T).ToList(), photo.WeighsOnHiring));
                }

                int seen = account.LikesSeen;
                var likes = new List<(Devices.InstantLike Like, Devices.InstantPost Post, int Order)>();
                int order = 0;
                for (int i = account.Posts.Count - 1; i >= 0; i--)
                {
                    Devices.InstantPost post = account.Posts[i];
                    InstantPhotoDefinition? photo = Session.Content.InstantPhoto(post.PhotoId);
                    string caption = photo != null && post.CaptionIndex >= 0 && post.CaptionIndex < photo.CaptionKeys.Count ? T(photo.CaptionKeys[post.CaptionIndex]) : string.Empty;
                    posts.Add(new InstantPostView(i, post.PhotoId, T(post.PhotoId), caption, WhenLabel(world.Date.WeeksSince(post.Date)),
                        post.IsPublic, post.Archived, post.Likes.Count, LikedBy(player, post), photo?.WeighsOnHiring == true)
                    {
                        Scene = photo == null ? null : InstantScene(photo, post),
                        Comments = photo == null ? new List<InstantCommentView>() : InstantComments(player, photo, post),
                        BossSaw = photo?.WeighsOnHiring == true && post.IsPublic && !post.Archived ? BossSaw(player) : string.Empty,
                    });
                }

                // Los avisos: cada me gusta, en el orden en que llegaron; los que pasan de los ya vistos son nuevos.
                foreach (Devices.InstantPost post in account.Posts)
                {
                    foreach (Devices.InstantLike like in post.Likes)
                    {
                        likes.Add((like, post, order++));
                    }
                }

                var arrived = likes.OrderBy(l => l.Like.Date.TotalWeeks).ThenBy(l => l.Order).ToList();
                for (int i = arrived.Count - 1; i >= 0 && notices.Count < InstanteView.MaxNotices; i--)
                {
                    if (!world.TryGetCharacter(arrived[i].Like.PersonId, out Character? person))
                    {
                        continue;
                    }

                    notices.Add(new InstantNoticeView(person.Id, ContactName(player, person), ContactRelation(player, person), person.Sex == Sex.Female,
                        T(arrived[i].Post.PhotoId), WhenLabel(world.Date.WeeksSince(arrived[i].Like.Date)), i >= seen,
                        player.Phone.Has(Devices.ChatSystem.AppId) && person.IsAlive));
                }
            }

            Character? boss = Night.NightRules.Bosses(world, player).FirstOrDefault();
            return new InstanteView(
                offers,
                posts,
                notices,
                account?.UnseenLikes ?? 0,
                Devices.InstanteSystem.Viewers(world, player, isPublic: true).Count,
                Devices.InstanteSystem.Footprint(Session.Content, player).Select(p => T(p.PhotoId)).ToList())
            {
                Boss = boss == null ? string.Empty : BossLabel(player, boss),
            };
        }

        /// <summary>"tu jefa Paula" (va dentro de una frase: "Ver como tu jefa Paula").</summary>
        private string BossLabel(Character player, Character boss) =>
            Text(boss.Sex == Sex.Female ? "ui.instante.tu_jefa" : "ui.instante.tu_jefe", boss.FirstName);

        /// <summary>"La vio tu jefa Paula", o vacío si no tienes jefe que te siga.</summary>
        private string BossSaw(Character player)
        {
            Character? boss = Night.NightRules.Bosses(Session.World, player).FirstOrDefault();
            return boss == null ? string.Empty : Text("ui.instante.jefe_vio", BossLabel(player, boss));
        }

        /// <summary>
        /// La foto en 3D de una foto con lugar: ese lugar, contigo y quien más te quiere de los que le
        /// dieron me gusta (o tu amigo más cercano), con la edad de cuando se sacó.
        /// </summary>
        private YearPhotoView? InstantScene(InstantPhotoDefinition photo, Devices.InstantPost post)
        {
            if (photo.Place == null)
            {
                return null;
            }

            MomentSceneView? scene = SceneOf(photo.Place, ClosestFriend(), null);
            return scene == null ? null : PhotoOfScene(scene, post.Date.Year);
        }

        /// <summary>Tu amigo o amiga que más te quiere (para las fotos con el grupo), o null si no tienes.</summary>
        private Character? ClosestFriend()
        {
            World world = Session.World;
            Character player = world.Player;
            return Devices.ChatSystem.PeopleAs(world, player, "amigo", Devices.InstanteSystem.MinAge)
                .OrderByDescending(p => RelationshipRules.Feelings(world, p, player).Affection)
                .ThenBy(p => p.Id)
                .FirstOrDefault();
        }

        /// <summary>Lo que comentó tu gente: cada quien que le dio me gusta y tiene texto para su rol.</summary>
        private List<InstantCommentView> InstantComments(Character player, InstantPhotoDefinition photo, Devices.InstantPost post)
        {
            var comments = new List<InstantCommentView>();
            World world = Session.World;
            foreach (Devices.InstantLike like in post.Likes)
            {
                if (comments.Count >= MaxInstantComments || !world.TryGetCharacter(like.PersonId, out Character? person))
                {
                    continue;
                }

                string? key = photo.Comments
                    .Where(c => Devices.ChatSystem.PeopleAs(world, player, c.Key, Devices.InstanteSystem.MinAge).Any(p => p.Id == person.Id))
                    .Select(c => c.Value)
                    .FirstOrDefault();
                if (key != null)
                {
                    comments.Add(new InstantCommentView(person.Id, ContactName(player, person), T(key)));
                }
            }

            return comments;
        }

        /// <summary>Cuántos comentarios muestra una foto.</summary>
        public const int MaxInstantComments = 3;

        /// <summary>Sube una foto de <see cref="InstanteView.Offers"/> con un texto (o -1, sin texto), para "Todos" o solo tu gente.</summary>
        public void PublishInstant(int offerIndex, int captionIndex, bool isPublic) => Session.PublishInstant(offerIndex, captionIndex, isPublic);

        /// <summary>No sube esa foto.</summary>
        public void SkipInstant(int offerIndex) => Session.SkipInstant(offerIndex);

        /// <summary>Archiva una de tus fotos.</summary>
        public void ArchiveInstant(int postIndex) => Session.ArchiveInstant(postIndex);

        /// <summary>Cambia quién ve una de tus fotos.</summary>
        public void SetInstantPublic(int postIndex, bool isPublic) => Session.SetInstantPublic(postIndex, isPublic);

        /// <summary>Abriste los avisos: ya no son nuevos.</summary>
        public void SeeInstantLikes() => Session.SeeInstantLikes();

        /// <summary>
        /// Flechazo, la app de citas: los perfiles que quedan esta semana, tus matches con su
        /// conversación y a quién quieres ver. Null si no tienes la app o eres menor de edad; la
        /// cuenta nace la primera semana con la app (antes, sin perfiles).
        /// </summary>
        public FlechazoView? Flechazo()
        {
            World world = Session.World;
            Character player = world.Player;
            if (!Devices.FlechazoRules.CanUse(world, player))
            {
                return null;
            }

            Devices.FlechazoAccount account = player.Flechazo ?? Devices.FlechazoRules.NewAccount(world, player);
            var profiles = new List<FlechazoProfileView>();
            for (int i = 0; i < account.Profiles.Count; i++)
            {
                Devices.FlechazoProfile profile = account.Profiles[i];
                if (profile.State != Devices.FlechazoProfileState.New)
                {
                    continue;
                }

                IReadOnlyList<string> shared = Devices.FlechazoRules.SharedInterests(Session.Content, player, profile);
                var interests = profile.Interests
                    .Select(id => Session.Content.FlechazoInterest(id))
                    .Where(d => d != null)
                    .Select(d => new FlechazoInterestView(d!.Icon ?? string.Empty, T(d.Id), shared.Contains(d.Id)))
                    .ToList();
                string g = profile.Gender == Gender.Female ? ".f" : ".m";
                profiles.Add(new FlechazoProfileView(i, Text("ui.flechazo.nombre_edad", profile.FirstName, profile.Age), ProfileWork(profile, g),
                    T(profile.CommuneId), T(profile.LookingFor), interests, ProfileFigure(world, profile)));
            }

            var matches = new List<FlechazoMatchView>();
            for (int i = account.Matches.Count - 1; i >= 0; i--)
            {
                Devices.FlechazoMatch match = account.Matches[i];
                if (!world.TryGetCharacter(match.PersonId, out Character? person))
                {
                    continue;
                }

                FlechazoInterestDefinition? asked = match.PendingInterest == null ? null : Session.Content.FlechazoInterest(match.PendingInterest);
                matches.Add(new FlechazoMatchView(i, person.Id, Text("ui.flechazo.nombre_edad", person.FirstName, person.AgeInYears(world.Date)), match.Stage,
                    MatchStatus(world, match), !match.Seen,
                    match.Lines.Select(l => new FlechazoLineView(l.Mine, T(l.TextKey))).ToList(),
                    asked == null ? (IReadOnlyList<string>)Array.Empty<string>() : asked.Answers.Select(a => T(a.Text)).ToList(),
                    match.Stage == Devices.FlechazoMatchStage.New, Devices.FlechazoRules.CanInvite(player, match),
                    Member(person, string.Empty, isPlayer: false)));
            }

            var places = Devices.FlechazoRules.DatePlaces
                .Select((id, index) => new FlechazoPlaceView(index, T("flechazo.lugar." + Devices.FlechazoRules.PlaceName(id)),
                    T("flechazo.lugar." + Devices.FlechazoRules.PlaceName(id) + ".nota")))
                .ToList();
            string partnerNote = player.PartnerId.HasValue && world.TryGetCharacter(player.PartnerId.Value, out Character? partner) && partner.IsAlive
                ? Text("ui.flechazo.tienes_pareja", partner.FirstName)
                : string.Empty;
            int left = profiles.Count;
            string leftLabel = left == 0 ? T("ui.flechazo.sin_perfiles") : left == 1 ? T("ui.flechazo.queda_uno") : Text("ui.flechazo.quedan", left);
            return new FlechazoView(profiles, leftLabel, matches, account.UnseenMatches, account.Show, account.MinAge, account.MaxAge, places, partnerNote);
        }

        /// <summary>Le das me gusta a un perfil de Flechazo. True si hicieron match.</summary>
        public bool LikeFlechazo(int profileIndex) => Session.LikeFlechazo(profileIndex);

        /// <summary>Le dices que no a un perfil de Flechazo.</summary>
        public void PassFlechazo(int profileIndex) => Session.PassFlechazo(profileIndex);

        /// <summary>Le escribes primero a un match.</summary>
        public void WriteFlechazo(int matchIndex) => Session.WriteFlechazo(matchIndex);

        /// <summary>Contestas la pregunta de un match.</summary>
        public void ReplyFlechazo(int matchIndex, int replyIndex) => Session.ReplyFlechazo(matchIndex, replyIndex);

        /// <summary>Invitas a un match a una cita (lugar de <see cref="FlechazoView.Places"/>).</summary>
        public void InviteFlechazo(int matchIndex, int placeIndex) => Session.InviteFlechazo(matchIndex, placeIndex);

        /// <summary>Abriste un match: lo nuevo ya no es nuevo.</summary>
        public void SeeFlechazo(int matchIndex) => Session.SeeFlechazo(matchIndex);

        /// <summary>Cambias a quién quieres ver y qué edades (los perfiles nuevos llegan la semana que viene).</summary>
        public void SetFlechazoSearch(Devices.FlechazoShow show, int minAge, int maxAge) => Session.SetFlechazoSearch(show, minAge, maxAge);

        /// <summary>En qué anda alguien de un perfil: su pega del juego, o "Trabaja", "Busca pega", "Estudia"; vacío si nada.</summary>
        private string ProfileWork(Devices.FlechazoProfile profile, string g)
        {
            switch (profile.Work)
            {
                case WorkStatus.Working:
                    return profile.CareerId == null ? T("ui.gente.vida.trabaja") : T(profile.CareerId + ".persona" + g);
                case WorkStatus.Unemployed:
                    return T("ui.gente.vida.busca_pega");
                case WorkStatus.Studying:
                    return T("ui.gente.vida.estudia_algo");
                default:
                    return string.Empty;
            }
        }

        /// <summary>La figura de un perfil (que todavía no es nadie del mundo), con su cara, para su foto.</summary>
        private HomeMemberView ProfileFigure(World world, Devices.FlechazoProfile profile)
        {
            int id = -1 - (int)(Randomness.GameRandom.StableHash(profile.Key) % 1000000000UL);
            return new HomeMemberView(id, profile.FirstName + " " + profile.LastName, string.Empty, profile.Age, StageOf(profile.Age), profile.Sex == Sex.Female, false)
            {
                Face = FaceRules.Stranger(world, Session.Content, world.Player.Residence!.CountryId, profile.Key, profile.Gender),
            };
        }

        /// <summary>En qué van con un match, en una línea.</summary>
        private string MatchStatus(World world, Devices.FlechazoMatch match)
        {
            string when = WhenLabel(world.Date.WeeksSince(match.LastActivity));
            string place = match.PlaceId == null ? string.Empty : T("flechazo.lugar." + Devices.FlechazoRules.PlaceName(match.PlaceId));
            switch (match.Stage)
            {
                case Devices.FlechazoMatchStage.New:
                    return Text("ui.flechazo.estado.nuevo", when);
                case Devices.FlechazoMatchStage.Talking:
                    return match.PendingInterest != null ? Text("ui.flechazo.estado.te_escribio", when)
                        : match.TalkedAbout.Count == 0 ? Text("ui.flechazo.estado.sin_respuesta", when)
                        : Text("ui.flechazo.estado.conversando", when);
                case Devices.FlechazoMatchStage.Invited:
                    return Text("ui.flechazo.estado.invitada", place);
                case Devices.FlechazoMatchStage.DateSet:
                    return match.When.HasValue && match.When.Value > world.Date
                        ? Text("ui.flechazo.estado.cita_proxima", place)
                        : Text("ui.flechazo.estado.cita_esta", place);
                case Devices.FlechazoMatchStage.Met:
                    return T("ui.flechazo.estado.se_conocieron");
                case Devices.FlechazoMatchStage.Declined:
                    return T("ui.flechazo.estado.dijo_no");
                default:
                    return T("ui.flechazo.estado.se_enfrio");
            }
        }

        /// <summary>"Le gusta a tu mamá", "Le gusta a Mamá y Javiera Soto", "Le gusta a Mamá, Javiera Soto y 4 más", o vacío.</summary>
        private string LikedBy(Character player, Devices.InstantPost post)
        {
            var names = post.Likes
                .Select(l => Session.World.TryGetCharacter(l.PersonId, out Character? person) ? ContactName(player, person) : null)
                .Where(n => !string.IsNullOrEmpty(n))
                .Cast<string>()
                .ToList();
            switch (names.Count)
            {
                case 0:
                    return string.Empty;
                case 1:
                    return string.Format(CultureInfo.InvariantCulture, T("ui.instante.le_gusta.uno"), names[0]);
                case 2:
                    return string.Format(CultureInfo.InvariantCulture, T("ui.instante.le_gusta.dos"), names[0], names[1]);
                default:
                    return string.Format(CultureInfo.InvariantCulture, T("ui.instante.le_gusta.mas"), names[0], names[1], names.Count - 2);
            }
        }

        /// <summary>
        /// El portal de empleo de tu celular (D15-3d): los avisos de esta semana, con lo que
        /// piden y si lo cumples, y tus postulaciones. Null si tu país no tiene portal.
        /// </summary>
        public JobPortalView? JobPortal()
        {
            World world = Session.World;
            Character player = world.Player;
            JobPortalDefinition? portal = JobPortalRules.Definition(Session.Content, player);
            if (portal == null || player.Residence == null)
            {
                return null;
            }

            string countryId = player.Residence.CountryId;
            bool searching = player.HasFlag(JobSearchRules.SearchingFlag);
            int left = JobPortalRules.ApplicationsLeft(world, Session.Content, player);
            double index = world.EconomyOf(countryId)?.PriceIndex ?? 1;
            ISet<string> yourCareers = YourCareers(player);
            var postings = new List<JobPostingView>();
            foreach (JobPosting posting in JobPortalRules.Postings(world, Session.Content, countryId))
            {
                JobPostingFit fit = JobPortalRules.Fit(world, Session.Content, player, posting);
                string rubro = RubroOf(posting.Target);
                string company = T(posting.CompanyNameId);
                postings.Add(new JobPostingView(
                    posting.Id,
                    company,
                    Initials(company),
                    PostingTitle(posting.Target, posting.PositionId),
                    PostingIcon(countryId, posting.Target, posting.CompanyNameId),
                    rubro,
                    MoneyLabel(PayrollCalculator.ToToday(posting.Salary, index)),
                    ExperienceLabel(posting.ExperienceMonths),
                    fit.Meets,
                    fit.Blocked,
                    FitReasons(portal, posting, fit),
                    Requirements(portal, posting, fit),
                    JobPortalRules.Applied(player, posting.Id),
                    yourCareers.Contains(rubro)));
            }

            int week = world.Date.TotalWeeks;
            var applications = new List<JobApplicationView>();
            foreach (JobApplication application in (player.JobSearch?.PortalApplications ?? new List<JobApplication>()).AsEnumerable().Reverse())
            {
                JobApplicationState state = !application.Answered ? JobApplicationState.Sent
                    : application.Outcome == JobApplicationOutcome.Call ? JobApplicationState.Called
                    : application.Outcome == JobApplicationOutcome.Rejected ? JobApplicationState.Rejected
                    : JobApplicationState.NoAnswer;
                int ago = week - application.AppliedWeek;
                string company = T(application.CompanyNameId);
                applications.Add(new JobApplicationView(
                    company,
                    Initials(company),
                    PostingTitle(application.Target, application.PositionId),
                    PostingIcon(countryId, application.Target, application.CompanyNameId),
                    RubroOf(application.Target),
                    MoneyLabel(PayrollCalculator.ToToday(application.Salary, index)),
                    T("ui.vacante.estado." + state.ToString().ToLowerInvariant()),
                    state,
                    ago <= 0 ? T("ui.vacante.esta_semana") : ago == 1 ? T("ui.vacante.hace_una_semana") : Text("ui.vacante.hace_semanas", ago)));
            }

            // Primero lo de tu carrera, después lo que puedes postular y al final lo que no.
            List<JobPostingView> sorted = postings
                .OrderBy(p => !p.Yours)
                .ThenBy(p => p.Blocked)
                .ThenBy(p => !p.Meets)
                .ToList();
            List<JobRubroView> rubros = sorted
                .GroupBy(p => p.RubroId)
                .Select(g => new JobRubroView(g.Key, g.First().RubroId == RubroGeneral ? GeneralIcon : RubroIcon(g.Key), RubroName(g.Key), g.Count(), yourCareers.Contains(g.Key)))
                .OrderBy(r => !r.Yours)
                .ThenBy(r => r.Id == RubroGeneral)
                .ThenByDescending(r => r.Count)
                .ToList();

            string? blocked = !searching ? T("ui.vacante.no_buscas") : left <= 0 ? T("ui.vacante.sin_postulaciones") : null;
            bool installed = player.Phone != null && player.Phone.Has(portal.AppId);
            return new JobPortalView(
                portal.AppId,
                T(portal.AppId),
                portal.Brand,
                T(player.Residence.CommuneId),
                PortalProfile(player, yourCareers),
                blocked == null,
                blocked,
                left,
                Text("ui.vacante.quedan", left),
                rubros,
                sorted,
                applications,
                applications.Count(a => a.Kind == JobApplicationState.Called),
                applications.Count(a => a.Kind == JobApplicationState.Rejected))
            {
                Installed = installed,
                WebAddress = T("web." + portal.Brand),
                ShowAppBanner = !installed && !player.HasFlag(JobPortalRules.WebBannerClosedFlag),
            };
        }

        /// <summary>Cierra la franja "Mejor en la app" de la página web del portal (sale una sola vez).</summary>
        public void CloseJobPortalWebBanner() => Session.CloseJobPortalWebBanner();

        /// <summary>El rubro de los avisos sin carrera (los de las empresas del país).</summary>
        public const string RubroGeneral = "general";

        /// <summary>El ícono de lo que no tiene uno propio (un maletín de trabajo).</summary>
        private const string GeneralIcon = "\U0001F4BC";

        /// <summary>Las carreras y oficios que son "tuyos": los de tus títulos, tu pega y tu última pega.</summary>
        private ISet<string> YourCareers(Character player)
        {
            var careers = new HashSet<string>();
            foreach (string degree in player.Degrees)
            {
                careers.Add(Session.Content.GetCareerLevel(degree).CareerId);
            }

            foreach (Economy.Job? job in new[] { player.Job, player.LastJob })
            {
                if (job?.Position != null && Session.Content.TryGetCareerArea(job.Position.AreaId, out CareerAreaDefinition? area))
                {
                    careers.Add(area!.CareerId);
                }
            }

            return careers;
        }

        private JobPortalProfileView PortalProfile(Character player, ISet<string> yourCareers)
        {
            string? career = yourCareers.FirstOrDefault();
            string icon = career == null ? GeneralIcon : RubroIcon(career);
            string title = player.Degrees.Count > 0 ? DegreeTitle(player.Degrees[player.Degrees.Count - 1])
                : player.Job?.Position != null ? T(player.Job.Position.PositionId)
                : T("ui.vacante.sin_titulo");
            string detail = Text("ui.vacante.ficha_detalle", ExperienceLabel(player.ContributedMonths), T(player.Residence!.CommuneId));
            return new JobPortalProfileView(icon, title, detail);
        }

        /// <summary>El nombre corto de un título ("Analista programador"), o el del nivel si no tiene.</summary>
        private string DegreeTitle(string levelId) => HasText(levelId + ".titulo") ? T(levelId + ".titulo") : T(levelId);

        private string RubroOf(string target) =>
            Session.Content.TryGetCareerArea(target, out CareerAreaDefinition? area) ? area!.CareerId : RubroGeneral;

        private string RubroIcon(string careerId) =>
            Session.Content.TryGetCareer(careerId, out CareerDefinition? career) ? career!.Icon ?? GeneralIcon : GeneralIcon;

        private string RubroName(string rubroId)
        {
            string key = "ui.vacante.rubro." + rubroId;
            return HasText(key) ? T(key) : T(rubroId);
        }

        private string PostingIcon(string countryId, string target, string companyNameId)
        {
            if (Session.Content.TryGetCareerArea(target, out CareerAreaDefinition? area))
            {
                return area!.Icon ?? RubroIcon(area.CareerId);
            }

            JobSearchDefinition? search = Session.Content.GetCountry(countryId).Economy?.JobSearch;
            return search != null && search.CompanyIcons.TryGetValue(companyNameId, out string? icon) ? icon : GeneralIcon;
        }

        /// <summary>Las iniciales de una empresa para su logo: las de sus dos primeras palabras con mayúscula.</summary>
        private static string Initials(string company)
        {
            string initials = string.Concat(company
                .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(w => char.IsUpper(w[0]))
                .Take(2)
                .Select(w => w[0]));
            return initials.Length > 0 ? initials : company.Substring(0, Math.Min(2, company.Length)).ToUpperInvariant();
        }

        private IReadOnlyList<JobRequirementView> Requirements(JobPortalDefinition portal, JobPosting posting, JobPostingFit fit)
        {
            Character player = Session.World.Player;
            var list = new List<JobRequirementView>();
            if (Session.Content.TryGetCareerArea(posting.Target, out CareerAreaDefinition? area))
            {
                CareerDefinition career = Session.Content.GetCareer(area!.CareerId);
                if (!career.IsOccupation)
                {
                    string? degree = player.Degrees.LastOrDefault(d => Session.Content.GetCareerLevel(d).CareerId == career.Id);
                    list.Add(new JobRequirementView(
                        Text("ui.vacante.req_titulo", T(career.Id)),
                        degree != null ? Text("ui.vacante.tienes", DegreeTitle(degree)) : T("ui.vacante.no_tienes_titulo"),
                        !fit.MissingDegree));
                }

                string requirements = area.Id + ".requisitos";
                if (HasText(requirements) || fit.MissingRequirements)
                {
                    list.Add(new JobRequirementView(
                        HasText(requirements) ? T(requirements) : T("ui.vacante.req_area"),
                        fit.MissingRequirements ? T("ui.vacante.no_lo_tienes") : T("ui.vacante.lo_tienes"),
                        !fit.MissingRequirements));
                }
            }

            list.Add(new JobRequirementView(
                ExperienceLabel(posting.ExperienceMonths),
                Text("ui.vacante.tienes", ExperienceLabel(player.ContributedMonths).ToLowerInvariant()),
                !fit.MissingExperience));
            list.Add(new JobRequirementView(
                Text("ui.vacante.req_edad", portal.MinAge),
                Text("ui.vacante.tienes_anos", player.AgeInYears(Session.World.Date)),
                !fit.TooYoung));
            return list;
        }

        /// <summary>Postula a un aviso del portal de empleo (D15-3d).</summary>
        public void ApplyToPosting(string postingId) => Session.ApplyToPosting(postingId);

        private string PostingTitle(string target, string? positionId)
        {
            if (positionId == null || !Session.Content.TryGetCareerArea(target, out CareerAreaDefinition? area))
            {
                return T("ui.vacante.puesto_general");
            }

            return Text("ui.vacante.cargo_area", T(positionId), T(area!.Id));
        }

        private string ExperienceLabel(int months) =>
            months <= 0 ? T("ui.vacante.sin_experiencia")
            : months < 12 ? Text("ui.vacante.meses_experiencia", months)
            : months < 24 ? T("ui.vacante.un_ano_experiencia")
            : Text("ui.vacante.anos_experiencia", months / 12);

        private IReadOnlyList<string> FitReasons(JobPortalDefinition portal, JobPosting posting, JobPostingFit fit)
        {
            if (fit.Meets)
            {
                return new[] { T("ui.vacante.cumples") };
            }

            var reasons = new List<string>();
            Session.Content.TryGetCareerArea(posting.Target, out CareerAreaDefinition? area);
            if (fit.TooYoung)
            {
                reasons.Add(Text("ui.vacante.no_edad", portal.MinAge));
            }

            if (fit.MissingDegree && area != null)
            {
                reasons.Add(Text("ui.vacante.no_titulo", T(area.CareerId)));
            }

            if (fit.MissingRequirements && area != null)
            {
                reasons.Add(HasText(area.Id + ".requisitos") ? T(area.Id + ".requisitos") : T("ui.vacante.no_requisitos"));
            }

            if (fit.MissingExperience)
            {
                reasons.Add(Text("ui.vacante.no_experiencia", ExperienceLabel(posting.ExperienceMonths).ToLowerInvariant()));
            }

            return reasons;
        }

        /// <summary>
        /// La app del banco en el celular (D6-1d): cada plata que te llegó a la cuenta queda como
        /// aviso, igual que en un celular de verdad. Los que no habías mirado vienen marcados.
        /// Null si no tienes cuenta. Mirarla no los marca: para eso, <see cref="ReadBankNotices"/>.
        /// </summary>
        public BankAppView? BankApp()
        {
            Character player = Session.World.Player;
            Economy.BankAccount? account = player.Account;
            if (account == null)
            {
                return null;
            }

            Content.BankDefinition? bank = Economy.BankRules.BankOf(Session.Content, player);
            var notices = new List<BankNoticeView>();
            foreach (Economy.BankMovement movement in account.Movements.Reverse())
            {
                if (notices.Count >= BankAppNotices)
                {
                    break;
                }

                if (!Economy.BankAccount.IsNotice(movement))
                {
                    continue;
                }

                MoneyLineView line = MovementLine(movement);
                notices.Add(new BankNoticeView(
                    Text("ui.banco.aviso", MoneyLabel(movement.Amount), line.Label),
                    line.Note,
                    notices.Count < account.UnreadNotices));
            }

            return new BankAppView(
                account.BankId,
                bank?.Kind ?? string.Empty,
                BankInitials(T(account.BankId)),
                T(account.BankId),
                BalanceOf(player.Money),
                notices);
        }

        /// <summary>Miraste los avisos en la app del banco: se apaga el número rojo.</summary>
        public void ReadBankNotices() => Session.ReadBankNotices();

        /// <summary>Lo que entra a la cuenta sin ser un ingreso: el efectivo que ya tenías y la plata prestada.</summary>
        private static readonly string[] NotIncome = { Economy.BankRules.OpeningDeposit, "movimiento.prestamo", "movimiento.devolucion_garantia", Economy.SavingsRules.WithdrawMovement, Economy.SavingsRules.MaturityMovement, Economy.DownPaymentHelpRules.GiftMovement };

        /// <summary>
        /// Los bancos de tu país donde puedes abrir tu cuenta (D6-1c), en su orden, con lo bueno y
        /// lo malo de cada uno y, si no cumples, por qué. Vacío si ya tienes cuenta o si en tu país
        /// no hay bancos.
        /// </summary>
        public IReadOnlyList<BankOfferView> BankOffers()
        {
            Character player = Session.World.Player;
            BanksDefinition? banks = Economy.BankRules.BanksFor(Session.Content, player);
            var offers = new List<BankOfferView>();
            if (banks == null || player.Account != null)
            {
                return offers;
            }

            foreach (BankDefinition bank in banks.Banks)
            {
                Economy.BankRules.Refusal refusal = Economy.BankRules.Check(Session.World, banks, bank, player);
                string name = T(bank.Id);
                double index = Session.World.EconomyOf(player.Residence!.CountryId)?.PriceIndex ?? 1;
                offers.Add(new BankOfferView(
                    bank.Id,
                    bank.Kind,
                    name,
                    BankInitials(name),
                    T("ui.banco.tipo." + bank.Kind),
                    T(bank.AccountKind),
                    bank.Lines.Select(T).ToList(),
                    refusal == Economy.BankRules.Refusal.None,
                    RefusalLabel(banks, bank, player, refusal))
                {
                    FeeLabel = MoneyLabel(PayrollCalculator.ToToday(bank.MonthlyFee, index)),
                    IsFree = bank.MonthlyFee <= 0,
                    LendsLabel = bank.LoanMax > 0 ? MoneyLabel(RoundAmount(PayrollCalculator.ToToday(bank.LoanMax, index))) : string.Empty,
                    CardsLabel = string.Join(", ", bank.Cards.Select(T)),
                    Requirements = BankRequirements(banks, bank, player),
                });
            }

            return offers;
        }

        /// <summary>
        /// Pides tu cuenta en ese banco (D6-1c). El banco contesta al tiro: si quedó lista, dónde
        /// quedó tu efectivo, cuánto cobra y qué te llega; si no, por qué.
        /// </summary>
        public BankAnswerView OpenAccount(string bankId)
        {
            Character player = Session.World.Player;
            BanksDefinition banks = Economy.BankRules.BanksFor(Session.Content, player)
                ?? throw new InvalidOperationException("En el país donde vive no hay bancos.");
            BankDefinition bank = banks.Bank(bankId) ?? throw new ArgumentException($"El banco {bankId} no existe en su país.", nameof(bankId));
            decimal cash = player.Money;
            Economy.BankRules.Refusal refusal = Session.OpenAccount(bankId);
            if (refusal != Economy.BankRules.Refusal.None)
            {
                return new BankAnswerView(false, T("ui.banco.no"), RefusalLabel(banks, bank, player, refusal));
            }

            double index = Session.World.EconomyOf(player.Residence!.CountryId)?.PriceIndex ?? 1;
            decimal fee = Economy.BankRules.MonthlyFee(Session.Content, player, index);
            string account = T(bank.AccountKind);
            var message = new List<string>();
            if (cash > 0)
            {
                message.Add(Text("ui.banco.deposito", MoneyLabel(cash)));
            }

            message.Add(fee > 0 ? Text("ui.banco.mantencion", MoneyLabel(fee)) : T("ui.banco.sin_mantencion"));
            message.Add(T("ui.banco.tarjeta_debito"));
            return new BankAnswerView(true, Text("ui.banco.lista", account.Length == 0 ? account : char.ToLowerInvariant(account[0]) + account.Substring(1)), string.Join(" ", message));
        }

        private string RefusalLabel(BanksDefinition banks, BankDefinition bank, Character player, Economy.BankRules.Refusal refusal)
        {
            switch (refusal)
            {
                case Economy.BankRules.Refusal.Age:
                    return Text("ui.banco.pide_edad", banks.MinAge);
                case Economy.BankRules.Refusal.Contract:
                    return T("ui.banco.pide_contrato");
                case Economy.BankRules.Refusal.Income:
                    double index = Session.World.EconomyOf(player.Residence!.CountryId)?.PriceIndex ?? 1;
                    decimal net = player.Job != null ? player.LastPayslip?.Net ?? 0 : 0;
                    return Text("ui.banco.pide_renta", MoneyLabel(PayrollCalculator.ToToday(bank.MinIncome, index)), MoneyLabel(net));
                default:
                    return string.Empty;
            }
        }

        /// <summary>"Banco Pacífico" → "BP"; "Tapp" → "T".</summary>
        private static string BankInitials(string name) =>
            string.Concat(name.Split(' ').Where(w => w.Length > 0).Take(2).Select(w => char.ToUpperInvariant(w[0])));

        /// <summary>
        /// Los avisos del banco que todavía no viste (D6-1b): lo que te llegó a la cuenta desde la
        /// última vez que preguntaste (el sueldo, la pensión, el Seguro de Cesantía). La primera
        /// vez solo cuenta lo de la última semana. No se guarda: es solo para la pantalla.
        /// Se recuerda el último movimiento visto (no la fecha): el sueldo de una semana se anota
        /// con la fecha en que empezó esa semana, que ya es "antes" cuando el juego pregunta.
        /// </summary>
        public IReadOnlyList<MoneyLineView> TakeBankNotices()
        {
            Economy.BankAccount? account = Session.World.Player.Account;
            if (account == null)
            {
                _lastBankMovementSeen = null;
                return new List<MoneyLineView>();
            }

            IReadOnlyList<Economy.BankMovement> movements = account.Movements;
            int first = 0;
            int seen = _lastBankMovementSeen == null ? -1 : IndexOf(movements, _lastBankMovementSeen);
            if (seen >= 0)
            {
                first = seen + 1;
            }
            else
            {
                // Primera vez (o el visto ya se borró de la cartola): lo de la última semana.
                int since = Session.World.Date.TotalWeeks - 1;
                while (first < movements.Count && movements[first].Date.TotalWeeks < since)
                {
                    first++;
                }
            }

            _lastBankMovementSeen = movements.Count > 0 ? movements[movements.Count - 1] : null;
            var notices = new List<MoneyLineView>();
            for (int i = first; i < movements.Count; i++)
            {
                Economy.BankMovement movement = movements[i];
                if (movement.Amount > 0 && movement.Id != Economy.BankRules.OpeningDeposit)
                {
                    notices.Add(MovementLine(movement));
                }
            }

            return notices;
        }

        private static int IndexOf(IReadOnlyList<Economy.BankMovement> movements, Economy.BankMovement movement)
        {
            for (int i = movements.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(movements[i], movement))
                {
                    return i;
                }
            }

            return -1;
        }

        private Economy.BankMovement? _lastBankMovementSeen;

        /// <summary>Una línea de la cartola: qué fue, de quién, cuánto y su fecha.</summary>
        private MoneyLineView MovementLine(Economy.BankMovement movement)
        {
            string label = T(movement.Id);
            if (movement.Id.StartsWith("opcion.", StringComparison.Ordinal))
            {
                // Lo que elegiste en un momento: basta su primera frase ("Le pides plata a tu mamá").
                int end = label.IndexOf(". ", StringComparison.Ordinal);
                label = end > 0 ? label.Substring(0, end) : label.TrimEnd('.');
            }

            if (movement.Detail.Length > 0 && !movement.Detail.StartsWith("evento.", StringComparison.Ordinal))
            {
                label += " · " + T(movement.Detail);
            }

            return new MoneyLineView(
                movement.Id,
                label,
                Signed(movement.Amount),
                movement.Amount > 0,
                Text("ui.cabecera.fecha", WeekOfMonthLabel(movement.Date), T("ui.mes." + movement.Date.Month)));
        }

        /// <summary>"+$742.000", "-$86.400" o "$0".</summary>
        private string Signed(decimal amount) =>
            amount > 0 ? "+" + MoneyLabel(amount) : amount < 0 ? "-" + MoneyLabel(-amount) : MoneyLabel(0);

        /// <summary>Un saldo: sin "+", porque es lo que tienes y no algo que entró; con "-" si debes.</summary>
        private string BalanceOf(decimal amount) => amount < 0 ? "-" + MoneyLabel(-amount) : MoneyLabel(amount);

        private MoneyLineView Outgoing(string id, string label, decimal amount, decimal salary) =>
            new MoneyLineView(id, label, "-" + MoneyLabel(amount), false, ShareLabel(amount, salary));

        /// <summary>
        /// "el 20 % de tu sueldo", "menos del 1 % de tu sueldo". Vacío sin sueldo, o con uno tan chico (un mes casi
        /// entero con licencia) que el porcentaje ya no dice nada. Antes se contaba en días: regla de tiempo del 05-12-2026.
        /// </summary>
        private string ShareLabel(decimal amount, decimal salary)
        {
            if (salary <= 0 || amount > salary * MaxSalaryTimes)
            {
                return string.Empty;
            }

            int percent = PercentOf(amount, salary);
            return percent == 0 ? T("ui.dinero.porcentaje.poco") : Text("ui.dinero.porcentaje", percent);
        }

        private string MonthInSalary(decimal spent, decimal salary)
        {
            string share = spent > 0 ? ShareLabel(spent, salary) : string.Empty;
            return share.Length == 0 ? string.Empty : Text("ui.dinero.mes_en_sueldo", share);
        }

        private const decimal MaxSalaryTimes = 10m;

        /// <summary>
        /// La bandeja de correo del jugador, del más nuevo al más viejo, como mucho
        /// <paramref name="max"/>. Vacía si no tiene correo.
        /// </summary>
        public IReadOnlyList<MailView> Mail(int max = 40)
        {
            Character player = Session.World.Player;
            var views = new List<MailView>();
            if (player.Mail == null)
            {
                return views;
            }

            IReadOnlyList<Devices.MailMessage> messages = player.Mail.Messages;
            for (int i = messages.Count - 1; i >= 0 && views.Count < max; i--)
            {
                Devices.MailMessage message = messages[i];
                MailDefinition? definition = Session.Content.Mail(message.MailId);
                views.Add(new MailView(
                    i,
                    message.MailId,
                    definition == null ? string.Empty : T(definition.Sender),
                    definition == null ? message.MailId : T(definition.SubjectKey),
                    T(message.MailId),
                    definition?.Topic ?? string.Empty,
                    DateLabel(message.Date),
                    AgeLabel(player, message.Date),
                    WhenLabel(Session.World.Date.WeeksSince(message.Date)),
                    message.Read,
                    definition?.Attachment == null ? string.Empty : T(definition.Attachment))
                {
                    // Quién manda, sin traducir: de ahí el logo de la app o del banco (07-12-2026).
                    SenderId = definition?.Sender ?? string.Empty,
                });
            }

            return views;
        }

        /// <summary>
        /// La ficha médica que trae adjunta un correo (su <see cref="MailView.Index"/>), como estaba
        /// el día que llegó, o null si ese correo no trae ficha (D8-1).
        /// </summary>
        public MedicalRecordView? MailRecord(int index)
        {
            Character player = Session.World.Player;
            if (player.Mail == null || index < 0 || index >= player.Mail.Messages.Count)
            {
                return null;
            }

            Devices.MailMessage message = player.Mail.Messages[index];
            return Session.Content.Mail(message.MailId)?.Attachment == MailDefinition.MedicalRecordAttachment
                ? Record(player, message.Date, withRisks: false)
                : null;
        }

        /// <summary>
        /// El expediente de la última licencia médica del jugador, como está hoy (D8-2b, boceto D), o
        /// null si nunca tuvo una. Mientras dura trae la franja de la vida (boceto C).
        /// </summary>
        public SickLeaveView? SickLeave()
        {
            Character player = Session.World.Player;
            Health.SickLeave? leave = Health.SickLeaveRules.Last(player);
            return leave == null ? null : LeaveView(player, leave, Session.World.Date);
        }

        /// <summary>
        /// El papel de la licencia que trae adjunto un correo (su <see cref="MailView.Index"/>), como
        /// estaba el día que llegó, o null si ese correo no trae una licencia (D8-2b).
        /// </summary>
        public SickLeaveView? MailSickLeave(int index)
        {
            Character player = Session.World.Player;
            if (player.Mail == null || index < 0 || index >= player.Mail.Messages.Count)
            {
                return null;
            }

            Devices.MailMessage message = player.Mail.Messages[index];
            if (Session.Content.Mail(message.MailId)?.Attachment != MailDefinition.SickLeaveAttachment)
            {
                return null;
            }

            Health.SickLeave? leave = Health.SickLeaveRules.At(player, message.Date);
            return leave == null ? null : LeaveView(player, leave, message.Date);
        }

        private SickLeaveView? LeaveView(Character player, Health.SickLeave leave, GameDate date)
        {
            SickLeaveRulesDefinition? rules = player.Residence == null ? null : Session.Content.SickLeaveRules(player.Residence.CountryId);
            if (rules == null)
            {
                return null;
            }

            Health.SickLeaveStatus status = Health.SickLeaveRules.StatusAt(leave, rules, date);
            string state = status.ToString().ToLowerInvariant();
            string tone = status == Health.SickLeaveStatus.Approved ? MedicalLineView.ToneGood
                : status == Health.SickLeaveStatus.Rejected || status == Health.SickLeaveStatus.FinalRejected || status == Health.SickLeaveStatus.NoCoverage
                    ? MedicalLineView.ToneBad
                    : MedicalLineView.ToneNeutral;
            bool covered = status != Health.SickLeaveStatus.NoCoverage;
            string payer = T(Health.SickLeaveRules.PayerOf(leave, rules));
            bool employer = rules.EmployerPays;
            string end = DateLabel(leave.End);

            var lines = new List<MedicalLineView>
            {
                new MedicalLineView("licencia.dias", T("ui.licencia.dias"), Number(leave.Days),
                    !covered ? T("ui.licencia.dias.sin_subsidio")
                    : employer ? (leave.WorkRelated ? T("ui.licencia.dias.art") : Text("ui.licencia.dias.empleador", Health.SickLeaveRules.PaidMonths(Session.World, player, rules)))
                    : leave.WorkRelated ? T("ui.licencia.dias.mutual")
                    : leave.Days <= rules.UnpaidUpToDays ? Text("ui.licencia.dias.corta", rules.UnpaidDays, rules.UnpaidUpToDays)
                    : Text("ui.licencia.dias.larga", rules.UnpaidUpToDays),
                    MedicalLineView.ToneNeutral),
                new MedicalLineView("licencia.fechas", T("ui.licencia.reposo"), T("ui.licencia.reposo.total"),
                    Text("ui.licencia.del_al", DateLabel(leave.Start), end), MedicalLineView.ToneNeutral),
                new MedicalLineView("licencia.causa", T("ui.licencia.causa"), T(leave.CauseId), string.Empty, MedicalLineView.ToneNeutral),
                new MedicalLineView("licencia.paga", T("ui.licencia.quien_paga"), covered ? payer : T("ui.licencia.nadie"),
                    !covered ? T("ui.licencia.sin_subsidio.por_que")
                        : employer ? T(leave.WorkRelated ? "ui.licencia.subsidio.art" : "ui.licencia.subsidio.empleador")
                        : leave.WorkRelated ? T("ui.licencia.subsidio.mutual") : T("ui.licencia.subsidio"),
                    covered ? MedicalLineView.ToneNeutral : MedicalLineView.ToneBad),
            };

            if (covered)
            {
                string paid = leave.PaidDays > 0 ? " " + Text("ui.licencia.ya_pagados", MoneyLabel(leave.PaidDays * leave.DailyPay)) : string.Empty;
                bool lost = status == Health.SickLeaveStatus.Rejected || status == Health.SickLeaveStatus.FinalRejected;
                lines.Add(new MedicalLineView("licencia.cuanto", T("ui.licencia.cuanto"),
                    lost ? T("ui.licencia.cuanto.nada") : MoneyLabel(leave.DailyPay * Health.SickLeaveRules.DaysPerMonth),
                    lost ? T("ui.licencia.cuanto.rechazada") : employer ? T("ui.licencia.cuanto.detalle.empleador") : T("ui.licencia.cuanto.detalle") + paid,
                    lost ? MedicalLineView.ToneBad : MedicalLineView.ToneNeutral));
            }

            bool active = leave.Covers(date) && !leave.Ended;
            if (active)
            {
                lines.Add(new MedicalLineView("licencia.pega", T("ui.licencia.tu_pega"), T("ui.licencia.protegida"),
                    T(employer ? "ui.licencia.protegida.detalle.empleador" : "ui.licencia.protegida.detalle"), MedicalLineView.ToneGood));
            }

            if (status == Health.SickLeaveStatus.Rejected)
            {
                lines.Add(new MedicalLineView("licencia.reclamo", T("ui.licencia.reclamo"), T("ui.licencia.reclamo.puedes"),
                    Text("ui.licencia.reclamo.plazo", MonthLabel((leave.DecidedDate ?? date).AddWeeks(rules.AppealWindowWeeks))), MedicalLineView.ToneBad));
            }
            else if (leave.AppealDate is GameDate appeal && date >= appeal)
            {
                lines.Add(new MedicalLineView("licencia.reclamo", T("ui.licencia.reclamo"),
                    T(status == Health.SickLeaveStatus.Appealed ? "ui.licencia.reclamo.esperando" : status == Health.SickLeaveStatus.Approved ? "ui.licencia.reclamo.ganado" : "ui.licencia.reclamo.perdido"),
                    Text(leave.AppealWithReport ? "ui.licencia.reclamo.con_informe" : "ui.licencia.reclamo.sin_informe", DateLabel(appeal)),
                    status == Health.SickLeaveStatus.Approved ? MedicalLineView.ToneGood : status == Health.SickLeaveStatus.Appealed ? MedicalLineView.ToneNeutral : MedicalLineView.ToneBad));
            }

            string band = string.Empty;
            string bandNote = string.Empty;
            if (active)
            {
                // En meses, no en días (regla de Isaias del 05-12-2026): el jugador avanza mes a mes.
                band = Text("ui.licencia.franja", MonthLabel(leave.End));
                bandNote = Text("ui.licencia.franja.nota", MonthLabel(leave.End));
            }

            string stamp = T("ui.licencia.estado." + state);
            return new SickLeaveView(T("ui.licencia.expediente"), Text("ui.licencia.folio", leave.Folio) + (covered ? " · " + payer : string.Empty),
                stamp, tone, lines, band, bandNote, stamp + " · " + T("ui.licencia.resumen." + state));
        }

        /// <summary>
        /// El expediente "Tu invalidez" (D8-3b, boceto F) como está hoy, o null si nunca la pediste
        /// (si tu médica te la propuso y no la pediste, tampoco hay expediente).
        /// </summary>
        public DisabilityView? Disability()
        {
            Character player = Session.World.Player;
            Health.Disability? disability = player.Disability;
            DisabilityRulesDefinition? rules = player.Residence == null ? null : Session.Content.DisabilityRules(player.Residence.CountryId);
            if (disability == null || rules == null || disability.Applied == null)
            {
                return null;
            }

            return DisabilityPaper(player, disability, rules, mail: false, rejectedThen: false);
        }

        /// <summary>
        /// El dictamen que trae adjunto un correo (su <see cref="MailView.Index"/>), como era el día que
        /// llegó, o null si ese correo no trae un dictamen (D8-3b, boceto D).
        /// </summary>
        public DisabilityView? MailDisability(int index)
        {
            Character player = Session.World.Player;
            if (player.Mail == null || index < 0 || index >= player.Mail.Messages.Count)
            {
                return null;
            }

            Devices.MailMessage message = player.Mail.Messages[index];
            Health.Disability? disability = player.Disability;
            DisabilityRulesDefinition? rules = player.Residence == null ? null : Session.Content.DisabilityRules(player.Residence.CountryId);
            if (Session.Content.Mail(message.MailId)?.Attachment != MailDefinition.DisabilityRulingAttachment
                || disability == null || rules == null || disability.Decided == null)
            {
                return null;
            }

            // Si después ganaste el reclamo, el correo del primer dictamen sigue diciendo que te la rechazaron.
            bool rejectedThen = disability.Status == Health.DisabilityStatus.Approved && message.Date < disability.Decided.Value;
            return DisabilityPaper(player, disability, rules, mail: true, rejectedThen);
        }

        private DisabilityView DisabilityPaper(Character player, Health.Disability disability, DisabilityRulesDefinition rules, bool mail, bool rejectedThen)
        {
            Health.DisabilityStatus status = rejectedThen ? Health.DisabilityStatus.FinalRejected : disability.Status;
            bool approved = status == Health.DisabilityStatus.Approved;
            bool rejected = status == Health.DisabilityStatus.Rejected || status == Health.DisabilityStatus.FinalRejected;
            int partial = (int)Math.Ceiling(rules.PartialFrom * 100);
            int total = (int)Math.Ceiling(rules.TotalFrom * 100);
            string degree = disability.Degree == Health.DisabilityDegree.Total ? T("ui.invalidez.grado.total") : T("ui.invalidez.grado.parcial");

            string state = approved ? (disability.Degree == Health.DisabilityDegree.Total ? "total" : "parcial") : status.ToString().ToLowerInvariant();
            string stamp = T("ui.invalidez.estado." + state);
            string tone = approved ? MedicalLineView.ToneGood : rejected ? MedicalLineView.ToneBad : MedicalLineView.ToneNeutral;

            // La regla del porcentaje (idea 5): solo cuando ya hay dictamen.
            int loss = rejectedThen || disability.Decided == null ? -1 : disability.LossPercent;
            string scaleLabel = loss >= 0 ? Text("ui.invalidez.regla", loss, approved ? degree : T("ui.invalidez.estado.rejected"))
                : rejectedThen ? Text("ui.invalidez.regla.menos", partial) : string.Empty;
            string scaleNote = Text("ui.invalidez.regla.nota", partial);

            // Los pasos del trámite (idea 1), en meses.
            var steps = new List<DisabilityStepView>();
            string stepNote = string.Empty;
            if (!mail)
            {
                GameDate hearing = disability.Hearing ?? disability.Applied!.Value.AddWeeks(rules.HearingWeeks);
                GameDate ruling = disability.Decided ?? hearing.AddWeeks(rules.RulingWeeks);
                bool heard = disability.Hearing.HasValue;
                steps.Add(new DisabilityStepView(T("ui.invalidez.paso.pedida"), MonthLabel(disability.Applied!.Value), DisabilityStepView.Done));
                steps.Add(new DisabilityStepView(T("ui.invalidez.paso.comision"), MonthLabel(hearing), heard ? DisabilityStepView.Done : DisabilityStepView.Now));
                steps.Add(new DisabilityStepView(T("ui.invalidez.paso.dictamen"), MonthLabel(ruling),
                    disability.Decided.HasValue ? DisabilityStepView.Done : heard ? DisabilityStepView.Now : DisabilityStepView.Next));
                if (disability.AppealDate is GameDate appeal)
                {
                    steps.Add(new DisabilityStepView(T("ui.invalidez.paso.reclamo"), MonthLabel(appeal),
                        status == Health.DisabilityStatus.Appealed ? DisabilityStepView.Now : DisabilityStepView.Done));
                }

                stepNote = status == Health.DisabilityStatus.Applied ? Text("ui.invalidez.ahora.citacion", MonthLabel(hearing))
                    : status == Health.DisabilityStatus.Evaluated ? Text("ui.invalidez.ahora.dictamen", MonthLabel(ruling))
                    : status == Health.DisabilityStatus.Rejected ? Text("ui.invalidez.ahora.reclamar", MonthLabel(disability.Decided!.Value.AddWeeks(rules.AppealWindowWeeks)))
                    : status == Health.DisabilityStatus.Appealed ? Text("ui.invalidez.ahora.reclamo", MonthLabel(disability.AppealDate!.Value.AddWeeks(rules.AppealResponseWeeks)))
                    : string.Empty;
            }

            // Antes y ahora (idea 6) y quién te paga (idea 7): solo con la pensión aprobada.
            var compare = new List<(string Label, string Amount)>();
            string compareNote = string.Empty;
            var payers = new List<DisabilityStepView>();
            double index = Session.World.EconomyOf(player.Residence?.CountryId ?? string.Empty)?.PriceIndex ?? 1;
            decimal pension = approved ? PayrollCalculator.ToToday(disability.Pension, index) : 0;
            if (approved && pension > 0)
            {
                decimal before = PayrollCalculator.ToToday(Health.DisabilityRules.IncomeBase(player), index);
                compare.Add((T("ui.invalidez.antes"), MoneyLabel(before)));
                compare.Add((T("ui.invalidez.ahora"), MoneyLabel(pension)));
                decimal gap = before - pension;
                compareNote = gap > 0 ? Text("ui.invalidez.diferencia.menos", MoneyLabel(gap), MoneyLabel(gap * 12))
                    : Text("ui.invalidez.diferencia.mas", MoneyLabel(-gap), MoneyLabel(-gap * 12));
                if (player.Job is Economy.Job job && job.HalfTime && !mail)
                {
                    compareNote += " " + Text("ui.invalidez.mas_media_jornada", MoneyLabel(job.Salary));
                }

                payers.Add(new DisabilityStepView(T("ui.invalidez.paga.sueldo"), T("ui.invalidez.paga.sueldo.detalle"), DisabilityStepView.Done));
                payers.Add(new DisabilityStepView(T("ui.invalidez.paga.licencia"), T("ui.invalidez.paga.licencia.detalle"), DisabilityStepView.Done));
                payers.Add(new DisabilityStepView(T(disability.Payer), Text("ui.invalidez.paga.pension.detalle", MonthLabel(disability.Decided!.Value)), DisabilityStepView.Now));
                string law = player.Sex == Sex.Female ? "ley.edad_jubilacion_mujeres" : "ley.edad_jubilacion_hombres";
                int oldAge = Session.Content.GetCountry(player.Residence!.CountryId).TryGetLaw(law, out Scripting.Value age) ? (int)age.AsNumber(law) : 65;
                payers.Add(new DisabilityStepView(T("ui.invalidez.paga.vejez"), Text("ui.invalidez.paga.vejez.detalle", oldAge), DisabilityStepView.Next));
            }

            var lines = new List<MedicalLineView>
            {
                new MedicalLineView("invalidez.causa", T("ui.invalidez.causa"), T(disability.CauseId), string.Empty, MedicalLineView.ToneNeutral),
                new MedicalLineView("invalidez.secuela", T("ui.invalidez.secuela"), T(disability.SequelId), T(disability.SequelId + ".detalle"), MedicalLineView.ToneNeutral),
            };
            if (approved)
            {
                lines.Add(new MedicalLineView("invalidez.grado", T("ui.invalidez.grado"), degree, T("ui.invalidez.transitoria"), MedicalLineView.ToneNeutral));
                lines.Add(new MedicalLineView("invalidez.paga", T("ui.invalidez.quien_paga"), T(disability.Payer), T(disability.Payer + ".detalle"), MedicalLineView.ToneNeutral));
                if (!mail)
                {
                    string job = player.Job == null ? T("ui.invalidez.pega.sin") : player.Job.HalfTime ? T("ui.invalidez.pega.media") : T("ui.invalidez.pega.sigue");
                    lines.Add(new MedicalLineView("invalidez.pega", T("ui.invalidez.tu_pega"), job, T("ui.invalidez.pega.protegida"), MedicalLineView.ToneGood));
                }
            }
            else if (rejected && !mail)
            {
                lines.Add(new MedicalLineView("invalidez.reclamo", T("ui.invalidez.reclamo"),
                    status == Health.DisabilityStatus.Rejected ? T("ui.invalidez.reclamo.puedes") : disability.AppealDate.HasValue ? T("ui.invalidez.reclamo.perdido") : T("ui.invalidez.reclamo.no"),
                    status == Health.DisabilityStatus.Rejected ? Text("ui.invalidez.ahora.reclamar", MonthLabel(disability.Decided!.Value.AddWeeks(rules.AppealWindowWeeks))) : T("ui.invalidez.reclamo.de_nuevo"),
                    MedicalLineView.ToneBad));
            }

            // La carpeta que llevas (idea 3) y lo que quedó en el acta (idea 4): solo en tu expediente.
            var folder = new List<DisabilityStepView>();
            string folderNote = string.Empty;
            var record = new List<string>();
            string recordTitle = string.Empty;
            string recordNote = string.Empty;
            if (!mail)
            {
                bool heard = disability.Hearing.HasValue;
                int leaves = player.SickLeaves.Count(l => l.CauseId == disability.CauseId);
                folder.Add(new DisabilityStepView(T("ui.invalidez.carpeta.carnet"), T("ui.invalidez.carpeta.carnet.detalle"), DisabilityStepView.Done));
                folder.Add(new DisabilityStepView(T("ui.invalidez.carpeta.informe"), Text("ui.invalidez.carpeta.informe.detalle", T(disability.SequelId)), DisabilityStepView.Done));
                if (leaves > 0)
                {
                    folder.Add(new DisabilityStepView(T("ui.invalidez.carpeta.licencias"), Text(leaves == 1 ? "ui.invalidez.carpeta.licencias.una" : "ui.invalidez.carpeta.licencias.varias", leaves, T(disability.CauseId)), DisabilityStepView.Done));
                }

                folder.Add(new DisabilityStepView(T("ui.invalidez.carpeta.examenes"), T("ui.invalidez.carpeta.examenes.detalle"), DisabilityStepView.Next));
                folderNote = T(heard ? "ui.invalidez.carpeta.nota.llevaste" : "ui.invalidez.carpeta.nota");

                if (disability.Statement is string said)
                {
                    recordTitle = T("ui.invalidez.acta.titulo");
                    record.Add(Text("ui.invalidez.acta.refiere." + said, T(disability.SequelId + ".acta")));
                    record.Add(leaves > 0 ? Text("ui.invalidez.acta.trae.licencias", leaves) : T("ui.invalidez.acta.trae"));
                    record.Add(T("ui.invalidez.acta.examen." + said));
                    Character? president = disability.BoardDoctorId is int doctorId && Session.World.TryGetCharacter(doctorId, out Character? found) ? found : null;
                    recordNote = president == null ? T("ui.invalidez.acta.nota")
                        : Text("ui.invalidez.acta.nota.preside", T("ui.invalidez.doctor." + (president.Sex == Sex.Female ? "f" : "m")), president.LastName.Split(' ')[0]);
                }
            }

            string subtitle = disability.Folio > 0 ? Text("ui.invalidez.folio", Number(disability.Folio)) : T("ui.invalidez.en_tramite");
            string summary = stamp + " · " + (approved ? T(disability.Payer) : T("ui.invalidez.resumen." + state));
            return new DisabilityView(T(mail ? "ui.invalidez.dictamen" : "ui.invalidez.titulo"), subtitle, stamp, tone, steps, stepNote,
                loss, partial, total, scaleLabel, scaleNote, compare, compareNote, compare.Count == 0 ? MedicalLineView.ToneNeutral : MedicalLineView.ToneBad, payers, lines, summary,
                folder, folderNote, recordTitle, record, recordNote);
        }

        /// <summary>
        /// El mes de una fecha, sin el día (regla de Isaias del 05-12-2026: el jugador vive el tiempo por
        /// meses): "junio", o "junio · 47 años" si es de otro año.
        /// </summary>
        private string MonthLabel(GameDate date)
        {
            string month = T("ui.mes." + date.Month);
            World world = Session.World;
            if (date.Year == world.Date.Year || date < world.Player.BirthDate)
            {
                return month;
            }

            return string.Format(CultureInfo.InvariantCulture, T("ui.fecha.otro_ano"), month, AgeLabel(world.Player, date));
        }

        /// <summary>
        /// La entrada de Salud (boceto C de D8-1): tu salud, tu previsión, la salud de tu comuna con sus
        /// datos reales, dónde atenderte y el resumen de tu ficha.
        /// </summary>
        public HealthView HealthSection()
        {
            World world = Session.World;
            Character player = world.Player;
            ContentDatabase content = Session.Content;
            HealthCareDefinition? rules = Economy.HealthCareRules.RulesFor(content, player);
            string coverage = string.Empty;
            if (rules != null)
            {
                decimal minimum = player.Residence == null ? 0 : content.GetCountry(player.Residence.CountryId).Economy?.Salaries?.Minimum ?? 0;
                double index = player.Residence == null ? 1 : world.EconomyOf(player.Residence.CountryId)?.PriceIndex ?? 1;
                coverage = Economy.HealthCareRules.PlanOf(rules, player) != null
                    ? T(player.HealthPlanId!)
                    : T(Economy.HealthCareRules.Tier(rules, player, minimum, index));
            }

            var places = new List<HealthPlaceRowView>();
            foreach (HealthPlaceDefinition place in Health.HealthPlaceRules.Places(content, player))
            {
                bool canUse = Health.HealthPlaceRules.CanUse(content, player, place);
                string line = canUse
                    ? PriceFrom(place) + " · " + WaitLabel(place.WaitWeeks)
                    : T("ui.salud.lugar.no_tu_prevision");
                places.Add(new HealthPlaceRowView(place.Id, T(place.Id), place.Shape, line, canUse,
                    canUse ? PriceFrom(place) : string.Empty, canUse ? WaitLabel(place.WaitWeeks) : string.Empty));
            }

            int diagnoses = Health.MedicalRecordRules.Diagnoses(content, player, world.Date).Count;
            int risks = Health.MedicalRecordRules.Risks(world, content, player).Count(r => r.Value == Health.MedicalRecordRules.High);
            string recordLine = Text("ui.salud.ficha.resumen", diagnoses, risks);
            string communeId = player.Residence?.CommuneId ?? string.Empty;
            return new HealthView(LifeBars().First(b => b.Id == "salud"), coverage, communeId.Length == 0 ? string.Empty : T(communeId),
                CommuneHealthRows(communeId), places, recordLine, AppointmentLine(player));
        }

        /// <summary>
        /// Entra a un lugar de salud (boceto A de D8-1): conoce a sus médicos (los que faltan nacen
        /// ahora) y muestra lo que cobra cada uno con tu previsión y si puedes pedir hora.
        /// </summary>
        public HealthPlaceView OpenHealthPlace(string placeId)
        {
            World world = Session.World;
            Character player = world.Player;
            ContentDatabase content = Session.Content;
            IReadOnlyList<Character> doctors = Session.EnterHealthPlace(placeId);
            HealthPlaceDefinition place = Health.HealthPlaceRules.Places(content, player).First(p => p.Id == placeId);
            double index = world.EconomyOf(player.Residence!.CountryId)?.PriceIndex ?? 1;
            var views = new List<DoctorView>();
            for (int slot = 0; slot < doctors.Count; slot++)
            {
                Character doctor = doctors[slot];
                int visits = Health.HealthPlaceRules.VisitsWith(player, doctor.Id);
                decimal price = PayrollCalculator.ToToday(Health.HealthPlaceRules.Copay(world, content, player, place, slot), index);
                string detail = visits > 0
                    ? Text("ui.salud.medico.te_atendio", visits)
                    : Text("ui.salud.medico.nuevo", T("ui.salud.medico.oficio." + (doctor.Sex == Sex.Female ? "f" : "m")), doctor.AgeInYears(world.Date));
                views.Add(new DoctorView(doctor.Id, FullName(doctor), price <= 0 ? T("ui.salud.gratis") : MoneyLabel(price), detail, visits,
                    visits >= Health.HealthPlaceRules.FamilyDoctorVisits));
            }

            string whyNot = !Health.HealthPlaceRules.CanUse(content, player, place) ? T("ui.salud.lugar.no_tu_prevision")
                : player.Appointment != null ? T("ui.salud.ya_tienes_hora")
                : Life.FreeTimeRules.Left(world, content, player) < 1 ? T("ui.salud.sin_tardes")
                : player.AgeInYears(world.Date) < Health.HealthPlaceRules.MinAge ? T("ui.salud.menor")
                : string.Empty;
            return new HealthPlaceView(place.Id, T(place.Id), T(place.Id + ".descripcion"), place.Shape, WaitLabel(place.WaitWeeks), views,
                whyNot.Length == 0, whyNot, AppointmentLine(player));
        }

        /// <summary>Pide una hora con ese médico de ese lugar (gasta una tarde libre). Ver <see cref="HealthPlaceView.CanBook"/>.</summary>
        public void BookAppointment(string placeId, int doctorId) => Session.BookAppointment(placeId, doctorId);

        private string PriceFrom(HealthPlaceDefinition place)
        {
            World world = Session.World;
            Character player = world.Player;
            double index = world.EconomyOf(player.Residence!.CountryId)?.PriceIndex ?? 1;
            decimal cheapest = Enumerable.Range(0, place.Doctors.Count)
                .Min(slot => PayrollCalculator.ToToday(Health.HealthPlaceRules.Copay(world, Session.Content, player, place, slot), index));
            if (cheapest <= 0)
            {
                return T("ui.salud.gratis");
            }

            return place.Doctors.Count > 1 ? Text("ui.salud.desde", MoneyLabel(cheapest)) : MoneyLabel(cheapest);
        }

        private string WaitLabel(int weeks) =>
            weeks <= 0 ? T("ui.salud.espera.esta_semana") : weeks == 1 ? T("ui.salud.espera.una_semana") : Text("ui.salud.espera.semanas", weeks);

        private string AppointmentLine(Character player)
        {
            Health.MedicalVisit? visit = player.Appointment;
            if (visit == null)
            {
                return string.Empty;
            }

            string doctor = Session.World.TryGetCharacter(visit.DoctorId, out Character? person) ? FullName(person) : string.Empty;
            return Text("ui.salud.tu_hora", DateLabel(visit.Date), doctor, T(visit.PlaceId));
        }

        private IReadOnlyList<ProfileRowView> CommuneHealthRows(string communeId)
        {
            var rows = new List<ProfileRowView>();
            CommuneHealthDefinition? health = Session.Content.CommuneHealth(communeId);
            if (health == null)
            {
                return rows;
            }

            string source = health.Source == null ? string.Empty : T(health.Source);
            if (health.LifeExpectancyWomen is double women)
            {
                rows.Add(new ProfileRowView("esperanza_mujeres", T("ui.salud.comuna.esperanza_mujeres"), Text("ui.salud.anos", Number(women)), source));
            }

            if (health.LifeExpectancyMen is double men)
            {
                rows.Add(new ProfileRowView("esperanza_hombres", T("ui.salud.comuna.esperanza_hombres"), Text("ui.salud.anos", Number(men)), source));
            }

            if (rows.Count == 0)
            {
                rows.Add(new ProfileRowView("esperanza", T("ui.salud.comuna.esperanza"), T("ui.salud.comuna.sin_dato"), source));
            }

            return rows;
        }

        /// <summary>La ficha médica del jugador hoy (boceto B de D8-1), con sus riesgos por hábitos.</summary>
        public MedicalRecordView MedicalRecord() => Record(Session.World.Player, Session.World.Date, withRisks: true);

        private MedicalRecordView Record(Character player, GameDate until, bool withRisks)
        {
            ContentDatabase content = Session.Content;
            World world = Session.World;
            var diagnoses = new List<MedicalLineView>();
            var medicines = new List<MedicalLineView>();
            foreach (KeyValuePair<DiagnosisDefinition, Health.MedicalEntry?> pair in Health.MedicalRecordRules.Diagnoses(content, player, until))
            {
                Health.MedicalEntry? entry = pair.Value;
                if (pair.Key.Acute && entry != null)
                {
                    // Lo que va y viene (un resfrío, un lumbago): cuántas veces y la última, sin remedio diario.
                    int times = player.MedicalRecord.Count(e => e.DiagnosisId == pair.Key.Id && e.Date.TotalWeeks <= until.TotalWeeks);
                    string last = DateLabel(entry.Date);
                    bool recent = until.WeeksSince(entry.Date) < ConsultWeeks;
                    diagnoses.Add(new MedicalLineView(pair.Key.Id, T(pair.Key.Id),
                        recent ? T("ui.ficha.estado." + entry.State) : T("ui.ficha.estado.agudo"),
                        times == 1 ? Text("ui.ficha.una_vez", last) : Text("ui.ficha.veces", times, last),
                        recent && entry.State == Health.MedicalEntry.Untreated ? MedicalLineView.ToneBad : MedicalLineView.ToneNeutral));
                    continue;
                }

                GameDate? since = Health.MedicalRecordRules.Since(player, pair.Key.Id);
                string when = since.HasValue ? Text("ui.ficha.desde", DateLabel(since.Value)) : T("ui.ficha.sin_fecha");
                Character? doctor = entry?.DoctorId == null ? null : world.Characters.FirstOrDefault(c => c.Id == entry.DoctorId.Value);
                string detail = doctor == null ? when : when + " · " + FullName(doctor);
                bool treated = entry == null || entry.State == Health.MedicalEntry.Treated;
                diagnoses.Add(new MedicalLineView(pair.Key.Id, T(pair.Key.Id), T("ui.ficha.estado." + (entry?.State ?? Health.MedicalEntry.Treated)), detail,
                    treated ? MedicalLineView.ToneNeutral : MedicalLineView.ToneBad));
                if (treated && pair.Key.Medicine != null)
                {
                    medicines.Add(new MedicalLineView(pair.Key.Medicine, T(pair.Key.Medicine), T(pair.Key.Medicine + ".dosis"), T(pair.Key.Id), MedicalLineView.ToneNeutral));
                }
            }

            var risks = new List<MedicalLineView>();
            if (withRisks)
            {
                foreach (KeyValuePair<HealthRiskDefinition, string> risk in Health.MedicalRecordRules.Risks(world, content, player))
                {
                    bool high = risk.Value == Health.MedicalRecordRules.High;
                    risks.Add(new MedicalLineView(risk.Key.Id, T(risk.Key.Id), T("ui.ficha.riesgo." + risk.Value), T(risk.Key.Id + "." + risk.Value),
                        high ? MedicalLineView.ToneBad : MedicalLineView.ToneGood));
                }
            }

            HealthCareDefinition? rules = Economy.HealthCareRules.RulesFor(content, player);
            string coverage = rules == null ? string.Empty : T(Economy.HealthCareRules.Coverage(rules, player)) + " · ";
            return new MedicalRecordView(
                T("ui.ficha.titulo"),
                coverage + Text("ui.ficha.al_dia", DateLabel(until)),
                diagnoses,
                T("ui.ficha.sin_diagnosticos"),
                medicines,
                new MedicalLineView("ficha.alergias", T("ui.ficha.alergias"), T("ui.ficha.alergias.ninguna"), string.Empty, MedicalLineView.ToneNeutral),
                risks);
        }

        /// <summary>El jugador abre un correo (su <see cref="MailView.Index"/>): queda leído.</summary>
        public void ReadMail(int index) => Session.ReadMail(index);

        /// <summary>
        /// La lista de chats de Mensajito, del que tuvo el último mensaje más nuevo al más
        /// viejo. Solo gente real de la vida del jugador; vacía si nunca tuvo la app.
        /// </summary>
        public IReadOnlyList<ChatSummaryView> Chats()
        {
            Character player = Session.World.Player;
            var views = new List<ChatSummaryView>();
            if (player.Chats == null)
            {
                return views;
            }

            foreach (Devices.Chat chat in player.Chats.Chats.Where(c => c.Messages.Count > 0).OrderByDescending(c => c.LastDate.TotalWeeks).ThenBy(c => c.OtherId))
            {
                if (!Session.World.TryGetCharacter(chat.OtherId, out Character? other))
                {
                    continue;
                }

                Devices.ChatMessage last = chat.Messages[chat.Messages.Count - 1];
                bool pinned = Devices.ChatPins.IsPinned(player, other);
                views.Add(new ChatSummaryView(
                    other.Id,
                    ContactName(player, other),
                    ContactRelation(player, other),
                    Shorten(ChatPreview(player, chat.OtherId, last)),
                    last.FromPlayer,
                    WhenLabel(Session.World.Date.WeeksSince(last.Date)),
                    chat.Unread,
                    chat.AwaitingReply != null,
                    other.Sex == Sex.Female)
                {
                    Pinned = pinned,
                    Archived = !pinned && chat.Unread == 0 && chat.AwaitingReply == null && Session.World.Date.WeeksSince(last.Date) > ChatArchiveWeeks,
                });
            }

            return views;
        }

        /// <summary>
        /// El texto de un mensaje de Mensajito. Un dato de la bolsa ("{empresa}") dice de qué
        /// empresa es: la del dato que esa persona le contó esa semana.
        /// </summary>
        private string ChatText(Character player, int otherId, Devices.ChatMessage message)
        {
            string text = T(message.TextKey);
            if (message.FromPlayer || !text.Contains("{empresa}"))
            {
                return text;
            }

            StockMarket? market = player.Residence == null ? null : Session.World.StockMarketOf(player.Residence.CountryId);
            StockTip? tip = market?.Tips.LastOrDefault(t => t.ToId == player.Id && t.FromId == otherId && t.Date == message.Date);
            return text.Replace("{empresa}", tip == null ? T("ui.mercado.una_empresa") : T(tip.InstrumentId));
        }

        /// <summary>La conversación con esa persona, o null si no hay. Abrirla no la marca como vista: para eso, <see cref="ReadChat"/>.</summary>
        public ChatView? Chat(int otherId)
        {
            Character player = Session.World.Player;
            Devices.Chat? chat = player.Chats?.With(otherId);
            if (!Session.World.TryGetCharacter(otherId, out Character? other)
                || (chat == null && !Devices.ChatSystem.Contacts(Session.World, player).Contains(other)))
            {
                return null;
            }

            IReadOnlyList<Devices.ChatMessage> messages = chat?.Messages ?? (IReadOnlyList<Devices.ChatMessage>)Array.Empty<Devices.ChatMessage>();
            var bubbles = messages
                .Select((m, i) => ChatBubble(player, other, m, messages, i))
                .ToList();
            ChatDefinition? awaiting = chat?.AwaitingReply == null ? null : Session.Content.Chat(chat.AwaitingReply);
            bool eventFirst = Session.Pending != null;
            var replies = awaiting == null || !other.IsAlive || eventFirst ? new List<string>() : awaiting.Replies.Select(r => T(r.Id)).ToList();
            var openers = eventFirst
                ? new List<ChatOpenerView>()
                : Devices.ChatSystem.OpenersFor(Session.World, Session.Content, player, other).Select(o => new ChatOpenerView(o.Id, T(o.Id))).ToList();

            // Lo último lo escribió el jugador primero: espera respuesta, o ya lo dejaron en visto.
            Devices.ChatMessage? last = chat == null || chat.Messages.Count == 0 ? null : chat.Messages[chat.Messages.Count - 1];
            bool wrote = last != null && last.FromPlayer && Session.Content.ChatOpener(last.TextKey) != null;
            bool waitingAnswer = wrote && chat!.PlayerWrote != null;
            bool leftOnRead = wrote && chat!.PlayerWrote == null;
            var view = new ChatView(other.Id, ContactName(player, other), ContactRelation(player, other), other.Sex == Sex.Female, bubbles, replies,
                eventFirst && (awaiting != null || Devices.ChatSystem.OpenersFor(Session.World, Session.Content, player, other).Count > 0),
                openers, waitingAnswer, leftOnRead);
            FillChatLife(view, player, other, chat, replies.Count == 0 ? null : awaiting, waitingAnswer);
            return view;
        }

        /// <summary>El jugador abre la conversación: ve todos los mensajes.</summary>
        public void ReadChat(int otherId) => Session.ReadChat(otherId);

        /// <summary>
        /// Las personas a las que el jugador puede escribirle (para "Nuevo chat"): su familia, su
        /// pareja y la gente con la que tiene un lazo. Vacía si no tiene Mensajito.
        /// </summary>
        public IReadOnlyList<ChatContactView> ChatContacts()
        {
            Character player = Session.World.Player;
            if (player.Phone == null || !player.Phone.Has(Devices.ChatSystem.AppId))
            {
                return new List<ChatContactView>();
            }

            return Devices.ChatSystem.Contacts(Session.World, player)
                .Select(p => new ChatContactView(p.Id, ContactName(player, p), ContactRelation(player, p), p.Sex == Sex.Female))
                .ToList();
        }

        /// <summary>El horario del jugador, o null si todavía no tiene (antes de los 6 años).</summary>
        public RoutineView? Routine()
        {
            World world = Session.World;
            Character player = world.Player;
            Life.Routine? routine = player.Routine;
            if (routine == null)
            {
                return null;
            }

            var slots = new List<RoutineSlotView>();
            for (int day = 0; day < Life.Routine.Days; day++)
            {
                foreach (Life.RoutineBlock block in new[] { Life.RoutineBlock.Afternoon, Life.RoutineBlock.Night })
                {
                    string? id = routine.Get(day, block);
                    Content.ActivityDefinition? activity = id == null ? null : Session.Content.Activity(id);
                    bool available = activity == null || Life.RoutineRules.IsAvailable(world, Session.Content, player, activity);
                    slots.Add(new RoutineSlotView(day, block, id, T(id ?? "ui.horario.libre"), available));
                }
            }

            int mood = Life.RoutineRules.MoodTarget(Life.RoutineRules.Total(world, Session.Content, player, routine, "animo") + Economy.HouseholdChoiceRules.Total(world, Session.Content, player, "animo")) - player.Stats.Happiness;
            int mind = Life.RoutineRules.MindTarget(Life.RoutineRules.Total(world, Session.Content, player, routine, "mente") + Economy.HouseholdChoiceRules.Total(world, Session.Content, player, "mente")) - player.Stats.Smarts;
            int health = Life.RoutineRules.HealthStep(Life.RoutineRules.Total(world, Session.Content, player, routine, "salud") + Economy.HouseholdChoiceRules.Total(world, Session.Content, player, "salud"));
            return new RoutineView(slots, routine.Confirmed, Trend(mood), Trend(mind), Trend(health));
        }

        /// <summary>Lo que se puede pegar en ese bloque del horario hoy.</summary>
        public IReadOnlyList<RoutineOptionView> RoutineOptions(Life.RoutineBlock block) =>
            Life.RoutineRules.Options(Session.World, Session.Content, Session.World.Player, block)
                .Select(a => new RoutineOptionView(a.Id, T(a.Id)))
                .ToList();

        /// <summary>Pone una actividad (por su id) en un bloque, o lo deja libre con null.</summary>
        public void SetRoutine(int day, Life.RoutineBlock block, string? activityId) => Session.SetRoutine(day, block, activityId);

        /// <summary>"Así queda mi semestre": la vida sigue con este horario hasta que lo cambie.</summary>
        public void ConfirmRoutine() => Session.ConfirmRoutine();

        private string Trend(int direction) =>
            T(direction > 0 ? "ui.horario.sube" : direction < 0 ? "ui.horario.baja" : "ui.horario.igual");

        /// <summary>El jugador le escribe primero a esa persona uno de <see cref="ChatView.Openers"/> (por su id).</summary>
        public void WriteChat(int otherId, string openerId) => Session.WriteChat(otherId, openerId);

        /// <summary>El jugador contesta con la respuesta número <paramref name="replyIndex"/> de <see cref="ChatView.Replies"/>.</summary>
        public void ReplyChat(int otherId, int replyIndex) => Session.ReplyChat(otherId, replyIndex);

        /// <summary>Cómo tendría guardado el jugador a esa persona: "Mamá" y "Papá" por lo que son; los demás, por su nombre.</summary>
        private string ContactName(Character player, Character other)
        {
            string relation = ContactRelation(player, other);
            return relation == T("ui.relacion.madre") || relation == T("ui.relacion.padre") ? relation : FullName(other);
        }

        /// <summary>Qué es esa persona para el jugador: madre, padre, pareja, hijo o hija, o el lazo que tienen.</summary>
        private string ContactRelation(Character player, Character other)
        {
            if (player.IsChildOf(other.Id))
            {
                return T(other.Sex == Sex.Female ? "ui.relacion.madre" : "ui.relacion.padre");
            }

            if (player.PartnerId == other.Id)
            {
                return T("ui.relacion.pareja");
            }

            if (other.IsChildOf(player.Id))
            {
                return ChildRelation(other);
            }

            string? bond = RelationshipRules.BondKey(player.RelationshipWith(other.Id)?.Bond ?? RelationshipBond.None);
            return bond == null ? string.Empty : T("ui.relacion." + bond);
        }

        /// <summary>Lo corta en <see cref="MailView.PreviewLength"/> letras, en una palabra, con "...".</summary>
        public static string Shorten(string text)
        {
            if (text.Length <= MailView.PreviewLength)
            {
                return text;
            }

            int cut = text.LastIndexOf(' ', MailView.PreviewLength);
            return text.Substring(0, cut > 0 ? cut : MailView.PreviewLength).TrimEnd(',', '.', ';', ':') + "...";
        }

        private NewsView NewsOf(NewsRecord record)
        {
            World world = Session.World;
            string topic = Session.Content.TryGetNews(record.NewsId, out NewsDefinition? definition) ? definition!.Topic : string.Empty;
            return new NewsView(
                record.NewsId,
                T(record.TextKey),
                topic,
                DateLabel(record.Date),
                AgeLabel(world.Player, record.Date),
                world.Date.WeeksSince(record.Date),
                record.CityId != null);
        }

        /// <summary>
        /// Un texto de la pantalla (botones, títulos) en el idioma del jugador.
        /// Los {0}, {1}... se reemplazan por los valores dados.
        /// </summary>
        public string Text(string key, params object[] values) =>
            values.Length == 0 ? T(key) : string.Format(CultureInfo.InvariantCulture, T(key), values);

        /// <summary>
        /// Resume lo que pasó entre dos fotos de la misma vida: el tiempo que corrió y los
        /// cambios de salud, felicidad, inteligencia y dinero. Si las fotos son de vidas
        /// distintas (se siguió con un hijo), no hay nada que comparar y el resumen sale vacío.
        /// </summary>
        public StepSummary Summarize(LifeSnapshot before, LifeSnapshot after, int weeks)
        {
            if (before == null)
            {
                throw new ArgumentNullException(nameof(before));
            }

            if (after == null)
            {
                throw new ArgumentNullException(nameof(after));
            }

            if (before.Generation != after.Generation || before.Seed != after.Seed)
            {
                return new StepSummary(0, string.Empty, new ChangeView[0]);
            }

            var changes = new List<ChangeView>();
            AddChange(changes, "ui.salud", after.Health - before.Health);
            AddChange(changes, "ui.felicidad", after.Happiness - before.Happiness);
            AddChange(changes, "ui.inteligencia", after.Smarts - before.Smarts);
            decimal money = Math.Round(after.Money - before.Money, 0, MidpointRounding.AwayFromZero);
            if (Math.Abs(money) >= MinVisibleMoneyChange)
            {
                string sign = money > 0 ? "+" : "-";
                changes.Add(new ChangeView($"{T("ui.dinero_titulo")} {sign}{MoneyLabel(Math.Abs(money))}", money > 0));
            }

            return new StepSummary(Math.Max(0, weeks), ElapsedLabel(weeks), changes);
        }

        /// <summary>"Pasó una semana", "Pasaron 3 semanas", "Pasó 1 año y 4 semanas"... Vacío si no pasó tiempo.</summary>
        public string ElapsedLabel(int weeks)
        {
            if (weeks <= 0)
            {
                return string.Empty;
            }

            int years = weeks / GameDate.WeeksPerYear;
            int rest = weeks % GameDate.WeeksPerYear;
            if (years == 0)
            {
                return weeks == 1 ? T("ui.paso.una_semana") : Text("ui.paso.semanas", weeks);
            }

            if (rest == 0)
            {
                return years == 1 ? T("ui.paso.un_ano") : Text("ui.paso.anos", years);
            }

            return years == 1 ? Text("ui.paso.un_ano_semanas", years, rest) : Text("ui.paso.anos_semanas", years, rest);
        }

        /// <summary>
        /// Cómo nace la vida de esta partida (para elegir entre varios nacimientos antes de empezar).
        /// Tiene sentido al principio, pero se puede pedir en cualquier momento.
        /// </summary>
        public BirthView Birth()
        {
            Character player = Session.World.Player;
            var parents = new List<PersonView>();
            if (player.MotherId.HasValue)
            {
                parents.Add(Person(Session.World.GetCharacter(player.MotherId.Value), T("ui.relacion.madre")));
            }

            if (player.FatherId.HasValue)
            {
                parents.Add(Person(Session.World.GetCharacter(player.FatherId.Value), T("ui.relacion.padre")));
            }

            bool female = player.Sex == Sex.Female;
            Residence? residence = player.Residence;
            return new BirthView(
                FullName(player),
                female,
                T(female ? "ui.nacer.nina" : "ui.nacer.nino"),
                Place(player),
                T(HomeLevelKey(player.HouseholdLevel)),
                parents,
                residence == null ? T("ui.nacer.registro") : T("ui.nacer.registro." + residence.CountryId),
                T("ui.mes." + player.BirthDate.Month),
                residence == null ? string.Empty : T(residence.CommuneId),
                BirthFamily(player));
        }

        /// <summary>
        /// Con quién vive quien nace, en pocas palabras, para la ficha de Nueva vida: sus papás,
        /// solo uno, su abuela o una residencia, si es en la casa de sus abuelos y sus hermanos mayores.
        /// </summary>
        private string BirthFamily(Character player)
        {
            World world = Session.World;
            string who;
            if (player.Upbringing == Upbringing.Residence)
            {
                who = T("ui.nacer.familia.residencia");
            }
            else if (player.Upbringing == Upbringing.Relatives)
            {
                who = T("ui.nacer.familia.abuela");
            }
            else if (player.FatherId.HasValue && player.LivesWithId == player.FatherId)
            {
                who = T("ui.nacer.familia.solo_papa");
            }
            else if (!player.FatherId.HasValue || player.LivesWithId == player.MotherId)
            {
                who = T("ui.nacer.familia.solo_mama");
            }
            else
            {
                who = T("ui.nacer.familia.ambos");
            }

            if (player.Upbringing == Upbringing.WithGrandparents)
            {
                who = Text("ui.nacer.familia.con_abuelos", who);
            }

            List<Character> siblings = world.Characters
                .Where(c => c.Id != player.Id && c.BirthDate < player.BirthDate
                    && ((player.MotherId.HasValue && c.MotherId == player.MotherId) || (player.FatherId.HasValue && c.FatherId == player.FatherId)))
                .ToList();
            if (siblings.Count == 1)
            {
                return Text(siblings[0].Sex == Sex.Female ? "ui.nacer.familia.una_hermana" : "ui.nacer.familia.un_hermano", who);
            }

            return siblings.Count > 1 ? Text("ui.nacer.familia.hermanos", who, siblings.Count) : who;
        }

        /// <summary>El hogar en una frase, según su nivel (0 a 100).</summary>
        public static string HomeLevelKey(int householdLevel) =>
            householdLevel >= WealthyHomeLevel ? "ui.hogar.acomodado"
            : householdLevel >= MiddleHomeLevel ? "ui.hogar.medio"
            : "ui.hogar.justo";

        private void AddChange(List<ChangeView> changes, string titleKey, int delta)
        {
            if (delta != 0)
            {
                string amount = delta > 0 ? "+" + delta.ToString(CultureInfo.InvariantCulture) : delta.ToString(CultureInfo.InvariantCulture);
                changes.Add(new ChangeView($"{T(titleKey)} {amount}", delta > 0));
            }
        }

        private int Advance(int maxWeeks)
        {
            LifePhase phase = Phase;
            if (phase != LifePhase.Living)
            {
                return 0;
            }

            int year = Session.World.Date.Year;
            int playerId = Session.World.PlayerId;
            // El período se vive completo y los momentos salen juntos al final (Isaias, 10-12-2026).
            int weeks = Session.AdvancePeriod(maxWeeks);
            if (Session.World.Date.Year > year && Session.World.PlayerId == playerId)
            {
                _closedChapter = Chapter(Session.World.Date.Year - 1);
            }

            return weeks;
        }

        private ChapterView? _closedChapter;

        /// <summary>
        /// El capítulo del año que se acaba de cerrar, una sola vez: la pantalla lo muestra al
        /// pasar de año (después vive en <see cref="Chapters"/>). Null si no se cerró ninguno.
        /// </summary>
        public ChapterView? TakeClosedChapter()
        {
            ChapterView? chapter = _closedChapter;
            _closedChapter = null;
            return chapter;
        }

        /// <summary>
        /// Un año como capítulo. El título lo da la línea del diario de más peso de ese año
        /// (chapters/ en los paquetes; si empatan, la más nueva). Un título (su texto) sale una sola vez
        /// por vida: si un año anterior ya lo usó, gana la siguiente línea. Si ninguna da
        /// título, el año se llama por la edad ("El año en que cumplí 9").
        /// </summary>
        public ChapterView Chapter(int year)
        {
            var used = new HashSet<string>(StringComparer.Ordinal);
            World world = Session.World;
            int first = world.Player.BirthDate.Year;
            for (int y = first; y < year; y++)
            {
                string? title = TitleText(BestTitle(y, used, out _, out _));
                if (title != null)
                {
                    used.Add(title);
                }
            }

            return ChapterWith(year, used);
        }

        /// <summary>
        /// El diario por capítulos: un capítulo por cada año vivido en que pasó algo, del
        /// primero al de ahora (el último puede estar abierto todavía).
        /// </summary>
        public IReadOnlyList<ChapterView> Chapters()
        {
            World world = Session.World;
            var years = new HashSet<int>(world.Journal.Where(e => e.CharacterId == world.PlayerId).Select(e => e.Date.Year));
            var used = new HashSet<string>(StringComparer.Ordinal);
            var chapters = new List<ChapterView>();
            for (int y = world.Player.BirthDate.Year; y <= world.Date.Year; y++)
            {
                if (years.Contains(y))
                {
                    chapters.Add(ChapterWith(y, used));
                }
                else
                {
                    string? title = TitleText(BestTitle(y, used, out _, out _));
                    if (title != null)
                    {
                        used.Add(title);
                    }
                }
            }

            return chapters;
        }

        /// <summary>Arma el capítulo de ese año sin repetir los títulos ya usados (y suma el suyo).</summary>
        private ChapterView ChapterWith(int year, HashSet<string> used)
        {
            World world = Session.World;
            Character player = world.Player;
            GameDate end = new GameDate((year * GameDate.WeeksPerYear) - 1);
            int age = player.AgeInYears(end);
            ChapterTitleDefinition? title = BestTitle(year, used, out JournalEntry? best, out Character? person);
            if (title != null)
            {
                used.Add(T(title.TitleKey));
            }

            string text = title != null
                ? WithPerson(T(title.TitleKey), person?.FirstName)
                : age == 0 ? T("ui.capitulo.nacer") : Text("ui.capitulo.cumpli", age);
            var months = world.Journal
                .Where(e => e.CharacterId == player.Id && e.Date.Year == year)
                .GroupBy(e => e.Date.Month)
                .OrderBy(g => g.Key)
                .Select(g => new ChapterMonthView(T("ui.mes." + g.Key), g.Select(e => T(e.TextKey)).ToList())
                {
                    // Los sellos de las apps donde pasó algo ese mes (idea 14 de los logos).
                    Apps = g.Select(e => AppMark(e.TextKey)).Where(m => m != null).Select(m => m!)
                        .GroupBy(m => m.AppId).Select(m => m.First()).ToList(),
                })
                .ToList();
            return new ChapterView(year, text, AgeLabel(player, end), months, best == null ? null : PhotoOf(best, person), year == world.Date.Year)
            {
                ByHabit = HabitLines(year),
            };
        }

        /// <summary>
        /// Lo que decidió la costumbre ese año (P4a), en orden: el mes, lo que hiciste y por qué ("Como la
        /// última vez" si repitió lo que elegiste tú antes; "Por cómo eres" si salió de tus rasgos).
        /// </summary>
        public IReadOnlyList<HabitLineView> HabitLines(int year) =>
            HabitLinesBetween(new GameDate((year - 1) * GameDate.WeeksPerYear), new GameDate((year * GameDate.WeeksPerYear) - 1));

        /// <summary>
        /// Lo que decidió la costumbre en las últimas <paramref name="weeks"/> semanas (P4a): "Lo que pasa"
        /// en Vida ágil cuenta lo último, con la cara de quien estaba. Vacío si no decidió nada.
        /// </summary>
        public IReadOnlyList<HabitLineView> RecentHabits(int weeks)
        {
            GameDate now = Session.World.Date;
            return weeks <= 0 ? Array.Empty<HabitLineView>() : HabitLinesBetween(new GameDate(Math.Max(0, now.TotalWeeks - weeks)), now);
        }

        /// <summary>Lo que decidió la costumbre entre esas dos fechas (las dos incluidas), en orden.</summary>
        private IReadOnlyList<HabitLineView> HabitLinesBetween(GameDate from, GameDate to)
        {
            World world = Session.World;
            var lines = new List<HabitLineView>();
            IReadOnlyList<EventRecord> history = world.EventHistory;
            for (int i = 0; i < history.Count; i++)
            {
                EventRecord record = history[i];
                if (!record.ByHabit || record.CharacterId != world.PlayerId || record.Date < from || record.Date > to || !record.ChosenOption.HasValue
                    || !Session.Content.TryGetEvent(record.EventId, out EventDefinition? definition) || definition == null
                    || record.ChosenOption.Value >= definition.Options.Count)
                {
                    continue;
                }

                bool asLastTime = false;
                for (int j = i - 1; j >= 0; j--)
                {
                    EventRecord before = history[j];
                    if (before.CharacterId == record.CharacterId && before.EventId == record.EventId && !before.ByHabit && before.ChosenOption.HasValue)
                    {
                        asLastTime = before.ChosenOption == record.ChosenOption;
                        break;
                    }
                }

                Character? person = record.PersonId.HasValue && world.TryGetCharacter(record.PersonId.Value, out Character? p) ? p : null;
                string? name = person == null ? null : PersonName(definition, person);
                lines.Add(new HabitLineView(
                    T("ui.mes." + record.Date.Month),
                    WithPerson(T(definition.Options[record.ChosenOption.Value].TextKey), name),
                    asLastTime,
                    T(asLastTime ? "ui.costumbre.como_la_ultima_vez" : "ui.costumbre.por_como_eres"),
                    person?.Id ?? record.CharacterId)
                {
                    Trait = asLastTime ? string.Empty : HabitTrait(definition.Options[record.ChosenOption.Value]),
                });
            }

            return lines;
        }

        /// <summary>El texto de un título sin la persona: dos líneas que titulan igual cuentan como el mismo título.</summary>
        private string? TitleText(ChapterTitleDefinition? title) => title == null ? null : T(title.TitleKey);

        /// <summary>
        /// La línea del diario que titula el año: la de más peso cuyo título no se haya usado
        /// (si empatan, la más nueva). Null si ninguna da título.
        /// </summary>
        private ChapterTitleDefinition? BestTitle(int year, HashSet<string> used, out JournalEntry? best, out Character? bestPerson)
        {
            World world = Session.World;
            best = null;
            bestPerson = null;
            ChapterTitleDefinition? bestTitle = null;
            foreach (JournalEntry entry in world.Journal.Where(e => e.CharacterId == world.PlayerId && e.Date.Year == year))
            {
                ChapterTitleDefinition? title = Session.Content.ChapterTitleFor(entry.TextKey);
                if (title == null || used.Contains(T(title.TitleKey)) || (bestTitle != null && title.Weight < bestTitle.Weight))
                {
                    continue;
                }

                Character? person = PersonOnThatDay(entry.Date);
                if (person == null && T(title.TitleKey).Contains(PersonMark))
                {
                    continue; // el título nombra a alguien que no sabemos quién es
                }

                best = entry;
                bestTitle = title;
                bestPerson = person;
            }

            return bestTitle;
        }

        /// <summary>
        /// La persona de un día: la del momento que plantó una semilla ese día (la que quedó
        /// ligada a lo que hiciste). Null si ese día no dejó a nadie.
        /// </summary>
        private Character? PersonOnThatDay(GameDate date)
        {
            World world = Session.World;
            foreach (Seed seed in world.Seeds.All.Where(s => s.OwnerId == world.PlayerId && s.PlantedDate == date && s.Origin != null))
            {
                int? id = seed.Origin!.PersonId ?? (seed.Witnesses.Count > 0 ? seed.Witnesses.First() : (int?)null);
                if (id.HasValue && world.TryGetCharacter(id.Value, out Character? person))
                {
                    return person;
                }
            }

            return null;
        }

        /// <summary>
        /// La imagen de un capítulo (D15-2c: "el capítulo siempre va con imagen"): la escena del
        /// momento que le dio el título, con su persona. Si ese momento no tenía lugar, la del
        /// momento más importante que viviste ese año (pesa más un día clave; entre iguales, el
        /// más nuevo). Si ese año no pasó nada con lugar, tu casa. Nunca es null.
        /// </summary>
        public MomentSceneView ChapterScene(ChapterView chapter) =>
            LivedScene(chapter) ?? new MomentSceneView(MomentSceneView.Home, null, null, null, T("ui.capitulo.titulo") + " · " + chapter.AgeLabel);

        /// <summary>La escena de lo que más marcó ese año, o null si ese año no pasó nada con lugar.</summary>
        private MomentSceneView? LivedScene(ChapterView chapter)
        {
            World world = Session.World;
            if (chapter.Photo?.PlaceKey != null)
            {
                Character? person = chapter.Photo.PersonId.HasValue && world.TryGetCharacter(chapter.Photo.PersonId.Value, out Character? found) ? found : null;
                MomentSceneView? scene = SceneOf(chapter.Photo.PlaceKey, person, null);
                if (scene != null)
                {
                    return scene;
                }
            }

            var lived = world.EventHistory
                .Where(r => r.CharacterId == world.PlayerId && r.Date.Year == chapter.Year)
                .Select(r => (Record: r, Definition: Session.Content.TryGetEvent(r.EventId, out EventDefinition? d) ? d : null))
                .Where(x => x.Definition?.Place != null && Session.Content.MapPlaceOfMoment(x.Definition.Place) != null)
                .OrderByDescending(x => x.Definition!.KeyDay)
                .ThenByDescending(x => x.Record.Date.TotalWeeks)
                .ToList();
            foreach (var (record, definition) in lived)
            {
                Character? person = record.PersonId.HasValue && world.TryGetCharacter(record.PersonId.Value, out Character? found) ? found : null;
                MomentSceneView? scene = SceneOf(definition!.Place!, person, null);
                if (scene != null)
                {
                    return scene;
                }
            }

            return null;
        }

        /// <summary>La foto del capítulo: el día de esa línea y, si se sabe, dónde y con quién.</summary>
        private ChapterPhotoView PhotoOf(JournalEntry entry, Character? person)
        {
            World world = Session.World;
            string? placeKey = world.Seeds.All
                .Where(s => s.OwnerId == world.PlayerId && s.PlantedDate == entry.Date && s.Origin?.PlaceKey != null)
                .Select(s => s.Origin!.PlaceKey)
                .FirstOrDefault();
            if (placeKey == null)
            {
                // Si ese día pasó un solo momento, su lugar.
                var records = world.EventHistory.Where(r => r.CharacterId == world.PlayerId && r.Date == entry.Date).ToList();
                if (records.Count == 1 && Session.Content.TryGetEvent(records[0].EventId, out EventDefinition? definition))
                {
                    placeKey = definition?.Place;
                }
            }

            string when = string.Format(CultureInfo.InvariantCulture, T("ui.fecha.dia"), WeekOfMonthLabel(entry.Date), T("ui.mes." + entry.Date.Month));
            return new ChapterPhotoView(when, placeKey == null ? null : T(placeKey), person?.FirstName, person?.Id, placeKey);
        }

        private string T(string key) => Session.Text(key, Language);

        /// <summary>Una decisión de la pega (pedir aumento, vacaciones, renunciar) con su nota, si el paquete la trae.</summary>
        private ActionView WorkDecision(Content.EventDefinition e)
        {
            string key = e.OnRequest!.TextKey;
            return new ActionView(e.Id, T(key), false, HasText(key + ".nota") ? T(key + ".nota") : null, e.OnRequest.Icon);
        }

        private bool HasText(string key) =>
            Session.Content.HasText(key, Session.Content.LanguageFor(Session.World.Player.Residence?.CountryId, Language));

        private JournalLine Line(JournalEntry entry) => new JournalLine(
            AgeLabel(Session.World.Player, entry.Date),
            T(entry.TextKey),
            string.Format(CultureInfo.InvariantCulture, T("ui.fecha.dia"), WeekOfMonthLabel(entry.Date), T("ui.mes." + entry.Date.Month)));

        private EventView EventOf(PendingEvent pending)
        {
            EventDefinition definition = Session.Content.GetEvent(pending.EventId);
            Character? person = EventSystem.PersonOf(Session.World, pending);
            string? personName = person == null ? null : PersonName(definition, person);
            var options = pending.AvailableOptions.Select(i => WithTest(WithPerson(T(definition.Options[i].TextKey), personName))).ToList();
            int? previous = Session.TimeMachine.PreviousChoice(pending);
            int position = previous.HasValue ? IndexOf(pending.AvailableOptions, previous.Value) : -1;
            string textKey = definition.TextKeyFor(Session.World.TimesHappened(definition, pending.CharacterId, pending.PersonId));

            // Quién mira y quién lo va a notar: los testigos de las semillas, sin aplicar nada.
            World world = Session.World;
            Seed? seed = pending.SeedId.HasValue ? world.Seeds.Get(pending.SeedId.Value) : null;
            var scope = new EventScope(world, Session.Content, world.GetCharacter(pending.CharacterId), seed, readOnly: true);
            var effects = pending.AvailableOptions.Select(i => definition.Options[i].CompiledEffects).ToList();
            bool remembered = effects.Any(list => list.Any(e => e.PlantsSeed));
            var noticedBy = effects.Select(list => Names(list.SelectMany(e => e.Witnesses(scope))
                    .Where(v => v.Kind == ValueKind.Object)
                    .Select(v => (v.AsObject("testigo") as CharacterObject)?.Character)))
                .Select(names => names.Length == 0 ? string.Empty : Text("ui.evento.lo_nota", names))
                .ToList();
            string watchers = seed == null ? string.Empty : Names(seed.Witnesses.Select(id => world.TryGetCharacter(id, out Character? c) ? c : null));
            string? watching = watchers.Length == 0 ? null : Text("ui.evento.miran", watchers);

            return new EventView(pending.EventId, WithTest(WithPerson(T(textKey), personName)), options, position >= 0 ? position : (int?)null, definition.KeyDay, remembered, watching, noticedBy)
            {
                Person = person == null ? null : PersonInMoment(definition, person),
                PersonId = person?.Id,
                Place = definition.Place == null ? null : T(definition.Place),
                AllowsRule = definition.AllowsOwnRule,
                IsGrave = definition.KeyDay && definition.Tone == EventDefinition.ToneGrave,
                IsGoodNews = definition.KeyDay && definition.Tone == EventDefinition.ToneGood,
                Hour = definition.KeyDay ? DayPartLabel(definition.Hour) : null,
                Difficult = definition.Difficult == null ? null : T("ui.dificil.habla." + definition.Difficult),
                HelpLine = System.Array.IndexOf(EventDefinition.HelpLineKinds, definition.Difficult) >= 0 ? HelpLine() : null,
                UrgentOptions = pending.AvailableOptions.Select(i => definition.Options[i].Urgent).ToList(),
                Origin = seed == null ? ComesFromOrigin(definition, pending.CharacterId, person) : OriginOf(seed),
                QuizOption = QuizPosition(pending, definition),
                When = string.Format(CultureInfo.InvariantCulture, T("ui.fecha.dia"), WeekOfMonthLabel(pending.Date), T("ui.mes." + pending.Date.Month)),
                HappenedEarlier = pending.Date.TotalWeeks < Session.World.Date.TotalWeeks - 1,
                BatchPosition = BatchPosition(),
                BatchSize = Math.Max(Session.MomentsInBatch, Session.MomentsWaiting),
            };
        }

        /// <summary>
        /// En qué lugar de la tanda del período va el momento que se vive (desde 1). Si la partida se
        /// abrió a mitad de tanda, cuenta desde los que quedan.
        /// </summary>
        private int BatchPosition()
        {
            int size = Math.Max(Session.MomentsInBatch, Session.MomentsWaiting);
            return size - Session.MomentsWaiting + 1;
        }

        /// <summary>La posición de la opción que resuelve la tarea con preguntas (D5b2); null si el momento no la tiene.</summary>
        private static int? QuizPosition(PendingEvent pending, EventDefinition definition)
        {
            for (int i = 0; i < pending.AvailableOptions.Count; i++)
            {
                if (definition.Options[pending.AvailableOptions[i]].TextKey == Work.WorkTaskRules.KnowOptionKey)
                {
                    return i;
                }
            }

            return null;
        }

        /// <summary>
        /// "Esto viene de acá": el día en que nació la semilla que hoy despierta. Null si la
        /// semilla no sabe de dónde viene (partidas viejas, o la plantó una regla y no un momento).
        /// </summary>
        private SeedOriginView? OriginOf(Seed seed)
        {
            SeedOrigin? origin = seed.Origin;
            if (origin != null && Session.Content.Actions.FirstOrDefault(a => a.Id == origin.EventId) is ActionDefinition action)
            {
                return ActionOrigin(seed, origin, action);
            }

            if (origin == null || !Session.Content.TryGetEvent(origin.EventId, out EventDefinition? definition) || definition == null)
            {
                return null;
            }

            World world = Session.World;
            // La persona de ese día: la del momento o, si el momento no tenía, la que quedó
            // ligada a la semilla (el amigo al que le prestaste plata).
            int? personId = origin.PersonId ?? (seed.Witnesses.Count > 0 ? seed.Witnesses.First() : (int?)null);
            Character? person = personId.HasValue && world.TryGetCharacter(personId.Value, out Character? c) ? c : null;
            string? personName = person == null ? null : PersonName(definition, person);
            string moment = WithPerson(T(definition.ResolvedTextKey), personName);
            string? choice = origin.OptionTextKey == null ? null : WithPerson(T(origin.OptionTextKey), personName);
            string when = string.Format(CultureInfo.InvariantCulture, T("ui.fecha.otro_ano"),
                string.Format(CultureInfo.InvariantCulture, T("ui.fecha.dia"), WeekOfMonthLabel(seed.PlantedDate), T("ui.mes." + seed.PlantedDate.Month)),
                AgeLabel(world.Player, seed.PlantedDate));

            return new SeedOriginView(
                T("ui.origen.titulo"),
                when,
                origin.PlaceKey == null ? null : T(origin.PlaceKey),
                person == null ? null : PersonInMoment(definition, person),
                WithTest(moment),
                choice == null ? null : Text("ui.origen.elegiste", choice))
            {
                Photo = MemberAt(world.Player, seed.PlantedDate),
            };
        }

        /// <summary>
        /// "Viene de" de lo que plantó una acción hecha con el tiempo parado (tanda 3): el texto de
        /// la acción con su persona ("Le pediste un consejo a Laura").
        /// </summary>
        private SeedOriginView ActionOrigin(Seed seed, SeedOrigin origin, ActionDefinition action)
        {
            World world = Session.World;
            int? personId = origin.PersonId ?? (seed.Witnesses.Count > 0 ? seed.Witnesses.First() : (int?)null);
            Character? person = personId.HasValue && world.TryGetCharacter(personId.Value, out Character? c) ? c : null;
            return new SeedOriginView(
                T("ui.origen.viene_de"),
                OriginWhen(seed.PlantedDate),
                null,
                person?.FirstName,
                WithPerson(T(action.Id), person),
                null)
            {
                Photo = MemberAt(world.Player, seed.PlantedDate),
            };
        }

        /// <summary>
        /// "Viene de" de un momento con "viene_de" (tanda 3, ley del 11-12-2026): lo que hiciste en un
        /// módulo y de donde nace (una línea de tu diario, una foto que subiste, un match). Null si no
        /// tiene "viene_de" o ya no se encuentra.
        /// </summary>
        private SeedOriginView? ComesFromOrigin(EventDefinition definition, int characterId, Character? person)
        {
            World world = Session.World;
            if (definition.ComesFrom == null || !world.TryGetCharacter(characterId, out Character? subject))
            {
                return null;
            }

            // Lo último que calce: el momento ya puede estar en la historia cuando se mira.
            ComesFromSource? source = ComesFromRules.Source(world, definition, subject, newerThanLastTime: false);
            if (source == null)
            {
                return null;
            }

            string moment = source.Key == ComesFromDefinition.FlechazoMatch ? WithPerson(T("ui.origen.flechazo_match"), person)
                : source.Key.StartsWith(ComesFromDefinition.PhotoPrefix, StringComparison.Ordinal) ? Text("ui.origen.foto", T(source.Key))
                : WithPerson(T(source.Key), person);
            return new SeedOriginView(T("ui.origen.viene_de"), OriginWhen(source.Date), null, person == null ? null : PersonInMoment(definition, person), WithTest(moment), null)
            {
                Photo = MemberAt(subject, source.Date),
                AppId = source.Key == ComesFromDefinition.FlechazoMatch ? Devices.FlechazoRules.AppId
                    : source.Key.StartsWith(ComesFromDefinition.PhotoPrefix, StringComparison.Ordinal) ? Devices.InstanteSystem.AppId
                    : null,
            };
        }

        /// <summary>"Última semana de marzo · 34 años": cuándo pasó lo que hoy vuelve.</summary>
        private string OriginWhen(GameDate date) =>
            string.Format(CultureInfo.InvariantCulture, T("ui.fecha.otro_ano"),
                string.Format(CultureInfo.InvariantCulture, T("ui.fecha.dia"), WeekOfMonthLabel(date), T("ui.mes." + date.Month)),
                AgeLabel(Session.World.Player, date));

        /// <summary>Una persona como era en esa fecha: su misma cara, con la edad y la etapa de entonces.</summary>
        private HomeMemberView MemberAt(Character character, GameDate date)
        {
            int age = Math.Max(0, character.AgeInYears(date));
            return new HomeMemberView(character.Id, FullName(character), string.Empty, age, StageOf(age), character.Sex == Sex.Female, character.Id == Session.World.PlayerId, character.Stats.Happiness)
            {
                Face = FaceRules.Peek(Session.World, Session.Content, character),
            };
        }

        /// <summary>
        /// Cómo se nombra a la persona del momento: a la mamá y al papá se les dice
        /// "tu mamá" y "tu papá" (también cuando van como apoderado); a los demás, por su nombre.
        /// </summary>
        private string PersonInMoment(EventDefinition definition, Character person) =>
            definition.With == "madre" || definition.With == "padre" ? T("ui.momento." + definition.With)
            : definition.With == EventDefinition.WitnessRole && Session.World.Player.MotherId == person.Id ? T("ui.momento.madre")
            : definition.With == EventDefinition.WitnessRole && Session.World.Player.FatherId == person.Id ? T("ui.momento.padre")
            : PersonName(definition, person);

        /// <summary>
        /// El nombre con que el texto de un momento nombra a la persona: a quien hace clases
        /// se le dice "la profe Carolina" o "el profe Juan"; a los demás, por su nombre.
        /// </summary>
        private string PersonName(EventDefinition definition, Character person) =>
            definition.With == "jefe" && Work.OccupationRules.CareerOf(Session.Content, Session.World.Player.Job)?.Occupation!.BossKey is string bossKey
                ? Text(bossKey + ".momento" + (person.Gender == Gender.Female ? ".f" : ".m"), person.FirstName)
            : definition.With == "profe" || definition.With == "jefe"
                ? Text("ui.momento." + definition.With + (person.Gender == Gender.Female ? ".f" : ".m"), person.FirstName)
                : definition.With == "apoderado"
                    ? T(person.Sex == Sex.Female ? "ui.momento.madre" : "ui.momento.padre")
                    : person.FirstName;

        /// <summary>
        /// La línea de con quién y dónde pasa el momento ("Con tu mamá · Tu casa"); null si no dice ninguna.
        /// </summary>
        public string? MomentLine(EventView view)
        {
            var parts = new List<string>();
            if (view.Person != null)
            {
                parts.Add(Text("ui.momento.con", view.Person));
            }

            if (view.Place != null)
            {
                parts.Add(view.Place);
            }

            return parts.Count == 0 ? null : string.Join(" · ", parts);
        }

        /// <summary>Marca de los textos que se cambia por el ramo de la prueba anunciada o devuelta ("Matemática").</summary>
        public const string SubjectMark = "{ramo}";

        /// <summary>Marca de los textos de la búsqueda que se cambia por la empresa que te llamó ("Moda Cordillera").</summary>
        public const string CompanyMark = "{empresa}";

        /// <summary>Marca de los textos que se cambia por la app de la carta de Vitrina ("Instante"): la que quieres bajar o la que borraste.</summary>
        public const string AskedAppMark = "{app}";

        /// <summary>
        /// El nombre de la app de la carta: el de tu banco si es su app, y casi igual (una letra cambiada) si es
        /// la app falsa que lo imita (Vitrina parte 3, idea 4).
        /// </summary>
        private string CardAppName(Content.AppDefinition app)
        {
            string real = app.Imitates.Length > 0 ? app.Imitates : app.Id;
            string? bank = real == Devices.AppStoreRules.BankAppId ? Session.World.Player.Account?.BankId : null;
            string name = bank != null ? T(bank) : T(app.Imitates.Length > 0 ? real : app.Id);
            return app.Imitates.Length > 0 ? Devices.AppStoreRules.FakeName(name) : name;
        }

        /// <summary>La marca del logo de la app de la carta (el banco del jugador para su app o la que la imita).</summary>
        private string CardAppBrand(string appId)
        {
            Content.AppDefinition? app = Session.Content.App(appId);
            string real = app != null && app.Imitates.Length > 0 ? app.Imitates : appId;
            return real == Devices.AppStoreRules.BankAppId ? Session.World.Player.Account?.BankId ?? string.Empty : string.Empty;
        }

        /// <summary>Marca de los textos que se cambia por la edad que pide esa app ("13").</summary>
        public const string AskedAgeMark = "{edad_app}";

        /// <summary>Marca de los textos que se cambia por la nota de esa prueba ("5,8").</summary>
        public const string MarkMark = "{nota}";

        /// <summary>Marca de los textos de las tareas de la pega que se cambia por su plazo ("esta semana", "la semana 2 de marzo", D5b).</summary>
        public const string DueMark = "{plazo}";

        /// <summary>Marca de los textos que se cambia por los puntajes de la última PAES ("NEM 612 · Ranking 680 · ...").</summary>
        public const string AdmissionMark = "{puntajes}";

        /// <summary>
        /// Los puntajes de la última vez que dio la PAES (D5a5): NEM, ranking y cada prueba, como en
        /// la hoja de resultados del DEMRE. Vacío si nunca la dio.
        /// </summary>
        public string AdmissionScores()
        {
            Education.SchoolRecord? record = Session.World.Player.SchoolRecord;
            Content.AdmissionDefinition? admission = Session.World.Player.Residence == null ? null
                : Session.Content.GetCountry(Session.World.Player.Residence.CountryId).Admission;
            if (record == null || record.AdmissionAttempts == 0 || admission == null)
            {
                return string.Empty;
            }

            var parts = new List<string> { Text("ui.paes.puntajes", record.AdmissionNem, record.AdmissionRanking) };
            foreach (Content.AdmissionTestDefinition test in admission.Tests)
            {
                int score = record.LastAdmissionTests.TryGetValue(test.Id, out int last) ? last : 0;
                parts.Add(Text("ui.paes.prueba", T(test.TextKey), score));
            }

            return string.Join(" · ", parts);
        }

        /// <summary>Cambia {ramo} y {nota} por los de la prueba del jugador (la anunciada o la que se devolvió).</summary>
        private string WithTest(string text)
        {
            if (text.Contains(DueMark))
            {
                Work.WorkTask? task = Work.WorkTaskRules.Pending(Session.World.Player, Session.World.Date.TotalWeeks)
                    ?? Session.World.Player.Job?.Tasks.Where(t => !t.Done).OrderBy(t => t.DueWeek).FirstOrDefault();
                string due = task == null ? T("ui.tarea.esta_semana") : DuePhrase(task);
                string capital = due.Length > 0 ? char.ToUpperInvariant(due[0]) + due.Substring(1) : due;
                if (text.StartsWith(DueMark, StringComparison.Ordinal))
                {
                    text = capital + text.Substring(DueMark.Length);
                }

                text = text.Replace(". " + DueMark, ". " + capital).Replace(DueMark, due);
            }

            if (text.Contains(AdmissionMark))
            {
                text = text.Replace(AdmissionMark, AdmissionScores());
            }

            if (text.Contains(AskedAppMark) || text.Contains(AskedAgeMark))
            {
                string? asked = Devices.AppStoreRules.CardApp(Session.World.Player);
                Content.AppDefinition? askedApp = asked == null ? null : Session.Content.App(asked);
                text = text.Replace(AskedAppMark, askedApp != null ? CardAppName(askedApp) : T("ui.vitrina.la_app"))
                    .Replace(AskedAgeMark, (askedApp?.MinAge ?? 13).ToString(CultureInfo.InvariantCulture));
            }

            if (text.Contains(ProposalReasonMark))
            {
                text = text.Replace(ProposalReasonMark, T("pareja.razon." + (Life.ProposalRules.LastReason(Session.World.Player) ?? "pronto")));
            }

            if (text.Contains(CompanyMark))
            {
                string? company = Session.World.Player.JobSearch?.CompanyNameId;
                text = text.Replace(CompanyMark, company != null ? T(company) : T("ui.busqueda.una_empresa"));
            }

            Education.SchoolRecord? record = Session.World.Player.SchoolRecord;
            if (record?.TestSubjectId == null)
            {
                return text;
            }

            text = text.Replace(SubjectMark, T(record.TestSubjectId));
            return record.TestMark.HasValue ? text.Replace(MarkMark, MarkText(record.TestMark.Value)) : text;
        }

        /// <summary>Una nota como se escribe en el país ("5,8" en Chile, "7" en Argentina).</summary>
        public string MarkText(double mark)
        {
            int decimals = Session.World.Player.Residence == null ? 1
                : Session.Content.GetCountry(Session.World.Player.Residence.CountryId).GradeScale?.Decimals ?? 1;
            return mark.ToString("F" + decimals.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture).Replace('.', ',');
        }

        /// <summary>Marca de los textos que se cambia por lo que te dice tu pareja cuando no te dice que sí (JD2a).</summary>
        public const string ProposalReasonMark = "{razon_pedida}";

        /// <summary>Marca de los textos que se cambia por el nombre de la persona del momento.</summary>
        public const string PersonMark = "{persona}";

        private static string WithPerson(string text, Character? person) => WithPerson(text, person?.FirstName);

        /// <summary>Pone a la persona donde va su marca; si empieza la frase, con mayúscula ("Tu jefa Camila quiere...").</summary>
        internal static string WithPerson(string text, string? name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return name == null ? text : text.Replace(PersonMark, name);
            }

            for (int at = text.IndexOf(PersonMark, StringComparison.Ordinal); at >= 0; at = text.IndexOf(PersonMark, at + name.Length, StringComparison.Ordinal))
            {
                text = text.Substring(0, at) + (StartsSentence(text, at) ? Capitalized(name) : name) + text.Substring(at + PersonMark.Length);
            }

            return text;
        }

        /// <summary>Si en ese lugar del texto empieza una frase: al principio, o después de un punto, "?" o "!" (los puntos suspensivos no cuentan).</summary>
        private static bool StartsSentence(string text, int at)
        {
            string before = text.Substring(0, at).TrimEnd();
            if (before.Length == 0)
            {
                return true;
            }

            char last = before[before.Length - 1];
            return before.Length < at && (last == '?' || last == '!' || (last == '.' && !before.EndsWith("..", StringComparison.Ordinal)));
        }

        /// <summary>Los nombres de pila de las personas vivas, en una lista ("Pedro, Ana y Luis"); vacío si no hay.</summary>
        private string Names(IEnumerable<Character?> people)
        {
            var names = people
                .Where(p => p != null && p.IsAlive && p.Id != Session.World.Player.Id)
                .Select(p => p!.FirstName)
                .Distinct()
                .ToList();
            if (names.Count <= 1)
            {
                return names.Count == 0 ? string.Empty : names[0];
            }

            return string.Join(", ", names.Take(names.Count - 1)) + T("ui.lista.y") + names[names.Count - 1];
        }

        /// <summary>La pregunta antes de volver: con la última carga lo dice, para que no sea sorpresa.</summary>
        private string MomentConfirmation(WorldSnapshot snapshot, int charges) => charges <= 1
            ? Text("ui.pasado.confirmar_ultima", snapshot.PlayerAgeInYears)
            : Text("ui.pasado.confirmar", snapshot.PlayerAgeInYears, charges);

        private string MomentLabel(WorldSnapshot snapshot) => snapshot.Kind == SnapshotKind.StageStart
            ? Text("ui.pasado.etapa", snapshot.PlayerAgeInYears, T(snapshot.StageId))
            : Text("ui.pasado.decision", snapshot.PlayerAgeInYears, T(Session.Content.GetEvent(snapshot.EventId!).ResolvedTextKey));

        private static int IndexOf(IReadOnlyList<int> list, int value)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == value)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>Hace cuánto pasó algo, contado en semanas: "Esta semana", "Hace 3 semanas", "Hace 2 meses", "Hace un año".</summary>
        public string WhenLabel(int weeks)
        {
            if (weeks <= 0)
            {
                return T("ui.hace.esta_semana");
            }

            if (weeks == 1)
            {
                return T("ui.hace.semana_pasada");
            }

            if (weeks < 9)
            {
                return string.Format(CultureInfo.InvariantCulture, T("ui.hace.semanas"), weeks);
            }

            int years = weeks / GameDate.WeeksPerYear;
            if (years == 0)
            {
                return string.Format(CultureInfo.InvariantCulture, T("ui.hace.meses"), Math.Max(2, weeks * 12 / GameDate.WeeksPerYear));
            }

            return years == 1 ? T("ui.hace.un_ano") : string.Format(CultureInfo.InvariantCulture, T("ui.hace.anos"), years);
        }

        /// <summary>El día de hoy para la cabecera: "Lunes 12 de marzo" (cada semana empieza un lunes).</summary>
        private string Today(GameDate date) =>
            string.Format(CultureInfo.InvariantCulture, T("ui.fecha.hoy"), WeekOfMonthLabel(date), T("ui.mes." + date.Month));

        /// <summary>
        /// Una fecha pasada como la diría una persona: "12 de marzo" si es de este año
        /// y "12 de marzo · 13 años" (la edad que tenías) si es de otro. Nunca "año 103, semana 10".
        /// </summary>
        private string DateLabel(GameDate date)
        {
            string day = string.Format(CultureInfo.InvariantCulture, T("ui.fecha.dia"), WeekOfMonthLabel(date), T("ui.mes." + date.Month));
            World world = Session.World;
            if (date.Year == world.Date.Year || date < world.Player.BirthDate)
            {
                return day;
            }

            return string.Format(CultureInfo.InvariantCulture, T("ui.fecha.otro_ano"), day, AgeLabel(world.Player, date));
        }

        private string AgeLabel(Character character, GameDate date)
        {
            int weeks = character.AgeInWeeks(date);
            int years = weeks / GameDate.WeeksPerYear;
            if (years == 0)
            {
                return string.Format(CultureInfo.InvariantCulture, T("ui.edad.semanas"), weeks);
            }

            return years == 1 ? T("ui.edad.un_ano") : string.Format(CultureInfo.InvariantCulture, T("ui.edad.anos"), years);
        }

        private string Place(Character player)
        {
            Residence? residence = player.Residence;
            return residence == null ? string.Empty : $"{T(residence.CommuneId)}, {T(residence.CityId)}, {T(residence.CountryId)}";
        }

        /// <summary>Un monto en la moneda del momento: si el país del jugador le quitó ceros, ya va sin ellos.</summary>
        private string MoneyLabel(decimal money)
        {
            money = InCurrency(money);
            var format = new NumberFormatInfo { NumberGroupSeparator = T("ui.separador_miles"), NumberDecimalDigits = 0 };
            string amount = Math.Round(money, 0, MidpointRounding.AwayFromZero).ToString("N0", format);
            return string.Format(CultureInfo.InvariantCulture, T("ui.dinero"), amount);
        }

        /// <summary>El monto de la partida pasado a la moneda que hoy usa el país del jugador.</summary>
        private decimal InCurrency(decimal money)
        {
            World world = Session.World;
            string? countryId = world.Player.Residence?.CountryId;
            CountryEconomy? economy = countryId == null ? null : world.EconomyOf(countryId);
            return economy == null ? money : money / CurrencyRules.Divisor(Session.Content.GetCountry(countryId!).Economy?.Inflation, economy.PriceIndex);
        }

        /// <summary>Cuántas cosas vividas juntos muestra la ficha de una persona.</summary>
        public const int MaxLived = 5;

        /// <summary>
        /// Tu gente (D4a): los cercanos (familia, pareja, amistades, rivales, ex) y los conocidos
        /// (tu curso, tus colegas, tu jefatura, tu profe y la gente que conociste en algún momento).
        /// </summary>
        public PeopleView People()
        {
            World world = Session.World;
            Character player = world.Player;
            var close = new List<(PersonRowView Row, bool Alive, bool Family, int Closeness)>();
            bool family = true;
            var seen = new HashSet<int> { player.Id };

            void AddClose(Character? person, string relation)
            {
                if (person == null || !seen.Add(person.Id))
                {
                    return;
                }

                PersonRowView row = Row(person, relation);
                close.Add((row, person.IsAlive, family, row.Closeness));
            }

            Character? mother = Find(player.MotherId);
            Character? father = Find(player.FatherId);
            AddClose(mother, T("ui.relacion.madre"));
            AddClose(father, T("ui.relacion.padre"));
            AddClose(Find(player.SecondParentId), T(Find(player.SecondParentId)?.Gender == Gender.Female ? "ui.relacion.madre" : "ui.relacion.padre"));
            // Padrastro o madrastra: la pareja nueva de tu mamá o tu papá (familias F2b).
            foreach ((Character? parent, Character? other) in new[] { (mother, father), (father, mother) })
            {
                Character? stepParent = parent != null && parent.IsAlive ? Find(parent.PartnerId) : null;
                if (stepParent != null && stepParent.Id != other?.Id)
                {
                    AddClose(stepParent, T(StepParentKey(stepParent, parent == mother)));
                }
            }

            AddClose(Find(player.PartnerId), T("ui.relacion.pareja"));
            if (player.LatePartnerId.HasValue && Find(player.LatePartnerId) is Character late && !late.IsAlive)
            {
                // La viudez: quien fue su pareja sigue en su gente, al final con quienes murieron.
                AddClose(late, T("ui.relacion.pareja_fallecida"));
            }

            foreach (Character child in world.ChildrenOf(player.Id))
            {
                AddClose(child, ChildRelation(child));
            }

            foreach (Character sibling in Siblings(player))
            {
                AddClose(sibling, T(sibling.Gender == Gender.Female ? "ui.relacion.hermana" : "ui.relacion.hermano"));
            }

            foreach (Character step in BirthFamilyRules.StepSiblings(world, player))
            {
                AddClose(step, T(step.Gender == Gender.Female ? "ui.relacion.hermanastra" : step.Gender == Gender.Male ? "ui.relacion.hermanastro" : "ui.relacion.hermanastre"));
            }

            foreach (Character? parent in new[] { mother, father })
            {
                foreach (int? id in new[] { parent?.MotherId, parent?.FatherId })
                {
                    Character? grandparent = Find(id);
                    if (grandparent != null)
                    {
                        AddClose(grandparent, T(grandparent.Gender == Gender.Female ? "ui.relacion.abuela" : "ui.relacion.abuelo"));
                    }
                }
            }

            family = false;
            foreach (RelationshipBond bond in new[] { RelationshipBond.Friend, RelationshipBond.Rival, RelationshipBond.Ex })
            {
                foreach (Character other in RelationshipRules.WithBond(world, player, bond))
                {
                    AddClose(other, T("ui.relacion." + RelationshipRules.BondKey(bond)));
                }
            }

            // Las amistades, rivales y ex que murieron siguen en su gente, al final, como "falleció".
            foreach (Relationship relationship in player.Relationships)
            {
                RelationshipBond bond = relationship.Bond;
                if ((bond == RelationshipBond.Friend || bond == RelationshipBond.Rival || bond == RelationshipBond.Ex)
                    && Find(relationship.OtherId) is Character departed && !departed.IsAlive)
                {
                    AddClose(departed, T("ui.relacion." + RelationshipRules.BondKey(bond)));
                }
            }

            // Los conocidos: todos los demás con quienes tiene relación, vivos.
            var acquaintances = new List<PersonRowView>();
            foreach (Relationship relationship in player.Relationships)
            {
                Character? other = Find(relationship.OtherId);
                if (other == null || !other.IsAlive || !seen.Add(other.Id))
                {
                    continue;
                }

                acquaintances.Add(Row(other, AcquaintanceRelation(other)));
            }

            // OrderBy es estable: con la misma fuerza queda el orden en que se agregaron.
            // Primero la familia viva (en su orden: papás, pareja, hijos, hermanos, abuelos), después
            // el resto por lo unidos que son y al final quienes murieron.
            var closeRows = close.OrderByDescending(c => c.Alive).ThenByDescending(c => c.Family).ThenByDescending(c => c.Family ? 0 : c.Closeness).Select(c => c.Row).ToList();
            var acquaintanceRows = acquaintances.OrderByDescending(a => a.Closeness).ToList();
            List<PersonRowView> interesting = InterestingPeopleRules.Shown(world, Session.Content, player).Select(InterestingRow).ToList();
            return new PeopleView(interesting, T("ui.gente.interesantes.nota"), closeRows, acquaintanceRows, Text("ui.gente.conocidos", acquaintanceRows.Count), AcquaintancesNote(player))
            {
                CloseNote = CloseNote(player, close.Where(c => c.Alive).Select(c => c.Row.Id)),
            };
        }

        /// <summary>
        /// El aviso de arriba de Tu gente (D15-3): cuántos de tus cercanos vivos llevan
        /// <see cref="LongTimeWeeks"/> semanas o más sin hacer nada contigo ("2 llevan meses sin
        /// saber de ti"). No cuenta a quienes viven contigo ni a quienes nunca vieron nada juntos
        /// (de ellos el juego no sabe cuándo fue la última vez). Vacío si no hay nadie así.
        /// </summary>
        private string CloseNote(Character player, IEnumerable<int> closeIds)
        {
            World world = Session.World;
            var atHome = new HashSet<int>(Home(player).Members.Select(m => m.Id));
            IReadOnlyDictionary<int, Events.EventRecord> lastMoments = LastMomentWith(world, player);
            int far = 0;
            foreach (int id in closeIds)
            {
                Character? person = Find(id);
                if (person == null || atHome.Contains(id))
                {
                    continue;
                }

                int? weeks = WeeksSinceTogether(player, person, lastMoments);
                if (weeks.HasValue && weeks.Value >= LongTimeWeeks)
                {
                    far++;
                }
            }

            return far == 0 ? string.Empty : far == 1 ? T("ui.gente.cercanos.lejos.uno") : Text("ui.gente.cercanos.lejos", far);
        }

        /// <summary>
        /// La figura de una persona de tu gente, para sacarle su foto carnet (D15-3): la misma cara
        /// y cuerpo con que sale en la escena. Si murió, con la edad que tenía. Null si no existe.
        /// </summary>
        public HomeMemberView? PersonFigure(int personId)
        {
            Character? person = Find(personId);
            if (person == null)
            {
                return null;
            }

            if (!person.IsAlive)
            {
                return MemberAt(person, person.DeathDate ?? Session.World.Date);
            }

            // La foto carnet lleva el gesto de cómo está contigo (D15-5g).
            HomeMemberView figure = Member(person, string.Empty, isPlayer: false);
            figure.Expression = PersonMood(personId)?.Expression ?? string.Empty;
            return figure;
        }

        /// <summary>La ficha de una persona (D4a); null si no existe.</summary>
        public PersonCardView? PersonCard(int personId)
        {
            World world = Session.World;
            Character player = world.Player;
            Character? person = Find(personId);
            if (person == null || person.Id == player.Id)
            {
                return null;
            }

            PeopleView people = People();
            PersonRowView row = people.Interesting.Concat(people.Close).Concat(people.Acquaintances).FirstOrDefault(r => r.Id == personId)
                ?? Row(person, AcquaintanceRelation(person));
            InterestingPerson? interesting = InterestingPeopleRules.Entry(player, personId);
            bool offersHidden = interesting != null && !InterestingPeopleRules.Met(player, personId);
            GameDate at = person.DeathDate ?? world.Date;
            var parts = new List<string> { row.Relation, Text("ui.gente.anos", person.AgeInYears(at)) };
            if (person.IsAlive && player.PartnerId == person.Id)
            {
                parts.Insert(1, CoupleLine(player));
            }
            if (person.IsAlive && person.Residence != null)
            {
                parts.Add(T(person.Residence.CommuneId));
            }

            var lived = world.EventHistory
                .Where(r => r.CharacterId == player.Id && r.PersonId == personId && r.ChosenOption.HasValue)
                .Reverse()
                .Select(r => (Record: r, Text: Memory(r, person)))
                .Where(x => x.Text != null)
                .Take(MaxLived)
                .Select(x => new LivedView(Text("ui.gente.a_los", player.AgeInYears(x.Record.Date)), x.Text!))
                .ToList();
            IReadOnlyList<DoableActionView> actions = !person.IsAlive ? new List<DoableActionView>()
                : Content.ActionDefinition.Groups.SelectMany(g => Actions(g, cardOnly: true)).Where(a => a.PersonId == personId).ToList();
            IReadOnlyList<ActionView> requests = person.IsAlive ? PersonActions(personId) : new List<ActionView>();
            IReadOnlyList<string> offers = offersHidden || !person.IsAlive ? new List<string>() : Offers(person);
            string life = interesting != null && person.IsAlive ? InterestingLife(person, interesting) ?? row.Life : row.Life;
            // La ficha de expediente (D15-3): en qué anda y dónde vive. Lo que el juego no sabe, lo dice.
            var facts = new List<FactView>();
            if (person.IsAlive)
            {
                string unknown = T("ui.gente.no_lo_sabes");
                // De tu familia y tu pareja no se dice "todavía no lo sabes": si el juego no sabe en qué andan, la línea no va.
                bool mine = player.PartnerId == person.Id || FamilyIds(player).Contains(person.Id)
                    || world.ChildrenOf(player.Id).Any(c => c.Id == person.Id) || Siblings(player).Any(c => c.Id == person.Id);
                if (life.Length > 0 || !mine)
                {
                    facts.Add(new FactView(T("ui.gente.ficha.anda"), life.Length > 0 ? life : unknown));
                }

                facts.Add(new FactView(T("ui.gente.ficha.vive"), person.Residence != null ? T(person.Residence.CommuneId) : unknown));
            }

            return new PersonCardView(row, string.Join(" · ", parts), life, lived, actions, requests, offers, offersHidden) { Facts = facts };
        }

        /// <summary>
        /// Lo que te puede aportar (D4b2): la frase ("aporta") de cada acción que de verdad podrías
        /// hacer con esa persona ahora (tu edad, tus condiciones, las suyas), sin mirar si ya la
        /// hiciste este mes ni si te va a decir que sí.
        /// </summary>
        private IReadOnlyList<string> Offers(Character person)
        {
            World world = Session.World;
            Character player = world.Player;
            int age = player.AgeInYears(world.Date);
            var playerScope = new EventScope(world, Session.Content, player, null, readOnly: true);
            var personScope = new EventScope(world, Session.Content, player, null, readOnly: true, person);
            var offers = new List<string>();
            foreach (ActionDefinition action in Session.Content.Actions)
            {
                if (action.Offers == null || action.With == null || age < action.MinAge || age > action.MaxAge
                    || (action.CompiledConditions != null && !action.CompiledConditions.Evaluate(playerScope).AsBool(action.Id))
                    || (action.CompiledPersonConditions != null && !action.CompiledPersonConditions.Evaluate(personScope).AsBool(action.Id))
                    || !ActionRules.People(world, Session.Content, player, action.With).Any(p => p.Id == person.Id))
                {
                    continue;
                }

                string offer = T(action.Offers);
                if (!offers.Contains(offer))
                {
                    offers.Add(offer);
                }
            }

            return offers;
        }

        /// <summary>Una tarjeta de "Gente que podrías conocer": su cargo, dónde la ves y la barra vacía.</summary>
        private PersonRowView InterestingRow(Character person)
        {
            PersonRowView row = Row(person, person.Job?.Position == null ? string.Empty : T(person.Job.Position.PositionId));
            return new PersonRowView(row.Id, row.Name, row.Initials, row.AgeInYears, true, row.Relation, row.Life, 0, T("ui.gente.no_se_conocen"), LifeBarLevel.Low)
            {
                Icon = row.Icon,
                IconWord = row.IconWord,
            };
        }

        /// <summary>
        /// Dónde ves a alguien interesante de tu horario, en una línea ("En Andes Software, tu
        /// pega"), o null si ya no está en tu horario.
        /// </summary>
        private string? InterestingLine(Character person, InterestingPerson entry) =>
            InterestingText(person, entry, "ui.gente.interesante.donde.");

        /// <summary>Su vida en la ficha: su cargo, su empresa y por qué la ves; null si ya no está en tu horario.</summary>
        private string? InterestingLife(Character person, InterestingPerson entry) =>
            InterestingText(person, entry, "ui.gente.interesante.vida.");

        private string? InterestingText(Character person, InterestingPerson entry, string prefix)
        {
            World world = Session.World;
            if (person.Job?.Position == null || !InterestingPeopleRules.StillThere(world, Session.Content, world.Player, entry, person))
            {
                return null;
            }

            Company? company = world.CompanyById(person.Job.CompanyId);
            string key = prefix + entry.Source + (company?.NameId == null ? "_sin_empresa" : string.Empty);
            return Text(key, T(person.Job.Position.PositionId), company?.NameId == null ? string.Empty : T(company.NameId));
        }

        /// <summary>
        /// En qué van con su pareja (D4d1): "Saliendo desde hace 3 semanas", "Pololeando desde hace
        /// 2 años", "Viven juntos desde hace un año" o, unidos ante la ley, "Casados".
        /// </summary>
        private string CoupleLine(Character player)
        {
            if (player.UnionTypeId != null && player.SpouseId == player.PartnerId)
            {
                return T(player.UnionTypeId + ".estado");
            }

            string? key = Events.CharacterObject.CoupleStageKey(Life.CoupleRules.Stage(player));
            if (!player.CoupleSince.HasValue)
            {
                return T("ui.pareja." + key + ".sin_fecha");
            }

            string when = WhenLabel(Life.CoupleRules.WeeksInStage(Session.World, player));
            return Text("ui.pareja." + key, char.ToLowerInvariant(when[0]) + when.Substring(1));
        }

        /// <summary>Una línea de la lista de Tu gente.</summary>
        private PersonRowView Row(Character person, string relation)
        {
            World world = Session.World;
            GameDate at = person.DeathDate ?? world.Date;
            string name = person.FirstName + " " + person.LastName.Split(' ')[0];
            string initials = person.FirstName.Substring(0, 1) + (person.LastName.Length > 0 ? person.LastName.Substring(0, 1) : string.Empty);
            if (!person.IsAlive)
            {
                return new PersonRowView(person.Id, name, initials, person.AgeInYears(at), false, relation,
                    Text("ui.gente.vida.fallecio", person.AgeInYears(at)), 0, string.Empty, LifeBarLevel.Low);
            }

            Relationship toward = RelationshipRules.Feelings(world, person, world.Player);
            bool resentful = toward.Resentment >= VisibleResentment;
            LifeBarLevel level = resentful ? LifeBarLevel.Low
                : toward.Affection >= 60 ? LifeBarLevel.Good
                : toward.Affection >= 40 ? LifeBarLevel.Middle
                : LifeBarLevel.Low;
            var row = new PersonRowView(person.Id, name, initials, person.AgeInYears(at), true, relation, LifeLine(person), toward.Affection, T(FeelingKey(toward)), level);
            (row.Icon, row.IconWord) = JobSeal(person);
            return row;
        }

        /// <summary>La lupa del sello de quien busca pega (D15-3g).</summary>
        public const string SearchingIcon = "\U0001F50E";

        /// <summary>
        /// El sello de la foto carnet de alguien (D15-3g): el ícono de su pega (el del área o la
        /// carrera, como en Vacante y Laburo; un maletín si el juego no sabe cuál), el de lo que
        /// estudia o una lupa si busca pega, con su palabra. Nada si no anda en nada de eso.
        /// </summary>
        private (string? Icon, string? Word) JobSeal(Character person)
        {
            if (!person.IsAlive)
            {
                return (null, null);
            }

            string g = person.Gender == Gender.Female ? ".f" : ".m";
            if (person.Job != null || person.WorkStatus == WorkStatus.Working)
            {
                if (person.Job?.Position != null && Session.Content.TryGetCareerArea(person.Job.Position.AreaId, out CareerAreaDefinition? area))
                {
                    string key = area!.CareerId + ".persona" + g;
                    return (area.Icon ?? RubroIcon(area.CareerId), HasText(key) ? T(key) : T(person.Job.Position.PositionId));
                }

                return (GeneralIcon, T("ui.gente.vida.trabaja"));
            }

            // Tu jefa y tus colegas trabajan contigo: su sello es el de tu pega.
            Character player = Session.World.Player;
            if (person.Id != player.Id && Work.WorkRules.InTeam(player) && player.Job?.Position != null
                && (Work.WorkRules.Boss(Session.World, player)?.Id == person.Id || Work.WorkRules.Colleagues(Session.World, player).Any(c => c.Id == person.Id))
                && Session.Content.TryGetCareerArea(player.Job.Position.AreaId, out CareerAreaDefinition? yours))
            {
                return (yours!.Icon ?? RubroIcon(yours.CareerId), T("ui.gente.vida.trabaja"));
            }

            if (person.Studies != null)
            {
                return Session.Content.TryGetCareer(person.Studies.CareerId, out CareerDefinition? career) && career!.Icon != null
                    ? (career.Icon, T("ui.gente.vida.estudia_algo"))
                    : ((string?)null, (string?)null);
            }

            if (person.WorkStatus == WorkStatus.Unemployed || person.HasFlag(JobSearchRules.SearchingFlag))
            {
                return (SearchingIcon, T("ui.gente.vida.busca_pega"));
            }

            return (null, null);
        }

        /// <summary>
        /// La vida de una persona en una línea, solo con lo que el juego sabe de verdad: si va a tu
        /// curso, si trabaja contigo (o te dirige), si es tu profe o qué estudia. Vacío si nada.
        /// </summary>
        private string LifeLine(Character person)
        {
            World world = Session.World;
            Character player = world.Player;
            InterestingPerson? interesting = InterestingPeopleRules.Entry(player, person.Id);
            string? where = interesting == null ? null : InterestingLine(person, interesting);
            if (where != null)
            {
                return where;
            }

            SchoolClassView? cls = player.SchoolClass == null ? null : SchoolClass();
            if (cls != null && Education.SchoolRules.Classmates(world, player).Any(c => c.Id == person.Id))
            {
                return Text("ui.gente.vida.curso", cls.Name);
            }

            if (cls != null && Education.SchoolRules.Teacher(world, player)?.Id == person.Id)
            {
                return Text("ui.gente.vida.profe", cls.Name);
            }

            if (Work.WorkRules.InTeam(player))
            {
                Company? company = world.CompanyById(player.Job?.CompanyId);
                string? companyName = company?.NameId == null ? null : T(company.NameId);
                bool boss = Work.WorkRules.Boss(world, player)?.Id == person.Id;
                if (boss || Work.WorkRules.Colleagues(world, player).Any(c => c.Id == person.Id))
                {
                    string key = boss ? "ui.gente.vida.jefatura" : "ui.gente.vida.colega";
                    return companyName == null ? T(key + "_sin_empresa") : Text(key, companyName);
                }
            }

            if (person.Studies != null)
            {
                return Text("ui.gente.vida.estudia", T(person.Studies.CareerId));
            }

            return WorkLine(person);
        }

        /// <summary>
        /// En qué anda alguien que nadie juega (ver Life.PeopleWorkSystem): su pega del juego y
        /// dónde ("Contadora en Estudio Rivas"), o solo "Trabaja", "Busca pega", "Estudia" o
        /// "Jubilada". Vacío si no anda en nada de eso o el juego todavía no lo ha mirado.
        /// </summary>
        private string WorkLine(Character person)
        {
            string g = person.Gender == Gender.Female ? ".f" : ".m";
            switch (person.WorkStatus)
            {
                case WorkStatus.Working:
                    if (person.Job?.Position == null || !Session.Content.TryGetCareerArea(person.Job.Position.AreaId, out CareerAreaDefinition? area))
                    {
                        return T("ui.gente.vida.trabaja");
                    }

                    string job = T(area!.CareerId + ".persona" + g);
                    Company? company = Session.World.CompanyById(person.Job.CompanyId);
                    return company?.NameId == null ? job : Text("ui.gente.vida.pega", job, T(company.NameId));
                case WorkStatus.Unemployed:
                    return T("ui.gente.vida.busca_pega");
                case WorkStatus.Studying:
                    return T("ui.gente.vida.estudia_algo");
                case WorkStatus.Retired:
                    return T("ui.gente.vida.jubilado" + g);
                default:
                    return string.Empty;
            }
        }

        /// <summary>Qué es tuyo un conocido: compañera de curso, colega, tu jefatura, tu profe o, si no, "Conocido".</summary>
        private string AcquaintanceRelation(Character person)
        {
            World world = Session.World;
            Character player = world.Player;
            string g = person.Gender == Gender.Female ? ".f" : ".m";
            if (player.SchoolClass != null && Education.SchoolRules.Classmates(world, player).Any(c => c.Id == person.Id))
            {
                return T("ui.relacion.companero" + g);
            }

            if (player.SchoolClass != null && Education.SchoolRules.Teacher(world, player)?.Id == person.Id)
            {
                return T("ui.relacion.profe" + g);
            }

            if (Work.WorkRules.InTeam(player) && Work.WorkRules.Boss(world, player)?.Id == person.Id)
            {
                return T("ui.relacion.jefatura" + g);
            }

            InterestingPerson? interesting = InterestingPeopleRules.Entry(player, person.Id);
            if (interesting != null && InterestingPeopleRules.StillThere(world, Session.Content, player, interesting, person))
            {
                return T("ui.relacion.interesante." + interesting.Source + g);
            }

            Relationship mine = RelationshipRules.Feelings(world, player, person);
            if (mine.Bond == RelationshipBond.Colleague)
            {
                bool current = Work.WorkRules.InTeam(player) && Work.WorkRules.Colleagues(world, player).Any(c => c.Id == person.Id);
                return current ? T("ui.relacion.colega") : T("ui.relacion.ex_colega" + g);
            }

            if (StockMeetingRules.ChairedInstrument(world, person) is string chaired)
            {
                return Text("ui.relacion.presidencia" + g, T(chaired));
            }

            if (person.HasFlag(Devices.FlechazoRules.MetFlag(player)))
            {
                return T("ui.relacion.flechazo");
            }

            return T("ui.relacion.conocido" + g);
        }

        /// <summary>De dónde son tus conocidos, en palabras: "tu curso, tu profe y tus colegas".</summary>
        private string AcquaintancesNote(Character player)
        {
            var parts = new List<string>();
            if (player.SchoolClass != null)
            {
                parts.Add(T(Education.UniversityRules.InSection(player) ? "ui.gente.de.seccion" : "ui.gente.de.curso"));
            }

            if (Work.WorkRules.InTeam(player))
            {
                parts.Add(T("ui.gente.de.pega"));
            }

            parts.Add(T("ui.gente.de.momentos"));
            return parts.Count == 1 ? parts[0] : string.Join(", ", parts.Take(parts.Count - 1)) + T("ui.lista.y") + parts[parts.Count - 1];
        }

        /// <summary>Los hermanos y hermanas: hijos de la misma mamá o del mismo papá.</summary>
        /// <summary>La relación con la pareja nueva de tu mamá o tu papá: padrastro, madrastra o, si no es ni hombre ni mujer, "pareja de tu mamá".</summary>
        private static string StepParentKey(Character stepParent, bool ofMother) =>
            stepParent.Gender == Gender.Female ? "ui.relacion.madrastra"
            : stepParent.Gender == Gender.Male ? "ui.relacion.padrastro"
            : ofMother ? "ui.relacion.pareja_de_mama" : "ui.relacion.pareja_de_papa";

        private IEnumerable<Character> Siblings(Character player)
        {
            World world = Session.World;
            var parents = new[] { player.MotherId, player.FatherId }.Where(id => id.HasValue).Select(id => id!.Value);
            return parents.SelectMany(id => world.ChildrenOf(id)).Where(c => c.Id != player.Id).GroupBy(c => c.Id).Select(g => g.First()).OrderBy(c => c.BirthDate.TotalWeeks);
        }

        private Character? Find(int? id) =>
            id.HasValue && Session.World.TryGetCharacter(id.Value, out Character? found) ? found : null;

        private IReadOnlyList<PersonView> Family(Character player)
        {
            World world = Session.World;
            var family = new List<PersonView>();
            if (player.MotherId.HasValue)
            {
                family.Add(Person(world.GetCharacter(player.MotherId.Value), T("ui.relacion.madre")));
            }

            if (player.FatherId.HasValue)
            {
                family.Add(Person(world.GetCharacter(player.FatherId.Value), T("ui.relacion.padre")));
            }

            if (player.PartnerId.HasValue)
            {
                family.Add(Person(world.GetCharacter(player.PartnerId.Value), T("ui.relacion.pareja")));
            }

            family.AddRange(world.ChildrenOf(player.Id).Select(c => Person(c, ChildRelation(c))));
            return family;
        }

        /// <summary>
        /// Quiénes están en la casa y cuál casa es: el jugador, su pareja, sus hijos
        /// menores de edad y, mientras no viva por su cuenta (no arrienda ni se fue de la
        /// casa en un evento), sus padres. Si arrienda, la casa es lo que arrendó.
        /// </summary>
        private HomeView Home(Character player)
        {
            World world = Session.World;
            int age = player.AgeInYears(world.Date);
            var members = new List<HomeMemberView> { Member(player, string.Empty, isPlayer: true) };

            if (!player.HasFlag(HousingRules.LivesOnOwnFlag))
            {
                AddIfAlive(members, player.MotherId, T("ui.relacion.madre"));
                AddIfAlive(members, player.FatherId, T("ui.relacion.padre"));
            }

            AddIfAlive(members, player.PartnerId, T("ui.relacion.pareja"));
            foreach (Character child in CustodyRules.MinorChildren(world, player).Where(c => CustodyRules.LivesWith(world, c, player)))
            {
                members.Add(Member(child, ChildRelation(child), isPlayer: false));
            }

            // Tus roomies también viven ahí (D7a-2): se ven en la casa.
            foreach (Character roommate in HousingRules.Roommates(world, player))
            {
                members.Add(Member(roommate, T("ui.relacion.roomie"), isPlayer: false));
            }

            // En la casa se les nota en la cara cómo están (D16b-3): a ti, tu ánimo; a los demás, cómo están contigo.
            foreach (HomeMemberView member in members)
            {
                member.Expression = member.IsPlayer ? PlayerExpression() : PersonMood(member.Id)?.Expression ?? string.Empty;
            }

            // La escena dibuja la forma de la vivienda (pieza, depto o casa) y, si es una de las viviendas con aviso, su interior (D7a-5e).
            // Si vive en su casa propia (D7b-2a-3), es esa: la que compró, con sus muebles.
            string? livesIn = player.Lease?.TypeId ?? (HomeKeysRules.LivesInOwnHome(player) ? player.Home!.TypeId : null);
            string? housingForm = livesIn == null ? null : HousingRules.FormOf(Session.Content, player, livesIn);

            // La calle de su comuna (D7a-5d); si arrienda una vivienda con aviso, su casa en la calle es esa.
            CommuneDefinition? commune = player.Residence == null ? null : ListingRules.Commune(Session.Content, player, player.Residence.CommuneId);
            string? ownHouse = livesIn != null && HousingClass(player, livesIn).Length > 0 ? livesIn : null;

            // Mientras vive con su familia, la casa es la vivienda de las familias de su comuna con ese
            // nivel del hogar (D7a-5f): se ve por dentro y es su casa en la calle.
            if (livesIn == null && !player.HasFlag(HousingRules.LivesOnOwnFlag))
            {
                ownHouse = commune?.FamilyHomeFor(player.HouseholdLevel);
            }

            var home = new HomeView(player.Residence?.CommuneId ?? string.Empty, player.HouseholdLevel, StageOf(age), members, SceneObjects(player), housingForm,
                StreetView.For(commune, ownHouse), ownHouse)
            {
                // El logo de tu banco va en tus tarjetas sobre la mesa (idea 9 de los logos).
                BankId = player.Account?.BankId,
                Season = SeasonRules.Of(world.Date.Month, player.Residence != null && Session.Content.GetCountry(player.Residence.CountryId).Northern),
            };

            IReadOnlyList<HomeActivity> doing = HomeActivityRules.For(world, members.Select(m => world.GetCharacter(m.Id)).ToList(), home.HasTv, home.HasSofa, home.HasKitchen, InBed());
            for (int i = 0; i < members.Count; i++)
            {
                members[i].Activity = doing[i];
            }

            return home;
        }

        /// <summary>
        /// Los objetos de la escena (paquetes, carpeta scene/) cuya condición se cumple ahora
        /// para el jugador: así la casa muestra lo que está viviendo y lo que decidió.
        /// </summary>
        public IReadOnlyList<string> SceneObjects(Character player)
        {
            if (player == null)
            {
                throw new ArgumentNullException(nameof(player));
            }

            var scope = new EventScope(Session.World, Session.Content, player, null, readOnly: true);
            return Session.Content.SceneObjects
                .Where(o => o.CompiledConditions != null && o.CompiledConditions.IsTrue(scope))
                .Select(o => o.Id)
                .ToList();
        }

        /// <summary>
        /// El lugar de trabajo sale del título que mejor paga (el mismo que usa el sueldo);
        /// sin título, trabaja en un local de atención.
        /// </summary>
        private WorkplaceView? Workplace(Character player)
        {
            if (player.Job == null)
            {
                return null;
            }

            HomeMemberView figure = Member(player, string.Empty, isPlayer: true);
            bool freelance = player.Job.Kind == JobKind.Freelance;
            Company? company = Session.World.CompanyById(player.Job.CompanyId);
            string? sizeId = company != null && company.IsOpen ? company.SizeId : null;
            string? companyText = sizeId == null ? null
                : company!.NameId != null ? Text("ui.trabajo.empresa", T(company.NameId), T(sizeId))
                : Text("ui.trabajo.empresa_sin_nombre", T(sizeId));
            if (player.Degrees.Count == 0 && player.Job.Position == null)
            {
                return new WorkplaceView(null, null, 1, freelance, figure, 0, companyText, sizeId);
            }

            double bestRelative = player.Degrees.Count == 0 ? 1 : player.Degrees.Max(d => Session.Content.GetCareerLevel(d).SalaryRelative);
            if (player.Degrees.Count == 0)
            {
                // Sin título, con cargo: trabaja en un oficio.
                return OccupationWorkplace(player, figure, freelance, companyText, sizeId, bestRelative);
            }

            CareerLevelDefinition best = player.Degrees
                .Select(d => Session.Content.GetCareerLevel(d))
                .OrderByDescending(l => l.SalaryRelative)
                .First();
            CareerPosition? position = player.Job.Position;
            if (position == null)
            {
                CareerDefinition career = Session.Content.GetCareer(best.CareerId);
                return new WorkplaceView(career.Id, career.WorkplaceKind, best.SalaryRelative, freelance, figure, 0, companyText, sizeId);
            }

            // Con cargo, manda la carrera del cargo (puede trabajar en algo distinto a su mejor título).
            return OccupationWorkplace(player, figure, freelance, companyText, sizeId, best.SalaryRelative);
        }

        /// <summary>El lugar de trabajo de quien tiene un cargo: el de la carrera o el oficio de ese cargo.</summary>
        private WorkplaceView OccupationWorkplace(Character player, HomeMemberView figure, bool freelance, string? companyText, string? sizeId, double salaryRelative)
        {
            CareerPosition position = player.Job!.Position!;
            CareerPositionDefinition current = Session.Content.GetCareerPosition(position.PositionId);
            CareerDefinition jobCareer = Session.Content.GetCareer(current.CareerId);
            string caption = Text("ui.trabajo.cargo", T(position.PositionId), T(position.AreaId), player.Job.Performance);
            if (jobCareer.IsOccupation && player.Job.GoalPercent > 0)
            {
                caption += " · " + Text("ui.oficio.meta", player.Job.GoalPercent);
            }

            if (companyText != null)
            {
                caption = companyText + " · " + caption;
            }

            return new WorkplaceView(jobCareer.Id, jobCareer.WorkplaceKind, salaryRelative, freelance, figure, RankOf(jobCareer, current), caption, sizeId);
        }

        /// <summary>
        /// Cuántos ascensos hay desde el primer cargo de la carrera hasta este
        /// (el camino más corto, porque la escalera se puede dividir).
        /// </summary>
        public static int RankOf(CareerDefinition career, CareerPositionDefinition position)
        {
            if (career.Positions.Count == 0)
            {
                return 0;
            }

            var depth = new Dictionary<string, int> { [career.Positions[0].Id] = 0 };
            var pending = new Queue<CareerPositionDefinition>();
            pending.Enqueue(career.Positions[0]);
            while (pending.Count > 0)
            {
                CareerPositionDefinition step = pending.Dequeue();
                foreach (CareerPositionDefinition next in step.NextPositions)
                {
                    if (!depth.ContainsKey(next.Id))
                    {
                        depth[next.Id] = depth[step.Id] + 1;
                        pending.Enqueue(next);
                    }
                }
            }

            return depth.TryGetValue(position.Id, out int rank) ? rank : 0;
        }

        private void AddIfAlive(List<HomeMemberView> members, int? id, string relation)
        {
            if (id.HasValue)
            {
                Character person = Session.World.GetCharacter(id.Value);
                if (person.IsAlive)
                {
                    members.Add(Member(person, relation, isPlayer: false));
                }
            }
        }

        private HomeMemberView Member(Character character, string relation, bool isPlayer)
        {
            int age = character.AgeInYears(Session.World.Date);
            return new HomeMemberView(character.Id, FullName(character), relation, age, StageOf(age), character.Sex == Sex.Female, isPlayer, character.Stats.Happiness)
            {
                Face = FaceRules.Peek(Session.World, Session.Content, character),
            };
        }

        /// <summary>
        /// Amistades, colegas, rivales y ex vivos, ordenados por lo fuerte que es el lazo
        /// visto desde la otra persona (el rival por su rencor, el resto por su cariño).
        /// </summary>
        private IReadOnlyList<PersonView> People(Character player)
        {
            World world = Session.World;
            var bonds = new[] { RelationshipBond.Friend, RelationshipBond.Ex, RelationshipBond.Colleague, RelationshipBond.Rival };
            var people = new List<(PersonView View, int Strength)>();
            foreach (RelationshipBond bond in bonds)
            {
                string relation = T("ui.relacion." + RelationshipRules.BondKey(bond));
                foreach (Character other in RelationshipRules.WithBond(world, player, bond))
                {
                    Relationship feelings = RelationshipRules.Feelings(world, other, player);
                    int strength = bond == RelationshipBond.Rival ? feelings.Resentment : feelings.Affection;
                    people.Add((Person(other, relation), strength));
                }
            }

            // OrderByDescending es estable: con la misma fuerza, se mantiene el orden de los lazos y de los ids.
            return people.OrderByDescending(p => p.Strength).Take(MaxPeople).Select(p => p.View).ToList();
        }

        /// <summary>
        /// La relación en una palabra, según lo que la otra persona siente por el jugador:
        /// el rencor fuerte pesa más que el cariño; si no, manda el cariño.
        /// </summary>
        public static string FeelingKey(Relationship towardPlayer)
        {
            if (towardPlayer.Resentment >= VisibleResentment)
            {
                return "ui.sentir.rencor";
            }

            int affection = towardPlayer.Affection;
            return affection >= 75 ? "ui.sentir.muy_unidos"
                : affection >= 55 ? "ui.sentir.buena"
                : affection >= 35 ? "ui.sentir.tibia"
                : "ui.sentir.distanciados";
        }

        /// <summary>Los tres estados que la pantalla muestra en palabras, sin números.</summary>
        public static readonly string[] States = { "salud", "animo", "mente" };

        /// <summary>
        /// Un estado del jugador (salud, ánimo o mente) en palabras, sin números
        /// (docs/diseno-app.md, "Pantalla de la vida"): "salud" usa la salud, "animo" la
        /// felicidad y "mente" la inteligencia.
        /// </summary>
        public string StateWord(string state, int value) => T(StateWordKey(state, value));

        /// <summary>La clave del texto de un estado: cinco tramos de 20 puntos, de 0 (lo peor) a 4 (lo mejor).</summary>
        public static string StateWordKey(string state, int value)
        {
            int band = value >= 80 ? 4 : value >= 60 ? 3 : value >= 40 ? 2 : value >= 20 ? 1 : 0;
            return $"ui.estado.{state}.{band}";
        }

        /// <summary>Desde cuánto rencor (0 a 100) se nota en el trato; un rival recién conocido ya lo muestra.</summary>
        public const int VisibleResentment = 40;

        private string ChildRelation(Character child) => T(child.Sex == Sex.Female ? "ui.relacion.hija" : "ui.relacion.hijo");

        private PersonView Person(Character character, string relation)
        {
            World world = Session.World;
            GameDate at = character.DeathDate ?? world.Date;
            string feeling = character.IsAlive && character.Id != world.Player.Id
                ? T(FeelingKey(RelationshipRules.Feelings(world, character, world.Player)))
                : string.Empty;
            return new PersonView(character.Id, FullName(character), relation, character.AgeInYears(at), character.IsAlive, feeling);
        }

        private static string FullName(Character character) => $"{character.FirstName} {character.LastName}";
    }
}
