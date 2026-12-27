using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using MistakesLife.Core.Content;
using Newtonsoft.Json;

namespace MistakesLife.Translation
{
    /// <summary>
    /// Herramienta de traducción (P5). Uso:
    ///   dotnet run --project tools/MistakesLife.Translation                       → informe de en y pt
    ///   dotnet run --project tools/MistakesLife.Translation -- informe en pt fr  → informe de esos idiomas
    ///   dotnet run --project tools/MistakesLife.Translation -- faltan en --capa pantallas --out faltan.json
    ///       → los textos en español que faltan en inglés (clave → texto), para traducirlos
    /// Opcional: --packs carpeta.
    /// </summary>
    public static class Program
    {
        /// <summary>Los idiomas acordados para el lanzamiento además del español (decisión 4).</summary>
        private static readonly string[] LaunchLanguages = { "en", "pt" };

        public static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            string? packs = null;
            string? output = null;
            string? layerName = null;
            var words = new List<string>();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--packs" && i + 1 < args.Length)
                {
                    packs = args[++i];
                }
                else if (args[i] == "--out" && i + 1 < args.Length)
                {
                    output = args[++i];
                }
                else if (args[i] == "--capa" && i + 1 < args.Length)
                {
                    layerName = args[++i];
                }
                else
                {
                    words.Add(args[i]);
                }
            }

            packs ??= FindPacks(Environment.CurrentDirectory) ?? FindPacks(AppContext.BaseDirectory);
            if (packs == null)
            {
                Console.Error.WriteLine("No encontré la carpeta packs/. Usa --packs.");
                return 1;
            }

            ContentDatabase content;
            try
            {
                content = PackLoader.LoadAll(packs);
            }
            catch (ContentLoadException ex)
            {
                Console.Error.WriteLine(ex.Message);
                return 1;
            }

            string command = words.Count > 0 ? words[0] : "informe";
            List<string> languages = words.Skip(1).ToList();
            if (command == "faltan")
            {
                if (languages.Count != 1)
                {
                    Console.Error.WriteLine("Uso: faltan <idioma> [--capa pantallas|vida|preguntas] [--out archivo.json]");
                    return 1;
                }

                TextLayer? layer = null;
                if (layerName != null)
                {
                    layer = TextLayers.Parse(layerName);
                    if (layer == null)
                    {
                        Console.Error.WriteLine($"No existe la capa '{layerName}': usa pantallas, vida o preguntas.");
                        return 1;
                    }
                }

                string json = Missing(content, languages[0], layer);
                Write(json, output);
                return 0;
            }

            if (command != "informe")
            {
                Console.Error.WriteLine($"No conozco '{command}': usa informe o faltan.");
                return 1;
            }

            Write(Report(content, languages.Count > 0 ? languages : LaunchLanguages.ToList()), output);
            return 0;
        }

        /// <summary>El informe en Markdown: por idioma y capa, cuánto está traducido y cuántas palabras faltan.</summary>
        private static string Report(ContentDatabase content, IReadOnlyList<string> languages)
        {
            var text = new StringBuilder();
            text.AppendLine("# Informe de traducción");
            text.AppendLine();
            text.AppendLine("| Idioma | Capa | Textos traducidos | % | Palabras en español | Palabras que faltan |");
            text.AppendLine("|---|---|---|---|---|---|");
            foreach (string language in languages)
            {
                TranslationCoverage coverage = TranslationCoverage.Measure(content, language);
                foreach (LayerCoverage layer in coverage.Layers)
                {
                    text.AppendLine($"| {language} | {TextLayers.Name(layer.Layer)} | {Number(layer.Translated)} de {Number(layer.Keys)} | {Percent(layer.Share)} | {Number(layer.Words)} | {Number(layer.MissingWords)} |");
                }
            }

            text.AppendLine();
            IReadOnlyList<string> ready = LanguageChoice.Ready(content);
            text.AppendLine($"Idiomas que se ofrecen al jugador (cada capa con al menos {TranslationCoverage.ReadyShare * 100:0} %): {string.Join(", ", ready)}.");
            return text.ToString();
        }

        /// <summary>Los textos que faltan en un idioma, en español, como un JSON clave → texto listo para traducir.</summary>
        private static string Missing(ContentDatabase content, string language, TextLayer? layer)
        {
            IReadOnlyDictionary<string, string> spanish = content.TextsOf(ContentDatabase.BaseLanguage);
            var missing = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (string key in TranslationCoverage.Measure(content, language).Missing)
            {
                if (layer == null || TextLayers.Of(key) == layer)
                {
                    missing[key] = spanish[key];
                }
            }

            return JsonConvert.SerializeObject(missing, Formatting.Indented);
        }

        /// <summary>Un número con punto de miles, como se escribe en Chile (1.636).</summary>
        private static string Number(int value) => value.ToString("N0", CultureInfo.InvariantCulture).Replace(',', '.');

        private static string Percent(double share) => (share * 100).ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',') + " %";

        private static void Write(string text, string? output)
        {
            if (output == null)
            {
                Console.WriteLine(text);
                return;
            }

            File.WriteAllText(output, text);
            Console.WriteLine($"Escrito en {output}");
        }

        private static string? FindPacks(string start)
        {
            string? dir = start;
            while (dir != null)
            {
                string candidate = Path.Combine(dir, "packs");
                if (Directory.Exists(candidate))
                {
                    return candidate;
                }

                dir = Path.GetDirectoryName(dir);
            }

            return null;
        }
    }
}
