namespace MistakesLife.Core.Presentation
{
    /// <summary>Una línea de la ventanita "por qué cambió": qué pasó, qué elegiste ahí y cuánto movió.</summary>
    public sealed class WhyLineView
    {
        public WhyLineView(string text, string detail, string amount, bool good, int? personId = null)
        {
            Text = text;
            Detail = detail;
            Amount = amount;
            Good = good;
            PersonId = personId;
        }

        /// <summary>"Discuten con Sofía por la plata", "Tu día a día te cansó", "Arriendo y cuentas".</summary>
        public string Text { get; }

        /// <summary>"Elegiste: «Pedirle perdón»", o vacío.</summary>
        public string Detail { get; }

        /// <summary>"▼ 5", "▲ 2" o "− $353.500": siempre con su signo, nunca solo el color.</summary>
        public string Amount { get; }

        public bool Good { get; }

        /// <summary>Con quién fue, para mostrar su cara, o null.</summary>
        public int? PersonId { get; }
    }
}
