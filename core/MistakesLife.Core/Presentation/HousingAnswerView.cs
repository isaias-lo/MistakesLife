namespace MistakesLife.Core.Presentation
{
    /// <summary>Lo que te contestan al postular a un aviso o al pedirle a alguien que viva contigo (D7a-3).</summary>
    public sealed class HousingAnswerView
    {
        public HousingAnswerView(bool done, string title, string message)
        {
            Done = done;
            Title = title;
            Message = message;
        }

        /// <summary>Si salió (te lo arriendan, se viene a vivir contigo).</summary>
        public bool Done { get; }

        /// <summary>"Te lo arriendan" o "No te lo arriendan".</summary>
        public string Title { get; }

        /// <summary>Qué pagaste y cuándo te mudas, o el motivo.</summary>
        public string Message { get; }
    }
}
