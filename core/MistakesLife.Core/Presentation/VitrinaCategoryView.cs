namespace MistakesLife.Core.Presentation
{
    /// <summary>Una categoría de Vitrina (apps del celular, PR 1): su id ("plata") y su nombre ("Plata").</summary>
    public sealed class VitrinaCategoryView
    {
        public VitrinaCategoryView(string id, string label)
        {
            Id = id;
            Label = label;
        }

        /// <summary>Id de la categoría, el mismo del campo "categoria" de las apps ("plata").</summary>
        public string Id { get; }

        /// <summary>Su nombre para el jugador.</summary>
        public string Label { get; }
    }
}
