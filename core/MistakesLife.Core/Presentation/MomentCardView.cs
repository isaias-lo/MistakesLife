using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La carta de un momento al centro de la pantalla (regla de Isaias del 11-12-2026, ejemplo: la
    /// carta A de la invitación del grupo): lo que tienes, el titular, cada respuesta con su precio y
    /// lo que te cambia, cuál te conviene y cuántos momentos vienen juntos.
    /// </summary>
    public sealed class MomentCardView
    {
        public string EventId { get; internal set; } = string.Empty;

        /// <summary>Cuándo y tu edad, más "Momento clave" si lo es ("Marzo · semana 2 · 28 años").</summary>
        public string Kicker { get; internal set; } = string.Empty;

        /// <summary>"1 de 4" si al cerrar el período salieron varios momentos juntos; si no, vacío.</summary>
        public string Batch { get; internal set; } = string.Empty;

        /// <summary>Tu plata ahora ("$546.275").</summary>
        public string Money { get; internal set; } = string.Empty;

        /// <summary>Tu energía ahora ("Energía 62").</summary>
        public string Energy { get; internal set; } = string.Empty;

        /// <summary>Tu tiempo libre (lo llena el hilo del tiempo libre); vacío mientras no exista.</summary>
        public string FreeTime { get; internal set; } = string.Empty;

        /// <summary>Si se puede dejar como costumbre ("Responder así las próximas veces").</summary>
        public bool AllowsRule { get; internal set; }

        /// <summary>
        /// La foto en 3D que se decide en la carta (la foto de la noche, D8-E2d-2), o null.
        /// </summary>
        public YearPhotoView? Photo { get; internal set; }

        /// <summary>
        /// La app de la que se trata, para su logo arriba de la carta ("app.instante" al crear la cuenta en
        /// Vitrina mintiendo la edad); vacío si la carta no es de una app.
        /// </summary>
        public string AppId { get; internal set; } = string.Empty;

        public IReadOnlyList<MomentChoiceView> Choices { get; internal set; } = new List<MomentChoiceView>();
    }
}
