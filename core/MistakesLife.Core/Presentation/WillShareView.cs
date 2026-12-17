namespace MistakesLife.Core.Presentation
{
    /// <summary>Una persona (o fundación) en el reparto de tu testamento: su cara, quién es, cuánto recibiría hoy y qué parte.</summary>
    public sealed class WillShareView
    {
        /// <summary>La persona, para su cara; null si es una fundación.</summary>
        public int? PersonId { get; set; }

        /// <summary>"Camila, tu esposa" o "Una fundación de niñez".</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Una línea con lo que es verdad de esa relación ("te escribe todas las semanas" no: solo datos del juego).</summary>
        public string Note { get; set; } = string.Empty;

        /// <summary>"50 %".</summary>
        public string Percent { get; set; } = string.Empty;

        /// <summary>Lo que recibiría hoy.</summary>
        public string Amount { get; set; } = string.Empty;

        /// <summary>Si lo eligió tu testamento (para marcarlo en amarillo).</summary>
        public bool Chosen { get; set; }
    }
}
