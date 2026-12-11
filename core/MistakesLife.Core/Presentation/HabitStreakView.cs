namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La racha de tu costumbre con una persona (idea 38, de Duolingo y Habitica, aprobada por Isaias el
    /// 10-12-2026): cuántas veces seguidas tu costumbre hizo lo mismo con ella. Se rompe cuando decides tú
    /// o cuando la costumbre hace otra cosa.
    /// </summary>
    public sealed class HabitStreakView
    {
        public HabitStreakView(int times, string label, string choice)
        {
            Times = times;
            Label = label;
            Choice = choice;
        }

        /// <summary>Cuántas veces seguidas.</summary>
        public int Times { get; }

        /// <summary>"4 veces seguidas" o "3 años seguidos".</summary>
        public string Label { get; }

        /// <summary>Lo que hace la costumbre ("Le cambias el domingo a Sebastián.").</summary>
        public string Choice { get; }
    }
}
