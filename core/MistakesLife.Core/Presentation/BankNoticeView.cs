namespace MistakesLife.Core.Presentation
{
    /// <summary>Un aviso del banco guardado en la app del banco del celular: lo que te llegó y cuándo.</summary>
    public sealed class BankNoticeView
    {
        public BankNoticeView(string text, string dateLabel, bool isNew)
        {
            Text = text;
            DateLabel = dateLabel;
            IsNew = isNew;
        }

        /// <summary>"Recibiste un depósito de $1.822.161: Remuneración · Ruta Binaria."</summary>
        public string Text { get; }

        /// <summary>"1 de enero".</summary>
        public string DateLabel { get; }

        /// <summary>Si todavía no lo habías mirado en la app.</summary>
        public bool IsNew { get; }
    }
}
