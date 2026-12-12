namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Alguien a quien le puedes dejar tu libre disposición (idea 23): una persona (de tu familia o no) o una
    /// fundación. Ver <see cref="WillRules.Candidates"/>.
    /// </summary>
    public sealed class WillCandidate
    {
        public WillCandidate(int? personId, string foundation, bool isHeir, bool canBetterment)
        {
            PersonId = personId;
            Foundation = foundation;
            IsHeir = isHeir;
            CanBetterment = canBetterment;
        }

        /// <summary>La persona, o null si es una fundación.</summary>
        public int? PersonId { get; }

        /// <summary>La fundación (id del paquete), o vacío si es una persona.</summary>
        public string Foundation { get; }

        /// <summary>Si hereda por ley (hijo, nieto, la pareja con quien vives o, sin ellos, tus papás).</summary>
        public bool IsHeir { get; }

        /// <summary>Si puede recibir la cuarta de mejoras (Chile: hijos, nietos o tu pareja).</summary>
        public bool CanBetterment { get; }
    }
}
