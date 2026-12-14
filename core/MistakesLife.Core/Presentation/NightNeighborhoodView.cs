using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Tu barrio de noche (D8-E2d-4, idea 46 aprobada por Isaias el 14-12-2026): si desde que vives
    /// donde vives te robaron o asaltaron dos veces o más volviendo de noche, aparece en Dónde vives
    /// con dónde pasó, cuándo y lo que puedes hacer. No obliga a nada: es otra razón para pensar en
    /// cómo vuelves o en mudarte. Sale del diario cada vez; no se guarda.
    /// </summary>
    public sealed class NightNeighborhoodView
    {
        public NightNeighborhoodView(string tag, string heading, string summary, IReadOnlyList<string> incidents,
            string tipsTitle, IReadOnlyList<string> tips, YearPhotoView? photo)
        {
            Tag = tag;
            Heading = heading;
            Summary = summary;
            Incidents = incidents;
            TipsTitle = tipsTitle;
            Tips = tips;
            Photo = photo;
        }

        /// <summary>"▲ Tu barrio de noche": la marca de algo malo, con palabra y no solo color.</summary>
        public string Tag { get; }

        /// <summary>Dónde pasó la última vez y en qué comuna ("En el paradero · Puente Alto").</summary>
        public string Heading { get; }

        /// <summary>"Te pasó 2 veces volviendo de noche desde que vives aquí. La última: hace 3 meses."</summary>
        public string Summary { get; }

        /// <summary>Cada vez, con tu edad ("Asalto · 29 años"; la pantalla le pone la marca ▲), de la más antigua a la última.</summary>
        public IReadOnlyList<string> Incidents { get; }

        /// <summary>"Lo que puedes hacer".</summary>
        public string TipsTitle { get; }

        /// <summary>Lo que puedes hacer: volver de otra forma (con su precio de hoy) o mirar otro barrio.</summary>
        public IReadOnlyList<string> Tips { get; }

        /// <summary>El lugar de la última vez en 3D, contigo; null si ese lugar no tiene modelo.</summary>
        public YearPhotoView? Photo { get; }
    }
}
