using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// El expediente de una licencia médica, ya traducido (D8-2b, boceto D): el papel con su folio,
    /// el timbre con su estado en palabras, los días, quién paga y cuánto, y lo que te protege.
    /// Mientras dura, también la franja de la vida (boceto C): "Con licencia hasta julio" (en meses, no en días).
    /// </summary>
    public sealed class SickLeaveView
    {
        public SickLeaveView(string title, string subtitle, string stamp, string stampTone, IReadOnlyList<MedicalLineView> lines,
            string band, string bandNote, string summary)
        {
            Title = title;
            Subtitle = subtitle;
            Stamp = stamp;
            StampTone = stampTone;
            Lines = lines;
            Band = band;
            BandNote = bandNote;
            Summary = summary;
        }

        /// <summary>"Expediente de licencia".</summary>
        public string Title { get; }

        /// <summary>"Folio 48211907 · Fonasa (COMPIN)".</summary>
        public string Subtitle { get; }

        /// <summary>El timbre: "Autorizada", "Rechazada", "En trámite", "Reclamada" o "Sin subsidio".</summary>
        public string Stamp { get; }

        /// <summary>El tono del timbre: <see cref="MedicalLineView.ToneBad"/>, <see cref="MedicalLineView.ToneGood"/> o <see cref="MedicalLineView.ToneNeutral"/>.</summary>
        public string StampTone { get; }

        /// <summary>Días, fechas, causa, quién paga, cuánto, tu pega y el reclamo, cada uno con su marca en palabras.</summary>
        public IReadOnlyList<MedicalLineView> Lines { get; }

        /// <summary>"Con licencia hasta julio" (en meses, no en días) mientras dura; vacío si ya terminó.</summary>
        public string Band { get; }

        /// <summary>"No vas a la pega: vuelves en julio." (vacío si ya terminó).</summary>
        public string BandNote { get; }

        /// <summary>La línea corta para la fila de Salud: "Autorizada · Fonasa (COMPIN) paga el subsidio".</summary>
        public string Summary { get; }
    }
}
