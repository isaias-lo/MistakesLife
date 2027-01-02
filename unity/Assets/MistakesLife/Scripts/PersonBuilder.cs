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
    /// Arma a una persona con las piezas gente.* hechas en Blender (tools/blender/gente.py; acuerdos
    /// con Isaias del 28-11 y del 27-12-2026, "La gente y su cara" en docs/diseno-juego.md): el cuerpo según su
    /// edad y su sexo, a su estatura, y la cabeza con su cara. La forma de la cara son llaves de forma
    /// (blend shapes) de 0 a 100, y los colores (piel, pelo, ojos, ropa) se ponen aquí. Todo sale de la
    /// cara que guarda el núcleo (<see cref="CoreFace"/>): Unity solo la dibuja.
    /// </summary>
    public static class PersonBuilder
    {
        /// <summary>Cómo es la gente del país, para las figuras de fondo que no son nadie del mundo.</summary>
        public static FacePopulationDefinition? People { get; set; }

        /// <summary>Estatura del cuerpo en las piezas.</summary>
        private const float ModelHeight = 1.70f;

        /// <summary>Alto de la cabeza (de la coronilla al mentón) en las piezas.</summary>
        private const float ModelHead = 0.2406f;

        /// <summary>Cuánto más adelante que los talones va el centro de la cabeza, en un cuerpo de 1,70 m.</summary>
        private const float HeadForward = 0.058f;

        /// <summary>El grueso de la suela, en un cuerpo de 1,70 m.</summary>
        private const float Sole = 0.014f;

        /// <summary>
        /// Qué parte de la estatura es la cabeza a cada edad (medido en el cuerpo base, con la cabeza un 13 % más
        /// grande que la real): de casi un cuarto al año a un séptimo de adulto.
        /// </summary>
        private static readonly (float Age, float Share)[] HeadShares =
        {
            (1f, 0.241f), (2f, 0.225f), (4f, 0.200f), (6f, 0.184f), (8f, 0.171f), (11f, 0.157f), (14f, 0.153f), (18f, 0.148f), (30f, 0.1415f),
        };

        /// <summary>Las edades de los cuerpos de Blender: el de niño y los de adulto.</summary>
        private const float ChildBodyAge = 8f;
        private const float AdultBodyAge = 30f;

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

        private static readonly Color Shoes = Rgb(0.24f, 0.20f, 0.18f);

        private static readonly Color Lashes = Rgb(0.10f, 0.07f, 0.06f);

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
            // El cuerpo se achica un poco más que la estatura en los más chicos: su cabeza ocupa más.
            float share = HeadShare(age);
            float scale = height / ModelHeight * NeckAt(share) / NeckAt(HeadShare(age < 13 ? ChildBodyAge : AdultBodyAge));
            float headScale = share * height / ModelHead;
            float headCenter = (HeadCenterAt(share) * height) + (Sole * scale);
            var headPlace = new Vector3(0f, headCenter, -HeadForward * height / ModelHeight);

            var root = new GameObject(member.Name.Length > 0 ? member.Name : "Persona");
            root.transform.SetParent(kit.Parent, false);
            root.transform.localPosition = feet;
            root.transform.localRotation = turn;

            string body = age < 13 ? "gente.cuerpo_nino" : member.IsFemale ? "gente.cuerpo_mujer" : "gente.cuerpo_hombre";
            GameObject? figure = Piece(root.transform, body, Vector3.zero, scale);

            var head = new List<GameObject>();
            foreach (string id in HeadPieces(face, age, member.IsFemale))
            {
                GameObject? piece = Piece(root.transform, id, headPlace, headScale);
                if (piece != null)
                {
                    head.Add(piece);
                }
            }

            if (stance != null && stance.Helmet)
            {
                GameObject? helmet = Piece(root.transform, "gente.casco", headPlace, headScale);
                if (helmet != null)
                {
                    head.Add(helmet);
                }
            }

            Dictionary<string, float> keys = Keys(face, age, member.IsFemale);
            // El gesto de la foto carnet (D15-5g): cómo está esa persona contigo.
            if (member.Expression == "cansancio")
            {
                // Cansado: los párpados caen y la boca baja un poco (son las mismas llaves de la cara).
                keys["parpadeo"] = TiredLids;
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
                ["pestanas"] = Lashes,
            };
            Tint(kit, root, colors, FaceSkin(age, member.IsFemale));
            PersonMotion? motion = stance == null || figure == null ? null : PersonMotion.Attach(root, figure, head, scale, member.Id, stance);
            if (motion != null)
            {
                PersonFace.Attach(root, head, keys, member.Expression, member.Id, stance!.Doing);
            }

            return headCenter + (ModelHead * headScale * 0.62f) + (motion == null ? 0f : motion.NeckDrop);
        }

        /// <summary>Las piezas de la cabeza que lleva a esta edad.</summary>
        private static IEnumerable<string> HeadPieces(CoreFace face, int age, bool isFemale)
        {
            yield return "gente.cabeza";
            yield return "gente.ojos";
            yield return face.ThickBrows ? "gente.cejas_gruesas" : isFemale || age < 13 ? "gente.cejas_finas" : "gente.cejas_rectas";

            // Las guaguas tienen pelo cortito, sea cual sea el peinado que tendrán.
            HairStyle style = age < 3 ? HairStyle.Buzzed : face.HairStyle;
            switch (style)
            {
                case HairStyle.Short:
                    // El pelo corto de una mujer es una melena hasta el cuello.
                    yield return isFemale && Models.Find("gente.pelo_melena") != null ? "gente.pelo_melena" : "gente.pelo_corto";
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
        public static Dictionary<string, float> Keys(CoreFace face, int age, bool isFemale)
        {
            // La cara de guagua pasa a la de niño a los 8, y la de niño a la de adulto a los 18.
            float baby = Mathf.Clamp01((8f - age) / 6.5f);
            float child = age <= 8 ? 1f - baby : Mathf.Clamp01((18f - age) / 10f);
            float grown = 1f - Mathf.Clamp01(baby + child);
            return new Dictionary<string, float>
            {
                ["ancha"] = Mathf.Max(0, face.Width - 50) * 2f,
                ["angosta"] = Mathf.Max(0, 50 - face.Width) * 2f,
                // El mentón marcado se nota menos en una mujer.
                ["menton"] = isFemale ? face.Chin * 0.5f : face.Chin,
                ["nariz_grande"] = Mathf.Max(0, face.Nose - 50) * 2f,
                ["nariz_chica"] = Mathf.Max(0, 50 - face.Nose) * 2f,
                ["labios_gruesos"] = face.Lips,
                ["pomulos"] = face.Cheekbones,
                ["ojos_grandes"] = face.EyeSize,
                ["guagua"] = baby * 100f,
                ["nino"] = child * 100f,
                // De chicos casi no se nota si es niña o niño; de grandes, sí.
                ["mujer"] = isFemale ? 25f + (75f * grown) : 0f,
                // La cara cambia de a poco desde los 25: a los 85 está entera la de una persona mayor.
                ["edad"] = Mathf.Clamp((age - 25) / 60f * 100f, 0f, 100f),
            };
        }

        /// <summary>Cuánto caen los párpados y la boca de alguien cansado (de 0 a 100).</summary>
        private const float TiredLids = 30f;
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

        /// <summary>Qué parte de la estatura es la cabeza a esta edad.</summary>
        private static float HeadShare(float age)
        {
            for (int i = 1; i < HeadShares.Length; i++)
            {
                (float to, float after) = HeadShares[i];
                if (age <= to)
                {
                    (float from, float before) = HeadShares[i - 1];
                    return Mathf.Lerp(before, after, Mathf.InverseLerp(from, to, age));
                }
            }

            return HeadShares[HeadShares.Length - 1].Share;
        }

        /// <summary>A qué altura va el centro de la cabeza, como parte de la estatura (medido en el cuerpo base).</summary>
        private static float HeadCenterAt(float share) => 1f - (0.413f * share);

        /// <summary>A qué altura va el cuello de la polera, como parte de la estatura: un poco bajo el mentón.</summary>
        private static float NeckAt(float share) => HeadCenterAt(share) - (0.63f * share);

        /// <summary>
        /// La piel de la cara de esa edad: cambia a los 38 y a los 60 (arrugas, manchas y ojeras de verdad). Es casi
        /// blanca y se multiplica por el color de piel de cada uno. Los niños usan la más lisa.
        /// </summary>
        private static Texture2D? FaceSkin(int age, bool isFemale)
        {
            string who = isFemale || age < 13 ? "mujer" : "hombre";
            string when = age < 38 ? "joven" : age < 60 ? "media" : "mayor";
            return Resources.Load<Texture2D>("Modelos/Texturas/gente.piel_" + who + "_" + when);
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

        /// <summary>El material de lo que está hecho de hebras (pelo, cejas, barba, pestañas): deja ver entre ellas.</summary>
        private static Shader? _hair;

        /// <summary>Pone el color de cada material según su nombre (piel, pelo, iris, polera...) y la piel de la cara.</summary>
        private static void Tint(ShapeKit kit, GameObject root, Dictionary<string, Color> colors, Texture2D? faceSkin)
        {
            _hair ??= Resources.Load<Shader>("Shaders/Pelo");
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
                                if ((color.Key == "pelo" || color.Key == "pestanas") && _hair != null)
                                {
                                    tinted.shader = _hair;
                                    bool fine = color.Key == "pestanas" || renderer.transform.name.StartsWith("gente.cejas", StringComparison.Ordinal)
                                        || (renderer.transform.parent != null && renderer.transform.parent.name.StartsWith("gente.cejas", StringComparison.Ordinal));
                                    tinted.SetFloat("_Fine", fine ? 1f : 0f);
                                }
                                else if (color.Key == "polera" || color.Key == "pantalon")
                                {
                                    Cloth(tinted);
                                }
                                else if (color.Key == "piel" && faceSkin != null && InHead(renderer.transform))
                                {
                                    tinted.mainTexture = faceSkin;
                                }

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

        /// <summary>La tela de una prenda: los pliegues que hace tools/blender/ropa.py para esa misma imagen y su tejido.</summary>
        private static Shader? _cloth;

        private static void Cloth(Material material)
        {
            _cloth ??= Resources.Load<Shader>("Shaders/Ropa");
            Texture? drawing = material.HasProperty("_MainTex") ? material.mainTexture : null;
            Texture2D? folds = drawing == null ? null : Resources.Load<Texture2D>("Superficies/" + drawing.name);
            if (_cloth == null || folds == null)
            {
                return;
            }

            material.shader = _cloth;
            material.SetTexture("_Folds", folds);
            material.SetTexture("_Weave", Resources.Load<Texture2D>("Superficies/tela"));
            material.SetFloat("_Glossiness", 0.12f);
        }

        private static bool InHead(Transform part) =>
            part.name == "gente.cabeza" || (part.parent != null && part.parent.name == "gente.cabeza");

        /// <summary>
        /// Un color tal como se ve (el proyecto está en espacio gamma: Unity lo usa igual). Los mismos
        /// números en Blender se ven parecidos porque Blender aplica su propio ajuste de luz.
        /// </summary>
        private static Color Rgb(float r, float g, float b) => new Color(r, g, b);
    }
}
