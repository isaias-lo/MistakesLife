using System;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Una preaprobación de crédito hipotecario pedida a un banco (D7b-1c): a qué banco, cuándo
    /// contesta y qué contestó (<see cref="MortgageRules.Approved"/> o el motivo del rechazo).
    /// </summary>
    public sealed class MortgageRequest
    {
        public MortgageRequest(string bankId, GameDate answerDate)
        {
            BankId = bankId ?? throw new ArgumentNullException(nameof(bankId));
            AnswerDate = answerDate;
        }

        /// <summary>"banco.chile.pacifico".</summary>
        public string BankId { get; }

        /// <summary>La semana en que el banco contesta.</summary>
        public GameDate AnswerDate { get; }

        /// <summary>Null mientras no contesta; si no, "aprobado", "pie", "renta", "antiguedad", "contrato", "puntaje" o "deudas".</summary>
        public string? Result { get; set; }

        /// <summary>Si ya pasó el momento en que se enteró de que se lo aprobaron.</summary>
        public bool Seen { get; set; }
    }
}
