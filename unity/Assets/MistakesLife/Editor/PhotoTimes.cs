#nullable enable

using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MistakesLife.Unity.Editor
{
    /// <summary>Prueba: cuánto demora cada dibujo (la primera vez, con su preparación, y la segunda).</summary>
    public static class PhotoTimes
    {
        private static readonly StringBuilder Report = new StringBuilder();

        public static void Measure()
        {
            QualitySettings.SetQualityLevel(Math.Max(0, Array.IndexOf(QualitySettings.names, "Medium")), true);
            Directory.CreateDirectory("../capturas");
            try
            {
                var camera = new GameObject("c").AddComponent<Camera>();
                camera.transform.position = new Vector3(0f, 1f, -5f);
                camera.fieldOfView = 32f;
                var sun = new GameObject("s").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.transform.rotation = Quaternion.Euler(45f, -25f, 0f);

                foreach (int aa in new[] { 1, 4 })
                {
                    One(camera, aa, "Standard", new Material(Shader.Find("Standard")), 1);
                    One(camera, aa, "Superficie", Surface(0f), 1);
                    One(camera, aa, "Superficie sucia", Surface(0.8f), 1);
                    One(camera, aa, "Ropa", Cloth(), 1);
                    One(camera, aa, "Pelo", new Material(Resources.Load<Shader>("Shaders/Pelo")) { mainTexture = Resources.Load<Texture2D>("Superficies/ramas") }, 1);
                    One(camera, aa, "Hojas", Leaves(), 1);
                    One(camera, aa, "Hojas x60", Leaves(), 60);
                }

                foreach (string id in new[] { "barrio.arbol", "salida.casa", "salida.plaza", "salida.parque" })
                {
                    GameObject? model = Models.Find(id);
                    if (model == null)
                    {
                        Say(id + ": no hay");
                        continue;
                    }

                    GameObject copy = Object.Instantiate(model);
                    Surfaces.Dress(copy);
                    Shoot(camera, 4, id, 2);
                    Object.DestroyImmediate(copy);
                }

                // Lo mismo sin el filtro de las superficies miradas de lado.
                foreach (Texture2D drawing in Resources.LoadAll<Texture2D>("Superficies"))
                {
                    drawing.anisoLevel = 1;
                }

                One(camera, 4, "Superficie, sin filtro de lado", Surface(0f), 1);
                One(camera, 4, "Superficie sucia, sin filtro de lado", Surface(0.8f), 1);
                One(camera, 4, "Ropa, sin filtro de lado", Cloth(), 1);
                One(camera, 4, "Hojas, sin filtro de lado", Leaves(), 1);
            }
            catch (Exception ex)
            {
                Say(ex.ToString());
            }

            File.WriteAllText("../capturas/tiempos.txt", Report.ToString());
            EditorApplication.Exit(0);
        }

        private static Material Surface(float dirt)
        {
            var material = new Material(Resources.Load<Shader>("Shaders/Superficie"));
            material.SetTexture("_Detail", Resources.Load<Texture2D>("Superficies/estuco"));
            material.SetFloat("_Dirt", dirt);
            return material;
        }

        private static Material Cloth()
        {
            var material = new Material(Resources.Load<Shader>("Shaders/Ropa"));
            material.SetTexture("_Folds", Resources.Load<Texture2D>("Superficies/gente.ropa_casualsuit04"));
            material.SetTexture("_Weave", Resources.Load<Texture2D>("Superficies/tela"));
            return material;
        }

        private static Material Leaves() => new Material(Resources.Load<Shader>("Shaders/Hojas")) { mainTexture = Resources.Load<Texture2D>("Superficies/ramas") };

        private static void One(Camera camera, int aa, string name, Material material, int layers)
        {
            var holder = new GameObject("h");
            for (int i = 0; i < layers; i++)
            {
                GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.transform.SetParent(holder.transform, false);
                quad.transform.localPosition = new Vector3(0f, 1f, i * 0.01f);
                quad.transform.localScale = Vector3.one * 3f;
                quad.GetComponent<Renderer>().sharedMaterial = material;
            }

            Shoot(camera, aa, name, 2);
            Object.DestroyImmediate(holder);
        }

        private static void Shoot(Camera camera, int aa, string name, int times)
        {
            var target = new RenderTexture(800, 520, 16) { antiAliasing = aa };
            var read = new Texture2D(8, 8, TextureFormat.RGB24, false);
            for (int i = 0; i < times; i++)
            {
                Stopwatch watch = Stopwatch.StartNew();
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                read.ReadPixels(new Rect(0, 0, 8, 8), 0, 0);
                RenderTexture.active = null;
                camera.targetTexture = null;
                Say($"suavizado {aa}, {name}, vez {i + 1}: {watch.ElapsedMilliseconds} ms");
            }
        }

        private static void Say(string line)
        {
            Report.AppendLine(line);
            UnityEngine.Debug.Log("TIEMPO " + line);
        }
    }
}
