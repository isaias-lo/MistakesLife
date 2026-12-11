namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un comprobante de transferencia que llega como foto en el chat (D8-E2c, idea 56: tu mamá te
    /// manda el comprobante de lo que le pidieron desde tu celular robado).
    /// </summary>
    public sealed class ChatReceiptView
    {
        public ChatReceiptView(string amount, string detail)
        {
            Amount = amount;
            Detail = detail;
        }

        /// <summary>"$150.000".</summary>
        public string Amount { get; }

        /// <summary>"A una cuenta que no es tuya".</summary>
        public string Detail { get; }
    }
}
