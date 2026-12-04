namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Cuánto cambió un precio, listo para mostrar sin depender del color: la flecha, el
    /// porcentaje y la palabra ("▲ 1,2 % sube").
    /// </summary>
    public sealed class MercadoChangeView
    {
        public MercadoChangeView(double value, string label)
        {
            Value = value;
            Label = label;
        }

        /// <summary>El cambio (0.012 = subió 1,2 %).</summary>
        public double Value { get; }

        /// <summary>"▲ 1,2 % sube", "▼ 0,8 % baja" o "= 0 % igual".</summary>
        public string Label { get; }

        /// <summary>1 si sube, -1 si baja, 0 si queda igual (para elegir el color, que nunca va solo).</summary>
        public int Sign => Value > 0.00005 ? 1 : Value < -0.00005 ? -1 : 0;
    }
}
