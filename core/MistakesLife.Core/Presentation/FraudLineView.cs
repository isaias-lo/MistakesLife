namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una cosa que hicieron con tu celular robado (D8-E2c): por qué app entraron (su logo), qué
    /// hicieron y cuánto se llevaron.
    /// </summary>
    public sealed class FraudLineView
    {
        public FraudLineView(string logoId, string title, string detail, string amount)
        {
            LogoId = logoId;
            Title = title;
            Detail = detail;
            Amount = amount;
        }

        /// <summary>El logo de la app por donde entraron: el id de tu banco, "mercado" o "mensajito".</summary>
        public string LogoId { get; }

        /// <summary>"Transferencia a una cuenta que no conoces".</summary>
        public string Title { get; }

        /// <summary>"Desde la app de tu banco".</summary>
        public string Detail { get; }

        /// <summary>"-$480.000".</summary>
        public string Amount { get; }
    }
}
