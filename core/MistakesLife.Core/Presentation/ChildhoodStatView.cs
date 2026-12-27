namespace MistakesLife.Core.Presentation
{
    /// <summary>Una barra del carnet de los 17: su nombre, su valor de 0 a 100 y si está baja.</summary>
    public sealed class ChildhoodStatView
    {
        /// <summary>Bajo este valor la barra se marca como baja (con color y con su palabra).</summary>
        public const int LowBelow = 45;

        public ChildhoodStatView(string label, int value, string lowWord)
        {
            Label = label;
            Value = value;
            LowWord = value < LowBelow ? lowWord : string.Empty;
        }

        public string Label { get; }

        public int Value { get; }

        public bool IsLow => LowWord.Length > 0;

        /// <summary>"baja", o vacío: el color nunca va solo.</summary>
        public string LowWord { get; }
    }
}
