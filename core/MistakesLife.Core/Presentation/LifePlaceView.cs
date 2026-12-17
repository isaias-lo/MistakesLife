using System.Collections.Generic;
using System.Linq;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un lugar de "Tu vida" (Cuidarte, Tu barrio, Tu pega, Tu casa, Papeles): su foto, quién está ahí y lo que puedes
    /// hacer en él. Los módulos nuevos del juego entran como filas de su lugar.
    /// </summary>
    public sealed class LifePlaceView
    {
        public LifePlaceView(string id, string title, string line, IReadOnlyList<LifeDoView> rows)
        {
            Id = id;
            Title = title;
            Line = line;
            Rows = rows;
        }

        /// <summary>"cuidarte", "barrio", "pega", "casa" o "papeles": elige la foto del lugar y su color.</summary>
        public string Id { get; }

        public string Title { get; }

        /// <summary>Cómo estás en ese lugar, en una línea ("Arriendas en Puente Alto", "Sin pega todavía").</summary>
        public string Line { get; }

        /// <summary>La persona del lugar (tu jefa en Tu pega), para su cara; null si no hay.</summary>
        public int? PersonId { get; set; }

        /// <summary>"Tu jefa: Carla"; null si no hay persona.</summary>
        public string? PersonLine { get; set; }

        public IReadOnlyList<LifeDoView> Rows { get; }

        /// <summary>Cuántas cosas esperan en todo el lugar.</summary>
        public int Badge => Rows.Sum(r => r.Badge);

        /// <summary>Si no hay nada que puedas hacer todavía (todo con candado): el lugar va al final.</summary>
        public bool AllLocked => Rows.All(r => r.IsLocked);
    }
}
