using System.Collections.Generic;
using System.Linq;

namespace MistakesLife.Core.Presentation
{
    /// <summary>La ventanita de Ciudad: "¿Qué necesitas?" y las cosas que se resuelven ahí (D16c-B2).</summary>
    public sealed class CityView
    {
        public CityView(string commune, IReadOnlyList<CityNeedView> needs)
        {
            Commune = commune;
            Needs = needs;
        }

        /// <summary>"Maipú".</summary>
        public string Commune { get; }

        public IReadOnlyList<CityNeedView> Needs { get; }

        public int Badge => Needs.Sum(n => n.Badge);
    }
}
