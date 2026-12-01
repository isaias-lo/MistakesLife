using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Alguien de tu familia a quien le puedes pedir ayuda para el pie (D7b-1c2), con lo que te
    /// contestó dicho en palabras.
    /// </summary>
    public sealed class HomeHelpView
    {
        public HomeHelpView(int personId, string name, string state, string statusLabel, bool canAsk)
        {
            PersonId = personId;
            Name = name;
            State = state;
            StatusLabel = statusLabel;
            CanAsk = canAsk;
        }

        /// <summary>Para pedirle con <see cref="LifePresenter.AskFamilyForDownPayment"/>.</summary>
        public int PersonId { get; }

        /// <summary>"Tu mamá, Carmen".</summary>
        public string Name { get; }

        /// <summary>"sin_pedir", "pensando", "ayudo" o "no_pudo" (con "no_pudo" le puedes pedir otra vez, menos).</summary>
        public string State { get; }

        /// <summary>Lo que pasa, en palabras: "Lo está pensando", "Te dio $3.000.000".</summary>
        public string StatusLabel { get; }

        /// <summary>Si le puedes pedir ahora.</summary>
        public bool CanAsk { get; }

        /// <summary>Cuánto le puedes pedir, lo eliges tú: todo lo que falta, la mitad o un cuarto. Vacío si no le puedes pedir.</summary>
        public IReadOnlyList<HomeHelpAskView> Asks { get; set; } = new List<HomeHelpAskView>();
    }
}
