namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una de tus costumbres (idea 39, de las instrucciones al asistente de Football Manager, aprobada por
    /// Isaias el 10-12-2026): un momento de rutina que la costumbre decide por ti, lo que hace, cuántas
    /// veces y si ahora lo decides tú.
    /// </summary>
    public sealed class HabitItemView
    {
        public HabitItemView(string eventId, string choice, string timesLabel, string lastLabel, int? personId, bool decideYourself)
        {
            EventId = eventId;
            Choice = choice;
            TimesLabel = timesLabel;
            LastLabel = lastLabel;
            PersonId = personId;
            DecideYourself = decideYourself;
        }

        /// <summary>El momento (para "Decido yo desde ahora").</summary>
        public string EventId { get; }

        /// <summary>Lo que hace tu costumbre, o lo que elegiste la última vez ("Le propones ir a comer afuera.").</summary>
        public string Choice { get; }

        /// <summary>"5 veces por costumbre"; vacío si la costumbre todavía no lo decidió.</summary>
        public string TimesLabel { get; }

        /// <summary>"La última vez: marzo de 2063".</summary>
        public string LastLabel { get; }

        /// <summary>Con quién pasa (para su foto carnet); tu propio id si pasa sin nadie.</summary>
        public int? PersonId { get; }

        /// <summary>Si dijiste "Decido yo desde ahora": la costumbre ya no lo toma y te detiene.</summary>
        public bool DecideYourself { get; }
    }
}
