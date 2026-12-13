namespace MistakesLife.Core.Presentation
{
    /// <summary>Una línea de la cartola del cierre de la tanda (P4g-2): el mes y lo que pasó.</summary>
    public sealed class BatchLineView
    {
        public BatchLineView(string month, string text)
        {
            Month = month;
            Text = text;
        }

        /// <summary>El mes en que pasó ("junio").</summary>
        public string Month { get; }

        /// <summary>Lo que elegiste, o el momento que ya no corría.</summary>
        public string Text { get; }
    }
}
