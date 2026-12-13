namespace MistakesLife.Core.Presentation
{
    /// <summary>Una fila de la sentencia (D8-E2c-2): qué pasa con tu plata o tu crédito y su monto.</summary>
    public sealed class CourtLineView
    {
        public CourtLineView(string text, string amount, bool good)
        {
            Text = text;
            Amount = amount;
            Good = good;
        }

        /// <summary>"El banco te devuelve", "Crédito a tu nombre".</summary>
        public string Text { get; }

        /// <summary>"$1.033.100", "Anulado".</summary>
        public string Amount { get; }

        /// <summary>Si es bueno para ti (verde) o malo (rojo): siempre con su signo o palabra.</summary>
        public bool Good { get; }
    }
}
