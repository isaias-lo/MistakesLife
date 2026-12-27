namespace MistakesLife.Core.Devices
{
    /// <summary>Cuántas veces llegó un mensaje al grupo de la familia y cuándo fue la última, para no repetirlo.</summary>
    public sealed class GroupSent
    {
        public GroupSent(int times, int lastWeek)
        {
            Times = times;
            LastWeek = lastWeek;
        }

        public int Times { get; }

        public int LastWeek { get; }
    }
}
