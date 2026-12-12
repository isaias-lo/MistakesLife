using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// En qué se fue tu tiempo libre este mes, por grupo (tu gente, estudios, salud, casa...):
    /// cuántos usaste ahí y qué hiciste ("Juntarte con la Javiera", "Ir a ver un depto").
    /// </summary>
    public sealed class FreeTimeSpentView
    {
        public FreeTimeSpentView(string group, string icon, string label, int amount, IReadOnlyList<string> items)
        {
            Group = group;
            Icon = icon;
            Label = label;
            Amount = amount;
            Items = items;
        }

        /// <summary>"gente", "estudios", "trabajo", "salud", "casa", "dinero" u "otros".</summary>
        public string Group { get; }

        public string Icon { get; }

        /// <summary>"Tu gente".</summary>
        public string Label { get; }

        /// <summary>Cuántos tiempos libres se fueron ahí.</summary>
        public int Amount { get; }

        /// <summary>Lo que hiciste, uno por vez (si lo repetiste, sale con "×2").</summary>
        public IReadOnlyList<string> Items { get; }
    }
}
