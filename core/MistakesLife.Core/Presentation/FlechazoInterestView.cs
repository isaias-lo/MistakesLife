namespace MistakesLife.Core.Presentation
{
    /// <summary>Un gusto en un perfil de Flechazo.</summary>
    public sealed class FlechazoInterestView
    {
        public FlechazoInterestView(string icon, string name, bool shared)
        {
            Icon = icon;
            Name = name;
            Shared = shared;
        }

        /// <summary>El emoji del gusto (Unity lo dibuja con Twemoji), o vacío.</summary>
        public string Icon { get; }

        public string Name { get; }

        /// <summary>Si tú también lo tienes (lo haces en tu horario).</summary>
        public bool Shared { get; }
    }
}
