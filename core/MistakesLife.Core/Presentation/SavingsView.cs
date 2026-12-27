using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Tu ahorro en el banco (D6-3c, bocetos D6-3 elegidos por Isaias el 28-11-2026): lo que tienes
    /// ahorrado, tus metas, dónde se puede guardar (los productos lado a lado) y cuánto del sueldo
    /// se aparta apenas llega. Todo sale de Economy.SavingsRules: nada se inventa al dibujar.
    /// </summary>
    public sealed class SavingsView
    {
        public SavingsView(string totalLabel, IReadOnlyList<SavingsGoalView> goals, IReadOnlyList<SavingsGoalKindView> newGoals, string exampleLabel, IReadOnlyList<SavingsProductView> products, IReadOnlyList<SavingsAsideView> asideOptions, string asideLabel, IReadOnlyList<string> asideGains, IReadOnlyList<string> asideLosses)
        {
            TotalLabel = totalLabel;
            Goals = goals;
            NewGoals = newGoals;
            ExampleLabel = exampleLabel;
            Products = products;
            AsideOptions = asideOptions;
            AsideLabel = asideLabel;
            AsideGains = asideGains;
            AsideLosses = asideLosses;
        }

        /// <summary>"Tienes ahorrado $1.330.000" o "Todavía no tienes nada ahorrado."</summary>
        public string TotalLabel { get; }

        /// <summary>"$9.200.000", o vacío si no tienes nada ahorrado.</summary>
        public string SavedLabel { get; set; } = string.Empty;

        /// <summary>"La diferencia es de $6.863 al año. Lo que de verdad cambia es si la puedes sacar en una emergencia."</summary>
        public string DifferenceLabel { get; set; } = string.Empty;

        /// <summary>Tus metas, en el orden en que las abriste.</summary>
        public IReadOnlyList<SavingsGoalView> Goals { get; }

        /// <summary>Las metas que todavía puedes abrir.</summary>
        public IReadOnlyList<SavingsGoalKindView> NewGoals { get; }

        /// <summary>"Si guardas $85.000 cada mes, en un año tienes:" (para comparar los productos).</summary>
        public string ExampleLabel { get; }

        /// <summary>Dónde se puede guardar, lado a lado.</summary>
        public IReadOnlyList<SavingsProductView> Products { get; }

        /// <summary>Cuánto del sueldo se puede apartar: Nada, 5 %, 10 %, 20 %.</summary>
        public IReadOnlyList<SavingsAsideView> AsideOptions { get; }

        /// <summary>Cuánto es lo apartado al mes y qué pasa si un mes no alcanza (o que hoy no tienes sueldo).</summary>
        public string AsideLabel { get; }

        /// <summary>Lo que ganas apartando (vacío si eliges nada).</summary>
        public IReadOnlyList<string> AsideGains { get; }

        /// <summary>Lo que pierdes apartando (vacío si eliges nada).</summary>
        public IReadOnlyList<string> AsideLosses { get; }
    }
}
