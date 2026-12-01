using System;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Lo que le pediste a alguien de tu familia para el pie de la casa (D7b-1c2): a quién, cuándo
    /// contesta y cuánto te dio (0 si no pudo).
    /// </summary>
    public sealed class FamilyHelpRequest
    {
        public FamilyHelpRequest(int personId, string role, GameDate answerDate, decimal asked)
        {
            Asked = asked;
            PersonId = personId;
            Role = role ?? throw new ArgumentNullException(nameof(role));
            AnswerDate = answerDate;
        }

        /// <summary>A quién se lo pediste.</summary>
        public int PersonId { get; }

        /// <summary>Qué es tuyo ("madre", "padre"): con eso te escribe por Mensajito.</summary>
        public string Role { get; }

        /// <summary>La semana en que contesta.</summary>
        public GameDate AnswerDate { get; }

        /// <summary>Cuánto le pediste: lo que te faltaba para el pie ese día.</summary>
        public decimal Asked { get; }

        /// <summary>Null mientras lo piensa; si no, cuánto te dio en dinero de ese día (0 = no pudo).</summary>
        public decimal? Amount { get; set; }
    }
}
