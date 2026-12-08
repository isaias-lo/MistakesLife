namespace MistakesLife.Core.Game
{
    /// <summary>Una fila de la ficha de "Crear tu vida": qué es, lo elegido y una nota corta (o vacía).</summary>
    public sealed class BirthFieldView
    {
        public BirthFieldView(BirthField field, string label, string value, string note)
        {
            Field = field;
            Label = label;
            Value = value;
            Note = note;
        }

        public BirthField Field { get; }

        public string Label { get; }

        public string Value { get; }

        public string Note { get; }
    }
}
