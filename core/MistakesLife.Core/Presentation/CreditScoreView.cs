using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Tu puntaje en el banco (D6-2a): el número, su frase y lo que lo mueve en tu vida.</summary>
    public sealed class CreditScoreView
    {
        public CreditScoreView(int score, int max, string phrase, int band, IReadOnlyList<CreditFactorView> factors, string yearLabel, string registryMessage)
        {
            Score = score;
            Max = max;
            Phrase = phrase;
            Band = band;
            Factors = factors;
            YearLabel = yearLabel;
            RegistryMessage = registryMessage;
        }

        /// <summary>De 1 a <see cref="Max"/>.</summary>
        public int Score { get; }

        /// <summary>999 en Chile.</summary>
        public int Max { get; }

        /// <summary>"Buen pagador".</summary>
        public string Phrase { get; }

        /// <summary>En qué tramo está, desde 0 (el más bajo): para el color.</summary>
        public int Band { get; }

        /// <summary>Lo que lo mueve: pagar a tiempo, lo que debes, el tiempo con cuenta y el registro de morosos.</summary>
        public IReadOnlyList<CreditFactorView> Factors { get; }

        /// <summary>"El año pasado tenías 655 · subió 57", o cómo se arma si todavía no pasa un año.</summary>
        public string YearLabel { get; }

        /// <summary>Si estás en el registro de morosos: por qué deuda, desde cuándo y cuánto. Vacío si no.</summary>
        public string RegistryMessage { get; }

        /// <summary>Desde qué puntaje empieza cada tramo, del más bajo al más alto (en Chile 1, 400, 600 y 800): para el dial.</summary>
        public IReadOnlyList<int> BandStarts { get; set; } = new List<int>();

        /// <summary>La frase de cada tramo, en el mismo orden que <see cref="BandStarts"/>: el dial los escribe, no solo los pinta.</summary>
        public IReadOnlyList<string> BandPhrases { get; set; } = new List<string>();

        /// <summary>"Te faltan 186 puntos para Excelente pagador"; vacío si ya estás en el tramo más alto.</summary>
        public string NextLabel { get; set; } = string.Empty;

        /// <summary>Lo que cuesta atrasarse ("Atrasarte te baja hasta 60 puntos en un mes").</summary>
        public string LateCostLabel { get; set; } = string.Empty;

        /// <summary>Lo que tu puntaje ya te abre en tu banco y lo que todavía no.</summary>
        public IReadOnlyList<BankRequirementView> Opens { get; set; } = new List<BankRequirementView>();
    }
}
