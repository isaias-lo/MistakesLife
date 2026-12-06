using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// El expediente cerrado de una vida (D15-5f, idea 16): su nombre, los años que vivió y los
    /// sellos de lo que logró; lo que faltó dice "no logrado".
    /// </summary>
    public sealed class ClosedFileView
    {
        public ClosedFileView(string kicker, string name, string lived, IReadOnlyList<(string Id, string Label, bool Done)> seals, string count, string notDone)
        {
            Kicker = kicker;
            Name = name;
            Lived = lived;
            Seals = seals;
            Count = count;
            NotDone = notDone;
        }

        /// <summary>"Expediente cerrado · año 1 – año 82".</summary>
        public string Kicker { get; }

        /// <summary>Su nombre completo.</summary>
        public string Name { get; }

        /// <summary>"Vivió 82 años."</summary>
        public string Lived { get; }

        /// <summary>Los sellos: id, nombre ("Casa propia") y si lo logró. Primero los logrados.</summary>
        public IReadOnlyList<(string Id, string Label, bool Done)> Seals { get; }

        /// <summary>"5 de 8 sellos de esta vida".</summary>
        public string Count { get; }

        /// <summary>La palabra de un sello que faltó: "no logrado".</summary>
        public string NotDone { get; }
    }
}
