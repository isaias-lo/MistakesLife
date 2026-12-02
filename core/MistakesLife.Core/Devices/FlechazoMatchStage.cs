namespace MistakesLife.Core.Devices
{
    /// <summary>En qué va un match de Flechazo.</summary>
    public enum FlechazoMatchStage
    {
        /// <summary>Recién hicieron match y nadie ha escrito.</summary>
        New,

        /// <summary>Están conversando.</summary>
        Talking,

        /// <summary>El jugador la invitó a una cita y espera que conteste.</summary>
        Invited,

        /// <summary>Dijo que sí: la cita tiene semana y lugar.</summary>
        DateSet,

        /// <summary>Ya se conocieron en persona: de aquí sigue en Tu gente y en Mensajito.</summary>
        Met,

        /// <summary>Dijo que no a la cita.</summary>
        Declined,

        /// <summary>Se enfrió: nadie escribió en una semana, o la cita no alcanzó a pasar.</summary>
        Cooled,
    }
}
