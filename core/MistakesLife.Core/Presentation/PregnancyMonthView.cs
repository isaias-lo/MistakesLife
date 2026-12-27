namespace MistakesLife.Core.Presentation
{
    /// <summary>Un mes del embarazo en la tira de "Tu embarazo" (D8-5c, boceto E).</summary>
    public sealed class PregnancyMonthView
    {
        public PregnancyMonthView(int month, string icon, string title, string word, bool done, bool now)
        {
            Month = month;
            Icon = icon;
            Title = title;
            Word = word;
            Done = done;
            Now = now;
        }

        /// <summary>De 1 a 9.</summary>
        public int Month { get; }

        public string Icon { get; }

        /// <summary>"Mes 5".</summary>
        public string Title { get; }

        /// <summary>Lo que toca ese mes: "Ecografía", "Control".</summary>
        public string Word { get; }

        public bool Done { get; }

        public bool Now { get; }
    }
}
