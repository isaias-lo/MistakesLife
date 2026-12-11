namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una forma de defenderte en la audiencia (D8-E2c-2), como caja de la carta: su dibujo, su
    /// nombre corto, lo que pasa si la eliges y su precio.
    /// </summary>
    public sealed class CourtOptionView
    {
        public CourtOptionView(int position, string icon, string title, string note, string price)
        {
            Position = position;
            Icon = icon;
            Title = title;
            Note = note;
            Price = price;
        }

        /// <summary>Su lugar entre las opciones del momento (para elegirla).</summary>
        public int Position { get; }

        /// <summary>El dibujo (un emoji con su imagen; vacío si no tiene).</summary>
        public string Icon { get; }

        /// <summary>El nombre corto: "Con abogado", "Defenderte solo", "Aceptar lo del banco".</summary>
        public string Title { get; }

        /// <summary>Lo que pasa si la eliges (el texto entero de la opción).</summary>
        public string Note { get; }

        /// <summary>Lo que cuesta hoy ("$450.000" o "$0").</summary>
        public string Price { get; }
    }
}
