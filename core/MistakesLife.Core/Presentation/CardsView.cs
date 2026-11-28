using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Las tarjetas de crédito de tu banco (D6-2c), dentro de la pestaña "Crédito": la que tienes
    /// (si tienes una) y las que da tu banco, cada una con lo que pide y si te la daría.
    /// </summary>
    public sealed class CardsView
    {
        public CardsView(string currentLabel, IReadOnlyList<CardOfferView> cards)
        {
            CurrentLabel = currentLabel;
            Cards = cards;
        }

        /// <summary>"Tienes la tarjeta Gold, con un cupo de $1.600.000." o "No tienes tarjeta de crédito."</summary>
        public string CurrentLabel { get; }

        /// <summary>Las tarjetas que da tu banco, de la más simple a la más alta.</summary>
        public IReadOnlyList<CardOfferView> Cards { get; }
    }
}
