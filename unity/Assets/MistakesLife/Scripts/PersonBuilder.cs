#nullable enable

using System;
using System.Collections.Generic;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Life;
using MistakesLife.Core.Presentation;
using UnityEngine;
using CoreFace = MistakesLife.Core.Characters.Face;
using Object = UnityEngine.Object;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Arma a una persona con las piezas gente.* hechas en Blender (tools/blender/gente.py; acuerdo
    /// con Isaias del 28-11-2026, "La gente y su cara" en docs/diseno-juego.md): el cuerpo según su
    /// edad y su sexo, a su estatura, y la cabeza con su cara. La forma de la cara son llaves de forma
    /// (blend shapes) de 0 a 100, y los colores (piel, pelo, ojos, ropa) se ponen aquí. Todo sale de la
    /// cara que guarda el núcleo (<see cref="CoreFace"/>): Unity solo la dibuja.
    /// </summary>
    public static class PersonBuilder
    {
        /// <summary>Cómo es la gente del país, para las figuras de fondo que no son nadie del mundo.</summary>
        public static FacePopulationDefinition? People { get; set; }

        /// <summary>Radio de la cabeza de un adulto de 1,70 m en las piezas (R_CABEZA en gente.py).</summary>
        private const float ModelHeadRadius = 0.124f;

        /// <summary>Estatura del cuerpo en las piezas.</summary>
        private const float ModelHeight = 1.70f;

        /// <summary>Altura del cuello en las piezas: el centro de la cabeza va 0,92 radios más arriba.</summary>
        private const float ModelNeck = 1.50f;

        /// <summary>Seis tonos de piel, de muy claro a muy oscuro (los de la pieza de piel de los bocetos).</summary>
        private static readonly Color[] Skins =
        {
            Rgb(0.92f, 0.79f, 0.70f), Rgb(0.86f, 0.68f, 0.56f), Rgb(0.78f, 0.58f, 0.44f),
            Rgb(0.62f, 0.44f, 0.32f), Rgb(0.42f, 0.29f, 0.21f), Rgb(0.26f, 0.17f, 0.12f),
        };

        /// <summary>Negro, castaño oscuro, castaño, rubio y colorín (en el orden de <see cref="HairColor"/>).</summary>
        private static readonly Color[] Hairs =
        {
            Rgb(0.05f, 0.04f, 0.04f), Rgb(0.13f, 0.08f, 0.05f), Rgb(0.28f, 0.17f, 0.09f),
            Rgb(0.62f, 0.47f, 0.26f), Rgb(0.45f, 0.15f, 0.06f),
        };

        /// <summary>Café oscuro, café claro, verdes y azules (en el orden de <see cref="EyeColor"/>).</summary>
        private static readonly Color[] Irises =
        {
            Rgb(0.20f, 0.12f, 0.06f), Rgb(0.38f, 0.25f, 0.12f), Rgb(0.30f, 0.40f, 0.22f), Rgb(0.32f, 0.48f, 0.62f),
        };

        private static readonly Color Gray = Rgb(0.70f, 0.70f, 0.68f);

        private static readonly Color[] Pants =
        {
            Rgb(0.20f, 0.26f, 0.40f), Rgb(0.30f, 0.28f, 0.25f), Rgb(0.16f, 0.17f, 0.20f), Rgb(0.45f, 0.40f, 0.32f),
        };

        private static readonly Color Shoes = Rgb(0.15f, 0.12f, 0.10f);

        /// <summary>Para revisar en el registro cómo llegaron los nombres de las llaves (una vez).</summary>
        private static bool _namesLogged;

        /// <summary>Si las piezas de Blender están en el juego (si no, se dibuja la figura simple).</summary>
        public static bool Available => Models.Find("gente.cabeza") != null && Models.Find("gente.cuerpo_hombre") != null;

        /// <summary>
        /// Arma a la persona con los pies en <paramref name="feet"/>, girada hacia la cámara.
        /// Devuelve la altura de la coronilla (para poner la marca del jugador encima), o null si
        /// faltan las piezas. Con <paramref name="stance"/>, la persona se mueve haciendo eso (D16b); sin
        /// ella queda de pie y quieta.
        /// </summary>
        public static float? Build(ShapeKit kit, HomeMemberView member, Vector3 feet, Quaternion turn, Color shirt, PersonStance? stance = null)
        {
            if (!Available)
            {
                return null;
            }

            CoreFace face = member.Face ?? FaceRules.Extra(member.Id, member.IsFemale, People);
            int age = member.AgeInYears;
            float height = (float)member.Height;
            float scale = height / ModelHeight;
            float headRadius = HeadRadius(height);
            float headScale = headRadius / ModelHeadRadius;
            float headCenter = (ModelNeck * scale) + (0.92f * headRadius);

            var root = new GameObject(member.Name.Length > 0 ? member.Name : "Persona");
            root.transform.SetParent(kit.Parent, false);
            root.transform.localPosition = feet;
            root.transform.localRotation = turn;

            string body = age < 13 ? "gente.cuerpo_nino" : member.IsFemale ? "gente.cuerpo_mujer" : "gente.cuerpo_hombre";
            GameObject? figure = Piece(root.transform, body, Vector3.zero, scale);

            var head = new List<GameObject>();
            foreach (string id in HeadPieces(face, age))
            {
                GameObject? piece = Piece(root.transform, id, new Vector3(0f, headCenter, 0f), headScale);
                if (piece != null)
                {
                    head.Add(piece);
                }
            }

            Dictionary<string, float> keys = Keys(face, age);
            // El gesto de la foto carnet (D15-5g): cómo está esa persona contigo.
            if (member.Expression == "cansancio")
            {
                // Cansado: los párpados caen y la boca baja un poco (son las mismas llaves de la cara).
                keys["edad"] = Mathf.Min(100f, keys["edad"] + TiredLids);
                keys["pena"] = TiredMouth;
            }
            else if (member.Expression.Length > 0)
            {
                keys[member.Expression] = ExpressionWeight(member.Expression);
            }
            foreach (GameObject piece in head)
            {
                foreach (SkinnedMeshRenderer skinned in piece.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    Mesh? mesh = skinned.sharedMesh;
                    if (mesh == null)
                    {
                        continue;
                    }

                    if (!_namesLogged && mesh.blendShapeCount > 0)
                    {
                        _namesLogged = true;
                        var names = new List<string>();
                        for (int i = 0; i < mesh.blendShapeCount; i++)
                        {
                            names.Add(mesh.GetBlendShapeName(i));
                        }

                        Debug.Log($"Gente: llaves de forma de {piece.name}: {string.Join(", ", names)}");
                    }

                    // Según cómo se importó, la llave se llama "ancha" o "Pelo corto.ancha": vale lo que va después del punto.
                    for (int index = 0; index < mesh.blendShapeCount; index++)
                    {
                        string name = mesh.GetBlendShapeName(index);
                        string key = name.Substring(name.LastIndexOf('.') + 1);
                        if (keys.TryGetValue(key, out float weight))
                        {
                            skinned.SetBlendShapeWeight(index, weight);
                        }
                    }
                }
            }

            var colors = new Dictionary<string, Color>
            {
                ["piel"] = SkinColor(face.SkinTone),
                ["pelo"] = HairColorAt(face, age),
                ["iris"] = Irises[Mathf.Clamp((int)face.Eyes, 0, Irises.Length - 1)],
                ["polera"] = shirt,
                ["pantalon"] = Pants[Mathf.Abs(member.Id) % Pants.Length],
                ["zapatos"] = Shoes,
            };
            Tint(kit, root, colors);
            PersonMotion? motion = stance == null || figure == null ? null : PersonMotion.Attach(root, figure, head, scale, member.Id, stance);
            return headCenter + (headRadius * 1.15f) + (motion == null ? 0f : motion.NeckDrop);
        }

        /// <summary>Las piezas de la cabeza que lleva a esta edad.</summary>
        private static IEnumerable<string> HeadPieces(CoreFace face, int age)
        {
            yield return "gente.cabeza";
            yield return "gente.ojos";
            yield return face.ThickBrows ? "gente.cejas_gruesas" : "gente.cejas_finas";

            // Las guaguas tienen pelo cortito, sea cual sea el peinado que tendrán.
            HairStyle style = age < 3 ? HairStyle.Buzzed : face.HairStyle;
            switch (style)
            {
                case HairStyle.Short:
                    yield return "gente.pelo_corto";
                    break;
                case HairStyle.Buzzed:
                    yield return "gente.pelo_rapado";
                    break;
                case HairStyle.Long:
                    yield return "gente.pelo_largo";
                    break;
                case HairStyle.Bun:
                    yield return "gente.pelo_mono";
                    break;
            }

            switch (FaceRules.BeardAt(face, age))
            {
                case BeardStyle.Mustache:
                    yield return "gente.barba_bigote";
                    break;
                case BeardStyle.Short:
                    yield return "gente.barba_corta";
                    break;
                case BeardStyle.Full:
                    yield return "gente.barba_completa";
                    break;
            }

            if (face.WearsGlasses(age))
            {
                yield return "gente.lentes";
            }
        }

        /// <summary>Las llaves de forma (0 a 100) de la cabeza, el pelo, la barba y los ojos.</summary>
        public static Dictionary<string, float> Keys(CoreFace face, int age)
        {
            return new Dictionary<string, float>
            {
                ["ancha"] = Mathf.Max(0, face.Width - 50) * 2f,
                ["angosta"] = Mathf.Max(0, 50 - face.Width) * 2f,
                ["menton"] = face.Chin,
                ["nariz_grande"] = Mathf.Max(0, face.Nose - 50) * 2f,
                ["nariz_chica"] = Mathf.Max(0, 50 - face.Nose) * 2f,
                ["labios_gruesos"] = face.Lips,
                ["pomulos"] = face.Cheekbones,
                ["ojos_grandes"] = face.EyeSize,
                // Desde los 45 el párpado cae de a poco: del todo a los 85.
                ["edad"] = Mathf.Clamp((age - 45) * 2.5f, 0f, 100f),
            };
        }

        /// <summary>Cuánto caen los párpados y la boca de alguien cansado (de 0 a 100).</summary>
        private const float TiredLids = 45f;
        private const float TiredMouth = 35f;

        /// <summary>
        /// Cuánto se nota cada gesto (de 0 a 100): la sonrisa y el enojo enteros, la pena de quien
        /// está distante a medias, para que se lea como frialdad y no como llanto.
        /// </summary>
        public static float ExpressionWeight(string expression) => expression == "pena" ? 60f : 100f;

        /// <summary>El color de piel para un tono de 0 (muy claro) a 100 (muy oscuro).</summary>
        public static Color SkinColor(int tone)
        {
            float t = Mathf.Clamp01(tone / 100f) * (Skins.Length - 1);
            int i = Mathf.Min(Skins.Length - 2, Mathf.FloorToInt(t));
            return Color.Lerp(Skins[i], Skins[i + 1], t - i);
        }

        /// <summary>El color del pelo a esta edad: el natural, y gris de a poco desde que salen las canas.</summary>
        public static Color HairColorAt(CoreFace face, int age)
        {
            Color natural = Hairs[Mathf.Clamp((int)face.Hair, 0, Hairs.Length - 1)];
            float gray = Mathf.Clamp01((age - face.GrayFromAge) / 20f);
            return Color.Lerp(natural, Gray, gray);
        }

        /// <summary>La muestra de un color de pelo, para el editor de caras.</summary>
        public static Color HairSwatch(HairColor color) => Hairs[Mathf.Clamp((int)color, 0, Hairs.Length - 1)];

        /// <summary>La muestra de un color de ojos, para el editor de caras.</summary>
        public static Color IrisSwatch(EyeColor color) => Irises[Mathf.Clamp((int)color, 0, Irises.Length - 1)];

        /// <summary>El color de ojos que se ve.</summary>
        public static Color IrisColor(CoreFace face) => Irises[Mathf.Clamp((int)face.Eyes, 0, Irises.Length - 1)];

        /// <summary>El radio de la cabeza según la estatura: los niños tienen la cabeza más grande para su cuerpo.</summary>
        private static float HeadRadius(float height)
        {
            if (height <= 1.28f)
            {
                return 0.075f + (Mathf.Max(0f, height - 0.5f) / 0.78f * 0.043f);
            }

            return Mathf.Min(ModelHeadRadius, 0.118f + ((height - 1.28f) * 0.02f));
        }

        private static GameObject? Piece(Transform parent, string id, Vector3 position, float scale)
        {
            GameObject? model = Models.Find(id);
            if (model == null)
            {
                return null;
            }

            GameObject copy = Object.Instantiate(model, parent, false);
            copy.name = id;
            copy.transform.localPosition = position;
            copy.transform.localScale = model.transform.localScale * scale;
            return copy;
        }

        /// <summary>La piel, el pelo y la ropa son mates: con el brillo por omisión del .fbx la cara
        /// se veía de plástico o de metal en el retrato. El iris y los lentes guardan su brillo.</summary>
        private static void Matte(Material material, string part)
        {
            if (part == "iris")
            {
                return;
            }

            if (material.HasProperty("_Metallic"))
            {
                material.SetFloat("_Metallic", 0f);
            }

            if (material.HasProperty("_Glossiness"))
            {
                material.SetFloat("_Glossiness", part == "pelo" ? 0.3f : 0.15f);
            }
        }

        /// <summary>Pone el color de cada material según su nombre (piel, pelo, iris, polera...).</summary>
        private static void Tint(ShapeKit kit, GameObject root, Dictionary<string, Color> colors)
        {
            var made = new Dictionary<Material, Material>();
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>())
            {
                Material[] materials = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material? shared = materials[i];
                    if (shared == null)
                    {
                        continue;
                    }

                    if (!made.TryGetValue(shared, out Material? tinted))
                    {
                        tinted = null;
                        foreach (KeyValuePair<string, Color> color in colors)
                        {
                            if (shared.name.StartsWith(color.Key, StringComparison.OrdinalIgnoreCase))
                            {
                                tinted = new Material(shared) { color = color.Value };
                                Matte(tinted, color.Key);
                                kit.Track(tinted);
                                break;
                            }
                        }

                        made[shared] = tinted ?? shared;
                        tinted = made[shared];
                    }

                    if (tinted != shared)
                    {
                        materials[i] = tinted;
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
        /// Un color tal como se ve (el proyecto está en espacio gamma: Unity lo usa igual). Los mismos
        /// números en Blender se ven parecidos porque Blender aplica su propio ajuste de luz.
        /// </summary>
        private static Color Rgb(float r, float g, float b) => new Color(r, g, b);
    }
}
