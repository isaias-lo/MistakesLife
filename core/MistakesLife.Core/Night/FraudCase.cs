using MistakesLife.Core.Time;

namespace MistakesLife.Core.Night
{
    /// <summary>
    /// Lo que hicieron con tu celular robado (D8-E2b): cada línea es plata que se fue, en dinero de
    /// ese momento. Queda guardado para el reclamo, el juicio y la línea de tiempo de la pantalla.
    /// </summary>
    public sealed class FraudCase
    {
        public FraudCase(GameDate date)
        {
            Date = date;
        }

        /// <summary>Cuándo te robaron el celular (y entraron a tus apps).</summary>
        public GameDate Date { get; }

        /// <summary>Lo que transfirieron de tu cuenta.</summary>
        public decimal Transfer { get; internal set; }

        /// <summary>El crédito de consumo que pidieron a tu nombre y se llevaron.</summary>
        public decimal Loan { get; internal set; }

        /// <summary>Lo que quedó sumado a tu deuda por ese crédito (con su impuesto).</summary>
        public decimal LoanDebt { get; internal set; }

        /// <summary>Lo que sacaron vendiendo tus acciones en Mercado.</summary>
        public decimal Stocks { get; internal set; }

        /// <summary>Lo que le sacaron a tu mamá pidiéndole plata desde tu Mensajito.</summary>
        public decimal Family { get; internal set; }

        /// <summary>A quién de tu familia le pidieron plata (null si a nadie).</summary>
        public int? FamilyId { get; internal set; }

        /// <summary>Si cuando te robaron tenías al menos uno de los dos cuidados (bloqueo o claves fuera del celular).</summary>
        public bool HadSomeCare { get; internal set; }

        /// <summary>Si cuando te robaron tenías el bloqueo de pantalla (D8-E2c, "Tus pruebas" en la audiencia).</summary>
        public bool HadLock { get; internal set; }

        /// <summary>Si cuando te robaron tenías tus claves fuera del celular (D8-E2c).</summary>
        public bool HadKeys { get; internal set; }

        /// <summary>Si bloqueaste todo a tiempo esa noche (D8-E2c).</summary>
        public bool BlockedInTime { get; internal set; }

        /// <summary>Quien juzga la causa con el banco (D8-E2c): una persona con nombre y cara, null si no hubo juicio.</summary>
        public int? JudgeId { get; internal set; }

        /// <summary>Si reclamaste al banco.</summary>
        public bool Claimed { get; internal set; }

        /// <summary>Lo que el banco ya te devolvió.</summary>
        public decimal Refunded { get; internal set; }

        /// <summary>Si el banco alegó culpa grave (te faltaban cuidados) y suspendió el resto.</summary>
        public bool GraveFault { get; internal set; }

        /// <summary>Cómo terminó: vacío mientras sigue; "devuelto", "sin_reclamo", "aceptado", "ganado" o "perdido".</summary>
        public string Outcome { get; internal set; } = string.Empty;

        /// <summary>Lo que te sacaron del banco (transferencia y crédito): es lo que cubre la ley.</summary>
        public decimal Bank => Transfer + Loan;

        /// <summary>Todo lo que se llevaron.</summary>
        public decimal Total => Transfer + Loan + Stocks + Family;
    }
}
