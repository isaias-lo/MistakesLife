using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Cómo se ve la calle de una comuna en la escena del barrio (D7a-5d): qué casas y edificios hay
    /// en tu vereda, qué hay al frente y cuántos árboles. Son ids de modelos 3D (los mismos de
    /// <c>tools/blender/modelos/</c>); la pantalla los pone en fila. Al mudarte cambia la calle.
    /// </summary>
    public sealed class CommuneStreetDefinition
    {
        /// <summary>Tope de árboles en la vereda.</summary>
        public const int MaxTrees = 5;

        /// <summary>Las casas y edificios de tu vereda, de izquierda a derecha (ids de modelos).</summary>
        [JsonProperty("casas")]
        public List<string> Houses { get; set; } = new List<string>();

        /// <summary>Cuál de <see cref="Houses"/> es la tuya, contando desde 0. Si arriendas una vivienda con aviso, ahí va la tuya.</summary>
        [JsonProperty("tu_casa")]
        public int PlayerHouse { get; set; }

        /// <summary>Lo que hay en la vereda del frente, después del colegio, de izquierda a derecha (almacén, feria, plaza, metro, mall).</summary>
        [JsonProperty("al_frente")]
        public List<string> Front { get; set; } = new List<string>();

        /// <summary>Cuántos árboles hay en la vereda (0 a <see cref="MaxTrees"/>).</summary>
        [JsonProperty("arboles")]
        public int Trees { get; set; } = 3;

        /// <summary>Si la calle tiene ciclovía.</summary>
        [JsonProperty("ciclovia")]
        public bool BikeLane { get; set; }

        /// <summary>Lo que se ve al fondo, detrás de las casas (la cordillera), o null.</summary>
        [JsonProperty("fondo")]
        public string? Backdrop { get; set; }
    }
}
