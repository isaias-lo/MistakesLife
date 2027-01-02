#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// De qué está hecha cada cosa (D16b, texturas): mira el nombre de los materiales de un modelo de Blender y les
    /// pone encima el dibujo de su superficie (veta, trama, estuco), sin cambiar su color. Qué nombre es qué
    /// superficie está en Resources/Superficies/nombres.txt; las imágenes las hace tools/blender/superficies.py.
    /// </summary>
    public static class Surfaces
    {
        private const string Folder = "Superficies/";
        private const string Painted = "pintado";
        private const string Plain = "liso";
        private const string Wood = "madera";
        private const string Leaves = "ramas";

        /// <summary>Con menos color que esto, una madera está pintada de blanco, crema o gris y no muestra la veta.</summary>
        private const float WoodColor = 0.22f;

        /// <summary>Cuánto quedan las manchas cuando el modelo ya trae su propio dibujo.</summary>
        private const float OverOwnDrawing = 0.5f;

        private static readonly int MainTex = Shader.PropertyToID("_MainTex");
        private static readonly int Glossiness = Shader.PropertyToID("_Glossiness");
        private static readonly int Metallic = Shader.PropertyToID("_Metallic");

        /// <summary>
        /// El material ya vestido de cada material de modelo, para que los objetos iguales lo compartan. Los muros de
        /// afuera se ensucian desde el suelo, así que se guardan por la altura del suelo (la calle o un estudio de fotos).
        /// </summary>
        private static readonly Dictionary<(Material, int), Material> Dressed = new Dictionary<(Material, int), Material>();

        private static Dictionary<string, Kind>? _kinds;
        private static Dictionary<string, Kind>? _byWord;
        private static Shader? _shader;
        private static Shader? _leafShader;

        /// <summary>Viste todos los materiales de un modelo recién puesto.</summary>
        public static void Dress(GameObject placed)
        {
            if (!Load())
            {
                return;
            }

            float floor = placed.transform.position.y;
            foreach (Renderer renderer in placed.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material? dressed = materials[i] == null ? null : Dress(materials[i], floor);
                    if (dressed != null && dressed != materials[i])
                    {
                        materials[i] = dressed;
                        changed = true;
                    }
                }

                if (changed)
                {
                    renderer.sharedMaterials = materials;
                }
            }
        }

        /// <summary>
        /// El material de una forma simple (un piso, un muro, la calle) según la primera palabra de su nombre, o null
        /// si esa palabra no está en la lista. Quien lo pide lo guarda y lo borra.
        /// </summary>
        public static Material? Make(string name, Color color)
        {
            if (!Load() || !_byWord!.TryGetValue(FirstWord(name), out Kind kind))
            {
                return null;
            }

            if (kind.Name == Wood && !ShowsGrain(color))
            {
                kind = _kinds![Painted];
            }

            return kind.Name == Plain || kind.Drawing == null ? null : Fill(new Material(_shader!) { name = kind.Name, color = color }, kind, 0.15f, 0f, false);
        }

        private static Material Fill(Material material, Kind kind, float gloss, float metal, bool drawn)
        {
            material.SetFloat(Glossiness, gloss);
            material.SetFloat(Metallic, metal);
            material.SetTexture("_Detail", kind.Drawing);
            material.SetFloat("_Size", kind.Size);
            material.SetFloat("_Stain", kind.Stain * (drawn ? OverOwnDrawing : 1f));
            material.SetFloat("_Relief", kind.Relief);
            material.SetFloat("_Dirt", kind.Dirt);
            return material;
        }

        private static string FirstWord(string name) => name.ToLowerInvariant().Split('_', '.', ' ')[0];

        /// <summary>Las dos primeras palabras: "muro_block" es de ladrillo aunque un "muro" cualquiera sea liso.</summary>
        private static string FirstWords(string name)
        {
            string[] words = name.ToLowerInvariant().Split('_', '.', ' ');
            return words.Length < 2 ? words[0] : words[0] + "_" + words[1];
        }

        /// <summary>Si es una madera a la vista, y no una pintada de blanco o gris.</summary>
        private static bool ShowsGrain(Color color) =>
            Mathf.Max(color.r, Mathf.Max(color.g, color.b)) - Mathf.Min(color.r, Mathf.Min(color.g, color.b)) >= WoodColor;

        private static Material Dress(Material original, float floor)
        {
            Kind? kind = KindOf(original);
            (Material, int) key = (original, kind != null && kind.Dirt > 0f ? Mathf.RoundToInt(floor * 10f) : 0);
            if (Dressed.TryGetValue(key, out Material done) && done != null)
            {
                return done;
            }

            Material result = original;
            if (kind != null && kind.Name == Leaves)
            {
                if (_leafShader != null)
                {
                    result = new Material(_leafShader) { name = original.name, color = original.color, mainTexture = kind.Drawing };
                    if (!Moves.Enabled)
                    {
                        result.SetFloat("_Wind", 0f);
                    }
                }
            }
            else if (kind != null)
            {
                bool drawn = original.HasProperty(MainTex) && original.mainTexture != null;
                // El mismo nombre: "pintura_" sigue sirviendo para pintar casas y autos (Models.Paint).
                result = new Material(_shader!) { name = original.name, color = original.color };
                if (drawn)
                {
                    result.mainTexture = original.mainTexture;
                    result.mainTextureScale = original.mainTextureScale;
                    result.mainTextureOffset = original.mainTextureOffset;
                }

                float gloss = original.HasProperty(Glossiness) ? original.GetFloat(Glossiness) : 0.3f;
                Fill(result, kind, gloss, original.HasProperty(Metallic) ? original.GetFloat(Metallic) : 0f, drawn);
                result.SetFloat("_Floor", floor);
            }

            Dressed[key] = result;
            return result;
        }

        /// <summary>La superficie de un material, o null si va liso (vidrio, pantallas, papeles, gente) o deja ver lo de atrás.</summary>
        private static Kind? KindOf(Material material)
        {
            if (material.shader == null || material.shader.name != "Standard" || material.renderQueue > 2000 || material.IsKeywordEnabled("_EMISSION"))
            {
                return null;
            }

            if (!_byWord!.TryGetValue(FirstWords(material.name), out Kind kind) && !_byWord.TryGetValue(FirstWord(material.name), out kind))
            {
                kind = _kinds![Painted];
            }

            if (kind.Name == Wood && material.mainTexture == null && !ShowsGrain(material.color))
            {
                kind = _kinds![Painted];
            }

            // "hoja" también es una hoja de papel: solo la verde y sin dibujo propio es de una planta.
            if (FirstWord(material.name).StartsWith("hoja", StringComparison.Ordinal) && (material.mainTexture != null || material.color.g <= material.color.r))
            {
                return null;
            }

            return kind.Name == Plain || kind.Drawing == null ? null : kind;
        }

        /// <summary>Lee la lista una vez. Si falta algo, los modelos se ven como antes.</summary>
        private static bool Load()
        {
            if (_kinds == null)
            {
                _kinds = new Dictionary<string, Kind>();
                _byWord = new Dictionary<string, Kind>();
                _shader = Resources.Load<Shader>("Shaders/Superficie");
                _leafShader = Resources.Load<Shader>("Shaders/Hojas");
                TextAsset? list = Resources.Load<TextAsset>(Folder + "nombres");
                foreach (string line in (list != null ? list.text : string.Empty).Split('\n'))
                {
                    int equals = line.IndexOf('=');
                    int colon = line.IndexOf(':');
                    if (line.StartsWith("#", StringComparison.Ordinal) || equals < 0 || colon < equals)
                    {
                        continue;
                    }

                    string name = line.Substring(0, equals).Trim();
                    string[] numbers = line.Substring(equals + 1, colon - equals - 1).Split(',');
                    var kind = new Kind(name, Resources.Load<Texture2D>(Folder + name), Number(numbers[0]), Number(numbers[1]), Number(numbers[2]), numbers.Length > 3 ? Number(numbers[3]) : 0f);
                    _kinds[name] = kind;
                    foreach (string word in line.Substring(colon + 1).Split(new[] { ' ', '\r' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        _byWord[word] = kind;
                    }
                }
            }

            return _shader != null && _kinds.ContainsKey(Painted);
        }

        private static float Number(string text) => float.Parse(text.Trim(), CultureInfo.InvariantCulture);

        private sealed class Kind
        {
            public Kind(string name, Texture2D? drawing, float size, float stain, float relief, float dirt)
            {
                Name = name;
                Drawing = drawing;
                Size = size;
                Stain = stain;
                Relief = relief;
                Dirt = dirt;
            }

            public string Name { get; }

            public Texture2D? Drawing { get; }

            /// <summary>Cuántos metros mide el dibujo antes de repetirse.</summary>
            public float Size { get; }

            public float Stain { get; }

            public float Relief { get; }

            /// <summary>Cuánto se ensucia de lluvia y polvo: solo los muros de afuera.</summary>
            public float Dirt { get; }
        }
    }
}
