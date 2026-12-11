using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace MistakesLife.Core.Life
{
    /// <summary>
    /// Tu firma (idea 34, aprobada por Isaias el 06-12-2026): la trazas una vez y queda dibujada en
    /// cada papel que se firma de tu carpeta. Siempre se puede tocar "Firmar" en vez de dibujar: entonces
    /// va tu nombre escrito a mano. Los trazos se guardan como puntos de 0 a 1000 dentro del recuadro:
    /// "x,y;x,y|x,y;x,y" (un trazo por cada vez que levantaste el dedo).
    /// </summary>
    public static class SignatureRules
    {
        /// <summary>Lo más fino que se guarda un trazo.</summary>
        public const int Scale = 1000;

        /// <summary>Cuántos puntos se guardan como mucho, para que la firma no agrande la partida.</summary>
        public const int MaxPoints = 400;

        /// <summary>Con menos puntos que estos no es una firma (un toque sin querer).</summary>
        public const int MinPoints = 6;

        /// <summary>Los papeles que llevan tu firma.</summary>
        public static readonly string[] SignedKinds = { PaperRules.Contract, PaperRules.Severance, PaperRules.Lease, PaperRules.Deed, PaperRules.RentDemand };

        /// <summary>
        /// Escribe los trazos (cada punto de 0 a 1 dentro del recuadro) como texto para guardar. Quita
        /// los puntos de más parejo en todos los trazos. Devuelve null si no alcanza a ser una firma.
        /// </summary>
        public static string? Encode(IReadOnlyList<IReadOnlyList<(float X, float Y)>> strokes)
        {
            int total = strokes.Sum(s => s.Count);
            if (total < MinPoints)
            {
                return null;
            }

            int step = (int)Math.Ceiling(total / (double)MaxPoints);
            var text = new StringBuilder();
            foreach (IReadOnlyList<(float X, float Y)> stroke in strokes.Where(s => s.Count > 0))
            {
                if (text.Length > 0)
                {
                    text.Append('|');
                }

                for (int i = 0; i < stroke.Count; i++)
                {
                    // Cada trazo guarda siempre su primer y su último punto.
                    if (i % step != 0 && i != stroke.Count - 1)
                    {
                        continue;
                    }

                    if (text.Length > 0 && text[text.Length - 1] != '|')
                    {
                        text.Append(';');
                    }

                    text.Append(Point(stroke[i].X)).Append(',').Append(Point(stroke[i].Y));
                }
            }

            return text.ToString();
        }

        /// <summary>Lee los trazos guardados (cada punto de 0 a 1). Vacío si la firma es "con tu nombre" o no hay.</summary>
        public static IReadOnlyList<IReadOnlyList<(float X, float Y)>> Decode(string? signature)
        {
            var strokes = new List<IReadOnlyList<(float X, float Y)>>();
            if (string.IsNullOrEmpty(signature))
            {
                return strokes;
            }

            foreach (string stroke in signature!.Split('|'))
            {
                var points = new List<(float X, float Y)>();
                foreach (string point in stroke.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] xy = point.Split(',');
                    if (xy.Length == 2
                        && int.TryParse(xy[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int x)
                        && int.TryParse(xy[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int y))
                    {
                        points.Add((x / (float)Scale, y / (float)Scale));
                    }
                }

                if (points.Count > 0)
                {
                    strokes.Add(points);
                }
            }

            return strokes;
        }

        private static string Point(float value) =>
            ((int)Math.Round(Math.Max(0f, Math.Min(1f, value)) * Scale)).ToString(CultureInfo.InvariantCulture);
    }
}
