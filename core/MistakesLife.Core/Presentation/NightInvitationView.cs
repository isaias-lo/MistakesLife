using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La invitación del grupo dentro de Mensajito (D8-E2c-3, pantalla A, aprobada por Isaias el
    /// 10-12-2026): quién invita con su cara, el grupo, el mensaje, cuántas noches llevas este mes y
    /// cada respuesta como caja con su precio.
    /// </summary>
    public sealed class NightInvitationView
    {
        /// <summary>El nombre del grupo: "Diego, Fran y tú".</summary>
        public string Group { get; internal set; } = string.Empty;

        /// <summary>Las caras del grupo (quien invita primero), hasta cuatro.</summary>
        public IReadOnlyList<int> FaceIds { get; internal set; } = new List<int>();

        /// <summary>Quien escribe: su nombre.</summary>
        public string From { get; internal set; } = string.Empty;

        public int? FromId { get; internal set; }

        /// <summary>Lo que escribe en el grupo (el texto del momento).</summary>
        public string Message { get; internal set; } = string.Empty;

        /// <summary>"Este mes: 2 noches", o vacío si todavía no sales este mes.</summary>
        public string MonthNights { get; internal set; } = string.Empty;

        public IReadOnlyList<NightOutOptionView> Options { get; internal set; } = new List<NightOutOptionView>();
    }
}
