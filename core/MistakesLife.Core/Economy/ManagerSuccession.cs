using MistakesLife.Core.Time;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// La búsqueda de gerente general de una empresa de la bolsa en la que compites tú (Mercado
    /// parte 4c): quién compite contigo (alguien de afuera, con nombre), cuándo es la entrevista con
    /// el directorio, qué contestaste y qué decidió el directorio. La lleva
    /// <see cref="ManagerSuccessionRules"/>; queda guardada en la acción de la empresa hasta la
    /// próxima búsqueda.
    /// </summary>
    public sealed class ManagerSuccession
    {
        public ManagerSuccession(int candidateId, int rivalId, int? outgoingId, GameDate interviewDate, GameDate decisionDate, bool viaContacts)
        {
            CandidateId = candidateId;
            RivalId = rivalId;
            OutgoingId = outgoingId;
            InterviewDate = interviewDate;
            DecisionDate = decisionDate;
            ViaContacts = viaContacts;
        }

        /// <summary>Tú: quien trabaja en la empresa y compite por el cargo.</summary>
        public int CandidateId { get; }

        /// <summary>La otra persona, que trajo la consultora (de afuera de la empresa).</summary>
        public int RivalId { get; }

        /// <summary>El gerente general que se va, o null si ya no estaba (murió).</summary>
        public int? OutgoingId { get; }

        /// <summary>La semana de la entrevista con el directorio.</summary>
        public GameDate InterviewDate { get; }

        /// <summary>La semana en que el directorio decide.</summary>
        public GameDate DecisionDate { get; }

        /// <summary>Si te llamaron por conocer a quien preside el directorio, sin estar en el cargo más alto.</summary>
        public bool ViaContacts { get; }

        /// <summary>Lo que contestaste en la entrevista ("resultados", "plan", "franqueza" o "retirarse"), o null si no fuiste.</summary>
        public string? Answer { get; internal set; }

        /// <summary>Si el directorio ya decidió.</summary>
        public bool Decided { get; internal set; }

        /// <summary>Si te eligió a ti (solo vale si ya decidió).</summary>
        public bool Won { get; internal set; }

        /// <summary>Si sigue abierta: el directorio todavía no decide.</summary>
        public bool IsOpen => !Decided;
    }
}
