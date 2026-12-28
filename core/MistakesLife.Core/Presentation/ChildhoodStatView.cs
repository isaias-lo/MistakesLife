namespace MistakesLife.Core.Presentation
{
    /// <summary>Una barra del carnet de los 17: su nombre, su valor de 0 a 100 y si está baja.</summary>
    public sealed class ChildhoodStatView
    {
        /// <summary>Bajo este valor la barra se marca como baja (en rojo; el número y el largo dicen lo mismo sin el color).</summary>
        public const int LowBelow = 45;

        public ChildhoodStatView(string label, int value)
        {
            Label = label;
            Value = value;
        }

        public string Label { get; }

        public int Value { get; }

        public bool IsLow => Value < LowBelow;
    }
}
