using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Un rubro de la bolsa con lo que se transa en él.</summary>
    public sealed class MercadoSectorView
    {
        public MercadoSectorView(string name, string icon, IReadOnlyList<MercadoRowView> rows)
        {
            Name = name;
            Icon = icon;
            Rows = rows;
        }

        public string Name { get; }

        public string Icon { get; }

        public IReadOnlyList<MercadoRowView> Rows { get; }
    }
}
