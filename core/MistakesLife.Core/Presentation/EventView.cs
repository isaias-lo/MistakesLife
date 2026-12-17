using System.Collections.Generic;
using System.Linq;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Un evento listo para mostrar: su texto y las opciones que el jugador puede elegir.</summary>
    public sealed class EventView
    {
        public EventView(string eventId, string text, IReadOnlyList<string> options)
            : this(eventId, text, options, null)
        {
        }

        public EventView(string eventId, string text, IReadOnlyList<string> options, int? intuitionOption)
            : this(eventId, text, options, intuitionOption, false)
        {
        }

        public EventView(string eventId, string text, IReadOnlyList<string> options, int? intuitionOption, bool isKeyMoment)
            : this(eventId, text, options, intuitionOption, isKeyMoment, false, null, null)
        {
        }

        public EventView(
            string eventId,
            string text,
            IReadOnlyList<string> options,
            int? intuitionOption,
            bool isKeyMoment,
            bool remembered,
            string? watching,
            IReadOnlyList<string>? noticedBy)
        {
            IsKeyMoment = isKeyMoment;
            Remembered = remembered;
            Watching = watching;
            NoticedBy = noticedBy ?? options.Select(_ => string.Empty).ToList();
            EventId = eventId;
            Text = text;
            Options = options;
            IntuitionOption = intuitionOption;
        }

        /// <summary>Con quién pasa el momento: su nombre de pila ("Tomás"). Null si es sin nadie en particular.</summary>
        public string? Person { get; internal set; }

        /// <summary>Id de esa persona (para mostrar su retrato o su ficha). Null si es sin nadie.</summary>
        public int? PersonId { get; internal set; }

        /// <summary>
        /// Si es un día clave grave (<c>"tono": "grave"</c>): la pantalla lo cuenta como expediente,
        /// con la escena a todo lo alto, la franja roja "Última hora" y el titular en rojo.
        /// </summary>
        public bool IsGrave { get; internal set; }

        /// <summary>Si es un día clave de buena noticia (<c>"tono": "buena"</c>): lleva la franja verde.</summary>
        public bool IsGoodNews { get; internal set; }

        /// <summary>La parte del día en que pasa ("en la noche"), si el paquete dice la hora (<c>hora</c>). Null si no.</summary>
        public string? Hour { get; internal set; }

        /// <summary>
        /// Si el momento es difícil de vivir, de qué habla, para el aviso antes de mostrarlo ("Lo que viene habla de
        /// una muerte"); null si no es difícil. La pantalla lo muestra solo si "Avisarme antes" está encendido.
        /// </summary>
        public string? Difficult { get; internal set; }

        /// <summary>La línea de ayuda real de tu país ("En Chile: *4141…"), para el aviso de un momento difícil; null si no hay.</summary>
        public string? HelpLine { get; internal set; }

        /// <summary>
        /// Por cada opción de <see cref="Options"/>, si corre contra el tiempo (<c>urgente</c> en
        /// el paquete): la pantalla la marca en rojo. Vacía si ninguna lo es.
        /// </summary>
        public IReadOnlyList<bool> UrgentOptions { get; internal set; } = new List<bool>();

        /// <summary>Dónde pasa el momento, ya en el idioma del jugador ("La plaza"). Null si no tiene lugar.</summary>
        public string? Place { get; internal set; }

        /// <summary>
        /// Cuándo pasó el momento ("semana 2 de marzo"): al juntar los momentos del período, uno puede
        /// haber pasado antes del cierre en que se vive.
        /// </summary>
        public string When { get; internal set; } = string.Empty;

        /// <summary>Si el momento pasó antes de esta semana (se juntó para el cierre del período).</summary>
        public bool HappenedEarlier { get; internal set; }

        /// <summary>En qué lugar de la tanda del período va este momento (1 = el primero).</summary>
        public int BatchPosition { get; internal set; } = 1;

        /// <summary>Cuántos momentos salieron juntos al cerrar el período (1 si es uno solo).</summary>
        public int BatchSize { get; internal set; } = 1;

        /// <summary>
        /// Si se puede elegir "hacer esto siempre" (una regla propia): no en un día clave ni
        /// en un error que vuelve, que se viven cada vez.
        /// </summary>
        public bool AllowsRule { get; internal set; }

        /// <summary>
        /// La posición de la opción que se resuelve respondiendo tres preguntas (D5b2: una tarea
        /// de la pega "con lo que sabes"). Al tocarla se abren las preguntas
        /// (<see cref="LifePresenter.StartTaskQuiz"/>) en vez de elegirla al tiro. Null si no hay.
        /// </summary>
        public int? QuizOption { get; internal set; }

        /// <summary>
        /// "Esto viene de acá": si lo que pasa ahora es un error que vuelve, el día en que
        /// empezó (fecha, lugar, persona, qué elegiste). Null si no viene de ningún momento.
        /// </summary>
        public SeedOriginView? Origin { get; internal set; }

        /// <summary>Id del evento (sirve para elegir una ilustración o una escena).</summary>
        public string EventId { get; }

        /// <summary>Texto del evento en el idioma del jugador.</summary>
        public string Text { get; }

        /// <summary>Opciones disponibles, en orden. Se responde con su posición en esta lista.</summary>
        public IReadOnlyList<string> Options { get; }

        /// <summary>
        /// La intuición después de volver al pasado: la posición (en <see cref="Options"/>)
        /// de lo que el jugador eligió la otra vez en este mismo momento. Null si es la primera vez.
        /// </summary>
        public int? IntuitionOption { get; }

        /// <summary>
        /// Si es un momento clave de la vida (<c>dia_clave</c> en el paquete): la pantalla lo
        /// destaca, porque lo que se elija aquí pesa más y se puede volver a él desde el futuro.
        /// </summary>
        public bool IsKeyMoment { get; }

        /// <summary>
        /// Si alguna opción deja una semilla: la pantalla le pone el sello "esto se recuerda",
        /// sin decir cuál opción es (eso se descubre años después).
        /// </summary>
        public bool Remembered { get; }

        /// <summary>
        /// Quiénes miran, ya en una frase ("Te miran: Pedro y Ana"): los testigos vivos de la
        /// semilla que despertó este evento. Null si nadie mira.
        /// </summary>
        public string? Watching { get; }

        /// <summary>
        /// Para cada opción (en el mismo orden que <see cref="Options"/>), quién lo va a notar,
        /// en una frase ("Lo va a notar Pedro"); vacío si nadie en particular.
        /// </summary>
        public IReadOnlyList<string> NoticedBy { get; }
    }
}
