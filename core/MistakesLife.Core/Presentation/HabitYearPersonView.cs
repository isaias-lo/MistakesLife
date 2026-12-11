namespace MistakesLife.Core.Presentation
{
    /// <summary>Una fila de "Tu año por costumbre" (idea 41): con quién y cuántas veces.</summary>
    public sealed class HabitYearPersonView
    {
        public HabitYearPersonView(int personId, string name, int times, string timesLabel)
        {
            PersonId = personId;
            Name = name;
            Times = times;
            TimesLabel = timesLabel;
        }

        /// <summary>La persona (para su foto carnet); tu propio id si fue sin nadie.</summary>
        public int PersonId { get; }

        /// <summary>"Con Sebastián" o "Tú solo".</summary>
        public string Name { get; }

        /// <summary>Cuántas veces.</summary>
        public int Times { get; }

        /// <summary>"5 veces".</summary>
        public string TimesLabel { get; }
    }
}
