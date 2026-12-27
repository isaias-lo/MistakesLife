using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Scripting;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Un evento tal como se escribe en un paquete JSON (carpeta events/):
    /// cuándo puede pasar, qué tan probable es, qué opciones ofrece y qué cambia cada una.
    /// </summary>
    public sealed class EventDefinition
    {
        /// <summary>Id estable, por ejemplo "evento.entrevista_testigo_copia".</summary>
        [JsonProperty("id", Required = Required.Always)]
        public string Id { get; set; } = string.Empty;

        /// <summary>Clave del texto que describe la escena. Por defecto, el mismo id.</summary>
        [JsonProperty("texto")]
        public string? TextKey { get; set; }

        /// <summary>
        /// Otras formas de contar la escena cuando el evento vuelve a pasar (claves de texto).
        /// La primera vez se usa <see cref="TextKey"/>; la segunda, la primera variante; y así.
        /// Cuando se acaban, se vuelve a empezar. Así un evento que se repite no se lee igual.
        /// </summary>
        [JsonProperty("variantes")]
        public List<string> Variants { get; set; } = new List<string>();

        /// <summary>
        /// Cuántas veces como máximo puede pasar en la vida del personaje (null = sin tope).
        /// "unico": true es lo mismo que 1.
        /// </summary>
        [JsonProperty("veces_maximas")]
        public int? MaxTimes { get; set; }

        /// <summary>
        /// Si es true (y el evento pasa <see cref="With"/> alguien), <see cref="MaxTimes"/> y las
        /// <see cref="Variants"/> se cuentan con cada persona: con tu pareja de hoy el aniversario
        /// se cuenta de nuevo, aunque con la anterior ya hayas vivido todas sus formas.
        /// </summary>
        [JsonProperty("por_persona")]
        public bool PerPerson { get; set; }

        /// <summary>Cuándo puede pasar (lenguaje de condiciones). Opcional.</summary>
        [JsonProperty("condiciones")]
        public string? Conditions { get; set; }

        /// <summary>Qué tan probable es frente a otros eventos posibles.</summary>
        [JsonProperty("peso")]
        public int Weight { get; set; } = 10;

        /// <summary>Si es true, detiene el tiempo: el jugador lo vive con calma.</summary>
        [JsonProperty("dia_clave")]
        public bool KeyDay { get; set; }

        /// <summary>
        /// Una decisión chica que llega como carta (D15-7, idea 17): no detiene el tiempo; se junta
        /// con las demás del mes y el jugador las responde al cerrar el mes, deslizando la carta o
        /// con sus dos botones. Solo en un evento de rutina con dos opciones (ver content-language.md).
        /// </summary>
        [JsonProperty("carta")]
        public bool Card { get; set; }

        /// <summary>
        /// Lo que el jugador tuvo que hacer antes en un módulo para que este momento pueda pasar
        /// (tanda 3 de cartas, ley del 11-12-2026); la carta lo muestra como "Viene de". Opcional.
        /// </summary>
        [JsonProperty("viene_de")]
        public ComesFromDefinition? ComesFrom { get; set; }

        /// <summary>
        /// Lo que hacen las opciones que solo sirve mientras dura lo que las hizo posibles: prepararse o
        /// copiar en la prueba anunciada, el trabajo (desempeño, amonestaciones, meta), los semestres,
        /// unirse con la pareja, las causas del juzgado, la entrevista o la llamada. Si eso cambió, la opción
        /// ya no se puede aplicar.
        /// </summary>
        public static readonly IReadOnlyList<string> StateNeedingEffects = new[]
        {
            "preparar_prueba", "copiar_en_prueba", "hacer_tarea", "entregar",
            "desempeno", "amonestaciones", "meses_bajo_meta", "semestres_aprobados", ".unirse(", "causa(",
            "terminar_pareja", "ascender(", "pedir_ascenso", "bajar_cargo", "cambiar_de_empresa", "nuevo_contrato",
            "tomar_vacaciones", "jubilarse", "renovar_arriendo", "avisar_arriendo", "repactar", "desafio(",
            "aceptar_oferta", "rechazar_oferta", "postular_en", "trabajar_en", "compartir_arriendo", "abrir_negocio",
            "pedir_tarjeta", "buscar_trabajo", "dar_entrevista", "ir_entrevista", "faltar_entrevista", "contestar_llamada",
            "cortar_llamada", "pensar_oferta", "pedir_mas_por_correo", "atender_hora", "declarar", "terminar_cita_flechazo",
            "instalar_app(", "estudiar_semestre", "desertar", "jugador.pareja.", "elegir_casa", "ofrecer_casa", "pensar_casa", "seguir_buscando_casa",
        };

        /// <summary>
        /// Lo de la rutina que tiene fecha y no espera al cierre del período: prepararse o copiar en la
        /// prueba anunciada, la tarea o la entrega de la pega. Lo que el jugador agendó (la visita a una
        /// casa, la entrevista, la hora médica, la cita) termina el período en su semana.
        /// </summary>
        public static readonly IReadOnlyList<string> OnTimeEffects = new[]
        {
            "preparar_prueba", "copiar_en_prueba", "hacer_tarea", "entregar",
        };

        /// <summary>
        /// Si al juntar los momentos del período (pedido de Isaias del 10-12-2026) este se decide en su
        /// semana por costumbre: sus opciones preparan algo que pasa antes del cierre (estudiar para la
        /// prueba anunciada). Se calcula de sus efectos; el paquete no tiene que decirlo.
        /// </summary>
        [JsonIgnore]
        public bool DecidedOnTime => Options.Any(o => o.Effects.Any(e => OnTimeEffects.Any(e.Contains)));

        /// <summary>
        /// Si alguna opción necesita que siga igual lo que hizo posible el momento (ver
        /// <see cref="StateNeedingEffects"/>): un momento así que ya no calza al cierre del período se cae.
        /// </summary>
        [JsonIgnore]
        public bool NeedsStateToApply => Options.Any(o => o.Effects.Any(e => StateNeedingEffects.Any(e.Contains)));

        /// <summary>
        /// Si es true, detiene el tiempo también en Vida ágil aunque no sea día clave (P4a): una decisión
        /// de rutina que igual marca la vida. Sin esto, en Vida ágil la rutina la decide la costumbre.
        /// </summary>
        [JsonProperty("importante")]
        public bool Important { get; set; }

        /// <summary>
        /// De qué parte de la vida es el momento ("trabajo", "plata", "salud", "amor", "familia", "estudios",
        /// "gente"), para "Qué te detiene el tiempo" en Configuración. Opcional: sin esto el juego lo deduce de
        /// con quién pasa, de su id y de su lugar (ver <see cref="Events.MomentTopics"/>).
        /// </summary>
        [JsonProperty("tema")]
        public string? Topic { get; set; }

        /// <summary>
        /// Si el momento es difícil de vivir ("muerte", "violencia", "salud" o "salud_mental": una muerte, un asalto, un
        /// diagnóstico grave). Con "Momentos difíciles" encendido en Configuración, el juego avisa antes de
        /// mostrarlo y puede mostrar la línea de ayuda del país. Solo cambia cómo se muestra, no lo que pasa.
        /// </summary>
        [JsonProperty("dificil")]
        public string? Difficult { get; set; }

        /// <summary>
        /// De dónde nace un momento que llega solo, sin que el jugador lo pida (regla de Isaias del 21-12-2026: el
        /// juego lo simula el jugador, no la máquina). "mundo": le pasa igual a todo el país o lo decide otra persona
        /// (la ley, la economía, una quiebra, la pareja que se cansa); "consecuencia": nace de algo que hizo el
        /// jugador o de cómo vive (una marca, una barra, su desempeño); "familia_al_nacer": la familia en que nació.
        /// Lo exige la prueba NaceDeTests a todo momento que llega solo con un cambio grande de vida
        /// (perder la pega, terminar o empezar una pareja, un hijo, un diagnóstico). Solo documenta: no cambia lo que pasa.
        /// </summary>
        [JsonProperty("nace_de")]
        public string? BornFrom { get; set; }

        /// <summary>Los valores que acepta "nace_de".</summary>
        public static readonly string[] BornFromKinds = { "mundo", "consecuencia", "familia_al_nacer" };

        /// <summary>Los valores que acepta "dificil".</summary>
        public static readonly string[] DifficultKinds = { "muerte", "violencia", "salud", "salud_mental" };

        /// <summary>
        /// Con qué momentos difíciles se muestra la línea de ayuda del país (prevención del suicidio): una muerte y
        /// la salud mental. Ante un asalto o un diagnóstico del cuerpo esa línea no es la que corresponde.
        /// </summary>
        public static readonly string[] HelpLineKinds = { "muerte", "salud_mental" };

        /// <summary>El tono "grave": algo que sale mal (un despido, un diagnóstico, un juicio).</summary>
        public const string ToneGrave = "grave";

        /// <summary>El tono "buena": una buena noticia (un título, un hijo, un ascenso).</summary>
        public const string ToneGood = "buena";

        /// <summary>
        /// Cómo se cuenta un día clave (D15-2b): "grave" como expediente, con la franja roja
        /// "Última hora" y el titular en rojo; "buena" con la franja verde de buena noticia; sin
        /// tono, como un momento importante sin color. Solo cambia cómo se ve, no lo que pasa.
        /// </summary>
        [JsonProperty("tono")]
        public string? Tone { get; set; }

        /// <summary>
        /// La hora del día en que pasa un día clave ("03:00"), en 24 horas. Solo se muestra: en un
        /// momento grave va grande sobre la escena. Opcional; sin hora se muestra la fecha.
        /// </summary>
        [JsonProperty("hora")]
        public string? Hour { get; set; }

        /// <summary>Si es true, solo puede pasar una vez en la vida del personaje.</summary>
        [JsonProperty("unico")]
        public bool Unique { get; set; }

        /// <summary>
        /// Semanas que deben pasar antes de que el mismo evento pueda repetirse
        /// (0 = sin espera). Evita que un evento común aparezca seguido.
        /// </summary>
        [JsonProperty("enfriamiento_semanas")]
        public int CooldownWeeks { get; set; }

        /// <summary>
        /// Si se indica, el evento no pasa al azar: es la escena que aparece
        /// cuando despierta una semilla de ese tipo.
        /// </summary>
        [JsonProperty("semilla")]
        public string? SeedType { get; set; }

        /// <summary>Efectos que se aplican apenas ocurre, antes de elegir.</summary>
        [JsonProperty("efectos")]
        public List<string> Effects { get; set; } = new List<string>();

        [JsonProperty("opciones")]
        public List<EventOptionDefinition> Options { get; set; } = new List<EventOptionDefinition>();

        /// <summary>
        /// Probabilidad de que ocurra en un año (0 a 1) mientras se cumplen sus condiciones,
        /// tomada de estadísticas reales (por ejemplo 0.04 para un robo). Si se usa, el
        /// evento no compite por peso con los demás: cada semana tiene su propia oportunidad.
        /// Opcional.
        /// </summary>
        [JsonProperty("probabilidad_anual")]
        public double? AnnualProbability { get; set; }

        /// <summary>
        /// Expresión que multiplica la probabilidad anual según dónde vive o cómo está el jugador
        /// (D7a-5c): con "probabilidad_anual": 1 y "probabilidad_por": "jugador.denuncias_comuna / 100000",
        /// un robo pasa con la tasa real de su comuna. Solo para eventos con probabilidad_anual
        /// que no tienen fecha ni salen de una actividad. Opcional.
        /// </summary>
        [JsonProperty("probabilidad_por")]
        public string? ProbabilityFactor { get; set; }

        [JsonIgnore]
        public Expression? CompiledProbabilityFactor { get; set; }

        /// <summary>Oportunidad semanal con la probabilidad anual multiplicada por ese factor (entre 0 y 1).</summary>
        public double WeeklyProbabilityTimes(double factor)
        {
            if (!AnnualProbability.HasValue)
            {
                return 0.0;
            }

            double annual = System.Math.Max(0.0, System.Math.Min(1.0, AnnualProbability.Value * factor));
            return 1.0 - System.Math.Pow(1.0 - annual, 1.0 / Time.GameDate.WeeksPerYear);
        }

        /// <summary>Oportunidad semanal equivalente a la probabilidad anual.</summary>
        [JsonIgnore]
        public double WeeklyProbability =>
            AnnualProbability.HasValue ? 1.0 - System.Math.Pow(1.0 - AnnualProbability.Value, 1.0 / Time.GameDate.WeeksPerYear) : 0.0;

        /// <summary>
        /// Si es verdadero, al armar el contenido se agrega una opción por cada nivel
        /// de cada carrera cargada ("estudiar esto"), antes de las opciones propias.
        /// Así un país no necesita conocer las carreras que existen.
        /// </summary>
        [JsonProperty("opciones_carreras")]
        public bool CareerOptions { get; set; }

        /// <summary>
        /// Con quién pasa el momento: un lugar en la vida del jugador (madre, padre,
        /// pareja, hijo, amigo, colega, rival, ex, conocido, cualquiera...). Al ocurrir se elige a una persona
        /// de verdad, con nombre, y en el evento se le habla como "persona"
        /// (por ejemplo "persona.carino += 3"). Si no hay nadie así, el evento no pasa.
        /// En los textos, {persona} se cambia por su nombre. Opcional.
        /// En un evento de semilla puede ser <see cref="WitnessRole"/>: pasa con quien vio
        /// lo que hiciste (el testigo vivo más antiguo de la semilla).
        /// </summary>
        [JsonProperty("con")]
        public string? With { get; set; }

        /// <summary>El "con" de los eventos de semilla que pasan con su testigo.</summary>
        public const string WitnessRole = "testigo";

        /// <summary>
        /// El "con" de los momentos en que conoces a alguien nuevo (D4d1): al pasar, el juego crea
        /// a una persona con nombre que te podría gustar (ver Life.FamilyFactory.CreateStranger) y
        /// queda como conocido. Sus condiciones no pueden usar "persona": se revisan antes de que exista.
        /// </summary>
        public const string NewPersonRole = "alguien_nuevo";

        /// <summary>
        /// Como <see cref="NewPersonRole"/>, pero la persona nueva es alguien de la vida de tu pareja
        /// que le podría gustar a ella (D4d2: con quien te engaña). Necesita pareja viva.
        /// </summary>
        public const string NewPersonOfPartnerRole = "alguien_nuevo_de_tu_pareja";

        /// <summary>
        /// El "con" de los momentos del duelo: alguien de tu vida que murió y que todavía recuerdas
        /// (ver Life.GriefRules), el más reciente primero. En las condiciones, persona.lazo,
        /// persona.peso_duelo y persona.semanas_desde_muerte.
        /// </summary>
        public const string DeceasedRole = "fallecido";

        /// <summary>Si el "con" crea a una persona nueva al pasar.</summary>
        public static bool IsNewPersonRole(string? role) => role == NewPersonRole || role == NewPersonOfPartnerRole;

        /// <summary>
        /// La app donde pasa el momento ("app.instante"), para su logo en la carta (D8-E2d-3): el aviso
        /// que te llega en Mensajito, tu celular a la venta en Instante. Opcional.
        /// </summary>
        [JsonProperty("app")]
        public string? App { get; set; }

        /// <summary>Dónde pasa el momento: la clave de un lugar con nombre ("lugar.plaza"). Opcional.</summary>
        [JsonProperty("lugar")]
        public string? Place { get; set; }

        /// <summary>
        /// Si se indica, el momento nace de tu horario: solo pasa si esa actividad está
        /// en tu semana, y es más probable mientras más veces la tengas.
        /// <see cref="AnnualProbability"/> es la probabilidad en un año haciéndola una vez por semana.
        /// </summary>
        [JsonProperty("actividad")]
        public string? Activity { get; set; }

        /// <summary>
        /// Si se indica, el momento tiene fecha: "24-12" (día-mes) pasa la semana de ese día,
        /// y "cumpleanos" pasa la semana del cumpleaños de la persona (pide "con").
        /// Pasa como mucho una vez al año. Si además tiene <see cref="AnnualProbability"/>,
        /// esa es la probabilidad de que ese año se viva como momento.
        /// </summary>
        [JsonProperty("fecha")]
        public string? Date { get; set; }

        /// <summary>Valor de "fecha" para los cumpleaños.</summary>
        public const string BirthdayDate = "cumpleanos";

        /// <summary>
        /// Valor de "fecha" para la consulta médica (D8-1b): el momento pasa la semana de tu hora
        /// médica (o la siguiente, si esa semana pasó otro momento), las veces que pidas hora.
        /// </summary>
        public const string AppointmentDate = "hora_medica";

        /// <summary>Si el momento es el día de tu hora médica.</summary>
        [JsonIgnore]
        public bool OnAppointment => Date == AppointmentDate;

        /// <summary>
        /// Fecha "licencia_rechazada" (D8-2a): el momento pasa cuando te rechazaron la licencia médica y
        /// todavía puedes reclamar (ver <see cref="Health.SickLeaveRules.CanAppeal"/>).
        /// </summary>
        public const string SickLeaveRejectedDate = "licencia_rechazada";

        /// <summary>Si es el momento del rechazo de la licencia médica.</summary>
        [JsonIgnore]
        public bool OnSickLeaveRejected => Date == SickLeaveRejectedDate;

        /// <summary>
        /// Fecha "invalidez" (D8-3a): el momento pasa cuando un paso de la pensión de invalidez espera
        /// al jugador (ver <see cref="Health.DisabilityRules.IsDue"/>): su médico se lo propone, lo cita
        /// la comisión médica, le rechazan el dictamen o tiene que resolver su pega. Sus condiciones
        /// dicen cuál (<c>jugador.invalidez_paso</c>).
        /// </summary>
        public const string DisabilityDate = "invalidez";

        /// <summary>
        /// Fecha "remate_casa" (D7b-3d): el momento pasa cuando un paso de la cobranza o el juicio por el
        /// dividendo espera al jugador (ver <see cref="Economy.HomeForeclosureRules.Due"/>): te llaman de
        /// cobranza, el receptor llega a tu reja, sale el aviso del remate o se remata tu casa. Sus condiciones
        /// dicen cuál (<c>jugador.remate_paso</c>).
        /// </summary>
        public const string ForeclosureDate = "remate_casa";

        /// <summary>Si es un momento de la cobranza o el remate de tu casa.</summary>
        [JsonIgnore]
        public bool OnForeclosureStep => Date == ForeclosureDate;

        /// <summary>Si es un momento de la pensión de invalidez.</summary>
        [JsonIgnore]
        public bool OnDisabilityStep => Date == DisabilityDate;

        /// <summary>
        /// Fecha "noche" (D8-E2): el momento pasa cuando algo de su última noche afuera espera al
        /// jugador (ver <see cref="Night.NightRules.IsDue"/>): elegir cómo vuelve, o vivir lo que le
        /// pasó de vuelta. Sus condiciones dicen cuál (<c>jugador.noche_paso</c>).
        /// </summary>
        public const string NightDate = "noche";

        /// <summary>Si es un momento de la noche.</summary>
        [JsonIgnore]
        public bool OnNightStep => Date == NightDate;

        /// <summary>
        /// Valor de "fecha" para la visita a una casa en venta (D7b-1b): el momento pasa la semana de
        /// la visita que pediste en la app de casas (o la siguiente, si esa semana pasó otro momento).
        /// </summary>
        public const string HouseVisitDate = "visita_casa";

        /// <summary>Si el momento es el día de tu visita a una casa en venta.</summary>
        [JsonIgnore]
        public bool OnHouseVisit => Date == HouseVisitDate;

        /// <summary>
        /// Valor de "fecha" para la búsqueda de trabajo con cita (D15-3f): el momento pasa la semana
        /// de la entrevista en la oficina (o la siguiente), cuando te ofrecen la pega ahí mismo y la
        /// semana en que llega la carta oferta (o su respuesta) por correo. Sus condiciones dicen cuál.
        /// </summary>
        public const string JobMeetingDate = "entrevista_presencial";

        /// <summary>Si el momento es de la entrevista en la oficina o de su oferta (en persona o por correo).</summary>
        [JsonIgnore]
        public bool OnJobMeeting => Date == JobMeetingDate;

        /// <summary>
        /// Valor de "fecha" para la preaprobación del crédito de la casa (D7b-1c): el momento pasa la
        /// semana en que un banco te aprueba el crédito que pediste (o la siguiente).
        /// </summary>
        public const string MortgageDate = "preaprobacion_casa";

        /// <summary>Si el momento es cuando un banco te aprueba el crédito de la casa.</summary>
        [JsonIgnore]
        public bool OnMortgageAnswer => Date == MortgageDate;

        /// <summary>
        /// Valor de "fecha" para los papeles de la casa (D7b-2): el momento pasa la semana en que te
        /// espera una decisión (firmar la promesa, la cláusula que no aceptaron, la tasación baja o un
        /// problema en los títulos). <c>jugador.tramite_casa</c> dice cuál.
        /// </summary>
        public const string PaperworkDate = "tramite_casa";

        /// <summary>Si el momento es una decisión de los papeles de la casa.</summary>
        [JsonIgnore]
        public bool OnPaperwork => Date == PaperworkDate;

        /// <summary>
        /// Valor de "fecha" para una cita de Flechazo: el momento pasa la semana de la cita que la
        /// otra persona aceptó (o la siguiente, si esa semana pasó otro momento).
        /// </summary>
        public const string FlechazoDate = "cita_flechazo";

        /// <summary>Si el momento es una cita de Flechazo.</summary>
        [JsonIgnore]
        public bool OnFlechazoDate => Date == FlechazoDate;

        /// <summary>
        /// Valor de "fecha" para el desplome de la bolsa (Mercado, parte 3c): el momento pasa el mes
        /// en que la bolsa de tu país se desploma al empezar una recesión o una crisis, si tienes algo
        /// en ella (ver <see cref="Economy.StockMarketRules.CrashedNow"/>).
        /// </summary>
        public const string StockCrashDate = "desplome_bolsa";

        /// <summary>Si es el momento del desplome de la bolsa.</summary>
        [JsonIgnore]
        public bool OnStockCrash => Date == StockCrashDate;

        /// <summary>
        /// Valor de "fecha" para lo que pasa en tu pega cuando tu empresa es de la bolsa e informa un
        /// hecho (Mercado, parte 3d): el momento pasa esa semana; sus condiciones miran cuál fue con
        /// <c>jugador.hecho_tu_empresa</c> (ver <see cref="Economy.StockMarketRules.EmployerEventNow"/>).
        /// </summary>
        public const string StockEmployerDate = "hecho_tu_empresa";

        /// <summary>Si es un momento de lo que informó tu empresa de la bolsa.</summary>
        [JsonIgnore]
        public bool OnStockEmployerEvent => Date == StockEmployerDate;

        /// <summary>
        /// Valor de "fecha" para la junta de accionistas en persona (Mercado, parte 4b): el momento
        /// pasa la semana de la junta si decidiste ir al salón del hotel (ver
        /// <see cref="Economy.StockMeetingRules.InPersonNow"/>).
        /// </summary>
        public const string StockMeetingDate = "junta_accionistas";

        /// <summary>Si es el momento de la junta de accionistas en persona.</summary>
        [JsonIgnore]
        public bool OnStockMeeting => Date == StockMeetingDate;

        /// <summary>
        /// Valor de "fecha" para la entrevista con el directorio por la gerencia general (Mercado,
        /// parte 4c): el momento pasa la semana de la entrevista (ver
        /// <see cref="Economy.ManagerSuccessionRules.InterviewNow"/>).
        /// </summary>
        public const string BoardInterviewDate = "entrevista_gerencia";

        /// <summary>Si es el momento de la entrevista con el directorio.</summary>
        [JsonIgnore]
        public bool OnBoardInterview => Date == BoardInterviewDate;

        /// <summary>
        /// Valor de "fecha" para firmar tu testamento (idea 18): el momento pasa la semana que elegiste para ir a la
        /// notaría o escribanía, o para escribirlo en tu casa (ver <see cref="Economy.WillRules.IsDue"/>).
        /// </summary>
        public const string WillDate = "testamento";

        /// <summary>Si es el momento de firmar tu testamento.</summary>
        [JsonIgnore]
        public bool OnWillSigning => Date == WillDate;

        /// <summary>
        /// Valor de "fecha" para los pasos del embarazo (D8-5a): la noticia, la pérdida si pasa y el parto, cada uno
        /// la semana que le toca (ver <see cref="Health.FertilityRules.Step"/>).
        /// </summary>
        public const string PregnancyDate = "embarazo";

        /// <summary>Si es un paso del embarazo.</summary>
        [JsonIgnore]
        public bool OnPregnancyStep => Date == PregnancyDate;

        /// <summary>
        /// Valor de "fecha" para los pasos del tratamiento de fertilidad (D8-5b): un intento que no resultó
        /// (ver <see cref="Health.FertilityTreatmentRules.Step"/>).
        /// </summary>
        public const string TreatmentDate = "tratamiento";

        /// <summary>Si es un paso del tratamiento de fertilidad.</summary>
        [JsonIgnore]
        public bool OnTreatmentStep => Date == TreatmentDate;

        /// <summary>Si la fecha la puso el jugador (hora médica, visita a una casa, preaprobación, rechazo de su licencia, cita de Flechazo, entrevista en la oficina): pasa cada vez que la pide, no una vez al año.</summary>
        [JsonIgnore]
        public bool OnPlayerDate => OnForeclosureStep || OnAppointment || OnHouseVisit || OnMortgageAnswer || OnPaperwork || OnSickLeaveRejected || OnDisabilityStep || OnNightStep || OnFlechazoDate || OnJobMeeting || OnWillSigning || OnPregnancyStep || OnTreatmentStep;

        /// <summary>Si la fecha es el cumpleaños de la persona.</summary>
        [JsonIgnore]
        public bool OnBirthday => Date == BirthdayDate;

        /// <summary>El día del año (desde 0) de una fecha fija como "24-12"; null si no tiene o es un cumpleaños.</summary>
        [JsonIgnore]
        public int? FixedDayOfYear { get; internal set; }

        /// <summary>
        /// Si se indica, el momento lo pide el jugador con un botón (ver <see cref="RequestDefinition"/>)
        /// y nunca pasa solo. Opcional.
        /// </summary>
        [JsonProperty("a_pedido")]
        public RequestDefinition? OnRequest { get; set; }

        /// <summary>
        /// Si es un momento que nace del horario, del calendario o de lo que pide el jugador
        /// (no compite al azar con los demás eventos).
        /// </summary>
        [JsonIgnore]
        public bool IsScheduled => Activity != null || Date != null || OnRequest != null;

        /// <summary>
        /// Si es la continuación de otro momento (está en el "sigue" de alguna opción): nunca llega solo,
        /// solo se abre después de esa opción. Lo calcula el paquete al cargar.
        /// </summary>
        [JsonIgnore]
        public bool FollowsAnother { get; set; }

        /// <summary>
        /// Grupo para las reglas propias del jugador ("regla.prueba"): una regla hecha en
        /// un evento del grupo sirve para todos los del grupo. Su texto ("Cuando hay prueba")
        /// va en lang/. Si falta, la regla sirve solo para este evento.
        /// </summary>
        [JsonProperty("regla")]
        public string? RuleGroup { get; set; }

        /// <summary>A qué se aplica una regla propia hecha en este evento.</summary>
        [JsonIgnore]
        public string RuleKey => RuleGroup ?? Id;

        /// <summary>
        /// Si el jugador puede decir "si vuelve a pasar, haz lo mismo". Un día clave y lo que
        /// despierta una semilla (un error que vuelve) siempre se viven: no admiten regla.
        /// </summary>
        [JsonIgnore]
        public bool AllowsOwnRule => !KeyDay && !NoRule && SeedType == null && Options.Count > 1;

        /// <summary>
        /// Con true, el momento no ofrece "Responder así las próximas veces": se vive una sola vez por
        /// algo que hizo el jugador (bajar la app falsa, abrir una app que pide permisos).
        /// </summary>
        [JsonProperty("sin_regla")]
        public bool NoRule { get; set; }

        [JsonIgnore]
        public string PackId { get; set; } = string.Empty;

        /// <summary>
        /// Si el evento viene del paquete de un país, ese país: solo le pasa a quien
        /// vive ahí. Null en los eventos del paquete base y de las carreras, que le
        /// pueden pasar a cualquiera.
        /// </summary>
        [JsonIgnore]
        public string? CountryId { get; internal set; }

        [JsonIgnore]
        public string ResolvedTextKey => string.IsNullOrEmpty(TextKey) ? Id : TextKey!;

        /// <summary>Todas las formas de contar la escena: la principal y sus variantes, en orden.</summary>
        [JsonIgnore]
        public IEnumerable<string> AllTextKeys
        {
            get
            {
                yield return ResolvedTextKey;
                foreach (string variant in Variants)
                {
                    yield return variant;
                }
            }
        }

        /// <summary>
        /// La clave del texto que toca mostrar, según cuántas veces le pasó antes
        /// al personaje (0 = es la primera vez).
        /// </summary>
        public string TextKeyFor(int timesBefore)
        {
            if (Variants.Count == 0 || timesBefore <= 0)
            {
                return ResolvedTextKey;
            }

            int index = timesBefore % (Variants.Count + 1);
            return index == 0 ? ResolvedTextKey : Variants[index - 1];
        }

        [JsonIgnore]
        public Expression? CompiledConditions { get; set; }

        [JsonIgnore]
        public List<Effect> CompiledEffects { get; } = new List<Effect>();
    }
}
