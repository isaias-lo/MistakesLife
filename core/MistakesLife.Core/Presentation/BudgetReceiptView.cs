namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// El comprobante de un cambio en tu presupuesto (D15-3h2): lo que dejas, lo que tomas,
    /// la diferencia al mes, cuánto te queda, desde cuándo rige y su timbre.
    /// </summary>
    public sealed class BudgetReceiptView
    {
        public BudgetReceiptView(string title, string leaveLabel, string takeLabel, string differenceLabel, bool cheaper, string leftLabel, string effect, string stampLabel, string fromNote, string journalNote)
        {
            Title = title;
            LeaveLabel = leaveLabel;
            TakeLabel = takeLabel;
            DifferenceLabel = differenceLabel;
            Cheaper = cheaper;
            LeftLabel = leftLabel;
            Effect = effect;
            StampLabel = stampLabel;
            FromNote = fromNote;
            JournalNote = journalNote;
        }

        /// <summary>El gasto que cambiaste ("Celular").</summary>
        public string Title { get; }

        /// <summary>Lo que dejas ("Prepago · $8.614"), o vacío si no tenías nada elegido.</summary>
        public string LeaveLabel { get; }

        /// <summary>Lo que tomas ("Plan · $15.990").</summary>
        public string TakeLabel { get; }

        /// <summary>La diferencia al mes para tu bolsillo ("-$7.376" si pagas más, "+$7.376" si ahorras), o vacío si es igual.</summary>
        public string DifferenceLabel { get; }

        /// <summary>Si con el cambio pagas menos.</summary>
        public bool Cheaper { get; }

        /// <summary>Lo que te va a quedar al mes con el cambio, o vacío sin sueldo.</summary>
        public string LeftLabel { get; }

        /// <summary>Lo que ganas con lo que tomas ("Sin cortes: tu gente te encuentra"), o vacío.</summary>
        public string Effect { get; }

        /// <summary>El timbre: "Contratado" si es con una empresa que te confirma, "Decidido" si depende solo de ti.</summary>
        public string StampLabel { get; }

        /// <summary>Desde cuándo rige ("Rige desde febrero. Hasta entonces sigues con Prepago.").</summary>
        public string FromNote { get; }

        /// <summary>La línea que quedó en tu diario, o vacío si no dejó.</summary>
        public string JournalNote { get; }
    }
}
