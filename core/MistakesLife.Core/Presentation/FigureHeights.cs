using System;
using MistakesLife.Core.Randomness;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La estatura con que se dibuja a una persona en la escena 3D, según su edad y su sexo.
    /// Los niños siguen las curvas de crecimiento de la OMS (mediana); los adultos, la estatura
    /// promedio de Chile (Encuesta Nacional de Salud 2016-2017: 1,71 m hombres y 1,59 m mujeres).
    /// Cada persona es un poco más alta o más baja (hasta 6 cm de adulta), siempre igual.
    /// Desde los 60 se pierde un poco de estatura, como en la vida real.
    /// </summary>
    public static class FigureHeights
    {
        /// <summary>Edad y estatura en metros (mediana OMS hasta los 18).</summary>
        private static readonly (int Age, double Girl, double Boy)[] ByAge =
        {
            (0, 0.50, 0.50),
            (1, 0.74, 0.76),
            (2, 0.86, 0.88),
            (3, 0.95, 0.96),
            (4, 1.03, 1.03),
            (5, 1.09, 1.10),
            (6, 1.15, 1.16),
            (8, 1.28, 1.28),
            (10, 1.38, 1.38),
            (12, 1.51, 1.49),
            (14, 1.59, 1.63),
            (16, 1.60, 1.70),
            (18, 1.59, 1.71),
        };

        /// <summary>Lo más que se aleja un adulto del promedio, arriba o abajo.</summary>
        public const double AdultSpread = 0.06;

        /// <summary>Estatura en metros de la persona <paramref name="id"/> a esta edad.</summary>
        public static double Height(int id, int ageInYears, bool isFemale)
        {
            int age = Math.Max(0, ageInYears);
            double height = Table(Math.Min(age, 18), isFemale);
            if (age > 60)
            {
                height -= Math.Min(0.05, (age - 60) * 0.0015);
            }

            // Cuánto más alta o baja es esta persona: crece con la edad hasta los 18.
            double own = (new GameRandom(GameRandom.StableHash("estatura." + id)).NextDouble() * 2) - 1;
            double grown = Math.Min(1.0, age / 18.0);
            return height + (own * AdultSpread * grown);
        }

        private static double Table(int age, bool isFemale)
        {
            for (int i = 1; i < ByAge.Length; i++)
            {
                (int to, double girl, double boy) = ByAge[i];
                (int from, double girlBefore, double boyBefore) = ByAge[i - 1];
                if (age <= to)
                {
                    double t = (age - from) / (double)(to - from);
                    double before = isFemale ? girlBefore : boyBefore;
                    double after = isFemale ? girl : boy;
                    return before + ((after - before) * t);
                }
            }

            return isFemale ? ByAge[ByAge.Length - 1].Girl : ByAge[ByAge.Length - 1].Boy;
        }
    }
}
