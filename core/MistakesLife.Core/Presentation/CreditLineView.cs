namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La línea de crédito de tu cuenta (D6-2d): el cupo, cuánto usaste, cuánto te queda y cómo
    /// funciona. Se usa sola cuando un mes no te alcanza la plata.
    /// </summary>
    public sealed class CreditLineView
    {
        public CreditLineView(bool hasLine, string limitLabel, string usedLabel, string availableLabel, bool used, string note, string lateLabel)
        {
            HasLine = hasLine;
            LateLabel = lateLabel;
            LimitLabel = limitLabel;
            UsedLabel = usedLabel;
            AvailableLabel = availableLabel;
            Used = used;
            Note = note;
        }

        /// <summary>Si tu cuenta trae línea (si no, LimitLabel dice que no la tienes).</summary>
        public bool HasLine { get; }

        /// <summary>"Cuentas atrasadas: $80.000..." si quedaron cuentas sin pagar, o vacío.</summary>
        public string LateLabel { get; }

        /// <summary>"Cupo de $1.500.000", o que tu cuenta no tiene línea.</summary>
        public string LimitLabel { get; }

        /// <summary>"Usaste $320.000" o "No la has usado".</summary>
        public string UsedLabel { get; }

        /// <summary>"Te quedan $1.180.000", o vacío si el banco la cerró.</summary>
        public string AvailableLabel { get; }

        /// <summary>Si debes algo en ella.</summary>
        public bool Used { get; }

        /// <summary>Cómo funciona: se usa sola, su interés y lo que se paga cada mes (o que el banco la cerró).</summary>
        public string Note { get; }
    }
}
