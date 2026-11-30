namespace MistakesLife.Core.Presentation
{
    /// <summary>Una línea de las cuentas de un aviso de venta: "Te prestan" y "UF 1.896" (D7b-1a).</summary>
    public sealed class HomeSaleLineView
    {
        public HomeSaleLineView(string label, string value)
        {
            Label = label;
            Value = value;
        }

        public string Label { get; }

        public string Value { get; }
    }
}
