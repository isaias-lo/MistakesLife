using MistakesLife.Core.Time;

namespace MistakesLife.Core.Health
{
    /// <summary>
    /// Una ayuda técnica de una persona con invalidez (D8-3b parte 3): cómo la consiguió o en qué va
    /// su postulación a la ayuda del Estado.
    /// </summary>
    public sealed class DisabilityAid
    {
        /// <summary>Cómo la consigue: nueva, usada o con la ayuda del Estado.</summary>
        public const string New = "nueva";
        public const string Used = "usada";
        public const string State = "estado";

        public DisabilityAid(string aidId, string way, GameDate requested, DisabilityAidStatus status)
        {
            AidId = aidId;
            Way = way;
            Requested = requested;
            Status = status;
        }

        /// <summary>La ayuda ("ayuda.silla_ruedas").</summary>
        public string AidId { get; }

        /// <summary>Cómo la consigue (<see cref="New"/>, <see cref="Used"/> o <see cref="State"/>).</summary>
        public string Way { get; internal set; }

        /// <summary>Cuándo la compró o pidió postular.</summary>
        public GameDate Requested { get; internal set; }

        public DisabilityAidStatus Status { get; internal set; }

        /// <summary>Cuándo postuló a la ayuda del Estado, o null.</summary>
        public GameDate? Applied { get; internal set; }

        /// <summary>Cuándo la tuvo, o null.</summary>
        public GameDate? Got { get; internal set; }

        /// <summary>Si se la rechazaron, la clave del motivo (el requisito que faltó o los cupos).</summary>
        public string RejectionReason { get; internal set; } = string.Empty;
    }
}
