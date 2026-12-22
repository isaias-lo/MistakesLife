using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Las estadísticas fáciles de leer de un video tuyo (MiTubo parte 3, boceto v3).</summary>
    public sealed class MiTuboStatsView
    {
        /// <summary>Las vistas, con su cifra corta ("1.284", "34 mil").</summary>
        public string Views { get; set; } = string.Empty;

        /// <summary>"▲ 2,3 × lo normal", "▼ la mitad de lo normal" o "Tu primer video".</summary>
        public string VersusNormal { get; set; } = string.Empty;

        /// <summary>Si le va mejor que lo normal (verde) o peor (rojo); null si no hay con qué comparar.</summary>
        public bool? Better { get; set; }

        /// <summary>Las horas que lo vio la gente ("12 h").</summary>
        public string Hours { get; set; } = string.Empty;

        /// <summary>"Tu canal: 140 de 4.000 h en el año".</summary>
        public string HoursGoal { get; set; } = string.Empty;

        /// <summary>"+58".</summary>
        public string SubscribersGained { get; set; } = string.Empty;

        /// <summary>"–3 se fueron", o vacío.</summary>
        public string SubscribersLost { get; set; } = string.Empty;

        /// <summary>Lo que ganó, o por qué todavía no gana ("Desde los 18 y 1.000 suscriptores").</summary>
        public string Earned { get; set; } = string.Empty;

        /// <summary>Si todavía no puede ganar (la caja se ve apagada con su requisito).</summary>
        public bool EarnedLocked { get; set; }

        /// <summary>De cada 100 a las que se lo mostraron, cuántas entraron (para pintar los 100 puntos).</summary>
        public int ClickDots { get; set; }

        /// <summary>"7 de cada 100 entraron. Lo normal está entre 2 y 10".</summary>
        public string ClickText { get; set; } = string.Empty;

        /// <summary>Once puntos de la curva de cuánta gente sigue viendo (1 = todos).</summary>
        public IReadOnlyList<double> Curve { get; set; } = new List<double>();

        /// <summary>En qué punto de la curva se fue más gente.</summary>
        public int DropAt { get; set; }

        /// <summary>"Aquí se fue más gente: al principio".</summary>
        public string DropText { get; set; } = string.Empty;

        /// <summary>"Se quedan 42 de cada 100 hasta el final".</summary>
        public string KeepText { get; set; } = string.Empty;

        /// <summary>De dónde llegaron.</summary>
        public IReadOnlyList<MiTuboShareView> Sources { get; set; } = new List<MiTuboShareView>();

        /// <summary>Las vistas de tus últimos videos (hasta 10, del más viejo al más nuevo).</summary>
        public IReadOnlyList<int> Last { get; set; } = new List<int>();

        /// <summary>Cuál de <see cref="Last"/> es este video.</summary>
        public int LastCurrent { get; set; }

        /// <summary>Cuál de <see cref="Last"/> es el mejor.</summary>
        public int LastBest { get; set; }

        /// <summary>Quiénes lo ven, por edad.</summary>
        public IReadOnlyList<MiTuboShareView> Ages { get; set; } = new List<MiTuboShareView>();

        /// <summary>"Cifras estimadas por el juego".</summary>
        public string Note { get; set; } = string.Empty;
    }
}
