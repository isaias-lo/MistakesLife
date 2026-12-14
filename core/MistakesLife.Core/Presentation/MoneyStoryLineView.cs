namespace MistakesLife.Core.Presentation
{
    /// <summary>Una parada de "Tu plata tiene historia": a qué edad pasó y qué pasó, con la cara de quien.</summary>
    public sealed class MoneyStoryLineView
    {
        /// <summary>La edad en años, solo el número ("4"), como en la línea de tu vida.</summary>
        public string Age { get; set; } = string.Empty;

        /// <summary>"Tus papás se separan." / "Muere tu abuela Rosa. Tu mamá administra lo que heredaste...".</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>La persona de esa parada (para su cara), o null.</summary>
        public int? PersonId { get; set; }

        /// <summary>Si es la parada en que la plata pasa a ser tuya (va con el amarillo de lo tuyo).</summary>
        public bool Yours { get; set; }
    }
}
