namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una cosa sobre "Tu mesa" (Tu dinero con vida, 27-12-2026): el sobre del sueldo, las cuentas, el chanchito
    /// o la tarjeta, con su nombre y su dato. Al tocarla se abre su ventanita.
    /// </summary>
    public sealed class MoneyThingView
    {
        public const string Salary = "sueldo";
        /// <summary>Tu plata en billetes, si todavía no tienes sueldo ni cuenta.</summary>
        public const string Cash = "efectivo";
        public const string Bills = "cuentas";
        public const string Piggy = "chanchito";
        public const string Card = "tarjeta";

        public MoneyThingView(string id, string label, string value, bool bad = false)
        {
            Id = id;
            Label = label;
            Value = value;
            Bad = bad;
        }

        public string Id { get; }

        /// <summary>"Las cuentas".</summary>
        public string Label { get; }

        /// <summary>"Pagadas ✓", "$492.000", "Vacío".</summary>
        public string Value { get; }

        /// <summary>Si es un problema: la etiqueta va en rojo, y además lo dice con palabras.</summary>
        public bool Bad { get; }
    }
}
