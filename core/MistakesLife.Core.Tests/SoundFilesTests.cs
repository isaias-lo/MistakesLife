using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// La música y los ambientes de Unity (D16b): si falta un archivo el juego no se cae, solo queda mudo,
    /// así que nadie lo notaría. Esta prueba lo nota.
    /// </summary>
    public class SoundFilesTests
    {
        private static readonly string Unity = Path.Combine(Path.GetDirectoryName(RepoPacks.Directory)!, "unity", "Assets", "MistakesLife");

        private static string Code => File.ReadAllText(Path.Combine(Unity, "Scripts", "SoundScape.cs"));

        [Fact]
        public void TodaMusicaLugarYDetalleQueSuena_TieneSuArchivo()
        {
            List<string> used = Regex.Matches(Code, "\"((?:musica|detalle)\\.[a-z_0-9]+)\"").Select(m => m.Groups[1].Value).ToList();
            List<string> places = Regex.Matches(Code, "(?:public|private) const string (\\w+) = \"([a-z_]+)\";").Select(m => m.Groups[2].Value).ToList();
            Assert.Equal(8, places.Count);
            Assert.Contains("musica.menu", used);

            foreach (string sound in used.Concat(places.Select(p => "ambiente." + p)).Distinct())
            {
                Assert.True(File.Exists(Path.Combine(Unity, "Resources", "Sonido", sound + ".ogg")),
                    sound + ".ogg no existe: ármalo con tools/sonido/armar_sonidos.py.");
            }
        }

        [Fact]
        public void TodaSalidaDelBarrio_TieneElegidoComoSuena()
        {
            // Las que no son del barrio (notaría, juzgado, comisión médica) son piezas calladas a propósito.
            string shapes = File.ReadAllText(Path.Combine(Unity, "Scripts", "OutingBuilder.cs"));
            string[] quiet = { "sala_reuniones", "notaria", "comision_medica", "psicologa", "juzgado", "sala_directorio" };
            foreach (string shape in Regex.Matches(shapes, "case \"([a-z_0-9]+)\":").Select(m => m.Groups[1].Value).Distinct().Except(quiet))
            {
                Assert.True(Code.Contains("\"" + shape + "\" =>"), "Falta decir en SoundScape.OfOuting cómo suena \"" + shape + "\".");
            }
        }
    }
}
