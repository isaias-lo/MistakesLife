using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La invitación del grupo en Mensajito (D8-E2c-3; carta al centro aprobada por Isaias el
    /// 11-12-2026): quién invita con su cara, el grupo y el mensaje. Las respuestas son las de la carta
    /// del momento (<see cref="LifePresenter.MomentCard"/>).
    /// </summary>
    public sealed class NightInvitationView
    {
        /// <summary>El nombre del grupo: "Diego, Fran y tú".</summary>
        public string Group { get; internal set; } = string.Empty;

        /// <summary>Cuántos son en el grupo, contándote ("El grupo · 5 personas").</summary>
        public string Members { get; internal set; } = string.Empty;

        /// <summary>Las caras del grupo (quien invita primero), hasta cuatro.</summary>
        public IReadOnlyList<int> FaceIds { get; internal set; } = new List<int>();

        /// <summary>Quien escribe: su nombre.</summary>
        public string From { get; internal set; } = string.Empty;

        public int? FromId { get; internal set; }

        /// <summary>Lo que escribe en el grupo (lo que va entre comillas en el texto del momento).</summary>
        public string Message { get; internal set; } = string.Empty;

        /// <summary>"Este mes: 2 noches afuera", o vacío si todavía no sales este mes.</summary>
        public string MonthNights { get; internal set; } = string.Empty;
    }
}
