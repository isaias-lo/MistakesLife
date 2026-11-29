using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Con quién vivir (D7a-3): tus roomies, tu gente que podría venirse y el aviso de "busco roomie".</summary>
    public sealed class RoommatesView
    {
        public RoommatesView(string title, string roomLabel, string shareLabel, IReadOnlyList<RoommateRowView> current, IReadOnlyList<RoommateRowView> candidates, IReadOnlyList<RoommateRowView> applicants, bool canPostAd, string adNote, string shareAmount)
        {
            ShareAmount = shareAmount;
            Title = title;
            RoomLabel = roomLabel;
            ShareLabel = shareLabel;
            Current = current;
            Candidates = candidates;
            Applicants = applicants;
            CanPostAd = canPostAd;
            AdNote = adNote;
        }

        /// <summary>"Depto de 2 dormitorios · Maipú".</summary>
        public string Title { get; }

        /// <summary>"Queda 1 pieza libre" o "No queda pieza libre".</summary>
        public string RoomLabel { get; }

        /// <summary>"Tu parte: $260.000 al mes".</summary>
        public string ShareLabel { get; }

        /// <summary>Quienes ya viven contigo.</summary>
        public IReadOnlyList<RoommateRowView> Current { get; }

        /// <summary>Tu gente que podría venirse, de quien más te quiere a quien menos.</summary>
        public IReadOnlyList<RoommateRowView> Candidates { get; }

        /// <summary>Quienes respondieron tu aviso.</summary>
        public IReadOnlyList<RoommateRowView> Applicants { get; }

        /// <summary>Si puedes publicar "busco roomie" ahora.</summary>
        public bool CanPostAd { get; }

        /// <summary>"En unas semanas te escribe gente por Mensajito..." o "Publicaste tu aviso: esperas respuestas".</summary>
        public string AdNote { get; }

        /// <summary>Tu parte al mes, solo el monto: "$260.000" (el número grande de la pantalla).</summary>
        public string ShareAmount { get; }
    }
}
