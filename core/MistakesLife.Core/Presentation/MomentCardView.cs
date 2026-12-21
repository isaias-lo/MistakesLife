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
        /// El sello del lugar donde pasa, para un momento en persona (idea de la ronda 2 del hilo de
        /// pantallas sin vida, 12-12-2026): los lugares de los paquetes se juntan en seis sellos
        /// (<see cref="MomentSeals"/>). Vacío si el momento no tiene lugar.
        /// </summary>
        public string Seal { get; internal set; } = string.Empty;

        /// <summary>El dibujo del sello ("💼"), vacío si no hay sello.</summary>
        public string SealIcon { get; internal set; } = string.Empty;

        /// <summary>Cuál de los seis sellos es ("pega", "casa"...), para su color; vacío si no hay.</summary>
        public string SealKind { get; internal set; } = string.Empty;

        /// <summary>
        /// La app de la que se trata, para su logo arriba de la carta ("app.instante" al crear la cuenta en
        /// Vitrina mintiendo la edad); vacío si la carta no es de una app.
        /// </summary>
        public string AppId { get; internal set; } = string.Empty;

        /// <summary>La marca del logo (el banco del jugador si es su app o la falsa que la imita); vacío si no cambia.</summary>
        public string AppBrand { get; internal set; } = string.Empty;

        /// <summary>
        /// Si la app de la carta es falsa (Vitrina parte 3, idea 4), la que imita ("app.banco"): su logo se dibuja
        /// casi igual. Vacío si es de verdad.
        /// </summary>
        public string AppImitates { get; internal set; } = string.Empty;

        public IReadOnlyList<MomentChoiceView> Choices { get; internal set; } = new List<MomentChoiceView>();
    }
}
