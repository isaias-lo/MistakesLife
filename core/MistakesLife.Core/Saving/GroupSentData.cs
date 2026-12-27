namespace MistakesLife.Core.Saving
{
    /// <summary>Cuántas veces llegó un mensaje al grupo de la familia y cuándo (desde la versión 129).</summary>
    internal sealed class GroupSentData
    {
        public string Id { get; set; } = string.Empty;

        public int Times { get; set; }

        public int LastWeek { get; set; }
    }
}
