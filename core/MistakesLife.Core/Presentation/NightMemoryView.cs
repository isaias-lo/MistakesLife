namespace MistakesLife.Core.Presentation
{
    /// <summary>Lo que te dejó una noche (el robo, el juicio): su dibujo, lo que anotaste y el mes.</summary>
    public sealed class NightMemoryView
    {
        public NightMemoryView(string icon, string text, string when, bool bad)
        {
            Icon = icon;
            Text = text;
            When = when;
            Bad = bad;
        }

        public string Icon { get; }

        /// <summary>La línea de tu diario: "Volviendo de noche me robaron el celular."</summary>
        public string Text { get; }

        /// <summary>El mes: "marzo".</summary>
        public string When { get; }

        /// <summary>Si fue algo malo (para la marca ▲ o ✓; nunca solo el color).</summary>
        public bool Bad { get; }
    }
}
