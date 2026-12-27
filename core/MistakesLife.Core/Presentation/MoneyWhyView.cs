using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// "En qué se fue" (punto 4 aprobado por Isaias el 27-12-2026): lo que entró y salió desde la última vez que
    /// avanzaste, para la pastilla de tu plata y su ventanita.
    /// </summary>
    public sealed class MoneyWhyView
    {
        public MoneyWhyView(string change, bool good, string title, string subtitle, IReadOnlyList<WhyLineView> lines, string note)
        {
            Change = change;
            Good = good;
            Title = title;
            Subtitle = subtitle;
            Lines = lines;
            Note = note;
        }

        /// <summary>"▼ $86.400" o "▲ $120.000": va bajo tu plata.</summary>
        public string Change { get; }

        public bool Good { get; }

        /// <summary>"Se fueron $86.400" o "Te quedaron $120.000 más".</summary>
        public string Title { get; }

        /// <summary>"Este mes salió más de lo que entró".</summary>
        public string Subtitle { get; }

        /// <summary>Primero lo que entró y después lo que salió, de lo más grande a lo más chico.</summary>
        public IReadOnlyList<WhyLineView> Lines { get; }

        /// <summary>"Lo distinto esta vez: el arreglo del calefont", o vacío si todo fue como siempre.</summary>
        public string Note { get; }
    }
}
