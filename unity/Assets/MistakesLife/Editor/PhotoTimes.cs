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
                new System.Threading.Thread(Watch) { IsBackground = true }.Start();
                TextSetup.Ensure();
                var content = CoreLoader.LoadContent();
                foreach (string part in new[] { "Childhood", "Screens" })
                {
                    Stopwatch watch = Stopwatch.StartNew();
                    UnityEngine.Debug.Log("TIEMPO empieza " + part);
                    typeof(SceneCaptures).GetMethod(part, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!.Invoke(null, new object[] { content, "../capturas" });
                    Say(part + ": " + (watch.ElapsedMilliseconds / 1000) + " s");
                }
            }
            catch (Exception ex)
            {
                Say(ex.ToString());
            }

            File.WriteAllText("../capturas/tiempos.txt", Report.ToString());
            EditorApplication.Exit(0);
        }

        /// <summary>Cada 20 segundos anota qué hilos y programas están ocupados: dice si una espera es trabajo o un bloqueo.</summary>
        private static void Watch()
        {
            var before = new System.Collections.Generic.Dictionary<string, long>();
            while (true)
            {
                var busy = new System.Collections.Generic.List<(long, string)>();
                foreach (string process in Directory.GetDirectories("/proc"))
                {
                    if (!char.IsDigit(Path.GetFileName(process)[0]))
                    {
                        continue;
                    }

                    try
                    {
                        foreach (string task in Directory.GetDirectories(process + "/task"))
                        {
                            string stat = File.ReadAllText(task + "/stat");
                            int open = stat.IndexOf('(');
                            int close = stat.LastIndexOf(')');
                            string[] rest = stat.Substring(close + 2).Split(' ');
                            long ticks = long.Parse(rest[11]) + long.Parse(rest[12]);
                            string wait = string.Empty;
                            try
                            {
                                wait = File.ReadAllText(task + "/wchan");
                            }
                            catch (Exception)
                            {
                            }

                            before.TryGetValue(task, out long old);
                            before[task] = ticks;
                            if (ticks - old > 100)
                            {
                                busy.Add((ticks - old, stat.Substring(open, close - open + 1) + Path.GetFileName(process) + "/" + Path.GetFileName(task) + " " + rest[0] + " " + wait));
                            }
                        }
                    }
                    catch (Exception)
                    {
                    }
                }

                busy.Sort((x, y) => y.Item1.CompareTo(x.Item1));
                var line = new StringBuilder("VIGIA");
                for (int i = 0; i < Math.Min(8, busy.Count); i++)
                {
                    line.Append(" | ").Append(busy[i].Item1).Append(' ').Append(busy[i].Item2);
                }

                Console.WriteLine(line.ToString());
                System.Threading.Thread.Sleep(20000);
            }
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
