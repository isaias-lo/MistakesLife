#nullable enable

using MistakesLife.Core.Presentation;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// La luz de cada estación (D16b, idea 3 de Animal Crossing): el sol alto y claro del verano, bajo y
    /// dorado en otoño, pálido y con sombras largas en invierno. Las alturas siguen las reales del sol de
    /// mediodía en Santiago y Buenos Aires (cerca de 80° en enero y 33° en junio), con el verano un poco
    /// más bajo para que las cosas todavía tengan sombra.
    /// </summary>
    public readonly struct SeasonLight
    {
        private SeasonLight(Color sky, Color sun, float strength, float height, Color ambient)
        {
            Sky = sky;
            Sun = sun;
            Strength = strength;
            Height = height;
            Ambient = ambient;
        }

        public Color Sky { get; }

        public Color Sun { get; }

        /// <summary>La fuerza del sol en un día despejado.</summary>
        public float Strength { get; }

        /// <summary>A cuántos grados sobre el horizonte está el sol.</summary>
        public float Height { get; }

        /// <summary>La luz pareja que llega a las sombras.</summary>
        public Color Ambient { get; }

        public static SeasonLight Of(Season season) => season switch
        {
            Season.Summer => new SeasonLight(new Color(0.70f, 0.87f, 0.97f), new Color(1f, 0.96f, 0.86f), 0.86f, 64f, new Color(0.43f, 0.43f, 0.44f)),
            Season.Autumn => new SeasonLight(new Color(0.93f, 0.87f, 0.77f), new Color(1f, 0.84f, 0.64f), 0.76f, 42f, new Color(0.43f, 0.40f, 0.40f)),
            Season.Winter => new SeasonLight(new Color(0.75f, 0.80f, 0.85f), new Color(0.86f, 0.92f, 1f), 0.58f, 33f, new Color(0.42f, 0.44f, 0.50f)),
            _ => new SeasonLight(new Color(0.80f, 0.91f, 0.91f), new Color(1f, 0.97f, 0.90f), 0.78f, 54f, new Color(0.42f, 0.43f, 0.43f)),
        };
    }
}
