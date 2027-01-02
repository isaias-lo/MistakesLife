#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Store;
using UnityEditor;
using UnityEngine;

namespace MistakesLife.Unity.Editor
{
    /// <summary>
    /// Saca capturas de las escenas 3D (pieza, barrio y trabajo) de algunas vidas fijas
    /// a distintas edades, y las deja como PNG en la carpeta "capturas" del repositorio.
    /// Sirve para revisar el diseño sin abrir el juego: lo corre GitHub
    /// (.github/workflows/capturas.yml) o el menú "MistakesLife > Sacar capturas".
    /// No es parte del juego.
    /// </summary>
    public static class SceneCaptures
    {
        /// <summary>
        /// Vidas fijas (número de partida y la carrera que esa vida elige cuando puede),
        /// así siempre salen las mismas y se comparan cambios. Una por lugar de trabajo:
        /// oficina abierta, cubículos, consulta y, sin estudiar, el local de atención.
        /// </summary>
        private static readonly (ulong Seed, string? Career)[] Lives =
        {
            (1, "carrera.software."),
            (7, "carrera.contabilidad."),
            (42, "carrera.psicologia."),
            (3, null),
            (42, "carrera.contabilidad."),
        };

        private const string CareerPrefix = "carrera.";

        /// <summary>Edades en que se saca la foto: guagua, niño, adolescente, joven y adulto.</summary>
        private static readonly int[] Ages = { 1, 8, 15, 22, 35 };

        /// <summary>Tamaño de la ventana 3D en un teléfono de 1080 de ancho.</summary>
        private const int Width = 1016;
        private const int Height = 560;

        [MenuItem("MistakesLife/Sacar capturas")]
        public static void CaptureFromMenu() => Capture();

        /// <summary>Punto de entrada para el armado automático (parámetro -executeMethod).</summary>
        public static void Capture()
        {
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "capturas"));
            Directory.CreateDirectory(folder);
            int saved = 0;

            // Las capturas se sacan con la calidad del teléfono, no con la del computador: así se ve lo
            // mismo que verá quien juega. "Medium" es la de Android en ProjectSettings/QualitySettings.asset.
            int phone = Array.IndexOf(QualitySettings.names, "Medium");
            if (phone >= 0)
            {
                QualitySettings.SetQualityLevel(phone, true);
            }

            try
            {
                TextSetup.Ensure();
                ContentDatabase content = CoreLoader.LoadContent();
                foreach ((ulong seed, string? career) in Lives)
                {
                    var presenter = new LifePresenter(new LifeSession(content, seed));
                    foreach (int age in Ages)
                    {
                        if (!LiveUntil(presenter, content, career, age))
                        {
                            break;
                        }

                        saved += Photograph(presenter.Snapshot(), folder, $"vida{seed}-{age:00}anos");
                    }
                }

                saved += Showcase(folder);
                saved += PiecesShowcase(folder);
                saved += StreetShowcase(content, folder);
                saved += InteriorShowcase(content, folder);
                saved += LivingHomeShowcase(folder);
                saved += RoomShowcase(content, folder);
                saved += PeopleShowcase(folder);
                saved += CardShowcase(folder);
                saved += Screens(content, folder);
                Debug.Log($"Capturas: {saved} imágenes en {folder}");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                Finish(false);
                return;
            }

            Finish(saved > 0);
        }

        /// <summary>
        /// Avanza la vida semana a semana hasta la edad pedida. Devuelve false si la vida terminó antes.
        /// </summary>
        private static bool LiveUntil(LifePresenter presenter, ContentDatabase content, string? career, int age)
        {
            for (int week = 0; week < 200 * 52 && presenter.Session.PlayerAgeInYears < age; week++)
            {
                switch (presenter.Phase)
                {
                    case LifePhase.Choosing:
                        presenter.Choose(Pick(presenter, content, career));
                        break;
                    case LifePhase.Living:
                        presenter.Session.Advance(1);
                        break;
                    default:
                        return false;
                }
            }

            return presenter.Session.PlayerAgeInYears >= age;
        }

        /// <summary>
        /// Avanza semanas respondiendo antes los momentos que esperan (eligiendo como <see cref="Pick"/>):
        /// las enfermedades comunes pueden dejar un momento pendiente en cualquier semana.
        /// </summary>
        private static void AdvanceSettled(LifePresenter life, ContentDatabase content, int weeks)
        {
            for (int week = 0; week < weeks; week++)
            {
                if (!Settle(life, content, null))
                {
                    return;
                }

                life.Session.Advance(1);
            }
        }

        /// <summary>Si la vida puede estudiar un ramo ahora: hay clases, un ramo con preguntas y una tarde libre.</summary>
        private static bool CanStudy(LifePresenter presenter) =>
            presenter.Phase == LifePhase.Living && presenter.StudySubjects().Any(s => s.CanStudy);

        /// <summary>
        /// Resuelve los momentos que la vida dejó esperando (eligiendo como <see cref="Pick"/>),
        /// para que la captura muestre la vida tranquila. Devuelve si la vida sigue viva.
        /// </summary>
        private static bool Settle(LifePresenter presenter, ContentDatabase content, string? career)
        {
            for (int moment = 0; moment < 20 && presenter.Phase == LifePhase.Choosing; moment++)
            {
                presenter.Choose(Pick(presenter, content, career));
            }

            return presenter.Phase == LifePhase.Living;
        }

        /// <summary>
        /// Qué opción elige la vida de prueba: la primera de su carrera si está disponible;
        /// si no, la primera que no sea estudiar una carrera (así la vida sin carrera no estudia).
        /// </summary>
        private static int Pick(LifePresenter presenter, ContentDatabase content, string? career)
        {
            PendingEvent pending = presenter.Session.Pending!;
            EventDefinition ev = content.GetEvent(pending.EventId);
            int fallback = -1;
            for (int position = 0; position < pending.AvailableOptions.Count; position++)
            {
                string key = ev.Options[pending.AvailableOptions[position]].TextKey;
                if (career != null && key.StartsWith(career, StringComparison.Ordinal))
                {
                    return position;
                }

                if (fallback < 0 && !key.StartsWith(CareerPrefix, StringComparison.Ordinal))
                {
                    fallback = position;
                }
            }

            return fallback < 0 ? 0 : fallback;
        }

        /// <summary>Una foto por vista (pieza, barrio y, si trabaja, el trabajo).</summary>
        private static int Photograph(LifeSnapshot life, string folder, string name)
        {
            HomeScene scene = HomeScene.Create();
            int count = 0;
            try
            {
                scene.Show(life.Home, life.DailyPlace, life.Workplace);
                scene.SetMood(life.Happiness);
                foreach (SceneView view in new[] { SceneView.Room, SceneView.Neighborhood, SceneView.Work })
                {
                    if (view == SceneView.Work && life.Workplace == null)
                    {
                        continue;
                    }

                    scene.View = view;
                    Texture2D image = scene.RenderToTexture(Width, Height);
                    File.WriteAllBytes(Path.Combine(folder, $"{name}-{view.ToString().ToLowerInvariant()}.png"), image.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(image);
                    count++;

                    if (view == SceneView.Room && name.EndsWith("22anos", StringComparison.Ordinal))
                    {
                        // La misma pieza girada (giro de 360°): desde el otro lado, con los muros de adelante escondidos.
                        foreach (int degrees in new[] { 120, 220 })
                        {
                            scene.Orbit(degrees);
                            Texture2D turned = scene.RenderToTexture(Width, Height);
                            File.WriteAllBytes(Path.Combine(folder, $"{name}-room-giro{degrees}.png"), turned.EncodeToPNG());
                            UnityEngine.Object.DestroyImmediate(turned);
                            scene.Orbit(-degrees);
                            count++;
                        }
                    }
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(scene.gameObject);
            }

            return count;
        }

        /// <summary>
        /// Vitrina: cada tipo de lugar de trabajo con un cargo alto (rango 3), para revisar
        /// los muebles que da un ascenso aunque ninguna vida de prueba llegue tan alto.
        /// Usa la casa de la primera vida solo como fondo; la foto es de la vista Trabajo.
        /// </summary>
        private static int Showcase(string folder)
        {
            var player = new HomeMemberView(1, string.Empty, string.Empty, 40, LifeStage.Adult, false, true);
            // Rango 3 en una empresa grande (con letrero) y una microempresa para comparar.
            const string Grande = "empresa.tamano.grande";
            var kinds = new (string? Career, string? Kind, string Name, int Rank, string? Size)[]
            {
                ("carrera.software", "lugar_trabajo.oficina_abierta", "oficina_abierta-rango3", 3, Grande),
                ("carrera.contabilidad", "lugar_trabajo.oficina_cubiculos", "oficina_cubiculos-rango3", 3, Grande),
                ("carrera.psicologia", "lugar_trabajo.consulta", "consulta-rango3", 3, Grande),
                ("carrera.otra", null, "oficina_comun-rango3", 3, Grande),
                ("carrera.software", "lugar_trabajo.oficina_abierta", "oficina_abierta-micro", 0, "empresa.tamano.micro"),
                ("oficio.vendedor", "lugar_trabajo.tienda", "tienda", 0, Grande),
                ("oficio.garzon", "lugar_trabajo.restoran", "restoran", 0, "empresa.tamano.pequena"),
                ("oficio.maestro", "lugar_trabajo.obra", "obra", 0, Grande),
            };
            var home = new HomeView("comuna.puente_alto", 50, LifeStage.Adult, new[] { player });
            int count = 0;
            foreach ((string? career, string? kind, string name, int rank, string? size) in kinds)
            {
                HomeScene scene = HomeScene.Create();
                try
                {
                    scene.Show(home, DailyPlace.Work, new WorkplaceView(career, kind, 3.0, false, player, rank, null, size));
                    scene.View = SceneView.Work;
                    Texture2D image = scene.RenderToTexture(Width, Height);
                    File.WriteAllBytes(Path.Combine(folder, $"vitrina-{name}-work.png"), image.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(image);
                    count++;
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(scene.gameObject);
                }
            }

            return count;
        }

        /// <summary>
        /// Vitrina de las calles (D7a-5d): el barrio de cada comuna que describe su calle en el paquete,
        /// con una pareja frente a su casa (vitrina-calle-&lt;comuna&gt;-neighborhood.png). Además, la
        /// primera comuna otra vez viviendo en su primera vivienda con aviso (…-arriendo-neighborhood.png).
        /// </summary>
        private static int StreetShowcase(ContentDatabase content, string folder)
        {
            var player = new HomeMemberView(1, string.Empty, string.Empty, 34, LifeStage.Adult, false, true);
            var partner = new HomeMemberView(2, string.Empty, string.Empty, 32, LifeStage.Adult, true, false);
            var shots = new List<(string Name, HomeView Home)>();
            foreach (CommuneDefinition commune in content.Countries.SelectMany(c => c.Cities).SelectMany(c => c.Communes).Where(c => c.Street != null))
            {
                int level = (commune.HouseholdLevelMin + commune.HouseholdLevelMax) / 2;
                string name = commune.Id.Substring(commune.Id.LastIndexOf('.') + 1);
                shots.Add((name, new HomeView(commune.Id, level, LifeStage.Adult, new[] { player, partner }, new string[0], null, StreetView.For(commune, null))));
                string? listed = commune.Rents.Keys.FirstOrDefault(id => commune.Street!.Houses.Contains(id));
                if (listed != null)
                {
                    shots.Add((name + "-arriendo", new HomeView(commune.Id, level, LifeStage.Adult, new[] { player, partner }, new string[0], "vivienda.casa", StreetView.For(commune, listed))));
                }
            }

            int count = 0;
            foreach ((string name, HomeView home) in shots)
            {
                HomeScene scene = HomeScene.Create();
                try
                {
                    scene.Show(home, DailyPlace.Work, null);
                    scene.View = SceneView.Neighborhood;
                    Texture2D image = scene.RenderToTexture(Width, Height);
                    File.WriteAllBytes(Path.Combine(folder, $"vitrina-calle-{name}-neighborhood.png"), image.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(image);
                    count++;
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(scene.gameObject);
                }
            }

            return count;
        }

        /// <summary>
        /// Cada vivienda con aviso por dentro (D7a-5e): una pareja que la arrienda, en la pieza
        /// (vitrina-interior-&lt;vivienda&gt;-room.png). Solo las que tienen su interior hecho en Blender.
        /// </summary>
        private static int InteriorShowcase(ContentDatabase content, string folder)
        {
            var player = new HomeMemberView(1, string.Empty, string.Empty, 34, LifeStage.Adult, false, true);
            var partner = new HomeMemberView(2, string.Empty, string.Empty, 32, LifeStage.Adult, true, false);
            int count = 0;
            foreach (CountryDefinition country in content.Countries)
            {
                foreach (HousingTypeDefinition type in country.Economy?.Housing?.Types ?? new List<HousingTypeDefinition>())
                {
                    CommuneDefinition? commune = country.Cities.SelectMany(c => c.Communes).FirstOrDefault(c => c.Rents.ContainsKey(type.Id));
                    var home = new HomeView(commune?.Id ?? string.Empty, 50, LifeStage.Adult, new[] { player, partner }, new string[0], type.FormId, null, type.Id);
                    if (RoomBuilder.Interior(home) == null)
                    {
                        continue;
                    }

                    HomeScene scene = HomeScene.Create();
                    try
                    {
                        scene.Show(home, DailyPlace.Home, null);
                        scene.View = SceneView.Room;
                        Texture2D image = scene.RenderToTexture(Width, Height);
                        string name = type.Id.Substring(type.Id.IndexOf('.') + 1);
                        File.WriteAllBytes(Path.Combine(folder, $"vitrina-interior-{name}-room.png"), image.EncodeToPNG());
                        UnityEngine.Object.DestroyImmediate(image);
                        count++;
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(scene.gameObject);
                    }
                }
            }

            return count;
        }

        /// <summary>
        /// Vitrina de las piezas comunes (D15, paso 1): el botón, la cabecera, las filas, la ficha
        /// de expediente, el timbre, las franjas y la foto de hoy junto a la misma foto del pasado,
        /// todo en una página, para revisar la identidad sin abrir el juego (vitrina-piezas.png).
        /// </summary>
        private static int PiecesShowcase(string folder)
        {
            // Una foto de verdad: la oficina abierta de la vitrina del trabajo.
            var player = new HomeMemberView(1, string.Empty, string.Empty, 30, LifeStage.Adult, false, true);
            var home = new HomeView("comuna.puente_alto", 50, LifeStage.Adult, new[] { player });
            Texture2D picture;
            HomeScene scene = HomeScene.Create();
            try
            {
                scene.Show(home, DailyPlace.Work, new WorkplaceView("carrera.software", "lugar_trabajo.oficina_abierta", 3.0, false, player, 1, null, "empresa.tamano.grande"));
                scene.View = SceneView.Work;
                picture = scene.RenderToTexture(Width, Height);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(scene.gameObject);
            }

            RectTransform canvas = UiFactory.CreateCanvas("Vitrina de piezas");
            try
            {
                RectTransform screen = UiFactory.Column(canvas, "Pantalla", 0, 0);
                UiFactory.Stretch(screen);
                Pieces.TopBar(screen, "Tu cuenta", () => { });
                RectTransform page = UiFactory.Column(screen, "Pagina", 56, 28);
                page.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleHeight = 1;

                Pieces.Masthead(page, "El Diario de tu Vida", "Domingo 29 de noviembre", "N° 1.204");
                Pieces.Header(page, "Dinero · noviembre", "Tu cuenta");
                Pieces.BigNumber(page, "Saldo de tu cuenta", "$1.245.300", "Te alcanza para 3,9 meses de arriendo");
                RectTransform rows = UiFactory.Column(page, "Filas", 0, 0);
                Pieces.Row(rows, "Sueldo de noviembre", "+$812.000", "Lo depositó tu empleador el día 30", RowTone.Good);
                Pieces.Row(rows, "Arriendo de la pieza", "−$320.000", null, RowTone.Bad);
                Pieces.Row(rows, "Tarjeta de crédito", "$0", "Al día", RowTone.Normal, () => { });

                RectTransform photos = UiFactory.Child(page, "Fotos");
                UnityEngine.UI.HorizontalLayoutGroup pair = photos.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                pair.spacing = 24;
                pair.childControlWidth = true;
                pair.childControlHeight = true;
                pair.childForceExpandWidth = true;
                pair.childForceExpandHeight = false;
                foreach ((string caption, bool past) in new[] { ("Hoy", false), ("Hace diez años", true) })
                {
                    RectTransform cell = UiFactory.Column(photos, caption, 0, 8);
                    // Las dos fotos del mismo ancho, aunque un pie de foto sea más largo que el otro.
                    UnityEngine.UI.LayoutElement cellSize = cell.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                    cellSize.preferredWidth = 1;
                    cellSize.flexibleWidth = 1;
                    Pieces.Photo(cell, picture, past, 300);
                    UiFactory.Label(cell, caption, TextSize.Note, Theme.FadedInk, TMPro.FontStyles.Normal, Face.Mono);
                }

                RectTransform grave = UiFactory.Column(page, "Momento grave", 0, 16);
                Pieces.Band(grave, "Última hora", BandKind.Breaking);
                UiFactory.Label(grave, "Te despiden de la pega", TextSize.Title, Theme.Bad, TMPro.FontStyles.UpperCase, Face.Title);
                RectTransform file = Pieces.CaseFile(grave, new[] { ("Hora", "09:12"), ("Lugar", "Oficina, piso 4, Providencia"), ("Con", "Marcela Rojas, jefa de área") });
                Pieces.Stamp(file, "Registrado", new Vector2(1f, 1f), new Vector2(-24f, 20f));
                Pieces.Button(grave, "Pedir la carta de despido", ButtonKind.Urgent, () => { });
                Pieces.Button(grave, "Irte sin decir nada", ButtonKind.Secondary, () => { }, "sin costo");

                Pieces.Band(page, "Buena noticia · te aprobaron la beca", BandKind.Good);
                Pieces.Button(page, "Seguir un mes", ButtonKind.Primary, () => { });
                Pieces.BottomBar(screen, new (string, string, UnityEngine.Events.UnityAction)[]
                {
                    (Icons.People, "Tu gente", () => { }),
                    (Icons.Studies, "Estudios", () => { }),
                    (Icons.Money, "Dinero", () => { }),
                    (Icons.More, "Más", () => { }),
                }, 2);

                File.WriteAllBytes(Path.Combine(folder, "vitrina-piezas.png"), RenderInterface(1080, 3400));
                return 1;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canvas.gameObject);
                UnityEngine.Object.DestroyImmediate(picture);
            }
        }

        /// <summary>
        /// Vitrina de la gente (B8): personas de 1 a 85 años armadas con las piezas de Blender,
        /// cada una con su cara, de cuerpo entero y de cerca, para revisar que calcen cuerpo,
        /// cabeza, pelo, barba y lentes.
        /// </summary>
        private static int PeopleShowcase(string folder)
        {
            var root = new GameObject("Vitrina de la gente");
            try
            {
                var kit = new ShapeKit(root.transform);
                var people = new (int Age, bool Female)[] { (1, false), (7, true), (12, false), (17, true), (25, true), (40, false), (55, true), (72, false), (85, true) };
                for (int i = 0; i < people.Length; i++)
                {
                    (int age, bool female) = people[i];
                    LifeStage stage = age < 3 ? LifeStage.Baby : age < 13 ? LifeStage.Child : age < 18 ? LifeStage.Teen : age >= 65 ? LifeStage.Elder : LifeStage.Adult;
                    var person = new HomeMemberView(-200 - i, string.Empty, string.Empty, age, stage, female, i == 5);
                    RoomBuilder.Person(kit, person, new Vector3((i - 4) * 0.62f, 0f, 0f), i, 0f);
                }

                kit.Box("Piso", new Vector3(0f, -0.01f, 0f), new Vector3(8f, 0.02f, 3f), new Color(0.72f, 0.68f, 0.62f));
                var light = new GameObject("Luz").AddComponent<Light>();
                light.transform.SetParent(root.transform, false);
                light.type = LightType.Directional;
                light.transform.rotation = Quaternion.Euler(35f, 160f, 0f);
                var fill = new GameObject("Luz de relleno").AddComponent<Light>();
                fill.transform.SetParent(root.transform, false);
                fill.type = LightType.Directional;
                fill.intensity = 0.5f;
                fill.transform.rotation = Quaternion.Euler(15f, 220f, 0f);
                var camera = new GameObject("Camara").AddComponent<Camera>();
                camera.transform.SetParent(root.transform, false);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.79f, 0.78f, 0.77f);

                int count = 0;
                foreach ((string name, Vector3 at, Vector3 look, float fov, int width, int height) in new[]
                {
                    ("vitrina-gente-cuerpos", new Vector3(0f, 1.0f, -8.4f), new Vector3(0f, 0.85f, 0f), 30f, 1400, 700),
                    ("vitrina-gente-caras", new Vector3(0.93f, 1.55f, -3.2f), new Vector3(0.93f, 1.45f, 0f), 13f, 1400, 600),
                    ("vitrina-gente-ninos", new Vector3(-1.55f, 1.10f, -3.6f), new Vector3(-1.55f, 0.95f, 0f), 18f, 1400, 600),
                })
                {
                    camera.fieldOfView = fov;
                    camera.transform.position = at;
                    camera.transform.LookAt(look);
                    var target = new RenderTexture(width, height, 24) { antiAliasing = 4 };
                    camera.targetTexture = target;
                    camera.Render();
                    RenderTexture.active = target;
                    var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                    image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    image.Apply();
                    RenderTexture.active = null;
                    camera.targetTexture = null;
                    File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(image);
                    UnityEngine.Object.DestroyImmediate(target);
                    count++;
                }

                kit.ReleaseMaterials();
                return count;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        /// <summary>
        /// Vitrina de las tarjetas (idea 9 de los logos): la tarjeta de débito y una de crédito de cada
        /// banco de Chile y Argentina, vistas desde arriba, con el logo de su banco impreso
        /// (vitrina-tarjetas-logos.png), y una de cerca (vitrina-tarjetas-logo-cerca.png). En la pieza
        /// miden lo mismo; aquí se ven grandes para revisar el logo.
        /// </summary>
        private static int CardShowcase(string folder)
        {
            var root = new GameObject("Vitrina de las tarjetas");
            try
            {
                var kit = new ShapeKit(root.transform);
                string[] banks = { "banco.chile.nacional", "banco.chile.pacifico", "banco.chile.tapp", "banco.argentina.patria", "banco.argentina.porteno", "banco.argentina.plata" };
                string[] levels = { "escena.casa.tarjeta_clasica", "escena.casa.tarjeta_gold", "escena.casa.tarjeta_platinum", "escena.casa.tarjeta_black", "escena.casa.tarjeta_clasica", "escena.casa.tarjeta_gold" };
                for (int i = 0; i < banks.Length; i++)
                {
                    var anchor = new GameObject("Mesa " + banks[i]).transform;
                    anchor.SetParent(root.transform, false);
                    anchor.localPosition = new Vector3((i % 3) * 0.28f, 0f, (i / 3) * 0.2f);
                    SceneObjectBuilder.PlaceObject(kit, anchor, "escena.casa.billetera_tarjeta", banks[i]);
                    SceneObjectBuilder.PlaceObject(kit, anchor, levels[i], banks[i]);
                }

                kit.Box("Mesa", new Vector3(0.5f, 0.43f, 0.46f), new Vector3(1.4f, 0.02f, 0.9f), new Color(0.55f, 0.40f, 0.27f));
                var light = new GameObject("Luz").AddComponent<Light>();
                light.transform.SetParent(root.transform, false);
                light.type = LightType.Directional;
                light.transform.rotation = Quaternion.Euler(60f, 160f, 0f);
                var fill = new GameObject("Luz de relleno").AddComponent<Light>();
                fill.transform.SetParent(root.transform, false);
                fill.type = LightType.Directional;
                fill.intensity = 0.5f;
                fill.transform.rotation = Quaternion.Euler(40f, 260f, 0f);
                var camera = new GameObject("Camara").AddComponent<Camera>();
                camera.transform.SetParent(root.transform, false);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.79f, 0.78f, 0.77f);
                camera.nearClipPlane = 0.01f;

                int count = 0;
                // Desde arriba, con el borde de arriba de las tarjetas hacia arriba de la foto.
                foreach ((string name, Vector3 look, float height, float fov) in new[]
                {
                    ("vitrina-tarjetas-logos", new Vector3(0.53f, 0.45f, 0.46f), 0.8f, 40f),
                    ("vitrina-tarjetas-logo-cerca", new Vector3(0.20f, 0.46f, 0.38f), 0.16f, 34f),
                })
                {
                    camera.fieldOfView = fov;
                    camera.transform.position = look + (Vector3.up * height);
                    camera.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.back);
                    var target = new RenderTexture(1400, 900, 24) { antiAliasing = 4 };
                    camera.targetTexture = target;
                    camera.Render();
                    RenderTexture.active = target;
                    var image = new Texture2D(1400, 900, TextureFormat.RGB24, false);
                    image.ReadPixels(new Rect(0, 0, 1400, 900), 0, 0);
                    image.Apply();
                    RenderTexture.active = null;
                    camera.targetTexture = null;
                    File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(image);
                    UnityEngine.Object.DestroyImmediate(target);
                    count++;
                }

                kit.ReleaseMaterials();
                return count;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        /// <summary>
        /// La casa viva (D16b): la misma familia de cinco haciendo cosas en las cuatro estaciones y con
        /// todas las actividades (vitrina-casa-viva-&lt;estación&gt;-room.png).
        /// </summary>
        private static int LivingHomeShowcase(string folder)
        {
            HomeActivity[][] doing =
            {
                new[] { HomeActivity.Study, HomeActivity.Cook, HomeActivity.WatchTv, HomeActivity.Play, HomeActivity.Read },
                new[] { HomeActivity.Phone, HomeActivity.WatchTv, HomeActivity.Cook, HomeActivity.Study, HomeActivity.WatchTv },
                new[] { HomeActivity.Talk, HomeActivity.Talk, HomeActivity.Phone, HomeActivity.Play, HomeActivity.Read },
                new[] { HomeActivity.WatchTv, HomeActivity.Around, HomeActivity.Read, HomeActivity.Study, HomeActivity.Talk },
            };
            int count = 0;
            foreach (Season season in new[] { Season.Summer, Season.Autumn, Season.Winter, Season.Spring })
            {
                HomeActivity[] now = doing[(int)season];
                var home = new HomeView("comuna.puente_alto", 50, season == Season.Spring ? LifeStage.Adult : LifeStage.Teen, new[]
                {
                    new HomeMemberView(1, string.Empty, string.Empty, 16, LifeStage.Teen, false, true) { Activity = now[0] },
                    new HomeMemberView(2, string.Empty, string.Empty, 44, LifeStage.Adult, true, false) { Activity = now[1] },
                    new HomeMemberView(3, string.Empty, string.Empty, 47, LifeStage.Adult, false, false) { Activity = now[2] },
                    new HomeMemberView(4, string.Empty, string.Empty, 7, LifeStage.Child, true, false) { Activity = now[3] },
                    new HomeMemberView(5, string.Empty, string.Empty, 72, LifeStage.Elder, true, false) { Activity = now[4] },
                }, new string[0], null, null, "vivienda.casa_villa") { Season = season };
                HomeScene scene = HomeScene.Create();
                try
                {
                    scene.Show(home, DailyPlace.Home, null);
                    scene.View = SceneView.Room;
                    Texture2D image = scene.RenderToTexture(Width, Height);
                    File.WriteAllBytes(Path.Combine(folder, $"vitrina-casa-viva-{season.ToString().ToLowerInvariant()}-room.png"), image.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(image);
                    count++;
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(scene.gameObject);
                }
            }

            return count;
        }

        /// <summary>
        /// Vitrina de la pieza con todos los objetos de la casa del paquete a la vez (aunque en
        /// una vida no salgan juntos), con día despejado y con cielo nublado, para revisar
        /// que cada objeto se vea y no choque con los muebles.
        /// </summary>
        private static int RoomShowcase(ContentDatabase content, string folder)
        {
            var objects = new System.Collections.Generic.List<string>();
            foreach (SceneObjectDefinition item in content.SceneObjects)
            {
                if (item.Place == "casa")
                {
                    objects.Add(item.Id);
                }
            }

            int count = 0;
            // La tercera es la vejez: pareja de 85 y 78 años (pelo gris, lentes y, a los 85, bastón).
            // Las últimas tres son lo que se puede arrendar: pieza, departamento y casa.
            foreach ((int level, int happiness, int age, string name, string? housing) in new (int, int, int, string, string?)[]
            {
                (30, 90, 40, "casa-todo-nivel30", null), (75, 15, 40, "casa-todo-nivel75-triste", null), (50, 70, 85, "casa-vejez", null),
                (40, 70, 26, "arriendo-pieza", "vivienda.pieza"), (40, 70, 30, "arriendo-departamento", "vivienda.departamento"), (40, 70, 34, "arriendo-casa", "vivienda.casa"),
            })
            {
                LifeStage stage = age >= 65 ? LifeStage.Elder : LifeStage.Adult;
                var player = new HomeMemberView(1, string.Empty, string.Empty, age, stage, false, true, happiness);
                var partner = new HomeMemberView(2, string.Empty, string.Empty, age - 7, stage, true, false, happiness);
                var home = new HomeView("comuna.puente_alto", level, stage, new[] { player, partner }, objects, housing);
                HomeScene scene = HomeScene.Create();
                try
                {
                    scene.Show(home, DailyPlace.Home, null);
                    scene.SetMood(happiness);
                    scene.View = SceneView.Room;
                    Texture2D image = scene.RenderToTexture(Width, Height);
                    File.WriteAllBytes(Path.Combine(folder, $"vitrina-{name}-room.png"), image.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(image);
                    count++;
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(scene.gameObject);
                }
            }

            return count;
        }

        /// <summary>
        /// Capturas de la interfaz (no solo del 3D): la pantalla de la vida con un evento
        /// esperando respuesta y el menú de inicio, del tamaño de un celular (1080 x 1920).
        /// Sirven para revisar letras, colores y tamaños sin abrir el juego.
        /// </summary>
        private static int Screens(ContentDatabase content, string folder)
        {
            var life = new LifePresenter(new LifeSession(content, 1));
            if (!LiveUntil(life, content, "carrera.software.", 22))
            {
                return 0;
            }

            int count = 0;

            // Una semana tranquila: el diario, el estado en palabras y "Vivir la semana".
            if (life.Phase == LifePhase.Living)
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-semana.png"));
            }

            // El celular con sus apps y la bandeja del correo, a los 22 años.
            if (!life.Phone().HasPhone)
            {
                Debug.LogWarning("Capturas: a los 22 la vida no tiene celular; pantalla-celular.png sale sin apps.");
            }

            // Apps del celular, PR 1 (27-12-2026): en el primer celular sale una vez la carta de Vitrina; después,
            // el inicio con la foto de tu vida y los avisos, de día y de noche.
            if (life.PhoneHome()?.WelcomeVitrina == true)
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-celular-vitrina-primera.png"), phone: PhoneCapture.Home);
                life.OpenedApp(MistakesLife.Core.Devices.AppStoreRules.AppId);
            }

            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-celular.png"), phone: PhoneCapture.Home);
            Theme.LightMode = false;
            try
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-celular-oscuro.png"), phone: PhoneCapture.Home);
            }
            finally
            {
                Theme.LightMode = true;
            }

            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-celular-entrada.png"), phone: PhoneCapture.Entrance);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-celular-ordenar.png"), phone: PhoneCapture.Arrange);
            // Íconos en un color (idea 8 de los logos): el mismo celular con todas las apps de un tono.
            PhoneScreen.OneColorIcons = true;
            try
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-celular-un-color.png"), phone: PhoneCapture.OneColor);
            }
            finally
            {
                PhoneScreen.OneColorIcons = false;
            }

            // Descargar apps (idea 7 de los logos): una app que llega después sale con el timbre "Nueva".
            if (life.Phone().HasPhone && !life.Phone().Apps.Any(a => a.AppId == "app.sonar"))
            {
                RunEffect(content, life, "jugador.instalar_app('app.sonar')");
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-celular-nueva.png"), phone: PhoneCapture.Home);
            }
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-correo.png"), phone: PhoneCapture.Mail);

            // Mensajito: la lista de chats con la gente de su vida, y la conversación de más arriba.
            if (life.Chats().Count == 0)
            {
                Debug.LogWarning("Capturas: a los 22 nadie le ha escrito por Mensajito; pantalla-mensajito.png sale vacía.");
            }

            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mensajito.png"), phone: PhoneCapture.Chats);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-chat.png"), phone: PhoneCapture.Chat);

            // Mensajito con vida (apps del celular, PR 2; bocetos MensajitoChats y MensajitoChatA): tu mamá
            // te invita por nota de voz (fijada, espera respuesta) y un amigo te manda una foto desde su casa.
            MistakesLife.Core.Characters.Character chatter = life.Session.World.Player;
            if (chatter.Chats != null && chatter.MotherId.HasValue)
            {
                MistakesLife.Core.Worlds.World chatWorld = life.Session.World;
                int mom = chatter.MotherId.Value;
                MistakesLife.Core.Characters.Character? buddy = MistakesLife.Core.Devices.ChatSystem.PeopleAs(chatWorld, chatter, "amigo").FirstOrDefault(c => c.IsAlive);
                if (buddy != null)
                {
                    chatter.Chats.Receive(buddy.Id, chatWorld.Date, "chat.amigo.juntarse", true);
                }

                chatter.Chats.Receive(mom, chatWorld.Date, "chat.madre.almuerzo_domingo", true);
                try
                {
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mensajito-lista.png"), phone: PhoneCapture.Chats);
                    Theme.LightMode = false;
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mensajito-lista-oscuro.png"), phone: PhoneCapture.Chats);
                    PhoneScreen.OpenChatForCapture = mom;
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mensajito-chat-oscuro.png"), phone: PhoneCapture.Chat);
                    Theme.LightMode = true;
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mensajito-chat.png"), phone: PhoneCapture.Chat);
                    if (buddy != null)
                    {
                        PhoneScreen.OpenChatForCapture = buddy.Id;
                        count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mensajito-foto.png"), phone: PhoneCapture.Chat);
                    }
                }
                finally
                {
                    Theme.LightMode = true;
                    PhoneScreen.OpenChatForCapture = null;
                }
            }

            // El celular sobre la escena (D16c): con la cara de tu mamá, que acaba de escribir.
            MistakesLife.Core.Characters.Character phoneOwner = life.Session.World.Player;
            if (phoneOwner.Chats != null && phoneOwner.MotherId.HasValue)
            {
                phoneOwner.Chats.Receive(phoneOwner.MotherId.Value, life.Session.World.Date, "chat.madre.llegaste", false);
            }

            // La pantalla principal nueva (26-12-2026): de día, de noche y con la ventanita de una estadística.
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-principal.png"));
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-principal-ventanita.png"), stat: "energia");
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-principal-persona.png"), homePerson: true);
            Theme.LightMode = false;
            try
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-principal-oscuro.png"));
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-principal-ventanita-oscuro.png"), stat: "energia");
            }
            finally
            {
                Theme.LightMode = true;
            }

            // Tu dinero (D15-3h): lo que tienes, la línea de tus meses y la boleta del mes con su timbre.
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-dinero.png"), money: true);
            if (life.Payslip() != null)
            {
                // Tu liquidación de sueldo, que se abre al tocar "Sueldo líquido".
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-liquidacion.png"), money: true, payslip: true);
            }
            else
            {
                Debug.LogWarning("Capturas: esta vida no tiene sueldo; no sale pantalla-liquidacion.png.");
            }

            // Tu ficha (D6-1a): se abre al tocar tu nombre en la cabecera.
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-ficha.png"), profile: true);

            // Tu banco (D6-1c): elegir dónde abrir la cuenta, la respuesta, la cuenta, la cartola y el aviso.
            count += Bank(content, folder);
            count += Budget(content, folder);
            count += FreeTime(content, folder);
            count += MoneyPlan(content, folder);
            count += Statuses(content, folder);

            // La carpeta del juzgado, con un juicio por deudas que ya avanzó unas semanas.
            count += CourtFolder(content, folder);
            count += DifficultWarning(content, folder);
            count += Childhood(content, folder);
            count += PapersFolder(content, folder);
            count += LifeLine(content, folder);
            count += ClosedFile(content, folder);
            count += MonthSheet(content, folder);
            count += DecisionCards(content, folder);
            count += AgileLife(content, folder);
            count += HabitReturnMoment(content, folder);

            // Los estudios: la libreta y el curso del colegio, y la libreta, la sección y la malla de la U.
            count += Studies(content, folder);

            // Tu equipo del trabajo: la jefatura y los colegas con nombre.
            count += Team(content, folder);

            // D15-3d: el portal de empleo del celular (Vacante), sus avisos, un aviso abierto y tus postulaciones.
            count += JobPortal(content, folder, "pais.chile", "vacante");
            count += JobPortal(content, folder, "pais.argentina", "laburo");

            // D7b-3d-4: la cuota UVA y la subasta en Argentina.
            count += ArgentinaHomeQuota(content, folder);

            // D15-3g: Trabajo sin pega es "Tu búsqueda", con la vitrina de Vacante.
            count += JobSearch(content, folder);

            // D15-3e: la llamada de una empresa (suena, la mini entrevista y la oferta) y la app Llamadas.
            count += Calls(content, folder);

            // D15-3f: la entrevista en persona en la sala de reuniones (la cita, una pregunta, la
            // pretensión de renta y la oferta en persona) y la carta oferta que llega por correo.
            count += Meetings(content, folder);

            // D7b-1a: la app de casas del celular (Mi Techo), sus avisos de venta y un aviso abierto.
            count += HomeMarket(content, folder);

            // D9b: Flechazo, la app de citas: un perfil (oscuro y claro), el match y la conversación.
            count += Flechazo(content, folder);
            // D9c: Mercado, la app de inversiones: Hoy (oscuro y claro), la ficha de una empresa, comprar y Lo tuyo.
            count += Mercado(content, folder);
            // MiTubo parte 1: la portada (oscuro y claro), el video de tu mamá con tu comentario, compartir y Tú.
            count += MiTubo(content, folder);
            // Vitrina parte 2: Para ti (lo que tu vida te pide), todas las apps, la ficha y la carta de mentir la edad.
            count += Vitrina(content, folder);

            // Lo que puedes hacer con el tiempo parado: Estudios a los 14, con las tardes libres del mes.
            count += Actions(content, folder);
            count += InheritedAsChild(content, folder);

            // Tu gente: la lista de cercanos y conocidos, y la ficha de una persona.
            count += People(content, folder);
            // Tu familia (familias F4b): la foto con el árbol, la foto de hace unos años, este mes, la ficha, el álbum y la carpeta.
            count += Family(content, folder);
            count += FamilyRoom(content, folder);

            // Hasta que aparezca un evento, para que se vea la tarjeta de papel.
            for (int week = 0; week < 5 * 52 && life.Phase == LifePhase.Living; week++)
            {
                life.Session.Advance(1);
            }

            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vida.png"));
            // Volver al pasado: la pregunta antes de gastar la carga, desde la pantalla principal.
            count += GoBackAsk(content, folder);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-diario.png"), news: true);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-capitulo.png"), chapter: true);
            // La portada: tu casa de día y de noche, y las dos vidas partidas cuando no hay una vida.
            count += CaptureScreen(content, life, true, Path.Combine(folder, "pantalla-menu.png"), height: SketchHeight);
            Theme.LightMode = false;
            try
            {
                count += CaptureScreen(content, life, true, Path.Combine(folder, "pantalla-menu-noche.png"), height: SketchHeight);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-menu-sin-vida-noche.png"), emptyMenu: true, height: SketchHeight);
            }
            finally
            {
                Theme.LightMode = true;
            }

            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-menu-sin-vida.png"), emptyMenu: true, height: SketchHeight);
            count += MenuStore(content, folder, life);
            count += SettingsSheet(content, folder, life);
            // Terminar esta vida (21-12-2026): la pregunta antes de terminar, con lo que pasa después.
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-ajustes-vida-terminar.png"), pauseEnd: true, height: SketchHeight);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-primera-vez.png"), firstTime: 1, height: SketchHeight);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-primera-vez-edad.png"), firstTime: 2, height: SketchHeight);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-primera-vez-leer.png"), firstTime: 3, height: SketchHeight);
            // Nueva vida (P4b): la ficha del Registro Civil en sus tres pasos.
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-nueva-vida-1.png"), birthStep: 1);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-nueva-vida-2.png"), birthStep: 2);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-nueva-vida-3.png"), birthStep: 3);
            // Desde los 18 (P4d) elegido en el paso 2, y el paso 3 que dice cuándo empieza.
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-nueva-vida-desde-18.png"), birthStep: 6);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-nueva-vida-desde-18-3.png"), birthStep: 7);
            // Crear tu vida (P4c): la ficha "¿Quién eres?" con un dado por fila y la lista de comunas.
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-crear-tu-vida.png"), birthStep: 4);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-crear-tu-vida-comuna.png"), birthStep: 5);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-cara-piel.png"), faceTab: "piel");
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-cara-pelo.png"), faceTab: "pelo");
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-cara-cara.png"), faceTab: "cara");
            count += WitnessCard(content, folder);
            count += ComesFromCard(content, folder);
            count += MomentScenes(content, folder);
            count += DisabilityBoard(content, folder);
            count += NightScreens(content, folder);
            count += StockMeetingRoom(content, folder);
            count += GeneralManagerRoom(content, folder);
            count += MomentTones(content, folder);
            count += MomentBatchScreens(content, folder);
            return count;
        }

        /// <summary>
        /// Volver al pasado (Isaias, 06-12-2026): solo en la pantalla principal y siempre preguntando
        /// antes de gastar la carga. Juega una vida hasta los 16 decidiendo la primera opción y
        /// saca la pantalla con la pregunta abierta.
        /// </summary>
        private static int GoBackAsk(ContentDatabase content, string folder)
        {
            var life = new LifePresenter(new LifeSession(content, 7));
            for (int step = 0; step < 900 && life.Phase != LifePhase.Over && life.Session.PlayerAgeInYears < 16; step++)
            {
                if (life.Phase == LifePhase.Choosing)
                {
                    life.Choose(0);
                    continue;
                }

                life.AdvanceUntilSomething();
            }

            while (life.Phase == LifePhase.Choosing)
            {
                life.Choose(0);
            }

            if (!life.TimeTravel().CanGoBack)
            {
                Debug.LogWarning("Capturas: la vida no tiene a qué momento volver; no sale pantalla-pasado-preguntar.png.");
                return 0;
            }

            return CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-pasado-preguntar.png"), goBackAsk: true);
        }

        /// <summary>
        /// La tanda de momentos (P4g-2, aprobada por Isaias el 11-12-2026): al avanzar un año salen
        /// varios juntos. La hoja "Tu año en N momentos", el segundo momento ("2 de N", con cuándo pasó)
        /// y la cartola timbrada del cierre, de la primera vida de prueba que junta 2 o más.
        /// </summary>
        private static int MomentBatchScreens(ContentDatabase content, string folder)
        {
            foreach (ulong seed in new ulong[] { 1, 2, 3, 4, 5, 6, 7, 8 })
            {
                var life = new LifePresenter(new LifeSession(content, seed));
                for (int step = 0; step < 900 && life.Phase != LifePhase.Over && life.Session.PlayerAgeInYears < 22; step++)
                {
                    if (life.Phase == LifePhase.Choosing)
                    {
                        life.Choose(0);
                        continue;
                    }

                    life.AdvanceUntilSomething();
                }

                for (int year = 0; year < 8 && life.Phase != LifePhase.Over; year++)
                {
                    while (life.Phase == LifePhase.Choosing)
                    {
                        life.Choose(0);
                    }

                    if (life.Phase != LifePhase.Living)
                    {
                        break;
                    }

                    life.AdvanceYear();
                    if (life.MomentBatch() == null || life.Session.MomentsInBatch < 3)
                    {
                        continue;
                    }

                    int count = CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-tanda-hoja.png"), batch: 1);
                    life.Choose(0);
                    if (life.Phase == LifePhase.Choosing)
                    {
                        count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-tanda-momento.png"));
                    }

                    for (int i = 0; i < 40 && life.Phase == LifePhase.Choosing; i++)
                    {
                        life.Choose(0);
                    }

                    if (life.BatchClosing() != null)
                    {
                        count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-tanda-cierre.png"), batch: 2);
                    }

                    return count;
                }
            }

            Debug.LogWarning("Capturas: ninguna vida de prueba juntó 3 momentos en un año; no salen las pantallas de la tanda.");
            return 0;
        }

        /// <summary>
        /// Las dos voces de un momento (D15-2b): el primer día clave grave (la escena a todo lo alto,
        /// "Última hora" y la ficha), el mismo con el timbre "Registrado" puesto, y la primera buena
        /// noticia con su franja verde.
        /// </summary>
        private static int MomentTones(ContentDatabase content, string folder)
        {
            bool grave = false;
            bool good = false;
            int count = 0;
            foreach (ulong seed in new ulong[] { 1, 2, 3, 4, 5 })
            {
                var life = new LifePresenter(new LifeSession(content, seed));
                for (int step = 0; step < 900 && !(grave && good) && life.Phase != LifePhase.Over && life.Session.PlayerAgeInYears < 60; step++)
                {
                    if (life.Phase == LifePhase.Living)
                    {
                        life.AdvanceUntilSomething();
                        continue;
                    }

                    if (life.Phase != LifePhase.Choosing)
                    {
                        break;
                    }

                    EventView? pending = life.Snapshot().PendingEvent;
                    if (pending != null && pending.IsGrave && !grave)
                    {
                        count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-momento-grave.png"));
                        count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-momento-timbre.png"), stamp: true);
                        grave = true;
                    }
                    else if (pending != null && pending.IsGoodNews && !good)
                    {
                        count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-momento-bueno.png"));
                        good = true;
                    }

                    life.Choose(0);
                }
            }

            if (!grave || !good)
            {
                Debug.LogWarning("Capturas: no salió un momento grave o una buena noticia en las vidas de prueba.");
            }

            return count;
        }

        /// <summary>
        /// La escena sigue lo que te pasa (D5c3): la primera carta que pasa en tu casa con alguien,
        /// la primera en tu sala o tu pega, y la primera en un lugar del barrio, cada una con la
        /// escena en ese lugar y la persona del momento destacada.
        /// </summary>
        private static int MomentScenes(ContentDatabase content, string folder)
        {
            var files = new Dictionary<string, string>
            {
                [MomentSceneView.Home] = "pantalla-momento-casa.png",
                [MomentSceneView.Section] = "pantalla-momento-lugar.png",
                [MomentSceneView.Out] = "pantalla-momento-salida.png",
            };
            int count = 0;
            foreach (ulong seed in new ulong[] { 1, 2, 3 })
            {
                var life = new LifePresenter(new LifeSession(content, seed));
                for (int step = 0; step < 600 && files.Count > 0 && life.Phase != LifePhase.Over && life.Session.PlayerAgeInYears < 40; step++)
                {
                    if (life.Phase == LifePhase.Living)
                    {
                        life.AdvanceUntilSomething();
                        continue;
                    }

                    if (life.Phase != LifePhase.Choosing)
                    {
                        break;
                    }

                    MomentSceneView? scene = life.MomentScene();
                    if (scene != null && scene.PersonId != null && files.TryGetValue(scene.Scene, out string? file))
                    {
                        count += CaptureScreen(content, life, false, Path.Combine(folder, file));
                        files.Remove(scene.Scene);
                    }

                    life.Choose(0);
                }
            }

            foreach (string file in files.Values)
            {
                Debug.LogWarning("Capturas: no apareció un momento para " + file + ".");
            }

            // El cierre de un mes: la escena queda en el lugar de lo que más marcó, junto al resumen.
            var month = new LifePresenter(new LifeSession(content, 1));
            for (int step = 0; step < 400 && month.Phase != LifePhase.Over && month.Session.PlayerAgeInYears < 40; step++)
            {
                if (month.Phase == LifePhase.Choosing)
                {
                    month.Choose(0);
                    continue;
                }

                int start = month.Session.World.Date.TotalWeeks;
                month.AdvanceMonth();
                while (month.Phase == LifePhase.Choosing)
                {
                    month.Choose(0);
                }

                int weeks = month.Session.World.Date.TotalWeeks - start;
                MomentSceneView? scene = month.MonthScene(weeks);
                if (scene != null && scene.PersonId != null && scene.Scene != MomentSceneView.Home)
                {
                    count += CaptureScreen(content, month, false, Path.Combine(folder, "pantalla-mes-escena.png"), monthWeeks: weeks);
                    return count;
                }
            }

            Debug.LogWarning("Capturas: ningún mes dejó la escena en un lugar para pantalla-mes-escena.png.");

            return count;
        }

        /// <summary>
        /// Mercado 4b: el salón del hotel el día de la junta de accionistas, con quien preside el
        /// directorio (pantalla-mercado-junta-salon.png), y la ficha de la empresa después de pedir la
        /// palabra, con lo que dice el acta (pantalla-mercado-junta-acta.png). Usa una vida propia
        /// de Chile, de 30 años, con acciones del Banco Nacional, que decide ir en persona.
        /// </summary>
        private static int StockMeetingRoom(ContentDatabase content, string folder)
        {
            const string share = "accion.chile.banco_nacional";
            var life = new LifePresenter(new LifeSession(content, 3500, "pais.chile"));
            for (int step = 0; step < 800 && life.Phase != LifePhase.Over && life.Session.PlayerAgeInYears < 30; step++)
            {
                if (life.Phase == LifePhase.Choosing)
                {
                    life.Choose(0);
                }
                else
                {
                    life.AdvanceUntilSomething();
                }
            }

            while (life.Phase == LifePhase.Choosing)
            {
                life.Choose(0);
            }

            MistakesLife.Core.Worlds.World world = life.Session.World;
            MistakesLife.Core.Characters.Character player = world.Player;
            if (life.Phase == LifePhase.Over || player.Residence?.CountryId != "pais.chile")
            {
                Debug.LogWarning("Capturas: la vida de Chile no llegó a los 30; no sale pantalla-mercado-junta-salon.png.");
                return 0;
            }

            var scope = new EventScope(world, content, player, null, readOnly: false);
            Effect.Parse("jugador.dar_celular()").Apply(scope);
            MistakesLife.Core.Devices.PhoneRules.CreateMail(world, player);
            if (player.Account == null)
            {
                Effect.Parse("jugador.abrir_cuenta('banco.chile.nacional')").Apply(scope);
            }

            player.Money = 3000000m;
            MistakesLife.Core.Economy.StockMarketRules.Ensure(world, content, "pais.chile");
            MistakesLife.Core.Economy.StockMarketRules.Buy(world, content, player, share, 800);
            int count = 0;
            for (int step = 0; step < 80; step++)
            {
                if (life.Phase != LifePhase.Choosing)
                {
                    if (MistakesLife.Core.Economy.StockMeetingRules.Pending(world, player, share) is MistakesLife.Core.Economy.StockMeeting meeting && !meeting.InPerson)
                    {
                        life.GoToStockMeeting(share, true);
                    }

                    life.AdvanceWeek();
                    continue;
                }

                if (life.Session.Pending?.EventId == "evento.chile.bolsa.junta_en_persona")
                {
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mercado-junta-salon.png"));
                    life.Choose(0);
                    _mercadoInstrument = share;
                    MercadoScreen.ShowMeetingForCapture = true;
                    try
                    {
                        count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mercado-junta-acta.png"), phone: PhoneCapture.MercadoCard);
                    }
                    finally
                    {
                        MercadoScreen.ShowMeetingForCapture = false;
                    }

                    return count;
                }

                life.Choose(0);
            }

            Debug.LogWarning("Capturas: no llegó la junta en persona; no sale pantalla-mercado-junta-salon.png.");
            return count;
        }

        /// <summary>
        /// Mercado 4c: el camino a gerente general en la ficha de tu empresa (pantalla-mercado-gerencia.png),
        /// la entrevista en la sala del directorio (pantalla-mercado-gerencia-sala.png) y la ficha
        /// cuando el directorio ya decidió (pantalla-mercado-gerencia-decision.png). Usa una vida propia
        /// de Chile, de 40 años, que trabaja de gerente de finanzas en el Hotel Cordillera cuando su
        /// gerente general se va.
        /// </summary>
        private static int GeneralManagerRoom(ContentDatabase content, string folder)
        {
            const string share = "accion.chile.hotel_cordillera";
            var life = new LifePresenter(new LifeSession(content, 3600, "pais.chile"));
            for (int step = 0; step < 1000 && life.Phase != LifePhase.Over && life.Session.PlayerAgeInYears < 40; step++)
            {
                if (life.Phase == LifePhase.Choosing)
                {
                    life.Choose(0);
                }
                else
                {
                    life.AdvanceUntilSomething();
                }
            }

            while (life.Phase == LifePhase.Choosing)
            {
                life.Choose(0);
            }

            MistakesLife.Core.Worlds.World world = life.Session.World;
            MistakesLife.Core.Characters.Character player = world.Player;
            if (life.Phase == LifePhase.Over || player.Residence?.CountryId != "pais.chile")
            {
                Debug.LogWarning("Capturas: la vida de Chile no llegó a los 40; no sale pantalla-mercado-gerencia.png.");
                return 0;
            }

            var scope = new EventScope(world, content, player, null, readOnly: false);
            Effect.Parse("jugador.dar_celular()").Apply(scope);
            MistakesLife.Core.Devices.PhoneRules.CreateMail(world, player);
            if (player.Account == null)
            {
                Effect.Parse("jugador.abrir_cuenta('banco.chile.nacional')").Apply(scope);
            }

            player.Money = 5000000m;
            MistakesLife.Core.Economy.StockMarket market = MistakesLife.Core.Economy.StockMarketRules.Ensure(world, content, "pais.chile")!;
            MistakesLife.Core.Economy.StockQuote? quote = market.Quote(share);
            MistakesLife.Core.Economy.Company? company = quote == null ? null : world.CompanyById(quote.CompanyId);
            if (company == null || MistakesLife.Core.Economy.ManagerSuccessionRules.WorkAt(world, content, player, share, "carrera.contabilidad.cargo.gerente_finanzas", 30, 85) == null)
            {
                Debug.LogWarning("Capturas: no se pudo poner a la vida en el Hotel Cordillera; no sale pantalla-mercado-gerencia.png.");
                return 0;
            }

            MistakesLife.Core.Economy.StockMarketRules.Buy(world, content, player, share, 300);
            MistakesLife.Core.Characters.Character? manager = MistakesLife.Core.Economy.StockMarketRules.ManagerFor(world, content, company);
            if (manager != null)
            {
                manager.Job = null;
            }

            MistakesLife.Core.Economy.StockMarketRules.EnsureManagers(world, content, market, content.GetCountry("pais.chile").Economy!.StockMarket!);
            int count = 0;
            _mercadoInstrument = share;
            MercadoScreen.ShowCareerForCapture = true;
            try
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mercado-gerencia.png"), phone: PhoneCapture.MercadoCard);
                bool interviewed = false;
                for (int step = 0; step < 60 && quote!.Succession != null && quote.Succession.IsOpen; step++)
                {
                    if (life.Phase != LifePhase.Choosing)
                    {
                        life.AdvanceWeek();
                        continue;
                    }

                    if (!interviewed && life.Session.Pending?.EventId == "evento.chile.bolsa.entrevista_gerencia")
                    {
                        count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mercado-gerencia-sala.png"));
                        interviewed = true;
                    }

                    life.Choose(0);
                }

                while (life.Phase == LifePhase.Choosing)
                {
                    life.Choose(0);
                }

                if (!interviewed)
                {
                    Debug.LogWarning("Capturas: no llegó la entrevista con el directorio; no sale pantalla-mercado-gerencia-sala.png.");
                }

                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mercado-gerencia-decision.png"), phone: PhoneCapture.MercadoCard);
            }
            finally
            {
                MercadoScreen.ShowCareerForCapture = false;
            }

            return count;
        }

        /// <summary>
        /// D8-E2c parte 1, las pantallas del robo: la vuelta como cajas (pantalla-noche-vuelta.png), sin
        /// celular con sus pasos (pantalla-noche-robo.png), el recibo del seguro (pantalla-noche-seguro.png),
        /// lo que hicieron con tu celular en la app del banco (pantalla-noche-fraude.png), tu reclamo
        /// (pantalla-noche-reclamo.png), tus escudos (pantalla-noche-escudos.png) y el comprobante de tu
        /// mamá (pantalla-noche-mama.png). Una vida propia de Chile de 30 años con cuenta y celular; cada
        /// captura usa una copia, para que una no le cambie nada a la otra.
        /// </summary>
        private static int NightScreens(ContentDatabase content, string folder)
        {
            var life = new LifePresenter(new LifeSession(content, 3, "pais.chile"));
            if (!LiveUntil(life, content, null, 30) || !Settle(life, content, null))
            {
                Debug.LogWarning("Capturas: la vida de Chile no llegó a los 30; no salen las pantallas de la noche.");
                return 0;
            }

            MistakesLife.Core.Worlds.World world = life.Session.World;
            MistakesLife.Core.Characters.Character player = world.Player;
            if (player.Account == null)
            {
                RunEffect(content, life, "jugador.abrir_cuenta('banco.chile.nacional')");
            }

            RunEffect(content, life, "jugador.dar_celular()");
            player.Move(world.Date, "movimiento.prueba", 600000 - player.Money);

            // Sin cuidados (sin bloqueo ni claves fuera del celular), como en NightScreenTests: así se ve todo lo que se llevan.
            player.ClearFlag(MistakesLife.Core.Night.FraudRules.LockFlag);
            player.ClearFlag(MistakesLife.Core.Night.FraudRules.KeysFlag);
            player.ClearFlag(MistakesLife.Core.Night.FraudRules.SecondKeyFlag);
            player.ClearFlag(MistakesLife.Core.Night.FraudRules.BlockedInTimeFlag);
            FraudDefinition? fraud = MistakesLife.Core.Night.FraudRules.Of(content, player);
            if (fraud == null)
            {
                Debug.LogWarning("Capturas: Chile no tiene la parte del fraude; no salen las pantallas de la noche.");
                return 0;
            }

            byte[] saved = life.Session.SaveToBytes();
            LifePresenter Copy() => new LifePresenter(LifeSession.LoadFromBytes(content, saved));
            int count = 0;

            LifePresenter ride = Copy();
            RunEffect(content, ride, "jugador.salir_de_noche('tarde')");
            count += WaitForMoment(ride, "evento.chile.noche.vuelta") ? CaptureScreen(content, ride, false, Path.Combine(folder, "pantalla-noche-vuelta.png")) : 0;

            LifePresenter theft = Copy();
            theft.Session.World.Player.NightStep = MistakesLife.Core.Night.NightRules.Theft;
            count += WaitForMoment(theft, "evento.chile.noche.hurto") ? CaptureScreen(content, theft, false, Path.Combine(folder, "pantalla-noche-robo.png")) : 0;

            LifePresenter insurance = Copy();
            RunEffect(content, insurance, "jugador.contratar('servicio.seguro_celular.robo')");
            RunEffect(content, insurance, "jugador.perder_celular()");
            RunEffect(content, insurance, "jugador.denunciar('denuncia.robo_celular')");
            insurance.Session.World.Player.NightStep = MistakesLife.Core.Night.FraudRules.InsuranceStep;
            count += WaitForMoment(insurance, "evento.chile.noche.seguro_celular") ? CaptureScreen(content, insurance, false, Path.Combine(folder, "pantalla-noche-seguro.png")) : 0;

            LifePresenter emptied = Copy();
            MistakesLife.Core.Characters.Character victim = emptied.Session.World.Player;
            MistakesLife.Core.Night.FraudRules.Commit(emptied.Session.World, content, victim, fraud);
            victim.NightStep = MistakesLife.Core.Night.FraudRules.FraudStep;
            count += WaitForMoment(emptied, "evento.chile.noche.fraude") ? CaptureScreen(content, emptied, false, Path.Combine(folder, "pantalla-noche-fraude.png")) : 0;

            LifePresenter claim = Copy();
            MistakesLife.Core.Night.FraudRules.Commit(claim.Session.World, content, claim.Session.World.Player, fraud);
            MistakesLife.Core.Night.FraudRules.Claim(claim.Session.World, content, claim.Session.World.Player);
            count += CaptureScreen(content, claim, false, Path.Combine(folder, "pantalla-noche-reclamo.png"), night: "reclamo");

            // D8-E2c-3: la invitación del grupo, dentro de Mensajito (puede tardar: el grupo invita unas veces al año).
            LifePresenter invited = Copy();
            invited.Session.World.Player.Routine = new MistakesLife.Core.Life.Routine("libre");
            bool invitation = false;
            for (int week = 0; week < 160 && !invitation && invited.Phase != LifePhase.Over; week++)
            {
                for (int moment = 0; moment < 20 && invited.Phase == LifePhase.Choosing && !invitation; moment++)
                {
                    // Una invitación que llegó sin plata para salir no sirve para la captura: se espera la que sigue.
                    invitation = invited.Session.Pending?.EventId == "evento.chile.noche.invitacion"
                        && invited.Session.Pending.AvailableOptions.Count >= 3;
                    if (!invitation)
                    {
                        invited.Choose(0);
                    }
                }

                if (!invitation && invited.Phase == LifePhase.Living)
                {
                    // Con plata en la cuenta, para que alcance para salir (si no, solo se puede quedar en la casa).
                    MistakesLife.Core.Characters.Character guest = invited.Session.World.Player;
                    if (guest.Money < 600000)
                    {
                        guest.Move(invited.Session.World.Date, "movimiento.prueba", 600000 - guest.Money);
                    }

                    invited.Session.Advance(1);
                }
            }

            if (invitation)
            {
                count += CaptureScreen(content, invited, false, Path.Combine(folder, "pantalla-noche-invitacion.png"));
                // Al responder "Hasta que cierren", la escena queda en el bar y debajo "Lo que pasó".
                count += CaptureScreen(content, invited, false, Path.Combine(folder, "pantalla-noche-lo-que-paso.png"), answer: 0);
            }
            else
            {
                Debug.LogWarning("Capturas: no llegó la invitación del grupo; falta pantalla-noche-invitacion.png.");
            }

            // D8-E2d-2, la foto del carrete: la carta con la foto 3D y después Instante con los comentarios y la jefa.
            LifePresenter party = Copy();
            RunEffect(content, party, "jugador.dar_celular()");
            RunEffect(content, party, "jugador.instalar_app('app.instante')");
            // Sin salir de noche por costumbre, para que la única foto sea la de esta noche.
            party.Session.World.Player.Routine = new MistakesLife.Core.Life.Routine("libre");
            RunEffect(content, party, "jugador.dejar_trabajo()");
            RunEffect(content, party, "jugador.trabajar(sueldo_minimo(), 'dependiente')");
            // Una semana en la pega, para que tenga jefa o jefe que vea la foto. Lo que llegue se contesta
            // con la última opción (a la invitación del grupo, no ir), para que la única foto sea la de esta noche.
            party.Session.Advance(1);
            for (int moment = 0; moment < 20 && party.Phase == LifePhase.Choosing; moment++)
            {
                party.Choose(party.Session.Pending!.AvailableOptions.Count - 1);
            }

            party.Session.World.Player.NightStep = MistakesLife.Core.Night.NightRules.PhotoStep;
            if (WaitForMoment(party, "evento.chile.noche.foto"))
            {
                count += CaptureScreen(content, party, false, Path.Combine(folder, "pantalla-noche-foto.png"));
                // La primera respuesta la sube para todos: la jefa la ve y los amigos comentan.
                party.Choose(0);
                count += CaptureScreen(content, party, false, Path.Combine(folder, "pantalla-instante-foto-carrete.png"), phone: PhoneCapture.InstanteHome);
                count += CaptureScreen(content, party, false, Path.Combine(folder, "pantalla-instante-ver-como-jefa.png"), phone: PhoneCapture.InstanteAsBoss);
            }
            else
            {
                Debug.LogWarning("Capturas: no llegó la foto del carrete; falta pantalla-noche-foto.png.");
            }

            // D8-E2d-3, después del robo: el aviso en Mensajito (idea 45) y tu celular a la venta en Instante (idea 43).
            LifePresenter warned = Copy();
            MistakesLife.Core.Characters.Character warnedPlayer = warned.Session.World.Player;
            MistakesLife.Core.Night.FraudRules.Commit(warned.Session.World, content, warnedPlayer, fraud);
            if (warnedPlayer.MotherId is int warnedMotherId && warned.Session.World.TryGetCharacter(warnedMotherId, out MistakesLife.Core.Characters.Character? warnedMother))
            {
                warnedMother.Money = Math.Max(warnedMother.Money, 1000000);
            }

            warnedPlayer.NightStep = MistakesLife.Core.Night.FraudRules.WarnStep;
            count += WaitForMoment(warned, "evento.chile.noche.aviso") ? CaptureScreen(content, warned, false, Path.Combine(folder, "pantalla-noche-aviso.png")) : 0;

            LifePresenter sale = Copy();
            RunEffect(content, sale, "jugador.dar_celular()");
            RunEffect(content, sale, "jugador.instalar_app('app.instante')");
            sale.Session.World.Player.Routine = new MistakesLife.Core.Life.Routine("libre");
            RunEffect(content, sale, "plantar('semilla.chile.noche.celular_venta')");
            RunEffect(content, sale, "semilla('semilla.chile.noche.celular_venta').fuerza = 100");
            count += WaitForMoment(sale, "evento.chile.noche.celular_venta", 20) ? CaptureScreen(content, sale, false, Path.Combine(folder, "pantalla-noche-celular-venta.png")) : 0;

            // D8-E2d-3b: el aviso de inicio de sesión raro (idea 69) y la cuenta falsa con tus fotos.
            foreach ((string seedId, string eventId, string file) in new[]
            {
                ("semilla.chile.noche.cuenta_entrada", "evento.chile.noche.inicio_sesion", "pantalla-noche-inicio-sesion.png"),
                ("semilla.chile.noche.fotos_filtradas", "evento.chile.noche.fotos_filtradas", "pantalla-noche-fotos-filtradas.png"),
            })
            {
                LifePresenter leaked = Copy();
                RunEffect(content, leaked, "jugador.dar_celular()");
                RunEffect(content, leaked, "jugador.instalar_app('app.instante')");
                leaked.Session.World.Player.ClearFlag(MistakesLife.Core.Night.FraudRules.LockFlag);
                leaked.Session.World.Player.Routine = new MistakesLife.Core.Life.Routine("libre");
                RunEffect(content, leaked, "plantar('" + seedId + "')");
                RunEffect(content, leaked, "semilla('" + seedId + "').fuerza = 100");
                count += WaitForMoment(leaked, eventId, 20) ? CaptureScreen(content, leaked, false, Path.Combine(folder, file)) : 0;
            }

            // D8-E2d-4, tu barrio de noche (idea 46): dos robos volviendo de noche, al final de Dónde vives.
            LifePresenter barrio = Copy();
            MistakesLife.Core.Worlds.World barrioWorld = barrio.Session.World;
            barrioWorld.Player.NightRide = "vuelta.micro_nocturna";
            barrioWorld.WriteJournal(barrioWorld.PlayerId, "diario.chile.noche.hurto");
            barrioWorld.WriteJournal(barrioWorld.PlayerId, "diario.chile.noche.asalto");
            if (barrio.NightNeighborhood() != null)
            {
                HousingScreen.ScrollToNightForCapture = true;
                count += CaptureScreen(content, barrio, false, Path.Combine(folder, "pantalla-vivienda-barrio-noche.png"), housing: "casa",
                    housingCommune: barrioWorld.Player.Residence?.CommuneId ?? string.Empty);
                HousingScreen.ScrollToNightForCapture = false;
            }
            else
            {
                Debug.LogWarning("Capturas: no salió tu barrio de noche; falta pantalla-vivienda-barrio-noche.png.");
            }

            // D8-E2c-2, el juicio: la citación en el correo, la audiencia con quien juzga y la sentencia.
            LifePresenter court = Copy();
            MistakesLife.Core.Characters.Character accused = court.Session.World.Player;
            // Con pega y sueldo (como en NightScreenTests), le sacan también un crédito: pasa el umbral de 35 UF y
            // el banco alega culpa grave. El banco pide 6 meses en la pega: se viven 7 meses con ella.
            accused.Routine = new MistakesLife.Core.Life.Routine("libre");
            accused.Job = new MistakesLife.Core.Economy.Job(MistakesLife.Core.Economy.JobKind.Employee, 1200000, 1);
            for (int week = 0; week < 31 && court.Phase != LifePhase.Over; week++)
            {
                for (int moment = 0; moment < 20 && court.Phase == LifePhase.Choosing; moment++)
                {
                    court.Choose(0);
                }

                court.Session.Advance(1);
            }

            while (court.Phase == LifePhase.Choosing)
            {
                court.Choose(0);
            }

            accused = court.Session.World.Player;
            accused.Move(court.Session.World.Date, "movimiento.prueba", 600000 - accused.Money);
            accused.ClearFlag(MistakesLife.Core.Night.FraudRules.LockFlag);
            accused.ClearFlag(MistakesLife.Core.Night.FraudRules.KeysFlag);
            accused.ClearFlag(MistakesLife.Core.Night.FraudRules.SecondKeyFlag);
            accused.ClearFlag(MistakesLife.Core.Night.FraudRules.BlockedInTimeFlag);
            MistakesLife.Core.Devices.PhoneRules.CreateMail(court.Session.World, accused);
            RunEffect(content, court, "jugador.denunciar('denuncia.robo_celular')");
            MistakesLife.Core.Night.FraudRules.Commit(court.Session.World, content, accused, fraud);
            accused.NightStep = MistakesLife.Core.Night.FraudRules.FraudStep;
            if (WaitForMoment(court, "evento.chile.noche.fraude"))
            {
                content.TryGetEvent("evento.chile.noche.fraude", out EventDefinition? fraudMoment);
                int claimOption = court.Session.Pending!.AvailableOptions.ToList().FindIndex(i => fraudMoment!.Options[i].TextKey == "opcion.chile.noche.fraude.reclamar_culpa");
                if (claimOption >= 0)
                {
                    court.Choose(claimOption);
                    court.Session.Advance(1);
                    PhoneScreen.OpenMailForCapture = "correo.chile.juzgado.fraude_citacion";
                    try
                    {
                        count += CaptureScreen(content, court, false, Path.Combine(folder, "pantalla-juicio-citacion.png"), phone: PhoneCapture.Mail);
                    }
                    finally
                    {
                        PhoneScreen.OpenMailForCapture = null;
                    }

                    // El abogado pide plata ("jugador.dinero >= precio(450000)") y, mientras llega la audiencia,
                    // la vida responde otros momentos que la gastan: se repone cada semana de la espera.
                    void KeepMoney()
                    {
                        if (accused.Money < 3000000)
                        {
                            accused.Move(court.Session.World.Date, "movimiento.prueba", 3000000 - accused.Money);
                        }
                    }

                    if (WaitForMoment(court, "evento.chile.noche.fraude_audiencia", 20, KeepMoney))
                    {
                        count += CaptureScreen(content, court, false, Path.Combine(folder, "pantalla-juicio-audiencia.png"));
                        // Con abogado: sin ningún cuidado igual pierde, y así se ve la sentencia con lo que devuelve.
                        string lawyer = court.Text("ui.noche.juicio.opcion.abogado");
                        IReadOnlyList<CourtOptionView> answers = court.FraudHearing()!.Options;
                        CourtOptionView? withLawyer = answers.FirstOrDefault(o => o.Title == lawyer);
                        if (withLawyer == null)
                        {
                            Debug.LogWarning("Capturas: la audiencia salió sin la opción del abogado; la sentencia sale sin él.");
                        }

                        court.Choose((withLawyer ?? answers[0]).Position);
                        if (WaitForMoment(court, "evento.chile.noche.fraude_sentencia", 20))
                        {
                            count += CaptureScreen(content, court, false, Path.Combine(folder, "pantalla-juicio-sentencia.png"));
                            // La noche queda en Tu historia como una parada, con cómo terminó (11-12-2026).
                            court.Choose(court.FraudVerdict()!.Position);
                            LifeLineEntryView? nightStop = court.LifeLine().Entries.LastOrDefault(e => e.Tag == court.Text("ui.vida_linea.etiqueta.noche"));
                            count += CaptureScreen(content, court, false, Path.Combine(folder, "pantalla-noche-historia.png"), lifeLineYear: nightStop?.Year ?? -1);
                        }
                    }
                }
                else
                {
                    Debug.LogWarning("Capturas: el fraude no ofrece reclamar; no salen las pantallas del juicio.");
                }
            }

            LifePresenter shields = Copy();
            RunEffect(content, shields, "jugador.contratar('servicio.seguro_celular.robo')");
            RunEffect(content, shields, "jugador.contratar('servicio.seguro_banco.apoyo')");
            RunEffect(content, shields, "jugador.cobrar_seguro_banco(20000)");
            count += CaptureScreen(content, shields, false, Path.Combine(folder, "pantalla-noche-escudos.png"), night: "escudos");

            LifePresenter mom = Copy();
            MistakesLife.Core.Worlds.World momWorld = mom.Session.World;
            MistakesLife.Core.Characters.Character child = momWorld.Player;
            MistakesLife.Core.Characters.Character? mother = child.MotherId == null ? null : momWorld.GetCharacter(child.MotherId.Value);
            if (mother != null && mother.IsAlive)
            {
                mother.Money = 1000000;
                MistakesLife.Core.Night.FraudRules.Commit(momWorld, content, child, fraud);
                child.Chats ??= new MistakesLife.Core.Devices.ChatInbox(0);
                child.Chats.Receive(mother.Id, momWorld.Date, "chat.madre.fraude_plata", expectsReply: true);
                count += CaptureScreen(content, mom, false, Path.Combine(folder, "pantalla-noche-mama.png"), phone: PhoneCapture.Chat);
            }
            else
            {
                Debug.LogWarning("Capturas: la vida de prueba no tiene mamá viva; no sale pantalla-noche-mama.png.");
            }

            return count;
        }

        /// <summary>Aplica un efecto del lenguaje de contenido a la vida de prueba (como lo haría un momento).</summary>
        private static void RunEffect(ContentDatabase content, LifePresenter life, string effect)
        {
            MistakesLife.Core.Worlds.World world = life.Session.World;
            Effect.Parse(effect).Apply(new EventScope(world, content, world.Player, null, readOnly: false));
        }

        /// <summary>Avanza semana a semana (contestando lo demás con la primera opción) hasta que llega ese momento.</summary>
        private static bool WaitForMoment(LifePresenter life, string eventId, int weeks = 4, System.Action? beforeEachWeek = null)
        {
            for (int week = 0; week <= weeks; week++)
            {
                for (int moment = 0; moment < 20 && life.Phase == LifePhase.Choosing; moment++)
                {
                    if (life.Session.Pending?.EventId == eventId)
                    {
                        return true;
                    }

                    life.Choose(0);
                }

                if (life.Phase != LifePhase.Living)
                {
                    break;
                }

                beforeEachWeek?.Invoke();
                life.Session.Advance(1);
            }

            if (life.Session.Pending?.EventId == eventId)
            {
                return true;
            }

            Debug.LogWarning($"Capturas: no llegó el momento {eventId}; falta su pantalla de la noche.");
            return false;
        }

        /// <summary>
        /// D8-3b parte 2: la sala de la comisión médica con quien la preside (pantalla-invalidez-comision.png)
        /// y, después de contar el caso con la verdad, el expediente con la carpeta y el acta
        /// (pantalla-invalidez-acta.png). Usa una vida propia de Chile, de unos 40 años, para no
        /// cambiar la vida de las otras capturas; la invalidez se pide con la parte pública del núcleo.
        /// </summary>
        private static int DisabilityBoard(ContentDatabase content, string folder)
        {
            var life = new LifePresenter(new LifeSession(content, 7, "pais.chile"));
            for (int step = 0; step < 800 && life.Phase != LifePhase.Over && life.Session.PlayerAgeInYears < 40; step++)
            {
                if (life.Phase == LifePhase.Choosing)
                {
                    life.Choose(0);
                }
                else
                {
                    life.AdvanceUntilSomething();
                }
            }

            MistakesLife.Core.Worlds.World world = life.Session.World;
            MistakesLife.Core.Characters.Character player = world.Player;
            if (life.Phase == LifePhase.Over || player.Residence == null || content.DisabilityRules(player.Residence.CountryId) == null)
            {
                Debug.LogWarning("Capturas: la vida de Chile no llegó a los 40; no sale pantalla-invalidez-comision.png.");
                return 0;
            }

            while (life.Phase == LifePhase.Choosing)
            {
                life.Choose(0);
            }

            player.Disability = new MistakesLife.Core.Health.Disability(world.Date, "diagnostico.cancer", "secuela.fatiga_cronica", MistakesLife.Core.Health.DisabilityStatus.Proposed);
            MistakesLife.Core.Health.DisabilityRules.Apply(world, player);
            int count = 0;
            for (int step = 0; step < 60; step++)
            {
                if (life.Phase != LifePhase.Choosing)
                {
                    life.AdvanceWeek();
                    continue;
                }

                if (life.Session.Pending?.EventId == "evento.chile.invalidez.comision")
                {
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-invalidez-comision.png"));
                    life.Choose(0);
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-invalidez-acta.png"), health: "invalidez");
                    return count;
                }

                life.Choose(0);
            }

            Debug.LogWarning("Capturas: no llegó la citación de la comisión; no sale pantalla-invalidez-comision.png.");
            return count;
        }

        /// <summary>
        /// Una decisión que nace de lo que hiciste en una app (tanda 3 de cartas, idea A): una vida
        /// que usa Flechazo hasta que un match le pide plata. La carta lleva arriba el sello
        /// "VIENE DE" con el logo de Flechazo y abajo el recorte de cuándo hiciste match.
        /// </summary>
        private static int ComesFromCard(ContentDatabase content, string folder)
        {
            for (ulong seed = 1; seed <= 6; seed++)
            {
                var life = new LifePresenter(new LifeSession(content, seed, "pais.chile"));
                life.Session.TimeMachine.Enabled = false;
                while ((life.Phase == LifePhase.Living || life.Phase == LifePhase.Choosing) && life.Session.PlayerAgeInYears < 28)
                {
                    if (life.Phase == LifePhase.Choosing)
                    {
                        life.Choose(0);
                    }
                    else
                    {
                        life.AdvanceMonth();
                    }
                }

                if (life.Phase != LifePhase.Living && life.Phase != LifePhase.Choosing)
                {
                    continue;
                }

                if (life.Session.World.Player.Phone == null)
                {
                    RunEffect(content, life, "jugador.dar_celular()");
                }

                RunEffect(content, life, "jugador.instalar_app('app.flechazo')");
                for (int week = 0; week < 4 * 52 && (life.Phase == LifePhase.Living || life.Phase == LifePhase.Choosing); week++)
                {
                    if (life.Phase == LifePhase.Choosing)
                    {
                        EventView pending = life.Snapshot().PendingEvent!;
                        if (pending.Origin?.AppId != null)
                        {
                            return CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-carta-viene-de.png"));
                        }

                        life.Choose(0);
                        continue;
                    }

                    MistakesLife.Core.Characters.Character player = life.Session.World.Player;
                    player.Money = System.Math.Max(player.Money, 2000000m);
                    if (week % 4 == 0 && player.Flechazo != null)
                    {
                        for (int i = 0; i < player.Flechazo.Profiles.Count; i++)
                        {
                            if (player.Flechazo.Profiles[i].State == MistakesLife.Core.Devices.FlechazoProfileState.New)
                            {
                                life.LikeFlechazo(i);
                            }
                        }

                        for (int m = 0; m < player.Flechazo.Matches.Count; m++)
                        {
                            if (player.Flechazo.Matches[m].Stage == MistakesLife.Core.Devices.FlechazoMatchStage.New)
                            {
                                life.WriteFlechazo(m);
                            }
                        }
                    }

                    life.AdvanceWeek();
                }
            }

            Debug.LogWarning("Capturas: ningún match pidió plata; no sale pantalla-carta-viene-de.png.");
            return 0;
        }

        /// <summary>
        /// La carta de un evento que se recuerda y tiene testigo (el amigo que pide plata):
        /// muestra el sello "ESTO SE RECUERDA" y la línea "Lo va a notar ..." bajo la opción.
        /// Se juega eligiendo siempre la primera opción hasta que aparece una carta así.
        /// </summary>
        private static int WitnessCard(ContentDatabase content, string folder)
        {
            var life = new LifePresenter(new LifeSession(content, 1));
            for (int step = 0; step < 400 && life.Phase != LifePhase.Over && life.Session.PlayerAgeInYears < 45; step++)
            {
                if (life.Phase == LifePhase.Living)
                {
                    life.AdvanceUntilSomething();
                    continue;
                }

                if (life.Phase != LifePhase.Choosing)
                {
                    break;
                }

                EventView card = life.Snapshot().PendingEvent!;
                if (card.Remembered && card.NoticedBy.Any(line => line.Length > 0))
                {
                    return CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-carta.png"));
                }

                life.Choose(0);
            }

            Debug.LogWarning("Capturas: no apareció una carta con testigo para pantalla-carta.png.");
            return 0;
        }

        /// <summary>
        /// Los estudios: una vida en Chile a los 13 (libreta y curso del colegio) que después
        /// estudia software y a los 20 muestra su libreta del semestre, su sección y su malla.
        /// </summary>
        private static int Studies(ContentDatabase content, string folder)
        {
            var life = new LifePresenter(new LifeSession(content, 1, "pais.chile"));
            int count = 0;
            if (LiveUntil(life, content, "carrera.software.", 13) && life.Phase == LifePhase.Living)
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-libreta.png"), studies: 0);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-curso.png"), studies: 1);
                // D5c: tu sala que se toca, sola y tocando a un compañero.
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-lugar-sala.png"), place: "estudios");
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-lugar-sala-persona.png"), place: "estudios", placePerson: true);

                // D16c, parte 2: tu sala y tu libreta de noche, y lo demás de Estudios.
                Theme.LightMode = false;
                try
                {
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-lugar-sala-noche.png"), place: "estudios");
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-libreta-noche.png"), studies: 0);
                }
                finally
                {
                    Theme.LightMode = true;
                }

                // D15-3b: estudiar un ramo en tu cuaderno. Las vacaciones no tienen clases: se
                // avanza hasta que haya un ramo que estudiar, y cada captura usa una copia de la
                // vida, para que estudiar no le cambie nada a la que sigue.
                for (int week = 0; week < 30 && !CanStudy(life); week++)
                {
                    if (!Settle(life, content, "carrera.software."))
                    {
                        break;
                    }

                    life.Session.Advance(1);
                }

                if (Settle(life, content, "carrera.software."))
                {
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-lugar-sala-clases.png"), place: "estudios");
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-lugar-sala-tocar.png"), place: "estudios", placePerson: true);
                }

                count += MarksAndTest(content, life, folder);

                string[] studyFiles = { "pantalla-estudiar-ramos.png", "pantalla-estudiar-con-quien.png", "pantalla-estudiar-pregunta.png", "pantalla-estudiar-resultado.png" };
                for (int stage = 0; stage < studyFiles.Length && Settle(life, content, "carrera.software."); stage++)
                {
                    var copy = new LifePresenter(LifeSession.LoadFromBytes(content, life.Session.SaveToBytes()));
                    count += CaptureScreen(content, copy, false, Path.Combine(folder, studyFiles[stage]), study: stage);
                }
            }

            // No todas las vidas llegan a la universidad: se busca la primera que a los 20 estudie una carrera.
            bool atUniversity = false;
            for (ulong seed = 1; seed <= 8 && !atUniversity; seed++)
            {
                life = seed == 1 ? life : new LifePresenter(new LifeSession(content, seed, "pais.chile"));
                atUniversity = LiveUntil(life, content, "carrera.software.", 20) && Settle(life, content, "carrera.software.") && life.StudyPlan() != null;
            }

            if (atUniversity)
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-libreta-u.png"), studies: 0);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-seccion.png"), studies: 1);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-malla.png"), studies: 2);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-lugar-aula.png"), place: "estudios");
            }
            else
            {
                Debug.LogWarning("Capturas: a los 20 la vida no estudia una carrera; no salen la sección ni la malla.");
            }

            return count;
        }

        /// <summary>
        /// Tu banco (D6-1c), en una vida de Chile: a los 18, sin cuenta, los bancos para elegir y la
        /// respuesta del primero que te abre; a los 25, la cuenta, la cartola y el aviso de lo que llegó.
        /// </summary>
        /// <summary>
        /// Lo que te mueve (D15-5, ideas 11 y 18): la pantalla principal con las fichas de estado y
        /// las barras con su cambio del mes, todo lo que te mueve en fichas de papel y lo que mueve
        /// la energía. La vida es la de Tu presupuesto (26 años, sola, con pega),
        /// con un horario de tele y dormir temprano, y sus barras de cómo empezaron el mes.
        /// </summary>
        private static int Statuses(ContentDatabase content, string folder)
        {
            var session = new LifeSession(content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            var world = session.World;
            new MistakesLife.Core.Simulation.WeekCycle().AdvanceWeeks(world, (26 * MistakesLife.Core.Time.GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            var player = world.Player;
            double index = world.EconomyOf("pais.chile")!.PriceIndex;
            player.SetFlag(MistakesLife.Core.Economy.HousingRules.LivesOnOwnFlag);
            player.SetFlag("trabajando");
            decimal net = MistakesLife.Core.Economy.PayrollCalculator.ToToday(850000m, index);
            player.Job = new MistakesLife.Core.Economy.Job(MistakesLife.Core.Economy.JobKind.Employee, net, 1);
            player.LastPayslip = new MistakesLife.Core.Economy.Payslip(world.Date, MistakesLife.Core.Economy.JobKind.Employee, net, new List<MistakesLife.Core.Economy.PayslipLine>(), net);
            player.Services.Clear();
            player.Services["servicio.cuentas"] = "servicio.cuentas.normal";
            player.Services["servicio.transporte"] = "servicio.transporte.bus_y_metro";
            player.Services["servicio.celular"] = "servicio.celular.prepago";
            player.Services["servicio.personales"] = "servicio.personales.normal";
            player.GroceryBasketId = "compra.basica";
            player.BudgetSince["servicio.transporte"] = world.Date.TotalWeeks - 35;
            var routine = new MistakesLife.Core.Life.Routine("capturas");
            for (int day = 0; day < MistakesLife.Core.Life.Routine.Days; day++)
            {
                routine.Set(day, MistakesLife.Core.Life.RoutineBlock.Night, day < 5 ? "actividad.tele" : "actividad.dormir_temprano");
            }

            player.Routine = routine;
            player.StatusSince["horario.actividad.tele"] = world.Date.TotalWeeks - 26;
            player.BarsLastMonth["felicidad"] = player.Stats.Happiness - 3;
            player.BarsLastMonth["salud"] = player.Stats.Health;
            player.BarsLastMonth["inteligencia"] = player.Stats.Smarts;
            player.BarsLastMonth["apariencia"] = player.Stats.Looks;
            player.BarsLastMonth["energia"] = player.Stats.Energy + 6;
            var life = new LifePresenter(session);
            int count = 0;
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vida-estados.png"));
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-estados.png"), statuses: "todo");
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-estados-energia.png"), statuses: "energia");

            // Estados que se agravan (idea 33): siete meses con la energía bajo 30 ya es agotamiento.
            player.Stats.Energy = 18;
            player.StatusSince["cansancio"] = world.Date.TotalWeeks - 31;
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-estados-agotado.png"), statuses: "cansancio");

            // La flecha de cómo va cada relación (idea 28): el mes pasado tu gente estaba un poco distinta.
            MistakesLife.Core.Life.StatusSystem.RememberFeelings(world, player);
            // Tu mamá está mejor contigo que el mes pasado y tu papá peor; el resto, igual.
            if (player.MotherId is int mom && player.FeelingsLastMonth.ContainsKey(mom))
            {
                player.FeelingsLastMonth[mom] -= 6;
            }

            if (player.FatherId is int dad && player.FeelingsLastMonth.ContainsKey(dad))
            {
                player.FeelingsLastMonth[dad] += 6;
            }

            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-gente-flechas.png"), people: 0);
            return count;
        }

        /// <summary>
        /// Tu presupuesto (D15-3h2): el anillo con tus gastos, la hoja de decisión de un gasto, el
        /// comprobante timbrado de un cambio y la lista con ese cambio esperando su mes. Para que se
        /// vean todos los grupos, la foto usa una vida armada igual que en BudgetTests: 26 años, sola
        /// en un departamento, con sueldo, cuentas, micro, celular, gastos personales y súper.
        /// </summary>
        /// <summary>
        /// Lo que viene con tu plata (ideas 21 a 24 de Dinero): una vida de 26 años que arrienda, con un
        /// crédito de consumo a medio pagar, la tarjeta y cuatro meses de cuenta. Arriba sale su colchón y
        /// lo que se cobra el mes que viene; abajo, su mes contra el anterior y sus deudas con cuenta regresiva.
        /// </summary>
        private static int MoneyPlan(ContentDatabase content, string folder)
        {
            var session = new LifeSession(content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            var world = session.World;
            new MistakesLife.Core.Simulation.WeekCycle().AdvanceWeeks(world, (26 * MistakesLife.Core.Time.GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            var player = world.Player;
            double index = world.EconomyOf("pais.chile")!.PriceIndex;
            player.SetFlag(MistakesLife.Core.Economy.HousingRules.LivesOnOwnFlag);
            decimal net = MistakesLife.Core.Economy.PayrollCalculator.ToToday(850000m, index);
            player.Services.Clear();
            player.Services["servicio.cuentas"] = "servicio.cuentas.sin_cuidar";
            player.Services["servicio.transporte"] = "servicio.transporte.bus_y_metro";
            player.GroceryBasketId = "compra.basica";
            player.Job = new MistakesLife.Core.Economy.Job(MistakesLife.Core.Economy.JobKind.Employee, net, 1);
            player.LastPayslip = new MistakesLife.Core.Economy.Payslip(world.Date, MistakesLife.Core.Economy.JobKind.Employee, net, new List<MistakesLife.Core.Economy.PayslipLine>(), net);
            player.Lease = new MistakesLife.Core.Economy.Lease("vivienda.departamento", player.Residence!.CommuneId, 380000m, index, 12, 0);
            decimal rent = MistakesLife.Core.Economy.PayrollCalculator.ToToday(380000m, index);
            decimal bus = MistakesLife.Core.Economy.PayrollCalculator.ToToday(48000m, index);
            decimal food = MistakesLife.Core.Economy.PayrollCalculator.ToToday(160000m, index);
            player.LastExpenses = new List<MistakesLife.Core.Economy.PayslipLine>
            {
                new MistakesLife.Core.Economy.PayslipLine("vivienda.departamento", rent),
                new MistakesLife.Core.Economy.PayslipLine("servicio.transporte.bus_y_metro", bus),
                new MistakesLife.Core.Economy.PayslipLine("compra.basica", food),
            };

            // Un mes que alcanza, con todo pagado y, si el banco la da, una tarjeta sin deuda: el primer boceto de Tu mesa.
            decimal good = net * 2.6m;
            MistakesLife.Core.Economy.Job job = player.Job;
            MistakesLife.Core.Economy.Payslip payslip = player.LastPayslip;
            player.Job = new MistakesLife.Core.Economy.Job(MistakesLife.Core.Economy.JobKind.Employee, good, 1);
            player.LastPayslip = new MistakesLife.Core.Economy.Payslip(world.Date, MistakesLife.Core.Economy.JobKind.Employee, good, new List<MistakesLife.Core.Economy.PayslipLine>(), good);
            player.Account = new MistakesLife.Core.Economy.BankAccount("banco.chile.nacional", world.Date);
            player.Money = MistakesLife.Core.Economy.PayrollCalculator.ToToday(12000000m, index);
            var easy = new LifePresenter(session);
            easy.RequestCard("tarjeta.chile.clasica");
            int before = MoneyDayAndNight(content, easy, folder, "pantalla-dinero-alcanza");
            before += CaptureScreen(content, easy, false, Path.Combine(folder, "pantalla-dinero-gastar-micro.png"), money: true, moneySheet: MoneyDoorView.Spend + ":servicio.transporte", height: PhoneHeight);
            player.Job = job;
            player.LastPayslip = payslip;

            // Cuatro meses de cuenta: sueldo, arriendo, micro y súper; el último mes, más gastos personales.
            MistakesLife.Core.Time.GameDate today = world.Date;
            MistakesLife.Core.Time.GameDate Back(int months) => today.AddWeeks(-(months * MistakesLife.Core.Time.GameDate.WeeksPerYear / 12) - 1);
            player.Account = new MistakesLife.Core.Economy.BankAccount("banco.chile.nacional", Back(5));
            for (int month = 4; month >= 1; month--)
            {
                player.Move(Back(month), MistakesLife.Core.Economy.PayrollSystem.SalaryMovement, net);
                player.Move(Back(month), "vivienda.departamento", -rent);
                player.Move(Back(month), "servicio.transporte.bus_y_metro", -bus);
                player.Move(Back(month), "compra.basica", -food);
            }

            player.Move(Back(1), "servicio.personales.normal", -MistakesLife.Core.Economy.PayrollCalculator.ToToday(90000m, index));
            player.Money = MistakesLife.Core.Economy.PayrollCalculator.ToToday(1450000m, index);
            var loan = new MistakesLife.Core.Economy.Debt("deuda.chile.consumo", MistakesLife.Core.Economy.PayrollCalculator.ToToday(1900000m, index), 36, index) { RemainingInstallments = 22 };
            player.AddDebt(loan);
            player.AddDebt(new MistakesLife.Core.Economy.Debt("deuda.chile.tarjeta", MistakesLife.Core.Economy.PayrollCalculator.ToToday(240000m, index), 1, index));

            var life = new LifePresenter(session);
            int count = before + CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-dinero-plan.png"), money: true);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-dinero-final.png"), money: true, moneyEnd: true);

            // Una meta con algo guardado: el chanchito crece y la foto toma color.
            SavingsGoalKindView? kind = life.Savings()?.NewGoals.FirstOrDefault(g => g.Id == "meta.viaje") ?? life.Savings()?.NewGoals.FirstOrDefault();
            if (kind != null)
            {
                life.OpenSavingsGoal(kind.Id, kind.ProductId);
                SavingsGoalView? goal = life.Savings()!.Goals.FirstOrDefault();
                if (goal?.Deposits.LastOrDefault() is SavingsAmountView deposit)
                {
                    life.SaveInGoal(goal.Id, deposit.Amount);
                }
            }

            // Las ventanitas de cada cosa de la mesa y la carta de gastar menos.
            foreach (string sheet in new[] { MoneyThingView.Salary, MoneyThingView.Bills, MoneyThingView.Piggy, MoneyThingView.Card, MoneyDoorView.Spend })
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-dinero-" + sheet + ".png"), money: true, moneySheet: sheet);
            }

            Theme.LightMode = false;
            try
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-dinero-oscuro.png"), money: true);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-dinero-chanchito-oscuro.png"), money: true, moneySheet: MoneyThingView.Piggy);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-dinero-gastar-oscuro.png"), money: true, moneySheet: MoneyDoorView.Spend, height: PhoneHeight);
            }
            finally
            {
                Theme.LightMode = true;
            }

            // Atrasado: las cuentas tapan la mesa.
            player.UnpaidBills = MistakesLife.Core.Economy.PayrollCalculator.ToToday(160000m, index);
            loan.MonthsLate = 2;
            player.Money = 0m;
            count += MoneyDayAndNight(content, life, folder, "pantalla-dinero-atrasado");
            return count + MoneyAt18(content, folder);
        }

        /// <summary>Tu mesa a los 18: sin sueldo ni cuenta, solo tu efectivo, el chanchito vacío y lo que puedes hacer.</summary>
        private static int MoneyAt18(ContentDatabase content, string folder)
        {
            var session = new LifeSession(content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            var world = session.World;
            new MistakesLife.Core.Simulation.WeekCycle().AdvanceWeeks(world, (18 * MistakesLife.Core.Time.GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            world.Player.Account = null;
            world.Player.Money = MistakesLife.Core.Economy.PayrollCalculator.ToToday(45000m, world.EconomyOf("pais.chile")!.PriceIndex);
            return MoneyDayAndNight(content, new LifePresenter(session), folder, "pantalla-dinero-18");
        }

        /// <summary>El alto de un celular de hoy (y del boceto) para un ancho de 1080; las demás capturas usan uno más corto.</summary>
        private const int PhoneHeight = 2340;

        /// <summary>La mesa de día y de noche, para ponerlas al lado del boceto.</summary>
        private static int MoneyDayAndNight(ContentDatabase content, LifePresenter life, string folder, string name)
        {
            int count = CaptureScreen(content, life, false, Path.Combine(folder, name + ".png"), money: true, height: PhoneHeight);
            Theme.LightMode = false;
            try
            {
                return count + CaptureScreen(content, life, false, Path.Combine(folder, name + "-oscuro.png"), money: true, height: PhoneHeight);
            }
            finally
            {
                Theme.LightMode = true;
            }
        }

        /// <summary>
        /// Tu tiempo libre (12-12-2026): una vida de 26 años que arrienda sola en Puente Alto, con pega,
        /// que ya juntó a una amistad y descansó una tarde este mes. Salen la cabecera con el reloj rosa,
        /// las tres pestañas (este mes, a qué se va, ganar tiempo) y la carta de activar la ayuda en la casa.
        /// </summary>
        private static int FreeTime(ContentDatabase content, string folder)
        {
            var session = new LifeSession(content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            var world = session.World;
            new MistakesLife.Core.Simulation.WeekCycle().AdvanceWeeks(world, (26 * MistakesLife.Core.Time.GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            var player = world.Player;
            double index = world.EconomyOf("pais.chile")!.PriceIndex;
            player.SetFlag(MistakesLife.Core.Economy.HousingRules.LivesOnOwnFlag);
            player.SetFlag("trabajando");
            decimal net = MistakesLife.Core.Economy.PayrollCalculator.ToToday(850000m, index);
            player.Job = new MistakesLife.Core.Economy.Job(MistakesLife.Core.Economy.JobKind.Employee, net, 1);
            player.LastPayslip = new MistakesLife.Core.Economy.Payslip(world.Date, MistakesLife.Core.Economy.JobKind.Employee, net, new List<MistakesLife.Core.Economy.PayslipLine>(), net);
            player.Lease = new MistakesLife.Core.Economy.Lease("vivienda.departamento", player.Residence!.CommuneId, 380000m, index, 12, 0);
            player.Services.Clear();
            player.Services["servicio.cuentas"] = "servicio.cuentas.normal";
            player.Services["servicio.transporte"] = "servicio.transporte.bus_y_metro";
            player.Services["servicio.celular"] = "servicio.celular.prepago";
            player.Services["servicio.personales"] = "servicio.personales.normal";
            player.Services["servicio.compras"] = "servicio.compras.a_domicilio";
            player.Services["servicio.ayuda_casa"] = "servicio.ayuda_casa.sin_ayuda";
            player.GroceryBasketId = "compra.basica";
            player.Stats.Energy = Math.Max(player.Stats.Energy, 60);
            // Esta vida se adelantó sin los sistemas de la partida: el horario (que marca desde cuándo hay
            // tiempo libre) se le pone aquí, como lo haría el juego.
            player.Routine ??= new MistakesLife.Core.Life.Routine("adulto");
            var life = new LifePresenter(session);
            if (life.FreeTimePlan() == null)
            {
                Debug.LogWarning("Capturas: esta vida todavía no tiene tiempo libre; no sale pantalla-tiempo-libre.png.");
                return 0;
            }

            // Algo hecho este mes, para que "En qué lo usaste" no salga vacío.
            if (life.Actions("salud").FirstOrDefault(a => a.Id == "accion.descansar" && a.CanAfford) != null)
            {
                life.DoAction("accion.descansar", null);
            }

            int count = 0;
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-tiempo-libre-cabecera.png"));
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-tiempo-libre.png"), freeTime: 0);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-tiempo-libre-a-que-se-va.png"), freeTime: 1);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-tiempo-libre-ganar.png"), freeTime: 2);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-tiempo-libre-carta.png"), freeTime: 3);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-tiempo-libre-acciones.png"), actions: "salud");
            return count;
        }

        private static int Budget(ContentDatabase content, string folder)
        {
            var session = new LifeSession(content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            var world = session.World;
            new MistakesLife.Core.Simulation.WeekCycle().AdvanceWeeks(world, (26 * MistakesLife.Core.Time.GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            var player = world.Player;
            double index = world.EconomyOf("pais.chile")!.PriceIndex;
            player.SetFlag(MistakesLife.Core.Economy.HousingRules.LivesOnOwnFlag);
            player.SetFlag("trabajando");
            decimal net = MistakesLife.Core.Economy.PayrollCalculator.ToToday(850000m, index);
            player.Job = new MistakesLife.Core.Economy.Job(MistakesLife.Core.Economy.JobKind.Employee, net, 1);
            player.LastPayslip = new MistakesLife.Core.Economy.Payslip(world.Date, MistakesLife.Core.Economy.JobKind.Employee, net, new List<MistakesLife.Core.Economy.PayslipLine>(), net);
            player.Lease = new MistakesLife.Core.Economy.Lease("vivienda.departamento", player.Residence!.CommuneId, 380000m, index, 12, 0);
            player.Services.Clear();
            player.Services["servicio.cuentas"] = "servicio.cuentas.normal";
            player.Services["servicio.transporte"] = "servicio.transporte.bus_y_metro";
            player.Services["servicio.celular"] = "servicio.celular.prepago";
            player.Services["servicio.internet"] = "servicio.internet.basico";
            player.Services["servicio.personales"] = "servicio.personales.normal";
            player.GroceryBasketId = "compra.basica";
            player.BudgetSince["servicio.transporte"] = world.Date.TotalWeeks - 35;
            var life = new LifePresenter(session);
            int count = 0;
            if (life.Budget() != null)
            {
                // Tu presupuesto (D15-3h2): el anillo con tus gastos, la hoja de decisión de un gasto,
                // el comprobante timbrado de un cambio y, después, la lista con ese cambio esperando su mes.
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-presupuesto.png"), bank: BankCapture.Budget);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-presupuesto-comparar.png"), bank: BankCapture.BudgetCompare);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-presupuesto-comprobante.png"), bank: BankCapture.BudgetReceipt);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-presupuesto-pendiente.png"), bank: BankCapture.Budget);
            }
            else
            {
                Debug.LogWarning("Capturas: esta vida todavía no tiene presupuesto; no sale pantalla-presupuesto.png.");
            }

            // El banco por dentro con sueldo y gastos de verdad (26-12-2026): la cuenta se abre y la vida
            // sigue dos meses y medio, para ver "te quedaron" y en qué se fue la plata de un mes entero.
            Effect.Parse("jugador.abrir_cuenta('banco.chile.pacifico')").Apply(new EventScope(world, content, player, null, readOnly: false));
            AdvanceSettled(life, content, 10);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-banco-sueldo.png"), bank: BankCapture.Account);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-cartola-sueldo.png"), bank: BankCapture.Statement);

            return count;
        }

        /// <summary>
        /// La tarjeta de tu banco (D15-3h3) con la mejor tarjeta de crédito que le dan, y la misma
        /// bloqueada como se vería en DICOM. Se arma en una copia de la vida, con un sueldo con
        /// contrato, para no cambiar las demás capturas.
        /// </summary>
        private static int BankCard(ContentDatabase content, LifePresenter life, string folder)
        {
            var copy = new LifePresenter(LifeSession.Load(content, life.Session.SaveToText()));
            var world = copy.Session.World;
            var player = world.Player;
            decimal net = MistakesLife.Core.Economy.PayrollCalculator.ToToday(1000000m, world.EconomyOf("pais.chile")!.PriceIndex);
            player.SetFlag("trabajando");
            player.Job = new MistakesLife.Core.Economy.Job(MistakesLife.Core.Economy.JobKind.Employee, net, 1);
            player.LastPayslip = new MistakesLife.Core.Economy.Payslip(world.Date, MistakesLife.Core.Economy.JobKind.Employee, net, new List<MistakesLife.Core.Economy.PayslipLine>(), net);
            CardOfferView? best = copy.Cards()?.Cards.LastOrDefault(c => c.Approved);
            if (best == null)
            {
                Debug.LogWarning("Capturas: el banco no le da ninguna tarjeta ni con sueldo; no salen pantalla-banco-tarjeta.png ni pantalla-banco-bloqueada.png.");
                return 0;
            }

            copy.RequestCard(best.Id);
            int count = CaptureScreen(content, copy, false, Path.Combine(folder, "pantalla-banco-tarjeta.png"), bank: BankCapture.Account);
            // En DICOM como pasa de verdad: un crédito de consumo con cuotas atrasadas.
            Effect.Parse("jugador.endeudarse('deuda.chile.consumo', 600000)").Apply(new EventScope(world, content, player, null, readOnly: false));
            foreach (var debt in player.Debts)
            {
                debt.MonthsLate = 3;
            }

            player.Delinquent = true;
            count += CaptureScreen(content, copy, false, Path.Combine(folder, "pantalla-banco-bloqueada.png"), bank: BankCapture.Account);
            return count;
        }

        /// <summary>
        /// El crédito y las tarjetas cuando el banco dice que sí (D6-2b, D6-2c): una copia de la vida con
        /// contrato pide el crédito, lo firma, lo paga antes, pide la tarjeta, la usa mes y medio
        /// y paga la cuenta. En una copia, para no cambiar las demás capturas.
        /// </summary>
        private static int LoanAndCards(ContentDatabase content, LifePresenter life, string folder)
        {
            var copy = new LifePresenter(LifeSession.Load(content, life.Session.SaveToText()));
            var world = copy.Session.World;
            var player = world.Player;
            decimal net = MistakesLife.Core.Economy.PayrollCalculator.ToToday(1200000m, world.EconomyOf("pais.chile")!.PriceIndex);
            player.SetFlag("trabajando");
            player.Job = new MistakesLife.Core.Economy.Job(MistakesLife.Core.Economy.JobKind.Employee, net, 1);
            player.LastPayslip = new MistakesLife.Core.Economy.Payslip(world.Date, MistakesLife.Core.Economy.JobKind.Employee, net, new List<MistakesLife.Core.Economy.PayslipLine>(), net);

            // El banco pide unos meses en la pega: la vida sigue hasta que le presta, como mucho un año.
            for (int week = 0; week < 52 && !LoanApproved(copy); week++)
            {
                if (copy.Phase == LifePhase.Choosing)
                {
                    copy.Choose(Pick(copy, content, "carrera.software."));
                    continue;
                }

                copy.Session.Advance(1);
            }

            Settle(copy, content, "carrera.software.");
            int count = 0;
            if (LoanApproved(copy))
            {
                count += CaptureScreen(content, copy, false, Path.Combine(folder, "pantalla-credito.png"), bank: BankCapture.Loan);
                count += CaptureScreen(content, copy, false, Path.Combine(folder, "pantalla-credito-respuesta.png"), bank: BankCapture.LoanAnswer);
                count += CaptureScreen(content, copy, false, Path.Combine(folder, "pantalla-credito-firmado.png"), bank: BankCapture.LoanSigned);

                // Con plata de sobra, lo paga antes (la carta con lo que se ahorra).
                player.Move(world.Date, "movimiento.devolucion_impuestos", player.Debts.Sum(d => d.Balance));
                count += CaptureScreen(content, copy, false, Path.Combine(folder, "pantalla-credito-antes.png"), bank: BankCapture.LoanPrepay);
                count += CaptureScreen(content, copy, false, Path.Combine(folder, "casa-credito.png"));
            }
            else
            {
                Debug.LogWarning("Capturas: el banco no presta ni con contrato; no sale pantalla-credito.png.");
            }

            if (!(copy.Cards()?.Cards.Any(c => c.Approved) ?? false))
            {
                Debug.LogWarning("Capturas: el banco no le da ninguna tarjeta; no sale pantalla-tarjetas.png.");
                return count;
            }

            count += CaptureScreen(content, copy, false, Path.Combine(folder, "pantalla-tarjetas.png"), bank: BankCapture.Cards);
            count += CaptureScreen(content, copy, false, Path.Combine(folder, "pantalla-tarjeta-respuesta.png"), bank: BankCapture.CardAnswer);

            // Con la tarjeta: carga todos sus gastos del mes y vive mes y medio, para ver el estado de cuenta y la tarjeta en la mesa.
            foreach (CardExpenseView expense in copy.Cards()?.Use?.Expenses ?? new List<CardExpenseView>())
            {
                copy.SetCardExpense(expense.Key, true);
            }

            for (int week = 0; week < 6; week++)
            {
                if (copy.Phase == LifePhase.Choosing)
                {
                    copy.Choose(Pick(copy, content, "carrera.software."));
                    continue;
                }

                copy.Session.Advance(1);
            }

            Settle(copy, content, "carrera.software.");
            count += CaptureScreen(content, copy, false, Path.Combine(folder, "pantalla-tarjeta-uso.png"), bank: BankCapture.Cards);
            count += CaptureScreen(content, copy, false, Path.Combine(folder, "pantalla-tarjeta-pago.png"), bank: BankCapture.CardPay);
            count += CaptureScreen(content, copy, false, Path.Combine(folder, "casa-tarjeta.png"));
            return count;
        }

        private static int Bank(ContentDatabase content, string folder)
        {
            var life = new LifePresenter(new LifeSession(content, 1, "pais.chile"));
            if (!LiveUntil(life, content, "carrera.software.", 18) || !Settle(life, content, "carrera.software."))
            {
                Debug.LogWarning("Capturas: la vida no llegó a los 18; no salen las pantallas del banco.");
                return 0;
            }

            int count = 0;
            if (life.Bank() == null)
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-banco-elegir.png"), bank: BankCapture.Choose);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-banco-respuesta.png"), bank: BankCapture.Answer);
            }
            else
            {
                Debug.LogWarning("Capturas: a los 18 la vida ya tenía cuenta; no salen pantalla-banco-elegir.png ni pantalla-banco-respuesta.png.");
            }

            // Al cumplir los 25 la vida puede quedar en un momento: se elige antes de mirar el banco.
            if (!LiveUntil(life, content, "carrera.software.", 25) || !Settle(life, content, "carrera.software.") || life.Bank() == null)
            {
                Debug.LogWarning("Capturas: a los 25 la vida no tiene cuenta; no salen la cuenta, la cartola ni el aviso del banco.");
                return count;
            }

            // Lo que llegue desde aquí es lo que avisan el banco y las apps (D15-5b).
            life.TakeNotices();
            for (int week = 0; week < 5; week++)
            {
                if (life.Phase == LifePhase.Choosing)
                {
                    life.Choose(Pick(life, content, "carrera.software."));
                }

                life.Session.Advance(1);
            }

            Settle(life, content, "carrera.software.");
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-banco.png"), bank: BankCapture.Account);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-banco-movimientos.png"), bank: BankCapture.Movements);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-cartola.png"), bank: BankCapture.Statement);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-puntaje.png"), bank: BankCapture.Score);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-aviso-banco.png"), bank: BankCapture.Notice);

            // Los avisos que bajan (D15-5b): un correo, un mensaje de su mamá y un depósito, juntos.
            if (life.Phone().HasPhone && life.Session.World.Player.MotherId is int mother)
            {
                var world = life.Session.World;
                var player = world.Player;
                var scope = new EventScope(world, content, player, null, readOnly: false);
                life.TakeNotices();
                if (player.Mail == null)
                {
                    Effect.Parse("jugador.crear_correo()").Apply(scope);
                }

                Effect.Parse("jugador.instalar_app('app.mensajito')").Apply(scope);
                player.Chats ??= new MistakesLife.Core.Devices.ChatInbox(0);
                Effect.Parse("jugador.recibir_correo('correo.casa.cuentas_vencidas')").Apply(scope);
                player.Chats.Receive(mother, world.Date, "chat.madre.llegaste", false);
                player.Move(world.Date, "movimiento.devolucion_impuestos", 84500m);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-avisos.png"), bank: BankCapture.Notice);

                // Avisos agrupados (D15-6e, idea 31): escriben su mamá y su papá, llegan tres
                // correos y dos movimientos; cada app baja en un solo aviso con cuántas cosas trae.
                Effect.Parse("jugador.recibir_correo('correo.casa.cuentas_vencidas')").Apply(scope);
                Effect.Parse("jugador.recibir_correo('correo.servicio.celular_cambio')").Apply(scope);
                Effect.Parse("jugador.recibir_correo('correo.casa.cuentas_vencidas')").Apply(scope);
                player.Chats.Receive(mother, world.Date, "chat.madre.almuerzo_domingo", false);
                if (player.FatherId is int father)
                {
                    player.Chats.Receive(father, world.Date, "chat.padre.partido", false);
                }

                player.Move(world.Date, "movimiento.propinas", 12000m);
                player.Move(world.Date, "movimiento.devolucion_garantia", 250000m);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-avisos-agrupados.png"), bank: BankCapture.Notice);
            }
            if (life.Phone().HasPhone)
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-celular-banco.png"), phone: PhoneCapture.Bank);
            }
            else
            {
                Debug.LogWarning("Capturas: a los 25 la vida no tiene celular; no sale pantalla-celular-banco.png.");
            }

            // El crédito de consumo (D6-2b): sin un sueldo que se pueda demostrar, el banco dice que no.
            if (life.Loan() != null && !LoanApproved(life))
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-credito-no.png"), bank: BankCapture.LoanAnswer);
            }

            count += LoanAndCards(content, life, folder);
            count += BankCard(content, life, folder);

            if (life.Savings() != null)
            {
                // Tu ahorro (D6-3c): la hoja para elegir dónde guardar, tus metas después de ahorrar de
                // verdad y, en la mesa, la libreta y el certificado del depósito.
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-ahorro-elegir.png"), bank: BankCapture.SavingsChoose);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-ahorro.png"), bank: BankCapture.Savings);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "casa-ahorro.png"));
            }
            else
            {
                Debug.LogWarning("Capturas: esta vida no tiene ahorro en su banco; no sale pantalla-ahorro.png.");
            }

            // Salud (D8-1c): la entrada, un lugar con sus médicos y la ficha médica.
            foreach (string page in new[] { "entrada", "lugar", "ficha" })
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-salud-" + page + ".png"), health: page);
            }

            // Enfermedades comunes (parte 1): la médica dice que es lumbago y por qué, con lo que vio de
            // esta vida (aquí, sin energía). Sin licencia, para no tapar la de la mutual de abajo.
            {
                MistakesLife.Core.Characters.Character player = life.Session.World.Player;
                int energy = player.Stats.Energy;
                player.Stats.Energy = 20;
                Effect.Parse("jugador.anotar_ficha('diagnostico.lumbago')")
                    .Apply(new EventScope(life.Session.World, content, player, null, readOnly: false));
                player.Stats.Energy = energy;
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-consulta.png"), health: "consulta");
            }

            // Salud mental (D8-4b): la médica dice depresión y deriva; primero elegir psicóloga (boceto C) y,
            // después de tres meses de terapia, "Tu terapia" con el ánimo mes a mes (boceto E). Se arma a
            // mano y se quita al final, para que no cambie las capturas que siguen.
            count += TherapyScreens(content, life, folder);

            // Fertilidad (D8-5c): los caminos después de los exámenes y "Tu embarazo" en el mes 5 y en el 8.
            count += FertilityScreens(content, life, folder);

            // La licencia médica (D8-2b, D8-2c): si la vida tiene trabajo, se accidenta en la pega y la mutual
            // le da 18 días de licencia. Salen la vida con la franja roja, la pieza con el reposo y las muletas,
            // y el expediente con su timbre.
            if (GiveSickLeave(content, life))
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-licencia-vida.png"));
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-licencia.png"), health: "licencia");
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-licencia-salud.png"), health: "entrada");
            }
            else
            {
                Debug.LogWarning("Capturas: esta vida no tiene trabajo con licencias; no sale pantalla-licencia.png.");
            }

            // La invalidez (D8-3b): el expediente con el trámite a medio camino y, después, con la
            // invalidez total aprobada (la regla del porcentaje, antes y ahora, y quién te paga).
            // Se arma a mano y se quita al final, para que no cambie las capturas que siguen.
            if (GiveDisability(content, life, approved: false))
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-invalidez-tramite.png"), health: "invalidez");
                GiveDisability(content, life, approved: true);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-invalidez.png"), health: "invalidez");
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-invalidez-salud.png"), health: "entrada");

                // Tu pieza (D8-3b parte 3): la hoja de la primera ayuda (pagar o esperar) y, después de
                // comprar la barra y la silla con brazos, la pieza antes y ahora con las fichas.
                if (life.DisabilityHome() != null)
                {
                    MistakesLife.Core.Characters.Character owner = life.Session.World.Player;
                    decimal money = owner.Money;
                    owner.Money += 500000;
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-pieza-ayuda.png"), health: "ayuda");
                    foreach (DisabilityAidRowView aid in life.DisabilityHome()!.Aids)
                    {
                        MistakesLife.Core.Health.DisabilityAidRules.Buy(life.Session.World, content, owner, aid.Id, used: false);
                    }

                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-pieza.png"), health: "pieza");
                    owner.Money = money;
                }
                else
                {
                    Debug.LogWarning("Capturas: la invalidez no trae ayudas técnicas; no sale pantalla-pieza.png.");
                }

                life.Session.World.Player.Disability = null;
            }
            else
            {
                Debug.LogWarning("Capturas: el país de esta vida no tiene pensión de invalidez; no sale pantalla-invalidez.png.");
            }

            CityMapView? city = life.HousingSearch();
            if (city != null && city.Communes.Count > 0)
            {
                // Dónde vives (D7a-3b): con tu familia, el mapa, la ficha de una comuna, sus avisos y un
                // aviso abierto; después arrienda lo más barato que le alcanza y saca tu casa y tus roomies.
                // Va al final porque arrendar cambia la vida que usan las otras capturas.
                string commune = city.Communes[city.Communes.Count / 2].Id;
                foreach (string page in new[] { "casa", "mapa", "comuna", "avisos", "aviso" })
                {
                    string name = page == "casa" ? "familia" : page;
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vivienda-" + name + ".png"), housing: page, housingCommune: commune);
                }

                // Los avisos de cada comuna, para ver las fotos de las 9 viviendas (D7a-4).
                for (int i = 0; i < city.Communes.Count; i++)
                {
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vivienda-avisos-" + (i + 1) + ".png"), housing: "avisos", housingCommune: city.Communes[i].Id);
                }

                // El mapa va de la comuna más cara a la más barata, y cada lista del aviso más barato al más caro.
                ListingRowView? cheapest = city.Communes
                    .Reverse()
                    .SelectMany(c => life.Listings(c.Id, "alcanza"))
                    .FirstOrDefault();
                bool rented = cheapest != null && life.RentListing(cheapest.Id).Done;
                if (!rented)
                {
                    // Si solo no le alcanza, prueba con su mamá o su papá de aval, como haría un jugador.
                    foreach (ListingRowView row in city.Communes.Reverse().SelectMany(c => life.Listings(c.Id)))
                    {
                        HousingOutView? guarantor = life.Listing(row.Id)?.Outs.FirstOrDefault(o => o.Kind == "aval");
                        if (guarantor != null && life.RentListing(row.Id, guarantor.PersonId).Done)
                        {
                            rented = true;
                            break;
                        }
                    }
                }

                if (!rented)
                {
                    rented = RentForCapture(content, life, city);
                }

                if (rented)
                {
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vivienda-casa.png"), housing: "casa", housingCommune: commune);
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vivienda-roomies.png"), housing: "roomies", housingCommune: commune);
                }
                else
                {
                    Debug.LogWarning("Capturas: a esta vida no le alcanza ningún aviso; no sale pantalla-vivienda-casa.png.");
                }
            }
            else
            {
                Debug.LogWarning("Capturas: esta vida todavía no puede buscar dónde vivir; no sale pantalla-vivienda-mapa.png.");
            }

            count += CaptureOwnedHome(content, life, folder);
            return count;
        }

        /// <summary>
        /// Tu casa (D7b-3a): la vida pasa a ser dueña de la casa del medio de la comuna del medio, con un
        /// crédito por el 70 % (para ver la barra de lo tuyo y lo del banco), y se saca la sección Casa.
        /// Va al final: deja a la vida con casa propia.
        /// </summary>
        private static int CaptureOwnedHome(ContentDatabase content, LifePresenter life, string folder)
        {
            MistakesLife.Core.Worlds.World world = life.Session.World;
            MistakesLife.Core.Characters.Character player = world.Player;
            IReadOnlyList<CommuneDefinition> communes = MistakesLife.Core.Economy.PurchaseRules.Terms(content, player) == null
                ? (IReadOnlyList<CommuneDefinition>)Array.Empty<CommuneDefinition>()
                : MistakesLife.Core.Economy.PurchaseRules.Communes(content, player);
            if (communes.Count == 0 || player.Home != null)
            {
                Debug.LogWarning("Capturas: en el país de esta vida no se compran casas; no sale pantalla-vivienda-tu-casa.png.");
                return 0;
            }

            CommuneDefinition commune = communes[communes.Count / 2];
            IReadOnlyList<MistakesLife.Core.Economy.SaleListing> sales = MistakesLife.Core.Economy.PurchaseRules.Listings(world, content, player, commune.Id);
            MistakesLife.Core.Economy.SaleListing sale = sales[sales.Count / 2];
            var purchase = new MistakesLife.Core.Economy.HomePurchase(sale.Id, sale.CommuneId, sale.TypeId, sale.UnitPrice, sale.BaseCommonFees, sale.Floor, 0, world.Date);
            if (player.Lease != null)
            {
                MistakesLife.Core.Economy.HousingRules.Leave(world.Date, player);
            }

            player.Home = new MistakesLife.Core.Economy.OwnedHome(purchase, world.Date.AddWeeks(-3 * MistakesLife.Core.Time.GameDate.WeeksPerYear)) { LivesThere = true };
            string? mortgage = MistakesLife.Core.Economy.PurchaseRules.Terms(content, player)!.Paperwork?.MortgageDebt;
            if (mortgage != null)
            {
                decimal value = MistakesLife.Core.Economy.HomeValueRules.Money(world, content, player);
                double index = world.EconomyOf(player.Residence!.CountryId)?.PriceIndex ?? 1;
                player.AddDebt(new MistakesLife.Core.Economy.Debt(mortgage, Math.Round(value * 0.7m), 22 * 12, index) { AnnualRate = 0.043 });
            }

            int count = CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vivienda-tu-casa.png"), housing: "casa", housingCommune: commune.Id);
            count += CaptureHomeSale(content, life, folder, commune.Id);
            count += CaptureHomeForeclosure(content, life, folder, commune.Id, string.Empty, ChileForeclosure);
            count += CaptureHomeRental(content, life, folder, commune.Id);
            return count + CaptureHomeSold(content, life, folder, commune.Id);
        }

        /// <summary>
        /// Venderla (D7b-3c): la página para publicar (precio y papel de lo que te queda), el aviso esperando
        /// ofertas con las visitas del mes, las cartas de compradores y la venta paso a paso. Al final la casa
        /// queda sin venta, para seguir con las capturas de Arrendarla.
        /// </summary>
        private static int CaptureHomeSale(ContentDatabase content, LifePresenter life, string folder, string communeId)
        {
            MistakesLife.Core.Worlds.World world = life.Session.World;
            MistakesLife.Core.Characters.Character player = world.Player;
            if (player.Home == null || MistakesLife.Core.Economy.HomeSaleRules.Definition(content, player) == null)
            {
                Debug.LogWarning("Capturas: en el país de esta vida no se venden casas propias; no salen las capturas de Venderla.");
                return 0;
            }

            int count = CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vivienda-vender.png"), housing: "vender", housingCommune: communeId);
            MistakesLife.Core.Economy.HomeSaleRules.List(world, content, player, 1, true);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vivienda-vender-esperando.png"), housing: "vender", housingCommune: communeId);
            MistakesLife.Core.Economy.HomeSaleRules.ReceiveOffers(world, content, player);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vivienda-vender-ofertas.png"), housing: "vender", housingCommune: communeId);
            IReadOnlyList<MistakesLife.Core.Characters.Character> offers = MistakesLife.Core.Economy.HomeSaleRules.Offers(world, player);
            if (offers.Count > 0)
            {
                MistakesLife.Core.Economy.HomeSaleRules.Accept(world, content, player, offers[0]);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vivienda-vender-venta.png"), housing: "vender", housingCommune: communeId);
            }

            player.Home.Sale = null;
            return count;
        }

        /// <summary>
        /// Si dejas de pagar tu casa (D7b-3d), en copias de la vida (la original sigue al día): con 2 dividendos
        /// sin pagar, Tu dividendo atrasado (pantalla-vivienda-dividendo-atrasado.png) y la carta de la llamada de
        /// cobranza (pantalla-remate-cobranza.png); con 6, el juicio (pantalla-vivienda-dividendo-juicio.png) y la
        /// carta del receptor (pantalla-remate-receptor.png); y el remate: la liquidación REMATADA
        /// (pantalla-vivienda-rematada.png) y la carta de la videollamada (pantalla-remate-videollamada.png).
        /// </summary>
        private static int CaptureHomeForeclosure(ContentDatabase content, LifePresenter life, string folder, string communeId, string prefix, string[] moments)
        {
            MistakesLife.Core.Characters.Character original = life.Session.World.Player;
            if (original.Home == null || MistakesLife.Core.Economy.HomeForeclosureRules.Definition(content, original) == null
                || MistakesLife.Core.Economy.HomeKeysRules.Mortgage(content, original) == null)
            {
                Debug.LogWarning("Capturas: esta vida no tiene casa con crédito en un país con remate; no salen las capturas del remate.");
                return 0;
            }

            byte[] saved = life.Session.SaveToBytes();
            LifePresenter Late(int months)
            {
                var copy = new LifePresenter(LifeSession.LoadFromBytes(content, saved));
                MistakesLife.Core.Worlds.World world = copy.Session.World;
                MistakesLife.Core.Characters.Character player = world.Player;
                player.Money = 0;
                MistakesLife.Core.Economy.HomeKeysRules.Mortgage(content, player)!.MonthsLate = months;
                MistakesLife.Core.Economy.HomeForeclosureRules.Month(world, content, player);
                return copy;
            }

            int count = 0;
            MistakesLife.Core.Content.HomeForeclosureDefinition definition = MistakesLife.Core.Economy.HomeForeclosureRules.Definition(content, original)!;
            LifePresenter collection = Late(definition.CollectionMonths);
            count += CaptureScreen(content, collection, false, Path.Combine(folder, "pantalla-" + prefix + "vivienda-dividendo-atrasado.png"), housing: "dividendo", housingCommune: communeId);
            count += CaptureScreen(content, collection, false, Path.Combine(folder, "pantalla-" + prefix + "vivienda-dividendo-repactar.png"), housing: "dividendo-repactar", housingCommune: communeId);
            count += CaptureScreen(content, collection, false, Path.Combine(folder, "pantalla-" + prefix + "vivienda-dividendo-salidas.png"), housing: "dividendo-salidas", housingCommune: communeId);
            count += WaitForMoment(collection, moments[0]) ? CaptureScreen(content, collection, false, Path.Combine(folder, "pantalla-" + prefix + "remate-cobranza.png")) : 0;

            LifePresenter sued = Late(definition.LawsuitMonths);
            count += CaptureScreen(content, sued, false, Path.Combine(folder, "pantalla-" + prefix + "vivienda-dividendo-juicio.png"), housing: "dividendo", housingCommune: communeId);
            count += WaitForMoment(sued, moments[1]) ? CaptureScreen(content, sued, false, Path.Combine(folder, "pantalla-" + prefix + "remate-receptor.png")) : 0;

            // El aviso (o el edicto): faltan pocas semanas para el remate.
            LifePresenter notice = Late(definition.LawsuitMonths);
            notice.Session.World.Player.Home!.Foreclosure!.AuctionWeek = notice.Session.World.Date.TotalWeeks + 4;
            MistakesLife.Core.Economy.HomeForeclosureRules.Answer(notice.Session.World.Player);
            MistakesLife.Core.Economy.HomeForeclosureRules.Week(notice.Session.World, content, notice.Session.World.Player);
            count += WaitForMoment(notice, moments[2]) ? CaptureScreen(content, notice, false, Path.Combine(folder, "pantalla-" + prefix + "remate-aviso.png")) : 0;

            LifePresenter auction = Late(definition.LawsuitMonths);
            MistakesLife.Core.Worlds.World auctionWorld = auction.Session.World;
            MistakesLife.Core.Characters.Character owner = auctionWorld.Player;
            for (int tries = 0; tries < 4 && owner.ForeclosedHome == null && owner.Home?.Foreclosure != null; tries++)
            {
                // El remate llega ya (puede quedar desierto: se vuelve a fijar para esta semana).
                owner.Home.Foreclosure.AuctionWeek = auctionWorld.Date.TotalWeeks;
                MistakesLife.Core.Economy.HomeForeclosureRules.Week(auctionWorld, content, owner);
            }

            if (owner.ForeclosedHome == null)
            {
                Debug.LogWarning("Capturas: el remate no se adjudicó; no salen la liquidación ni la videollamada.");
                return count;
            }

            count += CaptureScreen(content, auction, false, Path.Combine(folder, "pantalla-" + prefix + "vivienda-rematada.png"), housing: "rematada", housingCommune: communeId);
            count += WaitForMoment(auction, moments[3]) ? CaptureScreen(content, auction, false, Path.Combine(folder, "pantalla-" + prefix + "remate-videollamada.png")) : 0;
            return count;
        }

        /// <summary>Los momentos del remate en Chile, en orden: cobranza, receptor, aviso y remate.</summary>
        private static readonly string[] ChileForeclosure = { "evento.chile.remate.cobranza", "evento.chile.remate.receptor", "evento.chile.remate.aviso", "evento.chile.remate.videollamada" };

        /// <summary>Los mismos en Argentina: carta documento, oficial de justicia, edicto y subasta.</summary>
        private static readonly string[] ArgentinaForeclosure = { "evento.argentina.remate.carta", "evento.argentina.remate.oficial", "evento.argentina.remate.edicto", "evento.argentina.remate.subasta" };

        /// <summary>
        /// Tu cuota UVA en Argentina (D7b-3d-4): una vida de 30 años en Caballito, con su departamento, un crédito
        /// UVA que ya se lleva el 34 % de su sueldo y una pareja con quien vive. Saca la página en la app del banco
        /// al día (sola y pagando entre los dos) y después lo mismo que en Chile si deja de pagar.
        /// </summary>
        private static int ArgentinaHomeQuota(ContentDatabase content, string folder)
        {
            var life = new LifePresenter(new LifeSession(content, 21, "pais.argentina"));
            MistakesLife.Core.Worlds.World world = life.Session.World;
            for (int year = 0; year < 40 && world.Player.AgeInYears(world.Date) < 30 && life.Phase != LifePhase.Over; year++)
            {
                AdvanceSettled(life, content, MistakesLife.Core.Time.GameDate.WeeksPerYear);
            }

            if (!Settle(life, content, null) || world.Player.Residence?.CountryId != "pais.argentina")
            {
                Debug.LogWarning("Capturas: la vida de Argentina no llegó a los 30; no salen las capturas de la cuota UVA.");
                return 0;
            }

            // Con los precios de hoy: 30 años de inflación argentina dejan los montos en billones.
            Newtonsoft.Json.Linq.JObject saved = Newtonsoft.Json.Linq.JObject.Parse(life.Session.SaveToText());
            foreach (Newtonsoft.Json.Linq.JToken economy in saved.SelectTokens("$..economies[*]"))
            {
                economy["priceIndex"] = 1;
                economy["indexHistory"] = new Newtonsoft.Json.Linq.JArray();
            }

            life = new LifePresenter(LifeSession.Load(content, saved.ToString()));
            world = life.Session.World;
            MistakesLife.Core.Characters.Character player = world.Player;

            const string CommuneId = "comuna.caballito";
            var scope = new EventScope(world, content, player, null, readOnly: false);
            if (player.Phone == null)
            {
                Effect.Parse("jugador.dar_celular()").Apply(scope);
            }

            player.Account = null;
            Effect.Parse("jugador.abrir_cuenta('banco.argentina.patria')").Apply(scope);
            MistakesLife.Core.Economy.ListingRules.MoveTo(world, content, player, CommuneId);
            if (player.Lease != null)
            {
                MistakesLife.Core.Economy.HousingRules.Leave(world.Date, player);
            }

            MistakesLife.Core.Economy.SaleListing sale = MistakesLife.Core.Economy.PurchaseRules.Listings(world, content, player, CommuneId)[0];
            var purchase = new MistakesLife.Core.Economy.HomePurchase(sale.Id, CommuneId, sale.TypeId, sale.UnitPrice, sale.BaseCommonFees, sale.Floor, 0, world.Date) { PaidWith = "banco.argentina.patria" };
            player.Home = new MistakesLife.Core.Economy.OwnedHome(purchase, world.Date.AddWeeks(-3 * MistakesLife.Core.Time.GameDate.WeeksPerYear)) { LivesThere = true };
            player.SetFlag(MistakesLife.Core.Economy.HousingRules.LivesOnOwnFlag);
            decimal value = MistakesLife.Core.Economy.HomeValueRules.Money(world, content, player);
            double index = world.EconomyOf("pais.argentina")?.PriceIndex ?? 1;
            player.AddDebt(new MistakesLife.Core.Economy.Debt("deuda.argentina.hipotecario_uva", Math.Round(value * 0.6m), 30 * 12, index) { AnnualRate = 0.067 });

            // El sueldo con que la cuota se lleva el 34 % (la del boceto), y una pareja que gana lo mismo.
            decimal quota = MistakesLife.Core.Economy.HomeKeysRules.Dividend(world, content, player);
            decimal net = Math.Round(quota / 0.34m);
            var partner = new MistakesLife.Core.Characters.Character(world.NextCharacterId(), "Lucía", "Sosa", MistakesLife.Core.Characters.Sex.Female, player.BirthDate,
                new MistakesLife.Core.Characters.Personality(50, 50, 50, 50, 50), new MistakesLife.Core.Characters.Stats(80, 80, 50)) { Residence = player.Residence };
            world.AddCharacter(partner);
            foreach (MistakesLife.Core.Characters.Character person in new[] { player, partner })
            {
                person.Job = new MistakesLife.Core.Economy.Job(MistakesLife.Core.Economy.JobKind.Employee, net, 1);
                person.LastPayslip = new MistakesLife.Core.Economy.Payslip(world.Date, MistakesLife.Core.Economy.JobKind.Employee, net, new List<MistakesLife.Core.Economy.PayslipLine>(), net);
            }

            if (player.PartnerId is int old && world.TryGetCharacter(old, out MistakesLife.Core.Characters.Character? before))
            {
                before!.PartnerId = null;
            }

            player.PartnerId = partner.Id;
            partner.PartnerId = player.Id;
            player.CoupleStage = partner.CoupleStage = MistakesLife.Core.Characters.CoupleStage.LivingTogether;
            MistakesLife.Core.Characters.Relationship feelings = MistakesLife.Core.Life.RelationshipRules.Edit(world, partner, player);
            feelings.Affection = 90;
            feelings.Trust = 90;

            int count = CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-argentina-cuota-uva.png"), housing: "banco-dividendo", housingCommune: CommuneId);
            count += CaptureHomeForeclosure(content, life, folder, CommuneId, "argentina-", ArgentinaForeclosure);
            life.AskPartnerPay();
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-argentina-cuota-uva-pareja.png"), housing: "banco-dividendo", housingCommune: CommuneId);
            return count;
        }

        /// <summary>Vendida (D7b-3c): se vende a la primera oferta y se saca la liquidación con la última foto.</summary>
        private static int CaptureHomeSold(ContentDatabase content, LifePresenter life, string folder, string communeId)
        {
            MistakesLife.Core.Worlds.World world = life.Session.World;
            MistakesLife.Core.Characters.Character player = world.Player;
            if (player.Home == null || MistakesLife.Core.Economy.HomeSaleRules.Definition(content, player) == null)
            {
                return 0;
            }

            player.Home.Rental = null;
            MistakesLife.Core.Economy.HomeSaleRules.List(world, content, player, 1, true);
            MistakesLife.Core.Economy.HomeSaleRules.ReceiveOffers(world, content, player);
            IReadOnlyList<MistakesLife.Core.Characters.Character> offers = MistakesLife.Core.Economy.HomeSaleRules.Offers(world, player);
            if (offers.Count == 0)
            {
                return 0;
            }

            MistakesLife.Core.Economy.HomeSaleRules.Accept(world, content, player, offers[0]);
            MistakesLife.Core.Economy.HomeSaleRules.Complete(world, content, player);
            return CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vivienda-vendida.png"), housing: "vender", housingCommune: communeId);
        }

        /// <summary>
        /// Arrendarla (D7b-3b): la vida deja de vivir en su casa (como si arrendara en otro lado), se saca
        /// la página para publicarla; después la publica con corredor, le escriben los postulantes y se saca
        /// la página con sus fichas; al final elige al primero y se saca la página con su arrendatario.
        /// </summary>
        private static int CaptureHomeRental(ContentDatabase content, LifePresenter life, string folder, string communeId)
        {
            MistakesLife.Core.Worlds.World world = life.Session.World;
            MistakesLife.Core.Characters.Character player = world.Player;
            if (player.Home == null || MistakesLife.Core.Economy.HomeRentalRules.Definition(content, player) == null)
            {
                Debug.LogWarning("Capturas: en el país de esta vida no se arriendan casas propias; no salen las capturas de Arrendarla.");
                return 0;
            }

            player.Home.LivesThere = false;
            int count = CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vivienda-arrendar.png"), housing: "arrendar", housingCommune: communeId);
            MistakesLife.Core.Economy.HomeRentalRules.List(world, content, player, 1, 1, true);

            // D7b-3b-2 (idea 10): un aviso copió tus fotos; primero lo ves en "Avisos parecidos al tuyo", y
            // cuando llegan los postulantes alguien ya cayó. Después lo bajas y pones la denuncia.
            MistakesLife.Core.Economy.HomeRental listed = player.Home.Rental!;
            listed.CopiedRent = MistakesLife.Core.Economy.HomeRentalRules.Rounded(listed.BaseRent * 0.7m);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vivienda-aviso-falso.png"), housing: "arrendar", housingCommune: communeId);
            MistakesLife.Core.Economy.HomeRentalRules.ReceiveApplicants(world, content, player);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vivienda-aviso-copiado.png"), housing: "arrendar", housingCommune: communeId);
            MistakesLife.Core.Economy.CopiedListingRules.TakeDown(world, player);
            MistakesLife.Core.Economy.CopiedListingRules.Report(world, player);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vivienda-arrendar-postulantes.png"), housing: "arrendar", housingCommune: communeId);
            IReadOnlyList<MistakesLife.Core.Characters.Character> applicants = MistakesLife.Core.Economy.HomeRentalRules.Applicants(world, player);
            if (applicants.Count > 0)
            {
                MistakesLife.Core.Economy.HomeRentalRules.Accept(world, content, player, applicants[0]);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vivienda-arrendada.png"), housing: "arrendar", housingCommune: communeId);

                // El reajuste con contraoferta (idea 13): sube 6 % y te pide dejarlo en la mitad.
                MistakesLife.Core.Economy.HomeRental adjusted = player.Home.Rental!;
                adjusted.AdjustFromIndex = adjusted.AdjustedPriceIndex;
                adjusted.AdjustedPriceIndex *= 1.06;
                adjusted.AdjustAskIndex = adjusted.AdjustFromIndex * 1.03;
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vivienda-reajuste.png"), housing: "arrendar", housingCommune: communeId);
                MistakesLife.Core.Economy.RentAdjustmentRules.Answer(world, player, true);

                // Cuando el arriendo sale mal (D7b-3b-2): te debe dos meses, y después lo demandas.
                MistakesLife.Core.Economy.HomeRental rental = player.Home.Rental!;
                rental.Trouble = MistakesLife.Core.Economy.RentTroubleStage.Late;
                rental.MonthsOwed = 2;
                rental.Owed = rental.MonthlyRent * 2;
                rental.MonthsIn = 3;
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vivienda-arriendo-atrasado.png"), housing: "arrendar", housingCommune: communeId);
                MistakesLife.Core.Economy.RentTroubleRules.Sue(world, content, player);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vivienda-arriendo-juicio.png"), housing: "arrendar", housingCommune: communeId);

                // Al lanzamiento te devuelven la casa y dejas tu referencia (idea 8).
                MistakesLife.Core.Economy.RentTroubleRules.Evict(world, player);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vivienda-resena.png"), housing: "arrendar", housingCommune: communeId);
            }

            return count;
        }

        /// <summary>Si el banco le presta hoy el crédito que muestran las capturas (el tercer monto, en el plazo del medio).</summary>
        private static bool LoanApproved(LifePresenter life)
        {
            LoanView? loan = life.Loan();
            if (loan == null || loan.Amounts.Count == 0)
            {
                return false;
            }

            decimal amount = loan.Amounts[Mathf.Min(2, loan.Amounts.Count - 1)];
            return life.LoanQuote(amount, loan.Terms[loan.Terms.Count / 2])?.Approved ?? false;
        }

        /// <summary>Qué parte del banco se abre encima de la vida en una captura.</summary>
        private enum BankCapture
        {
            None,
            Choose,
            Answer,
            Account,
            Movements,
            Statement,
            Notice,
            Score,
            Loan,
            LoanAnswer,
            LoanSigned,
            LoanPrepay,
            Cards,
            CardAnswer,
            CardPay,
            Budget,
            BudgetCompare,
            BudgetReceipt,
            SavingsChoose,
            Savings,
        }

        /// <summary>
        /// Tu búsqueda (D15-3g): una vida que estudió software, a los 25, sin pega y buscando con
        /// celular; en Trabajo se ve cuánto lleva, sus números y la vitrina con tres avisos de Vacante.
        /// </summary>
        private static int JobSearch(ContentDatabase content, string folder)
        {
            var life = new LifePresenter(new LifeSession(content, 1, "pais.chile"));
            if (!LiveUntil(life, content, "carrera.software.", 25) || !Settle(life, content, "carrera.software."))
            {
                Debug.LogWarning("Capturas: la vida no llegó a los 25; no sale pantalla-busqueda.png.");
                return 0;
            }

            var scope = new EventScope(life.Session.World, content, life.Session.World.Player, null, readOnly: false);
            if (life.Session.World.Player.Phone == null)
            {
                Effect.Parse("jugador.dar_celular()").Apply(scope);
            }

            // A los 25 esta vida ya trabaja en software: renuncia para que Trabajo sea tu búsqueda.
            if (life.Session.World.Player.Job != null)
            {
                Effect.Parse("jugador.dejar_trabajo()").Apply(scope);
            }

            Effect.Parse("jugador.marcar('buscando_trabajo')").Apply(scope);
            // Busca por portales, como en el boceto (así cuentan las semanas y se ve "Por Portales de empleo").
            Effect.Parse("jugador.buscar_trabajo('busqueda.forma.portales')").Apply(scope);
            for (int week = 0; week < 3; week++)
            {
                AdvanceSettled(life, content, 1);
                Settle(life, content, "carrera.software.");
            }

            if (life.Phase != LifePhase.Living || life.JobSearchPage()?.Searching != true)
            {
                Debug.LogWarning("Capturas: la vida dejó de buscar pega; no sale pantalla-busqueda.png.");
                return 0;
            }

            // Sin la app del portal, la tarjeta dice "vacante.cl · para ti hoy" (la web); después se baja.
            int count = 0;
            _keepVitrina = true;
            try
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-busqueda-web.png"), team: 0);
            }
            finally
            {
                _keepVitrina = false;
            }

            return count + CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-busqueda.png"), team: 0);
        }

        /// <summary>
        /// El portal de empleo (D15-3d): una vida que estudió software, a los 25, buscando pega con
        /// celular; postula a los avisos que cumple durante tres semanas para que lleguen respuestas.
        /// </summary>
        private static int JobPortal(ContentDatabase content, string folder, string country, string name)
        {
            var life = new LifePresenter(new LifeSession(content, 1, country));
            if (!LiveUntil(life, content, "carrera.software.", 25) || !Settle(life, content, "carrera.software."))
            {
                Debug.LogWarning("Capturas: la vida no llegó a los 25; no sale pantalla-" + name + ".png.");
                return 0;
            }

            var scope = new EventScope(life.Session.World, content, life.Session.World.Player, null, readOnly: false);
            if (life.Session.World.Player.Phone == null)
            {
                Effect.Parse("jugador.dar_celular()").Apply(scope);
            }

            Effect.Parse("jugador.marcar('buscando_trabajo')").Apply(scope);
            for (int week = 0; week < 3; week++)
            {
                JobPortalView? portal = life.JobPortal();
                if (portal == null)
                {
                    Debug.LogWarning("Capturas: " + country + " no tiene portal de empleo; no sale pantalla-" + name + ".png.");
                    return 0;
                }

                foreach (JobPostingView posting in portal.Postings.Where(p => !p.Blocked).Take(3))
                {
                    if (life.Phase == LifePhase.Living && life.Session.World.Player.JobSearch?.Stage != MistakesLife.Core.Economy.JobSearchStage.Offer
                        && life.Session.World.Player.HasFlag(MistakesLife.Core.Economy.JobSearchRules.SearchingFlag))
                    {
                        life.ApplyToPosting(posting.Id);
                    }
                }

                // D15-3e: si llamaron al minuto, la llamada se contesta antes de seguir.
                Settle(life, content, "carrera.software.");
                life.Session.Advance(1);
                Settle(life, content, "carrera.software.");
            }

            // Para que se vea "Nuevo para ti": una semana con avisos de su carrera.
            for (int week = 0; week < 8 && !(life.JobPortal()?.Postings.Any(p => p.Yours) ?? true); week++)
            {
                AdvanceSettled(life, content, 1);
                Settle(life, content, "carrera.software.");
            }

            // Sin la app (14-12-2026): Tu búsqueda abre el portal en la web, como una página sencilla.
            // Se saca primero, antes de que las capturas bajen las apps de la vida.
            int count = 0;
            _keepVitrina = true;
            try
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-" + name + "-web.png"), phone: PhoneCapture.JobPortal);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-" + name + "-web-aviso.png"), phone: PhoneCapture.JobPosting);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-" + name + "-web-postulaciones.png"), phone: PhoneCapture.JobApplications);
                if (name == "vacante")
                {
                    Theme.LightMode = false;
                    try
                    {
                        count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-" + name + "-web-oscuro.png"), phone: PhoneCapture.JobPortal);
                    }
                    finally
                    {
                        Theme.LightMode = true;
                    }
                }
            }
            finally
            {
                _keepVitrina = false;
            }

            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-" + name + ".png"), phone: PhoneCapture.JobPortal);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-" + name + "-aviso.png"), phone: PhoneCapture.JobPosting);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-" + name + "-postulaciones.png"), phone: PhoneCapture.JobApplications);
            return count;
        }

        /// <summary>El video que se abre en las capturas de MiTubo.</summary>
        private static string _mituboVideo = string.Empty;

        /// <summary>
        /// MiTubo parte 1 (ver gratis): una vida de 22 años en Chile con celular, MiTubo y Mensajito.
        /// Su mamá y alguien más de su gente tienen canal con videos. La portada en oscuro y en claro;
        /// el video de su mamá con me gusta, suscrita y comentado (con la respuesta); el panel para
        /// compartir; y Tú, con lo que más mira.
        /// </summary>
        private static int MiTubo(ContentDatabase content, string folder)
        {
            var life = new LifePresenter(new LifeSession(content, 1, "pais.chile"));
            if (!LiveUntil(life, content, "carrera.software.", 22) || !Settle(life, content, "carrera.software."))
            {
                Debug.LogWarning("Capturas: la vida no llegó a los 22; no sale pantalla-mitubo.png.");
                return 0;
            }

            MistakesLife.Core.Characters.Character player = life.Session.World.Player;
            var scope = new EventScope(life.Session.World, content, player, null, readOnly: false);
            if (player.Phone == null)
            {
                Effect.Parse("jugador.dar_celular()").Apply(scope);
            }

            Effect.Parse("jugador.instalar_app('app.mitubo')").Apply(scope);
            Effect.Parse("jugador.instalar_app('app.mensajito')").Apply(scope);
            var random = new MistakesLife.Core.Randomness.GameRandom(11);
            var people = MistakesLife.Core.Devices.MiTuboRules.People(life.Session.World, player)
                .Where(p => p.IsAlive && p.AgeInYears(life.Session.World.Date) >= MistakesLife.Core.Devices.MiTuboRules.AccountAge)
                .OrderBy(p => p.Id == player.MotherId ? 0 : 1).ThenBy(p => p.Id)
                .Take(2)
                .ToList();
            if (people.Count == 0)
            {
                Debug.LogWarning("Capturas: la vida de MiTubo no tiene gente; no sale pantalla-mitubo.png.");
                return 0;
            }

            foreach (MistakesLife.Core.Characters.Character person in people)
            {
                if (person.MiTuboChannel == null)
                {
                    MistakesLife.Core.Devices.MiTuboSystem.Open(life.Session.World, content, person, random);
                }
            }

            AdvanceSettled(life, content, 6);
            foreach (MistakesLife.Core.Characters.Character person in people)
            {
                MistakesLife.Core.Devices.MiTuboSystem.Upload(life.Session.World, content, person, random);
            }

            AdvanceSettled(life, content, 1);
            if (!Settle(life, content, "carrera.software.") || life.MiTubo() == null)
            {
                Debug.LogWarning("Capturas: no hay MiTubo en el celular; no sale pantalla-mitubo.png.");
                return 0;
            }

            // Lo que mira: unos videos de su tema (así la portada y Tú muestran lo que le interesa).
            foreach (MiTuboCardView seen in life.MiTubo()!.Videos.Where(v => v.Figure == null).Take(4))
            {
                life.WatchMiTubo(seen.Key);
            }

            int count = CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mitubo.png"), phone: PhoneCapture.MiTuboHome);
            MiTuboScreen.ScrollForCapture = "cortos";
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mitubo-cortos.png"), phone: PhoneCapture.MiTuboHome);
            MiTuboScreen.ScrollForCapture = string.Empty;
            Theme.LightMode = false;
            try
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mitubo-oscuro.png"), phone: PhoneCapture.MiTuboHome);
            }
            finally
            {
                Theme.LightMode = true;
            }

            MistakesLife.Core.Characters.Character creator = people[0];
            _mituboVideo = MistakesLife.Core.Devices.MiTuboRules.PersonVideoKey(creator.Id, creator.MiTuboChannel!.Videos.Count - 1);
            life.OpenMiTubo();
            life.WatchMiTubo(_mituboVideo);
            life.LikeMiTubo(_mituboVideo);
            life.SubscribeMiTubo(MistakesLife.Core.Devices.MiTuboRules.PersonChannelKey(creator.Id));
            life.CommentMiTubo(_mituboVideo, 0);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mitubo-video.png"), phone: PhoneCapture.MiTuboWatch);
            MiTuboScreen.ScrollForCapture = "comentarios";
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mitubo-comentarios.png"), phone: PhoneCapture.MiTuboWatch);

            MiTuboScreen.OpenPanelForCapture("compartir");
            MiTuboScreen.ScrollForCapture = "compartir";
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mitubo-compartir.png"), phone: PhoneCapture.MiTuboWatch);
            MiTuboScreen.OpenPanelForCapture(string.Empty);
            MiTuboScreen.ScrollForCapture = string.Empty;

            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mitubo-tu.png"), phone: PhoneCapture.MiTuboProfile);
            count += MiTuboStudio(content, folder, life);
            return count;
        }

        /// <summary>Configuración en una hoja (D16d, parte 3): de día y de noche, y cada una de sus ventanitas.</summary>
        private static int SettingsSheet(ContentDatabase content, string folder, LifePresenter life)
        {
            int count = CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-configuracion.png"), settings: SettingsScreen.Window.None, height: SketchHeight);
            Theme.LightMode = false;
            MistakesLife.Unity.Settings.NightMode = true;
            try
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-configuracion-noche.png"), settings: SettingsScreen.Window.None, height: SketchHeight);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-configuracion-ver-mejor-noche.png"), settings: SettingsScreen.Window.SeeAndHear, height: SketchHeight);
            }
            finally
            {
                MistakesLife.Unity.Settings.NightMode = false;
                Theme.LightMode = true;
            }

            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-configuracion-ver-mejor.png"), settings: SettingsScreen.Window.SeeAndHear, height: SketchHeight);
            // Con la letra más grande nada se corta: la hoja y la ventanita se deslizan.
            MistakesLife.Unity.Settings.Letter = LetterSize.Larger;
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-configuracion-letra-grande.png"), settings: SettingsScreen.Window.None, height: SketchHeight);
            MistakesLife.Unity.Settings.Letter = LetterSize.Normal;
            // El filtro rojo-verde y el contraste puestos, para ver la muestra con ellos.
            MistakesLife.Unity.Settings.HighContrast = true;
            MistakesLife.Unity.Settings.ColorFilter = ColorFilterMode.RedGreen;
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-configuracion-filtro-rojo-verde.png"), settings: SettingsScreen.Window.SeeAndHear, height: SketchHeight);
            MistakesLife.Unity.Settings.ColorFilter = ColorFilterMode.None;
            MistakesLife.Unity.Settings.HighContrast = false;
            // Con Estudios apagado, para que se vea la diferencia.
            life.Session.SetQuietTopic(MistakesLife.Core.Events.MomentTopics.Studies, true);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-configuracion-detiene.png"), settings: SettingsScreen.Window.Stops, height: SketchHeight);
            life.Session.SetQuietTopic(MistakesLife.Core.Events.MomentTopics.Studies, false);
            // Con un cambio pendiente, para que se vea el timbre (y después se anula).
            MistakesLife.Core.Worlds.LifePace lived = life.Session.Pace;
            life.Session.ChangePace(lived == MistakesLife.Core.Worlds.LifePace.Intense ? MistakesLife.Core.Worlds.LifePace.Agile : MistakesLife.Core.Worlds.LifePace.Intense);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-configuracion-forma.png"), settings: SettingsScreen.Window.Pace, height: SketchHeight);
            life.Session.ChangePace(lived);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-configuracion-sonidos.png"), settings: SettingsScreen.Window.Sounds, height: SketchHeight);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-configuracion-como-venia.png"), settings: SettingsScreen.Window.Reset, height: SketchHeight);
            // En un celular más corto la hoja se desliza y el pie sigue a la vista.
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-configuracion-corta.png"), settings: SettingsScreen.Window.None);
            return count;
        }

        /// <summary>
        /// La Tienda del menú (A "La repisa"): la repisa antes de comprar, las cinco fichas, el pago de prueba, la
        /// boleta con el agradecimiento, el pago en espera, la repisa con lo comprado y Tus compras.
        /// </summary>
        private static int MenuStore(ContentDatabase content, string folder, LifePresenter life)
        {
            int count = 0;
            void Shot(string name, StoreScreen.Page page, string product = StoreCatalog.Creator) =>
                count += CaptureScreen(content, life, true, Path.Combine(folder, "pantalla-tienda-" + name + ".png"), store: page, storeProduct: product);

            var book = new PurchaseBook();
            PurchaseStore.UseForCapture(book);
            Shot("repisa", StoreScreen.Page.Shelf);
            Shot("ficha-creador", StoreScreen.Page.Product);
            Shot("ficha-pasado", StoreScreen.Page.Product, StoreCatalog.TimeMachine);
            Shot("ficha-aliento", StoreScreen.Page.Product, StoreCatalog.SecondWind);
            Shot("ficha-anuncios", StoreScreen.Page.Product, StoreCatalog.NoAds);
            Shot("ficha-paises", StoreScreen.Page.Product, StoreCatalog.Countries);
            Shot("pago", StoreScreen.Page.Pay);
            book.Register("captura-1", StoreCatalog.Creator, "US$3,99", PurchaseState.Paid);
            Shot("boleta", StoreScreen.Page.Receipt);
            book.Register("captura-2", StoreCatalog.TimeMachine, "US$3,99", PurchaseState.Pending);
            Shot("en-espera", StoreScreen.Page.Waiting, StoreCatalog.TimeMachine);
            Shot("repisa-comprado", StoreScreen.Page.Shelf);
            Shot("tus-compras", StoreScreen.Page.Purchases);
            PurchaseStore.UseForCapture(null);
            return count;
        }

        /// <summary>
        /// MiTubo parte 2 (tu canal y crear, paquete Creador de contenido): la misma vida compra el
        /// paquete. Abrir tu canal; el estudio en sus 5 pasos (categoría, la carta de idea, cómo lo
        /// haces, la miniatura, el título); ¡Subido!; y tu canal con sus videos un mes después.
        /// </summary>
        private static int MiTuboStudio(ContentDatabase content, string folder, LifePresenter life)
        {
            var world = life.Session.World;
            MistakesLife.Core.Characters.Character player = world.Player;
            life.Session.OwnedPacks.Add(MistakesLife.Core.Devices.MiTuboStudioRules.CreatorPack);
            int count = CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mitubo-abrir-canal.png"), phone: PhoneCapture.MiTuboProfile);
            if (!life.OpenMiTuboChannel(0))
            {
                Debug.LogWarning("Capturas: no se pudo abrir el canal de MiTubo; no salen las del estudio.");
                return count;
            }

            // Parte 3: el canal recién abierto, sin videos, invita a grabar el primero con tus temas.
            MiTuboScreen.ScrollForCapture = "arriba";
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mitubo-canal-vacio.png"), phone: PhoneCapture.MiTuboProfile);
            MiTuboScreen.ScrollForCapture = string.Empty;

            // Dos videos de antes, para que tu canal tenga historia (con tiempo libre de sobra).
            foreach (string idea in new[] { "mitubo.idea.cocina.primera_vez", "mitubo.idea.cocina.almuerzo_barato" })
            {
                player.FreeTime = null;
                life.PublishMiTubo(new MistakesLife.Core.Devices.MiTuboDraft { CategoryId = "mitubo.cat.cocina", IdeaId = idea, Title = 1, Thumbnail = 1 });
                AdvanceSettled(life, content, 5);
            }

            player.FreeTime = null;
            MiTuboScreen.StudioForCapture(1, new MistakesLife.Core.Devices.MiTuboDraft());
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mitubo-crear-1.png"), phone: PhoneCapture.MiTuboStudio);
            var draft = new MistakesLife.Core.Devices.MiTuboDraft { CategoryId = "mitubo.cat.cocina" };
            MiTuboScreen.StudioForCapture(2, draft);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mitubo-crear-2.png"), phone: PhoneCapture.MiTuboStudio);
            draft = new MistakesLife.Core.Devices.MiTuboDraft { CategoryId = "mitubo.cat.cocina", IdeaId = "mitubo.idea.cocina.receta_abuela" };
            var family = MistakesLife.Core.Devices.MiTuboStudioRules.Partner(world, player, "familia");
            if (family == null)
            {
                draft.IdeaId = "mitubo.idea.cocina.almuerzo_barato";
            }
            else
            {
                draft.WithId = family.Id;
            }

            MiTuboScreen.StudioForCapture(3, draft);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mitubo-crear-3.png"), phone: PhoneCapture.MiTuboStudio);
            draft.Thumbnail = 1;
            MiTuboScreen.StudioForCapture(4, draft);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mitubo-crear-4.png"), phone: PhoneCapture.MiTuboStudio);
            draft.Title = 1;
            MiTuboScreen.StudioForCapture(5, draft);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mitubo-crear-5.png"), phone: PhoneCapture.MiTuboStudio);

            MiTuboPublishedView published = life.PublishMiTubo(draft);
            if (!published.Done)
            {
                Debug.LogWarning("Capturas: no se pudo publicar en MiTubo (" + published.Refusal + "); no sale ¡Subido!.");
                return count;
            }

            MiTuboScreen.StudioForCapture(6, draft, published);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mitubo-subido.png"), phone: PhoneCapture.MiTuboStudio);
            AdvanceSettled(life, content, 3);
            MiTuboScreen.StartStudio();
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mitubo-canal.png"), phone: PhoneCapture.MiTuboProfile);
            count += MiTuboAfter(content, folder, life);
            return count;
        }

        /// <summary>El video tuyo que se abre en las capturas de "después de subir" (su posición en tu canal).</summary>
        private static string _mituboOwn = string.Empty;

        /// <summary>
        /// MiTubo parte 3 (después de subir): un video al que le fue bien (tu gente lo comentó y
        /// compartió, llegó a mil vistas, comentan desconocidos): sus avisos y comentarios, lo por
        /// revisar, la carta para moderar, las estadísticas; y uno recién subido que nadie vio,
        /// con la hoja para mandarlo por Mensajito.
        /// </summary>
        private static int MiTuboAfter(ContentDatabase content, string folder, LifePresenter life)
        {
            var world = life.Session.World;
            MistakesLife.Core.Characters.Character player = world.Player;
            foreach (MistakesLife.Core.Characters.Character person in MistakesLife.Core.Devices.MiTuboRules.People(world, player))
            {
                MistakesLife.Core.Life.RelationshipRules.Edit(world, person, player).Affection = 90;
            }

            MistakesLife.Core.Devices.MiTuboStudio studio = MistakesLife.Core.Devices.MiTuboStudioRules.Studio(player)!;
            MistakesLife.Core.Devices.MiTuboOwnVideo? good = null;
            for (int tries = 0; tries < 4; tries++)
            {
                player.FreeTime = null;
                life.PublishMiTubo(new MistakesLife.Core.Devices.MiTuboDraft { CategoryId = "mitubo.cat.cocina", IdeaId = "mitubo.idea.cocina.almuerzo_barato", Title = 1, Thumbnail = 1 });
                good = studio.Videos[studio.Videos.Count - 1];
                MistakesLife.Core.Devices.MiTuboStudioRules.SetTargetViewsForCaptures(good, 1800 + (tries * 400));
                AdvanceSettled(life, content, 3);
                if (good.Thread.Any(MistakesLife.Core.Devices.MiTuboAfterRules.ToReview))
                {
                    break;
                }
            }

            if (good == null)
            {
                return 0;
            }

            int index = studio.Videos.ToList().IndexOf(good);
            _mituboOwn = index.ToString(System.Globalization.CultureInfo.InvariantCulture);
            MiTuboVideoPageView? page = life.MiTuboOwnVideo(index);
            if (page == null)
            {
                return 0;
            }

            // Los avisos se marcan vistos al abrir el video: solo la primera captura los muestra con NUEVO.
            MiTuboScreen.MyVideoForCapture(false, false, -1);
            int count = CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mitubo-tu-video.png"), phone: PhoneCapture.MiTuboMyVideo);
            MiTuboScreen.MyVideoForCapture(false, false, -1);
            MiTuboScreen.ScrollForCapture = "pestanas";
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mitubo-tu-video-comentarios.png"), phone: PhoneCapture.MiTuboMyVideo);
            MiTuboScreen.MyVideoForCapture(false, true, -1);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mitubo-tu-video-revisar.png"), phone: PhoneCapture.MiTuboMyVideo);
            MiTuboScreen.ScrollForCapture = string.Empty;
            MiTuboOwnCommentView? target = page.CommentList.FirstOrDefault(c => c.ToReview) ?? page.CommentList.FirstOrDefault(c => c.Options.Count > 0);
            if (target != null)
            {
                MiTuboScreen.MyVideoForCapture(false, target.ToReview, target.Index);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mitubo-tu-video-carta.png"), phone: PhoneCapture.MiTuboMyVideo);
            }

            MiTuboScreen.MyVideoForCapture(true, false, -1);
            MiTuboScreen.ScrollForCapture = "pestanas";
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mitubo-tu-video-estadisticas.png"), phone: PhoneCapture.MiTuboMyVideo);
            MiTuboScreen.MyVideoForCapture(true, false, -1);
            MiTuboScreen.ScrollForCapture = "curva";
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mitubo-tu-video-curva.png"), phone: PhoneCapture.MiTuboMyVideo);
            MiTuboScreen.ScrollForCapture = string.Empty;

            // Uno recién subido que nadie vio (con la hoja para mandarlo abierta).
            player.FreeTime = null;
            life.PublishMiTubo(new MistakesLife.Core.Devices.MiTuboDraft { CategoryId = "mitubo.cat.cocina", IdeaId = "mitubo.idea.cocina.primera_vez", Title = 0, Thumbnail = 0 });
            MistakesLife.Core.Devices.MiTuboOwnVideo fresh = studio.Videos[studio.Videos.Count - 1];
            MistakesLife.Core.Devices.MiTuboStudioRules.SetTargetViewsForCaptures(fresh, 4);
            _mituboOwn = (studio.Videos.Count - 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
            MiTuboScreen.MyVideoForCapture(false, false, -1, "compartir");
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mitubo-tu-video-nadie.png"), phone: PhoneCapture.MiTuboMyVideo);
            MiTuboScreen.MyVideoForCapture(false, false, -1);
            count += MiTuboLive(folder, content, life);
            return count;
        }

        /// <summary>
        /// MiTubo parte 4 (el directo): prepararlo (canal chico, con la meta de aportes cerrada, y
        /// canal grande), el chat en vivo, la carta para resolver a alguien pesado o al curioso, la
        /// encuesta y el resumen con su recibo.
        /// </summary>
        private static int MiTuboLive(string folder, ContentDatabase content, LifePresenter life)
        {
            var world = life.Session.World;
            MistakesLife.Core.Characters.Character player = world.Player;
            MistakesLife.Core.Devices.MiTuboStudio studio = MistakesLife.Core.Devices.MiTuboStudioRules.Studio(player)!;
            player.FreeTime = null;
            var draft = new MistakesLife.Core.Devices.MiTuboLiveDraft { CategoryId = "mitubo.cat.cocina" };
            MiTuboScreen.LiveForCapture(draft);
            int count = CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mitubo-directo-preparar.png"), phone: PhoneCapture.MiTuboLive);

            // Un canal que ya puede recibir aportes, con alguien de tu gente moderando.
            MistakesLife.Core.Devices.MiTuboLiveRules.GrowForCaptures(world, studio, 2400);
            draft.Goal = MistakesLife.Core.Devices.MiTuboLiveRules.GoalMicrophone;
            var helpers = MistakesLife.Core.Devices.MiTuboLiveRules.Moderators(world, player);
            draft.ModeratorId = helpers.Count > 0 ? helpers[0].Id : (int?)null;
            string refusal = life.StartMiTuboLive(draft);
            if (refusal.Length > 0)
            {
                Debug.LogWarning("Capturas: no empezó el directo de MiTubo (" + refusal + "); no salen las del chat.");
                return count;
            }

            bool card = false;
            for (int i = 0; i < 12 && life.MiTuboLive()?.Finished == false; i++)
            {
                life.NextMiTuboLive();
                MiTuboLiveView view = life.MiTuboLive()!;
                if (view.Answers.Count > 0)
                {
                    if (!card)
                    {
                        card = true;
                        count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mitubo-directo-carta.png"), phone: PhoneCapture.MiTuboLive);
                    }

                    life.AnswerMiTuboLive(view.Answers[view.Answers.Count > 3 ? 0 : 1].Id);
                }

                if (i == 6)
                {
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mitubo-directo-vivo.png"), phone: PhoneCapture.MiTuboLive);
                    if (view.Actions.Any(a => a.Id == MistakesLife.Core.Devices.MiTuboLiveRules.ActionPoll && a.Open))
                    {
                        life.ActMiTuboLive(MistakesLife.Core.Devices.MiTuboLiveRules.ActionPoll);
                        count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mitubo-directo-encuesta.png"), phone: PhoneCapture.MiTuboLive);
                    }
                }
            }

            if (life.MiTuboLive()?.Finished == false)
            {
                life.FinishMiTuboLive();
            }

            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mitubo-directo-resumen.png"), phone: PhoneCapture.MiTuboLive);
            life.CloseMiTuboLive(true);
            return count;
        }

        /// <summary>La app cuya ficha se abre en las capturas de Vitrina.</summary>
        private static string _vitrinaApp = string.Empty;

        /// <summary>Con true, las capturas no bajan solas las apps que la vida pide (para ver Vitrina con sus sugerencias).</summary>
        private static bool _keepVitrina;

        /// <summary>
        /// Desde Vitrina (parte 2) las apps de tu vida no aparecen solas: se bajan. Las capturas las bajan
        /// como lo haría quien juega (el banco, el portal, la app de casas y Mercado), para que las demás
        /// pantallas se vean como siempre.
        /// </summary>
        private static void DownloadLifeApps(LifePresenter life)
        {
            if (life.Session.Pending != null || life.Session.World.Player.Phone == null)
            {
                return;
            }

            foreach (MistakesLife.Core.Devices.AppSuggestion suggestion in MistakesLife.Core.Devices.AppStoreRules.Suggestions(life.Session.World, life.Session.Content, life.Session.World.Player))
            {
                if (suggestion.FromLife)
                {
                    life.DownloadApp(suggestion.AppId);
                }
            }
        }

        /// <summary>
        /// Vitrina parte 2: una vida de 25 años en Chile con celular y cuenta en el banco: "Para ti" con lo
        /// que su vida le pide (el banco, Mi Techo, Mercado) y lo que usa su gente, en oscuro y en claro, y
        /// todas las apps. Después una vida de 12 años: la ficha de Instante con el candado de la edad y la
        /// carta al centro de crear la cuenta igual.
        /// </summary>
        private static int Vitrina(ContentDatabase content, string folder)
        {
            var life = new LifePresenter(new LifeSession(content, 1, "pais.chile"));
            if (!LiveUntil(life, content, "carrera.software.", 25) || !Settle(life, content, "carrera.software."))
            {
                Debug.LogWarning("Capturas: la vida no llegó a los 25; no sale pantalla-vitrina.png.");
                return 0;
            }

            MistakesLife.Core.Characters.Character player = life.Session.World.Player;
            var scope = new EventScope(life.Session.World, content, player, null, readOnly: false);
            if (player.Phone == null)
            {
                Effect.Parse("jugador.dar_celular()").Apply(scope);
            }

            if (player.Account == null)
            {
                Effect.Parse("jugador.abrir_cuenta('banco.chile.nacional')").Apply(scope);
            }

            int count = 0;
            _keepVitrina = true;
            try
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vitrina.png"), phone: PhoneCapture.VitrinaForYou);
                Theme.LightMode = false;
                try
                {
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vitrina-oscuro.png"), phone: PhoneCapture.VitrinaForYou);
                }
                finally
                {
                    Theme.LightMode = true;
                }

                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vitrina-todas.png"), phone: PhoneCapture.VitrinaAll);
                _vitrinaApp = "app.banco";
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vitrina-ficha-banco.png"), phone: PhoneCapture.VitrinaApp);

                // Parte 3: la ficha de una red que ya tienes, con las reseñas de tu gente y Borrar del celular.
                MistakesLife.Core.Content.AppDefinition instante = content.App("app.instante")!;
                if (MistakesLife.Core.Devices.AppStoreRules.Status(life.Session.World, player, instante) == MistakesLife.Core.Devices.AppStoreStatus.Available)
                {
                    life.DownloadApp("app.instante");
                }

                _vitrinaApp = "app.instante";
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vitrina-ficha-resenas.png"), phone: PhoneCapture.VitrinaApp);
                count += VitrinaParentalControl(content, folder);
                count += VitrinaFakeAndPermissions(content, life, folder);

                var kid = new LifePresenter(new LifeSession(content, 2, "pais.chile"));
                if (!LiveUntil(kid, content, null, 12) || !Settle(kid, content, null))
                {
                    Debug.LogWarning("Capturas: la vida no llegó a los 12; no sale pantalla-vitrina-ficha.png.");
                    return count;
                }

                MistakesLife.Core.Characters.Character child = kid.Session.World.Player;
                if (child.Phone == null)
                {
                    Effect.Parse("jugador.dar_celular()").Apply(new EventScope(kid.Session.World, content, child, null, readOnly: false));
                }

                _vitrinaApp = "app.instante";
                if (kid.Vitrina()?.All.FirstOrDefault(a => a.AppId == _vitrinaApp)?.CanLie != true)
                {
                    Debug.LogWarning("Capturas: a los 12 no se puede mentir en Instante; no sale pantalla-vitrina-ficha.png.");
                    return count;
                }

                count += CaptureScreen(content, kid, false, Path.Combine(folder, "pantalla-vitrina-ficha.png"), phone: PhoneCapture.VitrinaApp);
                if (kid.AskToLieForApp(_vitrinaApp))
                {
                    count += CaptureScreen(content, kid, false, Path.Combine(folder, "pantalla-vitrina-carta.png"));
                }
            }
            finally
            {
                _keepVitrina = false;
            }

            return count;
        }

        /// <summary>
        /// Vitrina parte 3b: la carta de permisos al abrir Instante por primera vez (idea 5) y la app falsa
        /// casi igual a la del banco (idea 4): Todas con la falsa al lado de la verdadera, su ficha y la carta
        /// que pide tu clave. La falsa sale con su probabilidad de cada año; aquí se fuerza con su marca.
        /// </summary>
        private static int VitrinaFakeAndPermissions(ContentDatabase content, LifePresenter life, string folder)
        {
            int count = 0;
            MistakesLife.Core.Characters.Character player = life.Session.World.Player;
            if (life.AskAppPermissions("app.instante"))
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vitrina-carta-permisos.png"));
                life.Session.Choose(1);
                _vitrinaApp = "app.instante";
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vitrina-ficha-permisos.png"), phone: PhoneCapture.VitrinaApp);
            }

            if (player.Phone!.Has(MistakesLife.Core.Devices.AppStoreRules.BankAppId))
            {
                Debug.LogWarning("Capturas: ya tiene la app del banco; no sale pantalla-vitrina-ficha-falsa.png.");
                return count;
            }

            player.SetFlag(MistakesLife.Core.Devices.AppStoreRules.FakeAskedPrefix + "app.banco_falso");
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vitrina-todas-falsa.png"), phone: PhoneCapture.VitrinaAll);
            _vitrinaApp = "app.banco_falso";
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vitrina-ficha-falsa.png"), phone: PhoneCapture.VitrinaApp);
            if (life.DownloadFakeApp("app.banco_falso"))
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vitrina-carta-falsa.png"));
            }

            return count;
        }

        /// <summary>
        /// Vitrina parte 3, control parental (idea 7): una vida de 13 años en Chile cuya mamá (o papá) es
        /// estricta. La ficha de Instante dice "Pedirle permiso a tu mamá" y la carta al centro para pedirlo.
        /// Se busca la primera semilla con una mamá así (se sabe al nacer), sin tocar a nadie.
        /// </summary>
        private static int VitrinaParentalControl(ContentDatabase content, string folder)
        {
            for (ulong seed = 3; seed < 60; seed++)
            {
                var session = new LifeSession(content, seed, "pais.chile");
                MistakesLife.Core.Characters.Character? parent = MistakesLife.Core.Devices.AppStoreRules.Guardian(session.World, session.World.Player);
                if (parent == null || parent.Personality.Conscientiousness < MistakesLife.Core.Devices.AppStoreRules.StrictParent)
                {
                    continue;
                }

                var kid = new LifePresenter(session);
                if (!LiveUntil(kid, content, null, 13) || !Settle(kid, content, null))
                {
                    continue;
                }

                MistakesLife.Core.Characters.Character child = kid.Session.World.Player;
                if (child.Phone == null)
                {
                    Effect.Parse("jugador.dar_celular()").Apply(new EventScope(kid.Session.World, content, child, null, readOnly: false));
                }

                _vitrinaApp = "app.instante";
                if (kid.Vitrina()?.All.FirstOrDefault(a => a.AppId == _vitrinaApp)?.NeedsPermission != true)
                {
                    continue;
                }

                int count = CaptureScreen(content, kid, false, Path.Combine(folder, "pantalla-vitrina-ficha-permiso.png"), phone: PhoneCapture.VitrinaApp);
                if (kid.AskParentForApp(_vitrinaApp))
                {
                    count += CaptureScreen(content, kid, false, Path.Combine(folder, "pantalla-vitrina-carta-permiso.png"));
                }

                return count;
            }

            Debug.LogWarning("Capturas: ninguna vida de 13 años con control parental; no sale pantalla-vitrina-ficha-permiso.png.");
            return 0;
        }

        /// <summary>Lo que se abre en las capturas de la ficha y de comprar en Mercado.</summary>
        private static string _mercadoInstrument = "accion.chile.banco_nacional";

        /// <summary>
        /// Mercado (D9c): una vida de 26 años en Chile con celular, cuenta en el banco y plata.
        /// Hoy en modo oscuro y en modo claro, la ficha de una empresa, la página de comprar, el
        /// gráfico de la semana y el del año, y,
        /// después de comprar acciones, un fondo y dólares y de dejar pasar unas semanas, Lo tuyo.
        /// </summary>
        private static int Mercado(ContentDatabase content, string folder)
        {
            const string share = "accion.chile.banco_nacional";
            // La misma vida de las capturas del banco: estudia software y a los 25 ya tiene su cuenta.
            var life = new LifePresenter(new LifeSession(content, 1, "pais.chile"));
            if (!LiveUntil(life, content, "carrera.software.", 26) || !Settle(life, content, "carrera.software."))
            {
                Debug.LogWarning("Capturas: la vida no llegó a los 26; no sale pantalla-mercado.png.");
                return 0;
            }

            MistakesLife.Core.Characters.Character player = life.Session.World.Player;
            var scope = new EventScope(life.Session.World, content, player, null, readOnly: false);
            if (player.Phone == null)
            {
                Effect.Parse("jugador.dar_celular()").Apply(scope);
            }

            AdvanceSettled(life, content, 2);
            if (!Settle(life, content, "carrera.software.") || life.Mercado() == null || life.MercadoCard(share) == null)
            {
                Debug.LogWarning("Capturas: no hay Mercado en el celular; no sale pantalla-mercado.png.");
                return 0;
            }

            if (player.Account == null)
            {
                // Sin cuenta no se puede comprar (ni sale la junta): se abre una en el banco de la bolsa.
                Effect.Parse("jugador.abrir_cuenta('banco.chile.nacional')").Apply(new EventScope(life.Session.World, content, player, null, readOnly: false));
            }

            if (player.Account == null)
            {
                Debug.LogWarning("Capturas: la vida de Mercado no tiene cuenta en el banco; comprar y Lo tuyo salen sin compras.");
            }

            // Ahorros para invertir (la plata se pone al final: así nada de la vida anterior se la lleva).
            player.Money = Math.Max(player.Money, 4000000m);

            int count = CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mercado.png"), phone: PhoneCapture.MercadoToday);
            Theme.LightMode = false;
            try
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mercado-oscuro.png"), phone: PhoneCapture.MercadoToday);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mercado-ficha-oscuro.png"), phone: PhoneCapture.MercadoCard);
            }
            finally
            {
                Theme.LightMode = true;
            }

            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mercado-bolsa.png"), phone: PhoneCapture.MercadoMarket);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mercado-ficha.png"), phone: PhoneCapture.MercadoCard);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mercado-comprar.png"), phone: PhoneCapture.MercadoBuy);

            // Comprar con precio límite: 200 acciones solo si bajan un 5 %.
            MercadoScreen.PrepareOrderForCapture(200, true, -5);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mercado-orden-limite.png"), phone: PhoneCapture.MercadoBuy);
            MercadoScreen.PrepareOrderForCapture(1, false, 0);

            // La ficha de la empresa con más hechos marcados en el año (con su lista "Lo que pasó").
            string? busiest = life.Mercado()?.Sectors.SelectMany(r => r.Rows)
                .Select(r => life.MercadoCard(r.InstrumentId))
                .Where(c => c != null && c.Charts.Count > 2 && c.Charts[2].Events.Count > 0)
                .OrderByDescending(c => c!.Charts[2].Events.Count)
                .FirstOrDefault()?.Row.InstrumentId;
            if (busiest != null)
            {
                _mercadoInstrument = busiest;
                MercadoScreen.ChartPeriod = 2;
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mercado-hechos.png"), phone: PhoneCapture.MercadoCard);
                MercadoScreen.ChartPeriod = 1;
                _mercadoInstrument = share;
            }
            else
            {
                Debug.LogWarning("Capturas: ninguna empresa informó hechos en el año; no sale pantalla-mercado-hechos.png.");
            }

            // Un dato de adentro (Mercado, parte 3c-2): su mamá trabaja en el banco y le cuenta que
            // se viene algo bueno. Se ve en Hoy ("Te contaron") y en la ficha, con la advertencia.
            MistakesLife.Core.Economy.StockMarket? bolsa = life.Session.World.StockMarketOf("pais.chile");
            int? motherId = player.MotherId;
            if (bolsa != null && motherId.HasValue && life.Session.World.TryGetCharacter(motherId.Value, out MistakesLife.Core.Characters.Character? mother) && mother.IsAlive)
            {
                MistakesLife.Core.Economy.StockTipRules.TellNow(life.Session.World, bolsa, player, mother, share, true, true, life.Session.World.Date.AddWeeks(-1));
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mercado-dato.png"), phone: PhoneCapture.MercadoToday);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mercado-dato-ficha.png"), phone: PhoneCapture.MercadoCard);
            }
            else
            {
                Debug.LogWarning("Capturas: la vida de Mercado no tiene mamá viva; no sale pantalla-mercado-dato.png.");
            }

            // Los otros dos periodos del gráfico de línea (el de partida es el mes).
            MercadoScreen.ChartPeriod = 0;
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mercado-semana.png"), phone: PhoneCapture.MercadoToday);
            MercadoScreen.ChartPeriod = 2;
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mercado-ficha-ano.png"), phone: PhoneCapture.MercadoCard);
            MercadoScreen.ChartPeriod = 1;

            life.BuyStock(share, Math.Max(1, life.MercadoCard(share)!.MaxUnits / 4));
            life.BuyStock("fondo.chile.acciones_mundo", Math.Max(1, life.MercadoCard("fondo.chile.acciones_mundo")?.MaxUnits / 3 ?? 1));
            life.BuyStock("dolar.chile", Math.Max(1, life.MercadoCard("dolar.chile")?.MaxUnits / 3 ?? 1));
            AdvanceSettled(life, content, 6);
            Settle(life, content, "carrera.software.");

            // La junta de accionistas (Mercado, parte 4a): llega la citación de la empresa en la que
            // tiene acciones, vota a favor del dividendo y por la persona independiente, y se ve en
            // la ficha (la tabla, quién vota y su parte) y en Hoy.
            MistakesLife.Core.Economy.StockMarket? junta = life.Session.World.StockMarketOf("pais.chile");
            MistakesLife.Core.Content.StockMarketDefinition? reglas = MistakesLife.Core.Economy.StockMarketRules.For(content, player);
            if (junta != null && reglas?.Meeting != null)
            {
                MistakesLife.Core.Time.GameDate citacion = life.Session.World.Date;
                while (citacion.WeekOfYear != reglas.Meeting.Week - reglas.Meeting.NoticeWeeks)
                {
                    citacion = citacion.AddWeeks(1);
                }

                MistakesLife.Core.Economy.StockMeetingRules.Call(life.Session.World, content, junta, reglas, citacion);
                life.VoteStockMeeting(share, MistakesLife.Core.Economy.StockMeetingVote.InFavor, MistakesLife.Core.Economy.StockMeetingDirector.Independent);
                MercadoScreen.ShowMeetingForCapture = true;
                try
                {
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mercado-junta.png"), phone: PhoneCapture.MercadoCard);
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mercado-junta-hoy.png"), phone: PhoneCapture.MercadoToday);
                }
                finally
                {
                    MercadoScreen.ShowMeetingForCapture = false;
                }
            }

            // Dos órdenes con precio límite esperando: vender la mitad si sube 8 % y comprar más fondo si baja 6 %.
            int held = life.Mercado()?.Holdings.FirstOrDefault(h => h.Row.InstrumentId == share)?.Row.Units ?? 0;
            if (held > 1)
            {
                life.PlaceStockOrder(share, held / 2, false, 8);
            }

            life.PlaceStockOrder("fondo.chile.acciones_chile", 10, true, -6);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mercado-lo-tuyo.png"), phone: PhoneCapture.MercadoYours);
            return count;
        }

        /// <summary>
        /// Flechazo (D9b): una vida de 25 años en Chile con la app. Un perfil de Descubrir en modo
        /// oscuro y en modo claro; después da me gusta hasta que hay match y muestra el ¡Flechazo! y
        /// la conversación (le escribe primero).
        /// </summary>
        private static int Flechazo(ContentDatabase content, string folder)
        {
            var life = new LifePresenter(new LifeSession(content, 1, "pais.chile"));
            if (!LiveUntil(life, content, null, 25) || !Settle(life, content, null))
            {
                Debug.LogWarning("Capturas: la vida no llegó a los 25; no sale pantalla-flechazo.png.");
                return 0;
            }

            var scope = new EventScope(life.Session.World, content, life.Session.World.Player, null, readOnly: false);
            if (life.Session.World.Player.Phone == null)
            {
                Effect.Parse("jugador.dar_celular()").Apply(scope);
            }

            Effect.Parse("jugador.instalar_app('app.flechazo')").Apply(scope);
            AdvanceSettled(life, content, 1);
            if (!Settle(life, content, null) || life.Flechazo() == null || life.Flechazo()!.Profiles.Count == 0)
            {
                Debug.LogWarning("Capturas: Flechazo no tiene perfiles; no sale pantalla-flechazo.png.");
                return 0;
            }

            int count = CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-flechazo.png"), phone: PhoneCapture.FlechazoDiscover);
            Theme.LightMode = false;
            try
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-flechazo-oscuro.png"), phone: PhoneCapture.FlechazoDiscover);
            }
            finally
            {
                Theme.LightMode = true;
            }

            for (int week = 0; week < 8 && life.Flechazo() is FlechazoView view && view.Matches.Count == 0; week++)
            {
                foreach (FlechazoProfileView profile in view.Profiles)
                {
                    if (life.LikeFlechazo(profile.Index))
                    {
                        break;
                    }
                }

                if (life.Flechazo()!.Matches.Count == 0)
                {
                    AdvanceSettled(life, content, 1);
                    Settle(life, content, null);
                }
            }

            FlechazoView? matched = life.Flechazo();
            if (matched == null || matched.Matches.Count == 0)
            {
                Debug.LogWarning("Capturas: no hubo match en Flechazo; no sale pantalla-flechazo-match.png.");
                return count;
            }

            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-flechazo-match.png"), phone: PhoneCapture.FlechazoMatch);
            // Le escribe a sus matches hasta que alguien le contesta (a veces lo dejan en visto).
            foreach (FlechazoMatchView match in matched.Matches)
            {
                if (match.CanWrite)
                {
                    life.WriteFlechazo(match.Index);
                }

                if (life.Flechazo()!.Matches.Any(m => m.Replies.Count > 0))
                {
                    break;
                }
            }

            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-flechazo-chat.png"), phone: PhoneCapture.FlechazoChat);
            return count;
        }

        /// <summary>
        /// Las llamadas del celular (D15-3e): una vida de 25 años con título de software que busca
        /// pega. Una empresa del portal la llama (suena), corta y queda perdida (la app Llamadas con
        /// "Devolver la llamada"), la devuelve y contesta (la pregunta 2 con la conversación escrita)
        /// y, si le va bien, la oferta en la misma llamada (si no, otra empresa llama la semana siguiente).
        /// </summary>
        private static int Calls(ContentDatabase content, string folder)
        {
            var life = new LifePresenter(new LifeSession(content, 1, "pais.chile"));
            if (!LiveUntil(life, content, "carrera.software.", 25) || !Settle(life, content, "carrera.software."))
            {
                Debug.LogWarning("Capturas: la vida no llegó a los 25; no salen las pantallas de llamada.");
                return 0;
            }

            MistakesLife.Core.Characters.Character player = life.Session.World.Player;
            var scope = new EventScope(life.Session.World, content, player, null, readOnly: false);
            if (player.Phone == null)
            {
                Effect.Parse("jugador.dar_celular()").Apply(scope);
            }

            if (player.Job != null)
            {
                Effect.Parse("jugador.dejar_trabajo()").Apply(scope);
            }

            Effect.Parse("jugador.marcar('buscando_trabajo')").Apply(scope);
            if (!RingForCapture(life, content))
            {
                Debug.LogWarning("Capturas: no sonó ninguna llamada; no salen las pantallas de llamada.");
                return 0;
            }

            int count = CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-llamada.png"), phone: PhoneCapture.Call);
            life.HangUpCall();
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-llamadas.png"), phone: PhoneCapture.CallLog);
            life.CallBack();
            life.AnswerCall();
            life.AnswerCallQuestion(0);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-llamada-pregunta.png"), phone: PhoneCapture.Call);
            for (int tries = 0; tries < 6; tries++)
            {
                while (life.Call()?.Question != null)
                {
                    life.AnswerCallQuestion(0);
                }

                if (life.FinishCall() == MistakesLife.Core.Economy.JobCallOutcome.Offer)
                {
                    return count + CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-llamada-oferta.png"), phone: PhoneCapture.Call);
                }

                Settle(life, content, "carrera.software.");
                life.Session.Advance(1);
                Settle(life, content, "carrera.software.");
                if (!RingForCapture(life, content))
                {
                    break;
                }

                life.AnswerCall();
            }

            Debug.LogWarning("Capturas: ninguna empresa ofreció la pega por teléfono; no sale pantalla-llamada-oferta.png.");
            return count;
        }

        /// <summary>
        /// La entrevista en la oficina (D15-3f): una vida de 25 años con título de software, citada
        /// por un aviso de su carrera. El día de la cita (la sala de reuniones en 3D con quien sería su
        /// jefa o jefe), una pregunta, la pretensión de renta con las cifras del aviso y la oferta en
        /// persona (empresa chica). Después, en una empresa grande, la carta oferta por correo.
        /// </summary>
        private static int Meetings(ContentDatabase content, string folder)
        {
            var life = new LifePresenter(new LifeSession(content, 1, "pais.chile"));
            if (!LiveUntil(life, content, "carrera.software.", 25) || !Settle(life, content, "carrera.software."))
            {
                Debug.LogWarning("Capturas: la vida no llegó a los 25; no salen las pantallas de la entrevista.");
                return 0;
            }

            MistakesLife.Core.Characters.Character player = life.Session.World.Player;
            var scope = new EventScope(life.Session.World, content, player, null, readOnly: false);
            if (player.Phone == null)
            {
                Effect.Parse("jugador.dar_celular()").Apply(scope);
            }

            Effect.Parse("jugador.marcar('buscando_trabajo')").Apply(scope);
            int count = 0;
            bool inPerson = false;
            for (int tries = 0; tries < 8 && !inPerson; tries++)
            {
                if (!CiteForCapture(life, content, "empresa.tamano.micro"))
                {
                    Debug.LogWarning("Capturas: no hubo cita en la oficina; no salen las pantallas de la entrevista.");
                    return count;
                }

                if (tries == 0)
                {
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-entrevista-cita.png"));
                }

                life.StartMeeting();
                life.AnswerMeetingQuestion(0);
                if (tries == 0)
                {
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-entrevista-pregunta.png"));
                }

                life.AnswerMeetingQuestion(0);
                if (tries == 0)
                {
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-entrevista-renta.png"));
                }

                life.AnswerMeetingQuestion(1);
                life.FinishMeeting();
                if (life.Meeting()?.Stage == MeetingStage.Offer)
                {
                    inPerson = true;
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-entrevista-oferta.png"));
                }
                else
                {
                    // El azar de la entrevista es el de la semana: otra semana, otra suerte.
                    NextWeekForCapture(life, content);
                }
            }

            if (!inPerson)
            {
                Debug.LogWarning("Capturas: nunca ofrecieron la pega en persona; no sale pantalla-entrevista-oferta.png.");
            }

            for (int tries = 0; tries < 8; tries++)
            {
                if (!CiteForCapture(life, content, "empresa.tamano.grande"))
                {
                    break;
                }

                life.StartMeeting();
                while (life.Meeting()?.Question != null)
                {
                    life.AnswerMeetingQuestion(0);
                }

                if (!life.FinishMeeting())
                {
                    NextWeekForCapture(life, content);
                    continue;
                }

                // La carta oferta llega por correo la semana siguiente.
                AdvanceSettled(life, content, 1);
                if (life.OfferLetter()?.CanReply != true && life.Session.World.Player.JobSearch?.MailPending == false)
                {
                    // Si esa semana pasó otro momento, la carta queda para cuando se despeje.
                    Settle(life, content, "carrera.software.");
                    if (life.Session.Pending == null)
                    {
                        life.Session.Events.StartNow(life.Session.World, MistakesLife.Core.Economy.JobMeetingRules.LetterEventId);
                    }
                }

                if (life.OfferLetter()?.CanReply == true)
                {
                    return count + CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-carta-oferta.png"));
                }
            }

            Debug.LogWarning("Capturas: no llegó la carta oferta; no sale pantalla-carta-oferta.png.");
            return count;
        }

        /// <summary>Solo para la captura: termina lo pendiente y pasa una semana.</summary>
        private static void NextWeekForCapture(LifePresenter life, ContentDatabase content)
        {
            Settle(life, content, "carrera.software.");
            if (life.Session.Pending == null)
            {
                life.Session.Advance(1);
            }
        }

        /// <summary>
        /// Solo para la captura: lo deja citado hoy en la oficina por un aviso de software de una
        /// empresa de ese tamaño (como si la llamada hubiera salido bien), con el momento pendiente.
        /// </summary>
        private static bool CiteForCapture(LifePresenter life, ContentDatabase content, string sizeId)
        {
            MistakesLife.Core.Worlds.World world = life.Session.World;
            MistakesLife.Core.Characters.Character player = world.Player;
            if (life.Session.Pending != null)
            {
                Settle(life, content, "carrera.software.");
                if (life.Session.Pending != null)
                {
                    return false;
                }
            }

            MistakesLife.Core.Economy.JobPosting? posting = MistakesLife.Core.Economy.JobPortalRules.Postings(world, content, player.Residence!.CountryId)
                .FirstOrDefault(p => p.Target.StartsWith("carrera.software.", System.StringComparison.Ordinal));
            if (posting == null)
            {
                return false;
            }

            var search = new MistakesLife.Core.Economy.JobSearch(posting.Target)
            {
                MethodId = "busqueda.forma.portales",
                Stage = MistakesLife.Core.Economy.JobSearchStage.Interview,
                CompanyNameId = posting.CompanyNameId,
                PositionId = posting.PositionId,
                PostingSalary = posting.Salary,
            };
            var random = new MistakesLife.Core.Randomness.GameRandom(world.Seed).Fork("captura.entrevista." + world.Date.TotalWeeks + "." + sizeId);
            MistakesLife.Core.Characters.Character interviewer = MistakesLife.Core.Work.WorkRules.NewInterviewer(world, content, player, random);
            search.Meeting = new MistakesLife.Core.Economy.JobMeeting(interviewer.Id, world.Date.TotalWeeks, 3, 10 * 60, sizeId);
            player.JobSearch = search;

            // Sin la marca, la búsqueda se borra al pasar la semana (si aceptó la oferta anterior, ya no la tiene).
            Effect.Parse("jugador.marcar('buscando_trabajo')").Apply(new EventScope(world, content, player, null, readOnly: false));
            return life.Session.Events.StartNow(world, MistakesLife.Core.Economy.JobMeetingRules.MeetingEventId) && life.Meeting() != null;
        }

        /// <summary>Solo para la captura: una empresa del portal llama esta semana por un aviso que cumple, y suena el celular.</summary>
        private static bool RingForCapture(LifePresenter life, ContentDatabase content)
        {
            MistakesLife.Core.Characters.Character player = life.Session.World.Player;
            JobPortalView? portal = life.JobPortal();
            JobPostingView? posting = portal?.Postings.FirstOrDefault(p => p.Meets && p.Yours) ?? portal?.Postings.FirstOrDefault(p => p.Meets);
            // Un aviso de "cualquier trabajo": la oferta sale en la misma llamada (los de una carrera
            // citan a la oficina, D15-3f, y esa pantalla sale en Meetings).
            IReadOnlyList<MistakesLife.Core.Economy.JobPosting> all = MistakesLife.Core.Economy.JobPortalRules.Postings(life.Session.World, content, player.Residence!.CountryId);
            MistakesLife.Core.Economy.JobPosting? chosen = all.FirstOrDefault(p => p.Target == MistakesLife.Core.Economy.JobSearch.AnyJob)
                ?? (posting == null ? null : all.FirstOrDefault(p => p.Id == posting.Id));
            if (chosen == null)
            {
                return false;
            }

            MistakesLife.Core.Economy.JobSearch search = player.JobSearch ??= new MistakesLife.Core.Economy.JobSearch(chosen.Target);
            search.MethodId ??= "busqueda.forma.portales";
            int week = life.Session.World.Date.TotalWeeks;
            search.PortalApplications.Add(new MistakesLife.Core.Economy.JobApplication(chosen.Id, chosen.CompanyNameId, chosen.Target, chosen.PositionId, chosen.Salary,
                week, week, MistakesLife.Core.Economy.JobApplicationOutcome.Call));
            MistakesLife.Core.Economy.JobPortalRules.DeliverAnswers(life.Session.World, content, player);
            return life.Session.Events.StartNow(life.Session.World, MistakesLife.Core.Economy.JobCallRules.CallEventId) && life.Call() != null;
        }

        /// <summary>
        /// La app de casas (D7b-1a): una vida que estudió software, a los 30 y con celular, mirando
        /// los avisos de venta de Mi Techo y uno abierto con las cuentas del crédito.
        /// </summary>
        private static int HomeMarket(ContentDatabase content, string folder)
        {
            var life = new LifePresenter(new LifeSession(content, 1, "pais.chile"));
            if (!LiveUntil(life, content, "carrera.software.", 30) || !Settle(life, content, "carrera.software."))
            {
                Debug.LogWarning("Capturas: la vida no llegó a los 30; no sale pantalla-mi-techo.png.");
                return 0;
            }

            if (life.Session.World.Player.Phone == null)
            {
                var scope = new EventScope(life.Session.World, content, life.Session.World.Player, null, readOnly: false);
                Effect.Parse("jugador.dar_celular()").Apply(scope);
            }

            if (life.HomeMarket() == null)
            {
                Debug.LogWarning("Capturas: Chile no tiene casas a la venta; no sale pantalla-mi-techo.png.");
                return 0;
            }

            int count = CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mi-techo.png"), phone: PhoneCapture.HomeMarket);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mi-techo-aviso.png"), phone: PhoneCapture.HomeSale);
            count += HomeVisit(content, life, folder);
            return count;
        }

        /// <summary>
        /// Ir a ver la casa (D7b-1b): se pide la visita al primer aviso, Mi Techo muestra la casa que
        /// estás viendo, llega el momento dentro de la casa en 3D con el corredor y, después de
        /// "lo voy a pensar", Mi Techo ofrece quedártela, ofrecer menos o seguir buscando.
        /// </summary>
        private static int HomeVisit(ContentDatabase content, LifePresenter life, string folder)
        {
            HomeSaleRowView? first = life.HomeMarket()?.Listings.FirstOrDefault();
            HomeSaleDetailView? sale = first == null ? null : life.HomeSale(first.Id);
            if (sale == null || !sale.CanSchedule)
            {
                Debug.LogWarning("Capturas: no se pudo pedir una visita (" + (sale?.ScheduleLabel ?? "sin avisos") + "); no salen las capturas de la visita.");
                return 0;
            }

            life.ScheduleHomeVisit(sale.Id);
            int count = CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mi-techo-visita-pedida.png"), phone: PhoneCapture.HomeMarket);
            for (int step = 0; step < 40 && life.Phase != LifePhase.Over; step++)
            {
                if (life.Phase == LifePhase.Living)
                {
                    life.AdvanceUntilSomething();
                    continue;
                }

                if (life.Phase != LifePhase.Choosing)
                {
                    break;
                }

                if (life.Session.Pending?.EventId.StartsWith("evento.chile.casa.visita", StringComparison.Ordinal) == true)
                {
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-momento-visita-casa.png"));
                    // "Lo voy a pensar": la casa queda en la app para decidir ahí.
                    life.Choose(2);
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-mi-techo-decidir.png"), phone: PhoneCapture.HomeMarket);
                    return count;
                }

                life.Choose(0);
            }

            Debug.LogWarning("Capturas: no llegó el momento de la visita; no sale pantalla-momento-visita-casa.png.");
            return count;
        }

        /// <summary>Tu equipo del trabajo: la primera vida en Chile que a los 25 a 35 trabaja con equipo y tiene
        /// tareas en la agenda (si ninguna las tiene, la primera con equipo).</summary>
        private static int Team(ContentDatabase content, string folder)
        {
            return Team(content, folder, withTasks: true) ?? Team(content, folder, withTasks: false) ?? 0;
        }

        private static int? Team(ContentDatabase content, string folder, bool withTasks)
        {
            // Las tareas solo las traen las carreras con título (software, contabilidad, psicología):
            // para la agenda, la vida estudia software.
            string? career = withTasks ? "carrera.software." : null;
            for (ulong seed = 1; seed <= 10; seed++)
            {
                var life = new LifePresenter(new LifeSession(content, seed, "pais.chile"));
                for (int age = 25; age <= 35; age += 2)
                {
                    if (!LiveUntil(life, content, career, age) || life.Phase != LifePhase.Living)
                    {
                        break;
                    }

                    TeamView? team = life.Team();
                    if (team != null && (!withTasks || team.Tasks.Count > 0))
                    {
                        int count = CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-equipo.png"), team: 0);
                        // D16c, parte 3: la ventanita de tu empresa, y las tres de noche.
                        count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-empresa.png"), team: 1);
                        Theme.LightMode = false;
                        try
                        {
                            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-equipo-noche.png"), team: 0);
                            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-empresa-noche.png"), team: 1);
                            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-lugar-pega-noche.png"), place: "trabajo");
                        }
                        finally
                        {
                            Theme.LightMode = true;
                        }

                        // D5c: tu pega que se toca, sola y tocando a un colega.
                        count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-lugar-pega.png"), place: "trabajo");
                        count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-lugar-pega-persona.png"), place: "trabajo", placePerson: true);
                        if (withTasks)
                        {
                            count += PendingTask(content, life, folder);
                            count += TaskCard(content, life, folder);
                        }

                        return count;
                    }
                }
            }

            if (!withTasks)
            {
                Debug.LogWarning("Capturas: ninguna vida trabajó con equipo; no sale pantalla-equipo.png.");
                return 0;
            }

            return null;
        }

        /// <summary>
        /// "Tu plata tiene historia" (herencia F2c-2b, boceto C): a los 13 muere su mamá, que a sus 8 años firmó su
        /// testamento en la notaría dejándole su parte libre. La ficha dice quién lo administra y la historia de esa
        /// plata hasta que pase a su cuenta a los 18.
        /// </summary>
        /// <summary>
        /// Tu pieza (familias F4c, boceto 5): la primera vida de Chile que nace compartiendo pieza con un hermano
        /// (casa de su comuna con pocos dormitorios), vista a los 10, con el camarote en 3D.
        /// </summary>
        private static int FamilyRoom(ContentDatabase content, string folder)
        {
            for (ulong seed = 1; seed < 60; seed++)
            {
                var session = new LifeSession(content, seed, "pais.chile");
                if (!MistakesLife.Core.Life.RoomRules.SharesRoom(session.World, content, session.World.Player))
                {
                    continue;
                }

                var life = new LifePresenter(session);
                if (!LiveUntil(life, content, null, 10) || life.Phase != LifePhase.Living || life.FamilyRoom() == null)
                {
                    continue;
                }

                return CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-familia-pieza.png"), family: "pieza");
            }

            Debug.LogWarning("Capturas: ninguna vida comparte pieza a los 10; no sale pantalla-familia-pieza.png.");
            return 0;
        }

        /// <summary>
        /// Tu familia (familias F4b, bocetos 1, 2, 3 y 6): una vida de Chile a los 12 cuyos papás se separan a los 9 (se
        /// queda con su mamá, fijan la pensión y un mes no llega), para que el árbol tenga a su papá en otra casa, el
        /// álbum una foto que cambió, "Hace N años" una foto distinta y la carpeta del caso sus tres papeles.
        /// </summary>
        private static int Family(ContentDatabase content, string folder)
        {
            var life = new LifePresenter(new LifeSession(content, 1, "pais.chile"));
            if (!LiveUntil(life, content, null, 9) || life.Phase != LifePhase.Living)
            {
                return 0;
            }

            MistakesLife.Core.Worlds.World world = life.Session.World;
            MistakesLife.Core.Characters.Character player = world.Player;
            if (!(player.MotherId is int momId) || !(player.FatherId is int dadId)
                || !world.TryGetCharacter(momId, out MistakesLife.Core.Characters.Character? mom) || !mom.IsAlive
                || !world.TryGetCharacter(dadId, out MistakesLife.Core.Characters.Character? dad) || !dad.IsAlive)
            {
                Debug.LogWarning("Capturas: la vida no tiene sus dos papás vivos a los 9; no salen las pantallas de tu familia.");
                return 0;
            }

            if (MistakesLife.Core.Life.BirthFamilyRules.ParentsTogether(world, player))
            {
                mom.PartnerId = null;
                dad.PartnerId = null;
                player.LivesWithId = mom.Id;
                world.WriteJournal(player.Id, LifePresenter.ParentsSplitJournal);
                world.WriteJournal(player.Id, LifePresenter.PensionSetJournal);
            }

            if (!LiveUntil(life, content, null, 12) || life.Phase != LifePhase.Living)
            {
                return 0;
            }

            world.WriteJournal(player.Id, LifePresenter.PensionMissedJournal);
            int count = CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-familia.png"), family: "inicio");
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-familia-hace.png"), family: "hace");
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-familia-mes.png"), family: "mes");
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-familia-ficha.png"), family: "ficha");
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-familia-album.png"), family: "album");
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-familia-caso.png"), family: "caso");

            return count + FamilyGroup(content, life, folder);
        }

        /// <summary>
        /// El grupo "Familia" de Mensajito (familias F4c-2, boceto A), en la misma vida: con tu papá en otra casa (su
        /// horario fijado). Salen la encuesta de la once esperando tu voto, la foto de
        /// los que fueron y el cambio de fin de semana ya aceptado.
        /// </summary>
        private static int FamilyGroup(ContentDatabase content, LifePresenter life, string folder)
        {
            if (!LiveUntil(life, content, null, 14) || life.Phase != LifePhase.Living)
            {
                return 0;
            }

            MistakesLife.Core.Worlds.World world = life.Session.World;
            MistakesLife.Core.Characters.Character player = world.Player;
            foreach (string effect in new[] { "jugador.dar_celular()", "jugador.instalar_app('app.mensajito')" })
            {
                if (player.Phone == null || !player.Phone.Has(MistakesLife.Core.Devices.ChatSystem.AppId))
                {
                    MistakesLife.Core.Scripting.Effect.Parse(effect).Apply(new MistakesLife.Core.Events.EventScope(world, content, player, null, readOnly: false));
                }
            }

            bool swapped = false;
            int count = 0;
            // Cada vuelta resuelve primero los momentos que quedaron esperando (con uno pendiente el grupo no deja contestar).
            for (int month = 0; month < 60 && Settle(life, content, null); month++)
            {
                FamilyGroupView? group = life.FamilyGroup();
                if (group != null && group.IsPoll && group.Replies.Count > 0 && group.Pinned != null)
                {
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-grupo-familia.png"), phone: PhoneCapture.FamilyGroup);
                    life.ReplyFamilyGroup(0);
                    AdvanceSettled(life, content, 2);
                    Settle(life, content, null);
                    if (life.FamilyGroup()?.Messages.Any(m => m.Photo != null) == true)
                    {
                        count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-grupo-familia-foto.png"), phone: PhoneCapture.FamilyGroup);
                    }

                    return count;
                }

                if (group != null && !swapped && group.Requests.Count > 0)
                {
                    swapped = life.AskWeekendSwap(group.Requests[group.Requests.Count - 1].Id);
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-grupo-familia-cambio.png"), phone: PhoneCapture.FamilyGroup);
                    swapped = true;
                }
                else if (group != null && group.Replies.Count > 0)
                {
                    life.ReplyFamilyGroup(0);
                }

                AdvanceSettled(life, content, 4);
            }

            Debug.LogWarning("Capturas: en cinco años no llegó una encuesta al grupo de la familia; no sale pantalla-grupo-familia.png.");
            return count;
        }

        private static int InheritedAsChild(ContentDatabase content, string folder)
        {
            var life = new LifePresenter(new LifeSession(content, 1, "pais.chile"));
            if (!LiveUntil(life, content, null, 13) || life.Phase != LifePhase.Living)
            {
                return 0;
            }

            MistakesLife.Core.Worlds.World world = life.Session.World;
            MistakesLife.Core.Characters.Character player = world.Player;
            MistakesLife.Core.Characters.Character? deceased = player.MotherId is int mom && world.TryGetCharacter(mom, out MistakesLife.Core.Characters.Character? mother) ? mother : null;
            if (deceased == null || !deceased.IsAlive)
            {
                Debug.LogWarning("Capturas: la vida no tiene mamá viva a los 13; no sale pantalla-herencia-historia.png.");
                return 0;
            }

            deceased.Money = 12400000m;
            deceased.Will = new MistakesLife.Core.Economy.Will(player.BirthDate.AddWeeks(8 * MistakesLife.Core.Time.GameDate.WeeksPerYear), "notaria")
            {
                FreeToId = player.Id,
                Reason = "acompano",
                AgeAtSigning = deceased.AgeInYears(world.Date) - 5,
            };
            deceased.Die(world.Date);
            MistakesLife.Core.Economy.InheritanceSettlement.Settle(world, content, deceased);
            MistakesLife.Core.Life.PaperSystem.Update(world, content, player);
            int paper = player.Papers.FindLastIndex(p => p.Kind == MistakesLife.Core.Life.PaperRules.Inheritance);
            if (paper < 0 || life.MoneyStory() == null)
            {
                Debug.LogWarning("Capturas: la herencia de la mamá no quedó guardada hasta los 18; no sale pantalla-herencia-historia.png.");
                return 0;
            }

            return CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-herencia-historia.png"), folderPaper: paper, folderScroll: life.MoneyStory()!.Title);
        }

        /// <summary>
        /// Lo que una vida de prueba no siempre muestra: la libreta con un ramo en rojo y la tarjeta con una prueba este
        /// mes. Usa una copia de la vida, a la que se le ponen esas notas; la prueba llega sola, avanzando.
        /// </summary>
        private static int MarksAndTest(ContentDatabase content, LifePresenter life, string folder)
        {
            var copy = new LifePresenter(LifeSession.LoadFromBytes(content, life.Session.SaveToBytes()));
            MistakesLife.Core.Education.SchoolRecord? record = copy.Session.World.Player.SchoolRecord;
            string? subject = copy.StudiesHome()?.Focus?.SubjectId;
            if (record == null || subject == null)
            {
                Debug.LogWarning("Capturas: sin un ramo que estudiar; no salen pantalla-libreta-rojo.png ni pantalla-lugar-sala-prueba.png.");
                return 0;
            }

            double[] marks = { 6.1, 5.8, 4.9, 5.4, 6.3 };
            int next = 0;
            foreach (string id in copy.StudySubjects().Select(s => s.SubjectId).ToList())
            {
                record.Marks[id] = id == subject ? new List<double> { 3.2, 4.4 } : new List<double> { marks[next % marks.Length], marks[++next % marks.Length] };
            }

            int count = CaptureScreen(content, copy, false, Path.Combine(folder, "pantalla-libreta-rojo.png"), studies: 0);
            string thisMonth = copy.Text("ui.sala.este_mes");
            // La prueba se anuncia con un momento: se responde antes de mirar.
            bool Testing() => Settle(copy, content, null) && copy.StudiesHome()?.Focus is StudyFocusView focus && focus.IsTest && focus.When == thisMonth;
            for (int week = 0; week < 40 && !Testing(); week++)
            {
                AdvanceSettled(copy, content, 1);
            }

            if (!Testing())
            {
                Debug.LogWarning("Capturas: no llegó una prueba de este mes; no sale pantalla-lugar-sala-prueba.png.");
                return count;
            }

            return count + CaptureScreen(content, copy, false, Path.Combine(folder, "pantalla-lugar-sala-prueba.png"), place: "estudios");
        }

        /// <summary>Tu pega con la tarea del mes todavía por hacer, en su papelito, de día y de noche. Usa una copia de la vida.</summary>
        private static int PendingTask(ContentDatabase content, LifePresenter life, string folder)
        {
            var copy = new LifePresenter(LifeSession.LoadFromBytes(content, life.Session.SaveToBytes()));
            // Con el tiempo parado y sin un momento encima: responder el de la tarea la dejaría hecha.
            bool Waiting() => copy.Phase == LifePhase.Living && copy.WorkHome()?.Task != null;
            for (int week = 0; week < 40 && !Waiting(); week++)
            {
                AdvanceSettled(copy, content, 1);
            }

            if (!Waiting())
            {
                Debug.LogWarning("Capturas: no llegó una tarea por hacer; no sale pantalla-lugar-pega-tarea.png.");
                return 0;
            }

            int count = CaptureScreen(content, copy, false, Path.Combine(folder, "pantalla-lugar-pega-tarea.png"), place: "trabajo");
            Theme.LightMode = false;
            try
            {
                count += CaptureScreen(content, copy, false, Path.Combine(folder, "pantalla-lugar-pega-tarea-noche.png"), place: "trabajo");
            }
            finally
            {
                Theme.LightMode = true;
            }

            return count;
        }

        /// <summary>
        /// La carta de la tarea del mes (ronda 2 del hilo de pantallas sin vida, ideas 15 y 16): con el
        /// sello de la pega, la respuesta rápida que avisa que puede salir con errores, y la carta dada
        /// vuelta con cómo salió. Avanza hasta que llegue el momento de una tarea (contestando lo demás).
        /// </summary>
        private static int TaskCard(ContentDatabase content, LifePresenter life, string folder)
        {
            for (int week = 0; week < 16 && life.Phase != LifePhase.Over; week++)
            {
                for (int moment = 0; moment < 20 && life.Phase == LifePhase.Choosing; moment++)
                {
                    MomentCardView? card = life.MomentCard();
                    int risky = card?.Choices.ToList().FindIndex(c => c.Risk.Length > 0) ?? -1;
                    if (life.Session.Pending?.EventId.Contains(".tarea.") == true && risky >= 0)
                    {
                        int count = CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-carta-tarea.png"));
                        count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-carta-tarea-reverso.png"), answer: risky, flip: true);
                        return count;
                    }

                    life.Choose(0);
                }

                if (life.Phase == LifePhase.Living)
                {
                    life.Session.Advance(1);
                }
            }

            Debug.LogWarning("Capturas: no llegó el momento de una tarea; no sale pantalla-carta-tarea.png.");
            return 0;
        }

        /// <summary>Lo que puedes hacer en Estudios a los 14 (D3): el contador del mes y la lista con lo que da cada cosa.</summary>
        private static int Actions(ContentDatabase content, string folder)
        {
            var life = new LifePresenter(new LifeSession(content, 1, "pais.chile"));
            if (!LiveUntil(life, content, null, 14))
            {
                return 0;
            }

            // Hasta un mes tranquilo con algo que hacer (con un momento encima, primero se decide).
            for (int week = 0; week < 52; week++)
            {
                if (life.Phase == LifePhase.Choosing)
                {
                    life.Choose(Pick(life, content, null));
                }
                else if (life.Phase == LifePhase.Living && life.Actions("estudios").Count == 0)
                {
                    life.Session.Advance(1);
                }
                else
                {
                    break;
                }
            }

            if (life.Phase != LifePhase.Living || life.Actions("estudios").Count == 0)
            {
                Debug.LogWarning("Capturas: a los 14 no hubo nada que hacer en Estudios; no sale pantalla-acciones.png.");
                return 0;
            }

            return CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-acciones.png"), actions: "estudios");
        }

        /// <summary>Tu gente (D4a) a los 16: la lista de cercanos y conocidos, y la ficha de la primera persona.</summary>
        private static int People(ContentDatabase content, string folder)
        {
            var life = new LifePresenter(new LifeSession(content, 1, "pais.chile"));
            if (!LiveUntil(life, content, null, 16) || life.Phase != LifePhase.Living)
            {
                Debug.LogWarning("Capturas: la vida no llegó a los 16; no sale pantalla-gente.png.");
                return 0;
            }

            int count = CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-gente.png"), people: 0);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-gente-ficha.png"), people: 1);
            // D16c: la ventanita de alguien, una salida con alguien elegido, toda tu gente y lo que pasó (al final: hace algo).
            foreach (string page in new[] { "persona", "mas", "salir", "todos" })
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-gente-" + page + ".png"), peoplePage: page);
            }

            Theme.LightMode = false;
            try
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-gente-noche.png"), people: 0);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-gente-persona-noche.png"), peoplePage: "persona");
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-gente-salir-noche.png"), peoplePage: "salir");
            }
            finally
            {
                Theme.LightMode = true;
            }

            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-gente-hecho.png"), peoplePage: "hecho");
            // El mismo joven con una pega por su cuenta: el botón de la barra pregunta a cuál entra.
            life.Session.World.Player.Job = new Core.Economy.Job(Core.Economy.JobKind.Freelance, 250000m, 1);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-barra-estudias-trabajas.png"), daily: true);
            life.Session.World.Player.Job = null;
            // D5c2: el mapa de tu barrio, el mall con el cine elegido, elegir con quién y la salida (esta va al final: hace la salida).
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-barrio.png"), map: true);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-barrio-lugar.png"), map: true, mapPlace: "lugar.barrio.mall");
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-barrio-elegir.png"), map: true, mapPlace: "lugar.barrio.mall", mapChoose: true);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-barrio-salida.png"), map: true, mapPlace: "lugar.barrio.mall", mapGo: true);
            return count;
        }

        /// <summary>
        /// La carpeta del juzgado: una vida en Chile hasta los 30 a la que le abren un juicio por
        /// deudas, y unas semanas después, para que se vea la línea del proceso avanzando.
        /// </summary>
        /// <summary>
        /// Desde los 18: "Tus 17 años" de una vida de Chile (rediseño del 27-12-2026): un momento de cada tipo
        /// (nacer, lo que se guardó, lo que volvió, un año que marcó) y el carnet, de día y de noche.
        /// </summary>
        private static int Childhood(ContentDatabase content, string folder)
        {
            var life = new LifePresenter(new LifeSession(content, 6, "pais.chile"));
            life.Session.LiveChildhood();
            int count = 0;
            foreach (string kind in new[] { ChildhoodStepView.Birth, ChildhoodStepView.Kept, ChildhoodStepView.Good, ChildhoodStepView.Error, ChildhoodStepView.Milestone, "fin" })
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-infancia-" + kind + ".png"), childhood: kind, height: SketchHeight);
            }

            Theme.LightMode = false;
            try
            {
                foreach (string kind in new[] { ChildhoodStepView.Birth, ChildhoodStepView.Kept, ChildhoodStepView.Good, ChildhoodStepView.Error, ChildhoodStepView.Milestone, "fin" })
                {
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-infancia-" + kind + "-noche.png"), childhood: kind, height: SketchHeight);
                }
            }
            finally
            {
                Theme.LightMode = true;
            }

            foreach (string kind in new[] { ChildhoodStepView.Good, "fin" })
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-infancia-" + kind + "-corta.png"), childhood: kind);
            }

            return count;
        }

        /// <summary>
        /// El aviso antes de un momento difícil (Configuración > Momentos difíciles): una vida en Chile hasta que le
        /// llega el primero (una muerte, un asalto o un diagnóstico grave), con la línea de ayuda *4141.
        /// </summary>
        private static int DifficultWarning(ContentDatabase content, string folder)
        {
            var life = new LifePresenter(new LifeSession(content, 2, "pais.chile"));
            for (int step = 0; step < 4000 && life.Phase != LifePhase.Over; step++)
            {
                if (life.Phase == LifePhase.Living)
                {
                    life.AdvanceUntilSomething();
                    continue;
                }

                if (life.Phase != LifePhase.Choosing)
                {
                    break;
                }

                if (life.Snapshot().PendingEvent?.Difficult != null)
                {
                    return CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-aviso-dificil.png"));
                }

                life.Choose(0);
            }

            Debug.LogWarning("Capturas: no llegó ningún momento difícil; falta pantalla-aviso-dificil.png.");
            return 0;
        }

        private static int CourtFolder(ContentDatabase content, string folder)
        {
            var session = new LifeSession(content, 1, "pais.chile");
            var life = new LifePresenter(session);
            if (!LiveUntil(life, content, null, 30))
            {
                return 0;
            }

            Effect.Parse("abrir_causa('causa.chile.cobro_deuda')").Apply(new EventScope(session.World, content, session.World.Player, null, readOnly: false));
            for (int week = 0; week < 12 && life.Phase == LifePhase.Living; week++)
            {
                session.Advance(1);
            }

            int count = CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-juzgado.png"), court: true);

            // La barra que crece con la edad (D16c-B2), en la misma vida a los 30 con su causa abierta: la pantalla
            // principal, Tiempo libre, una actividad en la casa, Ciudad con su aviso y las salidas de una estadística.
            // Sin una carta esperando, que taparía la barra y dejaría Tiempo libre sin nada que hacer.
            if (!Settle(life, content, null))
            {
                Debug.LogWarning("Capturas: esa vida terminó antes de tiempo; no salen las de la barra.");
                return count;
            }

            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-barra-30.png"));
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-tiempo-libre-salir.png"), bar: "tiempo:salir");
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-tiempo-libre-casa.png"), bar: "tiempo:casa");
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-tiempo-libre-hacerlo.png"), bar: "hacer:accion.descansar");
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-tiempo-libre-plan.png"), bar: "plan");
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-ciudad.png"), bar: "ciudad");
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-estadistica-salidas.png"), stat: "salud");
            // Los números te cuentan qué pasó: lo que más cambió este mes y en qué se fue la plata, de día y de noche.
            string moved = life.LifeBars().OrderByDescending(b => Mathf.Abs(b.Change)).First().Id;
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-porque.png"), stat: moved, height: SketchHeight);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-porque-plata.png"), bar: "plata", height: SketchHeight);
            Theme.LightMode = false;
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-tiempo-libre-noche.png"), bar: "tiempo:salir");
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-ciudad-noche.png"), bar: "ciudad");
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-porque-noche.png"), stat: moved, height: SketchHeight);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-porque-plata-noche.png"), bar: "plata", height: SketchHeight);
            Theme.LightMode = true;
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-tu-historia.png"), story: true, height: SketchHeight);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-ajustes-vida.png"), pause: true, height: SketchHeight);
            Theme.LightMode = false;
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-ajustes-vida-noche.png"), pause: true, height: SketchHeight);
            Theme.LightMode = true;
            Theme.LightMode = false;
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-tu-historia-noche.png"), story: true, height: SketchHeight);
            Theme.LightMode = true;

            // Dejó pasar una gripe (B3): el aviso puesto, la casa apagada, la cara cansada y en cama. Después sigue sano.
            session.World.Player.Untreated = new MistakesLife.Core.Health.UntreatedIllness("diagnostico.influenza", session.World.Date) { Months = 1 };
            int healthy = session.World.Player.Stats.Health;
            session.World.Player.Stats.Health = 34;
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-enfermo.png"), height: SketchHeight);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-enfermo-donde.png"), health: "donde", height: SketchHeight);

            // En una copia de esa vida: la carta que te detiene y, ya atendido, qué tienes y por qué.
            var sick = new LifePresenter(LifeSession.Load(content, session.SaveToText()));
            const string stillSick = "evento.chile.salud.sigues_mal";
            for (int week = 0; week < 60 && sick.Session.Pending?.EventId != stillSick && Settle(sick, content, null); week++)
            {
                sick.Session.World.Player.Untreated ??= new MistakesLife.Core.Health.UntreatedIllness("diagnostico.influenza", sick.Session.World.Date) { Months = 1 };
                sick.Session.Advance(1);
            }

            if (sick.Session.Pending?.EventId == stillSick)
            {
                count += CaptureScreen(content, sick, false, Path.Combine(folder, "pantalla-enfermo-carta.png"), height: SketchHeight);
                Theme.LightMode = false;
                count += CaptureScreen(content, sick, false, Path.Combine(folder, "pantalla-enfermo-carta-noche.png"), height: SketchHeight);
                Theme.LightMode = true;
                sick.Choose(0);
                count += CaptureScreen(content, sick, false, Path.Combine(folder, "pantalla-enfermo-porque.png"), health: "porque", height: SketchHeight);
                Theme.LightMode = false;
                count += CaptureScreen(content, sick, false, Path.Combine(folder, "pantalla-enfermo-porque-noche.png"), health: "porque", height: SketchHeight);
                Theme.LightMode = true;
            }
            else
            {
                Debug.LogWarning("Capturas: no llegó el momento de seguir mal; no salen pantalla-enfermo-carta ni pantalla-enfermo-porque.");
            }

            Theme.LightMode = false;
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-enfermo-noche.png"), height: SketchHeight);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-enfermo-donde-noche.png"), health: "donde", height: SketchHeight);
            Theme.LightMode = true;
            // Salud con el aviso arriba y "Cuidarte": el chequeo del año y dejar de fumar.
            session.World.Player.SetFlag("fuma");
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-salud-cuidarte.png"), health: "entrada", height: 3600);
            Theme.LightMode = false;
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-salud-cuidarte-noche.png"), health: "entrada", height: 3600);
            Theme.LightMode = true;
            // Las dos cartas que nacen de ahí; se contesta "todavía no" para dejar la vida como estaba.
            foreach ((string ask, string file) in new[] { ("evento.tabaco.dejar", "pantalla-tabaco-carta"), ("evento.chile.salud.chequeo", "pantalla-chequeo-carta") })
            {
                if (!session.Request(ask))
                {
                    Debug.LogWarning("Capturas: no se pudo pedir " + ask + "; no sale " + file + ".");
                    continue;
                }

                count += CaptureScreen(content, life, false, Path.Combine(folder, file + ".png"), height: SketchHeight);
                Theme.LightMode = false;
                count += CaptureScreen(content, life, false, Path.Combine(folder, file + "-noche.png"), height: SketchHeight);
                Theme.LightMode = true;
                life.Choose(1);
            }

            session.World.Player.ClearFlag("fuma");
            session.World.Player.Untreated = null;
            session.World.Player.Stats.Health = healthy;

            // A los 10 la barra tiene tres botones: tu gente, tu tiempo libre y el colegio.
            var child = new LifePresenter(new LifeSession(content, 5, "pais.chile"));
            if (LiveUntil(child, content, null, 10) && Settle(child, content, null))
            {
                count += CaptureScreen(content, child, false, Path.Combine(folder, "pantalla-barra-10.png"));
                count += CaptureScreen(content, child, false, Path.Combine(folder, "pantalla-tiempo-libre-nino.png"), bar: "tiempo");
            }

            // Tu gente te muestra el camino (B3): a los 14 te invitan y conoces Tiempo libre; a los 18, Ciudad.
            foreach ((int age, string what, string file) in new[] { (14, "tiempo", "pantalla-guia-tiempo-libre"), (18, "ciudad", "pantalla-guia-ciudad") })
            {
                if (!LiveUntil(child, content, null, age) || !Settle(child, content, null) || child.Guide(id => id != what) == null)
                {
                    Debug.LogWarning("Capturas: a los " + age + " nadie le muestra " + what + "; falta " + file + ".png.");
                    continue;
                }

                count += CaptureScreen(content, child, false, Path.Combine(folder, file + ".png"), guide: what, height: SketchHeight);
                Theme.LightMode = false;
                count += CaptureScreen(content, child, false, Path.Combine(folder, file + "-noche.png"), guide: what, height: SketchHeight);
                Theme.LightMode = true;
                if (age == 14)
                {
                    count += CaptureScreen(content, child, false, Path.Combine(folder, "pantalla-guia-gasto.png"), guide: "gasto", height: SketchHeight);
                    Theme.LightMode = false;
                    count += CaptureScreen(content, child, false, Path.Combine(folder, "pantalla-guia-gasto-noche.png"), guide: "gasto", height: SketchHeight);
                    Theme.LightMode = true;
                }
            }

            return count;
        }

        /// <summary>
        /// Tu carpeta de papeles (D15-5c): una vida en Chile hasta los 30, con lo que su vida dejó
        /// (sus licencias del colegio, sus contratos) más un arriendo y una licencia médica, para
        /// que se vean varias pestañas. Después, el primer papel de trabajo abierto con su timbre.
        /// </summary>
        private static int PapersFolder(ContentDatabase content, string folder)
        {
            var session = new LifeSession(content, 1, "pais.chile");
            var life = new LifePresenter(session);
            if (!LiveUntil(life, content, null, 30))
            {
                return 0;
            }

            MistakesLife.Core.Characters.Character player = session.World.Player;
            if (player.Lease == null && player.Residence != null)
            {
                player.Lease = new MistakesLife.Core.Economy.Lease("vivienda.departamento", player.Residence.CommuneId, 380000m,
                    session.World.EconomyOf("pais.chile")!.PriceIndex, 12, 0);
            }

            player.SickLeaves.Add(new MistakesLife.Core.Health.SickLeave(session.World.Date, 14, "diagnostico.apendicitis", 4812733, false, 20000m,
                MistakesLife.Core.Health.SickLeaveStatus.Approved));

            // La vida puede llegar a los 30 con un momento esperando (un resfrío, por ejemplo): se
            // responde antes de avanzar la semana.
            if (!Settle(life, content, null))
            {
                return 0;
            }

            session.Advance(1);

            int count = CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-carpeta.png"), folderPaper: -1);

            // Tu testamento (idea 18): el papel de hoy, sin testamento (boceto A), y la carta para elegir a quién (boceto B).
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-testamento.png"), will: 1);
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-testamento-elegir.png"), will: 2);
            FolderView papers = life.Folder(null);
            PaperView? open = papers.Papers.FirstOrDefault(p => p.Group == "trabajo") ?? papers.Papers.FirstOrDefault();
            if (open != null)
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-carpeta-papel.png"), folderPaper: open.Index);
            }

            // Papeles que vencen y tu firma (ideas 29 y 34): el arriendo con dos meses por delante, abierto
            // sin firma (el recuadro para trazarla) y después firmado con trazos de ejemplo.
            if (player.Lease != null)
            {
                player.Lease.MonthsLeft = 2;
                int lease = player.Papers.FindLastIndex(p => p.Kind == MistakesLife.Core.Life.PaperRules.Lease);
                if (lease >= 0)
                {
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-carpeta-vence.png"), folderPaper: -1);
                    player.Signature = null;
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-carpeta-firmar.png"), folderPaper: lease);
                    var strokes = new List<IReadOnlyList<(float X, float Y)>>();
                    var first = new List<(float X, float Y)>();
                    for (int i = 0; i <= 40; i++)
                    {
                        float t = i / 40f;
                        first.Add((0.08f + (t * 0.55f), 0.45f + (0.25f * Mathf.Sin(t * 9f)) * (1f - (t * 0.5f))));
                    }

                    strokes.Add(first);
                    strokes.Add(new List<(float X, float Y)> { (0.55f, 0.3f), (0.7f, 0.62f), (0.86f, 0.38f) });
                    life.SaveSignature(strokes);
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-carpeta-firmado.png"), folderPaper: lease);
                }
            }

            // Lo que heredaste (herencia F2c-2): muere su mamá, dueña de la casa con su pareja y con ahorros. La ficha
            // se abre desde la carpeta, con el sobre del testamento (dejado para que se reparta como dice la ley, así los
            // montos son los reales del reparto), el papel y el anillo del reparto.
            if (player.MotherId is int motherId && session.World.TryGetCharacter(motherId, out MistakesLife.Core.Characters.Character? mother) && mother.IsAlive)
            {
                mother.SetFlag(MistakesLife.Core.Economy.InheritanceSettlement.OwnsHomeFlag);
                mother.Money = 8560000m;
                // Su testamento, firmado hace 20 años (idea 18, boceto D): te dejó su parte libre, y la ficha lo dice.
                mother.Will = new MistakesLife.Core.Economy.Will(session.World.Date.AddWeeks(-20 * MistakesLife.Core.Time.GameDate.WeeksPerYear), "notaria")
                {
                    FreeToId = player.Id,
                    Reason = "acompano",
                    AgeAtSigning = mother.AgeInYears(session.World.Date) - 20,
                };
                mother.Die(session.World.Date);
                MistakesLife.Core.Economy.InheritanceSettlement.Settle(session.World, content, mother);
                if (player.Inheritances.Count > 0)
                {
                    player.Inheritances[player.Inheritances.Count - 1].HadWill = true;
                    MistakesLife.Core.Life.PaperSystem.Update(session.World, content, player);
                    int inheritance = player.Papers.FindLastIndex(p => p.Kind == MistakesLife.Core.Life.PaperRules.Inheritance);
                    if (inheritance >= 0)
                    {
                        count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-herencia.png"), folderPaper: inheritance);
                    }

                    // El recuerdo de la familia (idea 13): el objeto que te quedó, en tu pieza.
                    if (MistakesLife.Core.Economy.KeepsakeRules.Latest(player) != null)
                    {
                        count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-recuerdo-pieza.png"));
                    }
                    else
                    {
                        Debug.LogWarning("Capturas: la herencia no dejó recuerdo; no sale pantalla-recuerdo-pieza.png.");
                    }

                    count += InheritedHomeNotary(content, life, folder);
                    count += WillSigning(content, life, folder);
                }
            }

            return count;
        }

        /// <summary>
        /// La casa heredada (F2c-3): con la casa de la familia por decidir, se juega hasta que llega el momento en la
        /// notaría con quien quiere venderla (después del trámite de la herencia).
        /// </summary>
        /// <summary>
        /// Tu testamento (idea 18, boceto C): lo dejas listo con quien recomienda el juego, llega el momento de firmarlo en
        /// la notaría, lo firmas y tu carpeta lo muestra otorgado, con la frase.
        /// </summary>
        private static int WillSigning(ContentDatabase content, LifePresenter life, string folder)
        {
            MistakesLife.Core.Characters.Character player = life.Session.World.Player;
            WillChoiceView choices = life.WillChoices(1, null, string.Empty);
            if (choices.Cards.Count == 0 || player.Will != null)
            {
                Debug.LogWarning("Capturas: no hay a quién dejarle el testamento; no sale pantalla-momento-testamento.png.");
                return 0;
            }

            WillCardView pick = choices.Cards[Mathf.Max(0, choices.Recommended)];
            player.Money += 200000m;
            if (!life.PrepareWill("notaria", pick.PersonId, pick.Foundation, null))
            {
                Debug.LogWarning("Capturas: no se pudo dejar listo el testamento; no sale pantalla-momento-testamento.png.");
                return 0;
            }

            for (int step = 0; step < 200 && life.Phase != LifePhase.Over; step++)
            {
                if (life.Phase == LifePhase.Living)
                {
                    life.AdvanceUntilSomething();
                    continue;
                }

                if (life.Phase != LifePhase.Choosing)
                {
                    break;
                }

                if (life.Session.Pending?.EventId == "evento.testamento.notaria")
                {
                    int count = CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-momento-testamento.png"));
                    life.Choose(0);
                    return count + CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-testamento-firmado.png"), will: 1);
                }

                life.Choose(0);
            }

            Debug.LogWarning("Capturas: no llegó el momento de firmar el testamento; no sale pantalla-momento-testamento.png.");
            return 0;
        }

        private static int TherapyScreens(ContentDatabase content, LifePresenter life, string folder)
        {
            MistakesLife.Core.Worlds.World world = life.Session.World;
            MistakesLife.Core.Characters.Character player = world.Player;
            if (content.TherapyRules("pais.chile") == null || player.Residence?.CountryId != "pais.chile")
            {
                Debug.LogWarning("Capturas: esta vida no es de Chile; no sale pantalla-terapia.png.");
                return 0;
            }

            var scope = new EventScope(world, content, player, null, readOnly: false);
            Effect.Parse("jugador.anotar_ficha('diagnostico.depresion')").Apply(scope);
            Effect.Parse("jugador.marcar('terapia.derivado')").Apply(scope);
            int count = CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-terapia-elegir.png"), health: "terapia_elegir");

            decimal money = player.Money;
            int happiness = player.Stats.Happiness;
            player.Money += 500000;
            MistakesLife.Core.Health.TherapyRules.Start(world, content, player, "terapia.ges");
            foreach (int mood in new[] { 22, 40, 64 })
            {
                player.Stats.Happiness = mood;
                MistakesLife.Core.Health.TherapyRules.Month(world, content, player);
            }

            // Los tres meses se jugaron en la misma semana: se les pone su mes de verdad, uno por mes hacia atrás.
            MistakesLife.Core.Health.Therapy therapy = MistakesLife.Core.Health.TherapyRules.Current(player)!;
            var played = therapy.Months.ToList();
            therapy.Months.Clear();
            for (int i = 0; i < played.Count; i++)
            {
                int weeksBack = (played.Count - 1 - i) * 5;
                therapy.Months.Add(new MistakesLife.Core.Health.TherapyMonth(
                    new MistakesLife.Core.Time.GameDate(Math.Max(0, world.Date.TotalWeeks - weeksBack)), played[i].Sessions, played[i].Mood));
            }

            player.SetFlag("terapia.aprendio.pedir_ayuda");
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-terapia.png"), health: "terapia");

            // Se deshace: sin terapia, sin marcas y con la plata y el ánimo de antes.
            player.Therapies.Clear();
            player.ClearFlag("terapia.aprendio.pedir_ayuda");
            player.ClearFlag(MistakesLife.Core.Health.TherapyRules.ReferredFlag);
            player.Money = money;
            player.Stats.Happiness = happiness;
            return count;
        }

        /// <summary>
        /// Buscar un hijo con los exámenes hechos (los dos y los caminos) y el embarazo en el mes 5 y el 8. Se arma a mano
        /// y se deshace al final, para que no cambie las capturas que siguen.
        /// </summary>
        private static int FertilityScreens(ContentDatabase content, LifePresenter life, string folder)
        {
            MistakesLife.Core.Worlds.World world = life.Session.World;
            MistakesLife.Core.Characters.Character player = world.Player;
            if (content.FertilityCare("pais.chile") == null || player.Residence?.CountryId != "pais.chile")
            {
                Debug.LogWarning("Capturas: esta vida no es de Chile; no salen pantalla-fertilidad-caminos.png ni pantalla-embarazo-*.png.");
                return 0;
            }

            // Con su pareja si es del otro sexo; si no, una de prueba: alguien del otro sexo que ya conoce.
            int? before = player.PartnerId;
            MistakesLife.Core.Characters.Pregnancy? pregnancy = player.Pregnancy;
            MistakesLife.Core.Time.GameDate? trying = player.TryingSince;
            MistakesLife.Core.Characters.Character? partner = before.HasValue && world.TryGetCharacter(before.Value, out MistakesLife.Core.Characters.Character? current)
                && current.IsAlive && current.Sex != player.Sex ? current : world.Characters
                .Where(c => c.IsAlive && c.Id != player.Id && c.Sex != player.Sex && !c.PartnerId.HasValue && c.Id != player.MotherId && c.Id != player.FatherId)
                // Nunca alguien de su familia: ni hermanos ni hijos.
                .Where(c => !(c.MotherId.HasValue && c.MotherId == player.MotherId) && !(c.FatherId.HasValue && c.FatherId == player.FatherId))
                .Where(c => c.MotherId != player.Id && c.FatherId != player.Id)
                .Where(c => c.AgeInYears(world.Date) >= 25 && c.AgeInYears(world.Date) <= 40)
                .OrderBy(c => c.Id)
                .FirstOrDefault();
            if (partner == null)
            {
                Debug.LogWarning("Capturas: nadie puede ser su pareja de prueba; no salen pantalla-fertilidad-caminos.png ni pantalla-embarazo-*.png.");
                return 0;
            }

            decimal money = player.Money;
            int? partnerBefore = partner.PartnerId;
            player.Money = 4000000;
            player.Pregnancy = null;
            player.PartnerId = partner.Id;
            partner.PartnerId = player.Id;
            string[] flags = new[] { "buscando_hijo", "fertilidad.examinada", "fertilidad.hallazgo.ovulos" }.Where(f => !player.HasFlag(f)).ToArray();
            foreach (string flag in flags)
            {
                player.SetFlag(flag);
            }

            player.TryingSince = new MistakesLife.Core.Time.GameDate(Math.Max(0, world.Date.TotalWeeks - 60));
            int count = CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-fertilidad.png"), health: "fertilidad");
            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-fertilidad-caminos.png"), health: "fertilidad:ui.fertilidad.caminos");

            int carrier = player.Sex == MistakesLife.Core.Characters.Sex.Female ? player.Id : partner.Id;
            foreach ((int month, int weeks) in new[] { (5, 19), (8, 32) })
            {
                player.Pregnancy = new MistakesLife.Core.Characters.Pregnancy(carrier, carrier == player.Id ? partner.Id : player.Id,
                    new MistakesLife.Core.Time.GameDate(Math.Max(0, world.Date.TotalWeeks - weeks)), true, null) { Told = true };
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-embarazo-mes-" + month + ".png"), health: "fertilidad");
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-embarazo-pieza-mes-" + month + ".png"), health: "fertilidad:ui.fertilidad.pieza");
                if (month == 5)
                {
                    // La casa sin la interfaz encima: la ecografía en el muro y la caja de la cuna.
                    count += Photograph(life.Snapshot(), folder, "casa-embarazo");
                }
            }

            player.Pregnancy = pregnancy;
            player.TryingSince = trying;
            foreach (string flag in flags)
            {
                player.ClearFlag(flag);
            }

            // El nombre de la guagua, entre los dos (D8-5c-2): sin nombre, con uno que les gusta y con uno que no.
            // Es una guagua de prueba: queda sin papás al terminar, para que no salga en las capturas que siguen.
            player.Pregnancy = new MistakesLife.Core.Characters.Pregnancy(carrier, carrier == player.Id ? partner.Id : player.Id,
                new MistakesLife.Core.Time.GameDate(Math.Max(0, world.Date.TotalWeeks - 38)), true, null) { Told = true };
            MistakesLife.Core.Characters.Character? child = MistakesLife.Core.Health.FertilityRules.GiveBirth(world, content, player);
            if (child != null)
            {
                foreach ((int step, string page) in new[] { (1, "nombre"), (2, "nombre-acuerdo"), (3, "nombre-desacuerdo") })
                {
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-inscribir-" + page + ".png"), childName: step);
                }

                child.MotherId = null;
                child.FatherId = null;
            }

            player.Pregnancy = pregnancy;
            player.PartnerId = before;
            partner.PartnerId = partnerBefore;
            player.Money = money;
            return count;
        }

        private static int InheritedHomeNotary(ContentDatabase content, LifePresenter life, string folder)
        {
            if (MistakesLife.Core.Economy.InheritedHomeRules.Pending(life.Session.World.Player) == null)
            {
                Debug.LogWarning("Capturas: la herencia no dejó casa por decidir; no sale pantalla-momento-notaria.png.");
                return 0;
            }

            for (int step = 0; step < 200 && life.Phase != LifePhase.Over; step++)
            {
                if (life.Phase == LifePhase.Living)
                {
                    life.AdvanceUntilSomething();
                    continue;
                }

                if (life.Phase != LifePhase.Choosing)
                {
                    break;
                }

                if (life.Session.Pending?.EventId == "evento.herencia.notaria")
                {
                    return CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-momento-notaria.png"));
                }

                life.Choose(0);
            }

            Debug.LogWarning("Capturas: no llegó el momento de la notaría; no sale pantalla-momento-notaria.png.");
            return 0;
        }

        /// <summary>
        /// La línea de tu vida (D15-5d): una vida en Chile jugada hasta los 30 con sus decisiones,
        /// para que se vean sus hitos y algún error que vuelve. Después, el capítulo de un año
        /// con un error que volvió (o el último hito) abierto.
        /// </summary>
        private static int LifeLine(ContentDatabase content, string folder)
        {
            var session = new LifeSession(content, 1, "pais.chile");
            var life = new LifePresenter(session);
            if (!LiveUntil(life, content, null, 30))
            {
                return 0;
            }

            int count = CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-linea-vida.png"), lifeLineYear: -1);
            LifeLineView line = life.LifeLine();
            LifeLineEntryView? open = line.Entries.LastOrDefault(e => e.Kind == LifePresenter.LineError) ?? line.Entries.LastOrDefault();
            if (open != null)
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-linea-vida-ano.png"), lifeLineYear: open.Year);
            }

            // La foto del año (D15-6g): el año con foto más reciente, con alguien si se puede.
            LifeLineEntryView? photo = line.Entries.LastOrDefault(e => e.Photo?.Scene.Companion != null) ?? line.Entries.LastOrDefault(e => e.Photo != null);
            if (photo != null)
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-linea-vida-foto.png"), lifeLineYear: photo.Year);
            }
            else
            {
                Debug.LogWarning("Capturas: la vida no tiene ningún año con foto; no sale pantalla-linea-vida-foto.png.");
            }

            // Los sellos de las apps en Tu vida (idea 14 de los logos): el capítulo más reciente con algo que
            // pasó en una app. Si esta vida no tiene ninguno, solo para la captura se anotan en el diario de
            // este mes una orden cumplida en Mercado y una primera cita de Flechazo.
            int stampedYear = -1;
            for (int year = session.World.Date.Year; year >= session.World.Player.BirthDate.Year && stampedYear < 0; year--)
            {
                if (life.Chapter(year).Months.Any(m => m.Apps.Count > 0))
                {
                    stampedYear = year;
                }
            }

            if (stampedYear < 0)
            {
                session.World.WriteJournal(session.World.PlayerId, "diario.bolsa.orden_cumplida");
                session.World.WriteJournal(session.World.PlayerId, "diario.flechazo.primera_cita");
                stampedYear = session.World.Date.Year;
            }

            count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-linea-vida-sellos.png"), lifeLineYear: stampedYear);
            return count;
        }

        /// <summary>
        /// Las decisiones chicas en carta (D15-7, ideas 17 y 32): una vida en Chile desde los 22 que
        /// sigue de a un mes hasta que el cierre de un mes trae cartas.
        /// </summary>
        private static int DecisionCards(ContentDatabase content, string folder)
        {
            var session = new LifeSession(content, 3, "pais.chile");
            var life = new LifePresenter(session);
            if (!LiveUntil(life, content, null, 22))
            {
                return 0;
            }

            for (int i = 0; i < 600 && !life.CardsDue && session.World.Player.IsAlive; i++)
            {
                if (life.Phase == LifePhase.Choosing)
                {
                    life.Choose(Pick(life, content, null));
                }
                else
                {
                    life.AdvanceMonth();
                }
            }

            if (!life.CardsDue)
            {
                Debug.LogWarning("Capturas: la vida no juntó cartas; no sale pantalla-cartas.png.");
                return 0;
            }

            return CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-cartas.png"), cards: true);
        }

        /// <summary>
        /// Vida ágil (P4a): una vida en Chile hasta los 24 viviendo con la costumbre. La pantalla principal
        /// con sus botones (un mes o un año) y lo último que hizo la costumbre, y el capítulo con la hoja
        /// "Lo que hiciste por costumbre".
        /// </summary>
        /// <summary>
        /// La costumbre que vuelve (idea 42): tu amigo, al que siempre le dijiste que no, te escribe. Se
        /// planta la semilla con ese amigo de testigo y se deja su momento de vuelta pendiente.
        /// </summary>
        private static int HabitReturnMoment(ContentDatabase content, string folder)
        {
            var session = new LifeSession(content, 11, "pais.chile");
            session.StartWithPace(MistakesLife.Core.Worlds.LifePace.Agile);
            var life = new LifePresenter(session);
            if (!LiveUntil(life, content, null, 24))
            {
                return 0;
            }

            MistakesLife.Core.Worlds.World world = session.World;
            MistakesLife.Core.Characters.Character? friend = MistakesLife.Core.Devices.ChatSystem.PeopleAs(world, world.Player, "amigo", minAge: 0).FirstOrDefault(c => c.IsAlive);
            if (friend == null)
            {
                Debug.LogWarning("Capturas: la vida no tiene amigos; no sale pantalla-momento-costumbre-vuelve.png.");
                return 0;
            }

            // Se planta la semilla con ese amigo de testigo (como si le hubieras dicho que no las veces que
            // pide) y se vive hasta que despierta.
            const string seedType = "semilla.costumbre.amigo_nunca";
            Effect.Parse("plantar('" + seedType + "', persona)").Apply(new EventScope(world, content, world.Player, null, readOnly: false, friend));
            if (!WaitForMoment(life, "evento.costumbre.amigo_nunca_vuelve", 3 * 52))
            {
                return 0;
            }

            return CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-momento-costumbre-vuelve.png"));
        }

        private static int AgileLife(ContentDatabase content, string folder)
        {
            var session = new LifeSession(content, 11, "pais.chile");
            session.StartWithPace(MistakesLife.Core.Worlds.LifePace.Agile);
            var life = new LifePresenter(session);
            if (!LiveUntil(life, content, null, 24))
            {
                return 0;
            }

            int count = CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-capitulo-costumbre.png"), chapter: true);

            // Tu año por costumbre (idea 41): la tarjeta que llega después de tu año en cifras.
            if (life.HabitYear(session.World.Date.Year - 1) != null)
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-costumbre-ano.png"), habitYear: true);
            }
            else
            {
                Debug.LogWarning("Capturas: la costumbre no decidió nada el año pasado; no sale pantalla-costumbre-ano.png.");
            }

            // La racha de tu costumbre (idea 38), en la ficha de alguien con quien la costumbre repite lo mismo.
            int? streak = session.World.Characters.Where(c => c.Id != session.World.PlayerId && c.IsAlive)
                .Select(c => (int?)c.Id).FirstOrDefault(id => life.HabitStreak(id!.Value) != null);
            if (streak.HasValue)
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-costumbre-racha.png"), person: streak.Value);
            }
            else
            {
                Debug.LogWarning("Capturas: la costumbre no tiene racha con nadie; no sale pantalla-costumbre-racha.png.");
            }

            // Tus costumbres una por una (idea 39), con la primera marcada "Decido yo desde ahora", y la
            // estrella de su mamá (idea 45).
            IReadOnlyList<HabitItemView> yours = life.YourHabits();
            if (yours.Count > 0)
            {
                session.SetDecideYourself(yours[0].EventId, true);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-costumbres.png"), habits: true);
                session.SetDecideYourself(yours[0].EventId, false);
            }
            else
            {
                Debug.LogWarning("Capturas: la costumbre no decidió nada; no sale pantalla-costumbres.png.");
            }

            if (session.World.Player.MotherId is int mom && session.World.TryGetCharacter(mom, out MistakesLife.Core.Characters.Character? mother) && mother.IsAlive)
            {
                session.SetPausePerson(mom, true);
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-costumbre-estrella.png"), person: mom);
                session.SetPausePerson(mom, false);
            }

            bool notice = false;
            for (int i = 0; i < 24; i++)
            {
                while (life.Phase == LifePhase.Choosing)
                {
                    life.Choose(Pick(life, content, null));
                }

                // Lo que llegue desde aquí es lo que avisa el resumen de tu costumbre (idea 44).
                life.TakeNotices();
                int start = session.World.Date.TotalWeeks;
                life.AdvanceMonth();
                int weeks = session.World.Date.TotalWeeks - start;
                if (life.Phase == LifePhase.Living && life.RecentHabits(weeks).Count > 1 && !notice)
                {
                    count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-costumbre-aviso.png"), bank: BankCapture.Notice);
                    notice = true;
                }

                if (life.Phase == LifePhase.Living && life.RecentHabits(weeks).Count > 0 && notice)
                {
                    return count + CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-vida-agil.png"), monthWeeks: weeks);
                }
            }

            Debug.LogWarning("Capturas: la costumbre no decidió nada en dos años; no sale pantalla-vida-agil.png.");
            return count;
        }

        /// <summary>
        /// La hoja del calendario (D15-5e): una vida en Chile hasta los 30 con una cuota atrasada
        /// y otra al día, para que la hoja del mes traiga lo que pesa.
        /// </summary>
        private static int MonthSheet(ContentDatabase content, string folder)
        {
            var session = new LifeSession(content, 1, "pais.chile");
            var life = new LifePresenter(session);
            if (!LiveUntil(life, content, null, 30))
            {
                return 0;
            }

            MistakesLife.Core.Characters.Character player = session.World.Player;
            player.AddDebt(new MistakesLife.Core.Economy.Debt("deuda.chile.consumo", 500000m, 9, 1));
            player.AddDebt(new MistakesLife.Core.Economy.Debt("deuda.chile.linea_credito", 120000m, 4, 1) { MonthsLate = 1 });
            int count = CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-hoja-mes.png"), monthSheet: true);

            // Tu año en cifras (idea 25), el papel que viene después de la hoja de enero.
            if (life.YearInNumbers(session.World.Date.Year - 1) != null)
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-ano-en-cifras.png"), yearSheet: true);
            }
            else
            {
                Debug.LogWarning("Capturas: el año pasado no tiene nada que contar; no sale pantalla-ano-en-cifras.png.");
            }

            // Tú hace cinco años (idea 27), en la liquidación, si hace cinco años ya tenía sueldo.
            if (life.Payslip()?.PastLabel.Length > 0)
            {
                count += CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-liquidacion-antes.png"), money: true, payslip: true, moneyEnd: true);
            }
            else
            {
                Debug.LogWarning("Capturas: hace cinco años esta vida no tenía sueldo; no sale pantalla-liquidacion-antes.png.");
            }

            return count;
        }

        /// <summary>
        /// El expediente cerrado con los sellos de una vida (D15-5f): una vida en Chile jugada hasta
        /// que termina, con lo que logró timbrado y lo que faltó escrito "no logrado".
        /// </summary>
        private static int ClosedFile(ContentDatabase content, string folder)
        {
            var session = new LifeSession(content, 2, "pais.chile");
            var life = new LifePresenter(session);
            LiveUntil(life, content, null, 120);
            if (life.Phase != LifePhase.ChoosingHeir && life.Phase != LifePhase.Over)
            {
                Debug.LogWarning("Capturas: la vida no terminó; pantalla-sellos.png no sale.");
                return 0;
            }

            return CaptureScreen(content, life, false, Path.Combine(folder, "pantalla-sellos.png"));
        }

        /// <summary>Qué parte del celular se abre encima de la vida en una captura.</summary>
        private enum PhoneCapture
        {
            None,
            Home,
            Entrance,
            Arrange,
            OneColor,
            Mail,
            Chats,
            Chat,
            FamilyGroup,
            Bank,
            JobPortal,
            JobPosting,
            JobApplications,
            HomeMarket,
            HomeSale,
            FlechazoDiscover,
            FlechazoMatch,
            FlechazoChat,
            MercadoToday,
            MercadoMarket,
            MercadoCard,
            MercadoBuy,
            MercadoYours,
            MiTuboHome,
            MiTuboWatch,
            MiTuboProfile,
            MiTuboStudio,
            MiTuboMyVideo,
            MiTuboLive,
            InstanteHome,
            InstanteProfile,
            InstanteAsBoss,
            VitrinaForYou,
            VitrinaAll,
            VitrinaApp,
            Call,
            CallLog,
        }

        /// <summary>
        /// Solo para la captura: si esta vida no tiene pega, se le pone un sueldo y plata a mano para
        /// poder mostrar tu casa y tus roomies (el arriendo sigue las reglas de siempre).
        /// </summary>
        private static bool RentForCapture(ContentDatabase content, LifePresenter life, CityMapView city)
        {
            MistakesLife.Core.Worlds.World captureWorld = life.Session.World;
            MistakesLife.Core.Characters.Character tenant = captureWorld.Player;
            // Un aviso directo del dueño: pide tener trabajo, no meses de antigüedad con liquidaciones.
            MistakesLife.Core.Economy.RentalListing? wanted = city.Communes.Reverse()
                .SelectMany(c => MistakesLife.Core.Economy.ListingRules.Listings(captureWorld, content, tenant, c.Id))
                .FirstOrDefault(l => !l.ByAgency);
            if (wanted == null)
            {
                return false;
            }

            decimal pay = MistakesLife.Core.Economy.ListingRules.Today(captureWorld, tenant, wanted.BaseRent) * 4;
            tenant.Job = new MistakesLife.Core.Economy.Job(MistakesLife.Core.Economy.JobKind.Employee, pay, 1);
            tenant.LastPayslip = new MistakesLife.Core.Economy.Payslip(captureWorld.Date, MistakesLife.Core.Economy.JobKind.Employee, pay, new System.Collections.Generic.List<MistakesLife.Core.Economy.PayslipLine>(), pay);
            tenant.Delinquent = false;
            tenant.Money = pay * 6;
            if (tenant.Routine == null)
            {
                tenant.Routine = new MistakesLife.Core.Life.Routine("captura");
            }

            return life.RentListing(wanted.Id).Done;
        }

        /// <summary>Saca una captura de la pantalla de la vida (con el menú o el celular encima si se pide) y la borra.</summary>
        /// <summary>Le da al jugador una licencia de la mutual por un accidente en la pega (D8-2c), con un contrato si no tenía pega; false si su país no tiene licencias.</summary>
        /// <summary>El alto de las capturas que se ponen al lado de su boceto (390 x 844, la forma de los celulares de hoy).</summary>
        private const int SketchHeight = 2337;

        /// <summary>
        /// Le pone a la vida de las capturas una invalidez por cáncer con fatiga crónica: recién pedida
        /// (el trámite va en la comisión) o ya aprobada como total, pagada por su AFP con el seguro.
        /// </summary>
        private static bool GiveDisability(ContentDatabase content, LifePresenter life, bool approved)
        {
            MistakesLife.Core.Characters.Character player = life.Session.World.Player;
            if (player.Residence == null || content.DisabilityRules(player.Residence.CountryId) == null)
            {
                return false;
            }

            // Solo con la parte pública del núcleo: su médico la propone, la pide en la AFP y, si toca
            // la aprobada, va a la comisión y espera el dictamen. El dictamen sale del azar de la
            // partida: se prueba con otras fechas de la propuesta hasta que salga aprobada.
            MistakesLife.Core.Worlds.World world = life.Session.World;
            MistakesLife.Core.Content.DisabilityRulesDefinition rules = content.DisabilityRules(player.Residence.CountryId)!;
            for (int tries = 0; tries < 60; tries++)
            {
                var disability = new MistakesLife.Core.Health.Disability(world.Date.AddWeeks(-tries), "diagnostico.cancer", "secuela.fatiga_cronica", MistakesLife.Core.Health.DisabilityStatus.Proposed);
                player.Disability = disability;
                MistakesLife.Core.Health.DisabilityRules.Apply(world, player);
                if (!approved)
                {
                    break;
                }

                MistakesLife.Core.Health.DisabilityRules.Testify(world, player, MistakesLife.Core.Health.Disability.Truth);
                MistakesLife.Core.Health.DisabilityRules.Decide(world, content, player, rules);
                if (disability.Status == MistakesLife.Core.Health.DisabilityStatus.Approved)
                {
                    break;
                }
            }

            return life.Disability() != null;
        }

        private static bool GiveSickLeave(ContentDatabase content, LifePresenter life)
        {
            MistakesLife.Core.Characters.Character player = life.Session.World.Player;
            if (player.Residence == null || content.SickLeaveRules(player.Residence.CountryId) == null)
            {
                return false;
            }

            if (player.Job == null)
            {
                // La vida de las capturas a veces no tiene pega esa semana: entra con contrato para sacar la licencia.
                player.Job = new MistakesLife.Core.Economy.Job(MistakesLife.Core.Economy.JobKind.Employee, 900000, 1);
            }

            Effect.Parse("jugador.dar_licencia_mutual('diagnostico.accidente_trabajo', 18)")
                .Apply(new EventScope(life.Session.World, content, player, null, readOnly: false));
            return life.SickLeave() != null;
        }

        private static int CaptureScreen(ContentDatabase content, LifePresenter life, bool menu, string file, PhoneCapture phone = PhoneCapture.None, bool money = false, bool payslip = false, bool court = false, int studies = -1, int team = -1, string? actions = null, int people = -1, string? place = null, bool placePerson = false, bool map = false, string? mapPlace = null, bool mapChoose = false, bool mapGo = false, int monthWeeks = 0, bool profile = false, BankCapture bank = BankCapture.None, string? faceTab = null, string? housing = null, string housingCommune = "", bool news = false, bool stamp = false, bool chapter = false, int study = -1, string? health = null, string? statuses = null, int folderPaper = -2, int lifeLineYear = -2, bool monthSheet = false, bool goBackAsk = false, bool moneyEnd = false, bool yearSheet = false, int birthStep = 0, bool cards = false, string? night = null, bool habitYear = false, int person = -1, int answer = -1, bool habits = false, int batch = 0, int freeTime = -1, int will = 0, bool chapterEnd = false, bool flip = false, string? folderScroll = null, SettingsScreen.Window? settings = null, bool pause = false, bool pauseEnd = false, int firstTime = 0, bool story = false, string? childhood = null, string? family = null, StoreScreen.Page? store = null, string storeProduct = "", int childName = 0, string? stat = null, bool homePerson = false, string? peoplePage = null, bool daily = false, bool emptyMenu = false, string? bar = null, string? guide = null, string? moneySheet = null, int height = 1920)
        {
            if (!_keepVitrina)
            {
                DownloadLifeApps(life);
            }

            var root = new GameObject("Captura de pantalla");
            try
            {
                LifeScreen screen = root.AddComponent<LifeScreen>();
                screen.ShowForCapture(content, life, menu);
                if (emptyMenu)
                {
                    screen.OpenEmptyMenuForCapture();
                }

                if (answer >= 0 && flip)
                {
                    // Idea 15: la carta ya dada vuelta, con lo que pasó por detrás.
                    screen.FlipMomentForCapture(answer);
                }
                else if (answer >= 0)
                {
                    // Se responde la carta del momento: queda la escena con "Lo que pasó" debajo.
                    screen.AnswerMomentForCapture(answer);
                }
                if (faceTab != null)
                {
                    // Una vida recién nacida (siempre la misma), para armarle la cara.
                    screen.OpenFaceEditorForCapture(new LifePresenter(new LifeSession(content, 4242)), faceTab);
                }

                if (birthStep > 0)
                {
                    // La ficha de Nueva vida (P4b) con una vida recién nacida (siempre la misma).
                    screen.OpenBirthStepForCapture(new LifePresenter(new LifeSession(content, 4242)), birthStep);
                }

                if (phone != PhoneCapture.None)
                {
                    if (phone == PhoneCapture.FlechazoDiscover || phone == PhoneCapture.FlechazoMatch || phone == PhoneCapture.FlechazoChat)
                    {
                        FlechazoView? flechazo = life.Flechazo();
                        int match = flechazo == null || flechazo.Matches.Count == 0 ? -1 : (flechazo.Matches.FirstOrDefault(m => m.Replies.Count > 0) ?? flechazo.Matches[0]).Index;
                        screen.OpenFlechazoForCapture(phone == PhoneCapture.FlechazoDiscover ? FlechazoScreen.Page.Discover
                            : phone == PhoneCapture.FlechazoMatch ? FlechazoScreen.Page.MatchMade : FlechazoScreen.Page.Chat, match);
                    }
                    else if (phone == PhoneCapture.MercadoToday || phone == PhoneCapture.MercadoMarket || phone == PhoneCapture.MercadoCard
                        || phone == PhoneCapture.MercadoBuy || phone == PhoneCapture.MercadoYours)
                    {
                        screen.OpenMercadoForCapture(phone == PhoneCapture.MercadoToday ? MercadoScreen.Page.Today
                            : phone == PhoneCapture.MercadoMarket ? MercadoScreen.Page.Market
                            : phone == PhoneCapture.MercadoCard ? MercadoScreen.Page.Card
                            : phone == PhoneCapture.MercadoBuy ? MercadoScreen.Page.Buy : MercadoScreen.Page.Yours, _mercadoInstrument);
                    }
                    else if (phone == PhoneCapture.MiTuboLive)
                    {
                        screen.OpenMiTuboForCapture(MiTuboScreen.Page.Live, string.Empty);
                    }
                    else if (phone == PhoneCapture.MiTuboMyVideo)
                    {
                        screen.OpenMiTuboForCapture(MiTuboScreen.Page.MyVideo, _mituboOwn);
                    }
                    else if (phone == PhoneCapture.MiTuboHome || phone == PhoneCapture.MiTuboWatch || phone == PhoneCapture.MiTuboProfile || phone == PhoneCapture.MiTuboStudio)
                    {
                        screen.OpenMiTuboForCapture(phone == PhoneCapture.MiTuboHome ? MiTuboScreen.Page.Home
                            : phone == PhoneCapture.MiTuboWatch ? MiTuboScreen.Page.Watch
                            : phone == PhoneCapture.MiTuboStudio ? MiTuboScreen.Page.Studio : MiTuboScreen.Page.Profile, _mituboVideo);
                    }
                    else if (phone == PhoneCapture.InstanteHome || phone == PhoneCapture.InstanteProfile || phone == PhoneCapture.InstanteAsBoss)
                    {
                        screen.OpenInstanteForCapture(phone == PhoneCapture.InstanteHome ? InstanteScreen.Page.Home : InstanteScreen.Page.Profile,
                            phone == PhoneCapture.InstanteAsBoss);
                    }
                    else if (phone == PhoneCapture.VitrinaForYou || phone == PhoneCapture.VitrinaAll || phone == PhoneCapture.VitrinaApp)
                    {
                        screen.OpenVitrinaForCapture(phone == PhoneCapture.VitrinaForYou ? VitrinaScreen.Page.ForYou
                            : phone == PhoneCapture.VitrinaAll ? VitrinaScreen.Page.All : VitrinaScreen.Page.App, _vitrinaApp);
                    }
                    else if (phone == PhoneCapture.HomeMarket || phone == PhoneCapture.HomeSale)
                    {
                        screen.OpenHomeMarketForCapture(phone == PhoneCapture.HomeMarket ? 0 : 1);
                    }
                    else if (phone == PhoneCapture.Call)
                    {
                        screen.OpenCallForCapture();
                    }
                    else if (phone == PhoneCapture.CallLog)
                    {
                        screen.OpenCallLogForCapture();
                    }
                    else if (phone == PhoneCapture.FamilyGroup)
                    {
                        screen.OpenFamilyGroupForCapture();
                    }
                    else if (phone == PhoneCapture.Entrance)
                    {
                        screen.OpenAppEntranceForCapture();
                    }
                    else if (phone == PhoneCapture.Arrange || phone == PhoneCapture.OneColor)
                    {
                        screen.OpenArrangingForCapture();
                    }
                    else if (phone == PhoneCapture.JobPortal || phone == PhoneCapture.JobPosting || phone == PhoneCapture.JobApplications)
                    {
                        screen.OpenJobPortalForCapture(phone == PhoneCapture.JobPortal ? 0 : phone == PhoneCapture.JobPosting ? 1 : 2);
                    }
                    else
                    {
                        screen.OpenPhoneForCapture(phone == PhoneCapture.Mail, phone == PhoneCapture.Chats || phone == PhoneCapture.Chat, phone == PhoneCapture.Chat, phone == PhoneCapture.Bank);
                    }
                }

                if (money)
                {
                    screen.OpenMoneyForCapture(payslip, moneyEnd, moneySheet);
                }

                if (health != null)
                {
                    screen.OpenHealthForCapture(health);
                }

                if (statuses != null)
                {
                    screen.OpenStatusesForCapture(statuses == "todo" ? null : statuses);
                }

                if (profile)
                {
                    screen.OpenProfileForCapture();
                }

                if (news)
                {
                    screen.OpenNewsForCapture();
                }

                if (stamp)
                {
                    screen.ShowStampForCapture();
                }

                if (goBackAsk)
                {
                    screen.AskGoBackForCapture();
                }

                if (chapter && !screen.ShowChapterForCapture(chapterEnd))
                {
                    Debug.LogWarning($"Capturas: la vida no ha cerrado ningún año; {Path.GetFileName(file)} sale sin capítulo.");
                }

                if (housing != null)
                {
                    screen.OpenHousingForCapture(housing, housingCommune);
                }

                if (bank == BankCapture.Notice)
                {
                    screen.ShowBankNoticeForCapture();
                }
                else if (childName > 0)
                {
                    screen.OpenChildNameForCapture(childName);
                }
                else if (freeTime >= 0)
                {
                    // Tu tiempo libre (12-12-2026): 0 este mes, 1 a qué se va, 2 ganar tiempo, 3 la carta de activar.
                    screen.OpenFreeTimeForCapture(freeTime >= 3 ? FreeTimeScreen.Tab.Gain : (FreeTimeScreen.Tab)freeTime, freeTime >= 3);
                }
                else if (bank == BankCapture.Budget || bank == BankCapture.BudgetCompare || bank == BankCapture.BudgetReceipt)
                {
                    screen.OpenBudgetForCapture(bank == BankCapture.BudgetCompare, bank == BankCapture.BudgetReceipt);
                }
                else if (bank == BankCapture.SavingsChoose || bank == BankCapture.Savings)
                {
                    screen.OpenSavingsForCapture(bank == BankCapture.Savings);
                }
                else if (bank != BankCapture.None)
                {
                    screen.OpenBankForCapture(bank == BankCapture.Statement, bank == BankCapture.Answer, bank == BankCapture.Score, bank == BankCapture.Loan ? 1 : bank == BankCapture.LoanAnswer ? 2 : bank == BankCapture.LoanSigned ? 3 : bank == BankCapture.LoanPrepay ? 4 : 0, bank == BankCapture.Cards ? 1 : bank == BankCapture.CardAnswer ? 2 : bank == BankCapture.CardPay ? 3 : 0, bank == BankCapture.Movements);
                }

                if (night == "reclamo")
                {
                    screen.OpenFraudClaimForCapture();
                }
                else if (night == "escudos")
                {
                    screen.OpenShieldsForCapture();
                }

                if (court)
                {
                    screen.OpenCourtForCapture();
                }

                if (folderPaper >= -1)
                {
                    screen.OpenFolderForCapture(folderPaper == -1 ? (int?)null : folderPaper, folderScroll);
                }

                if (will > 0)
                {
                    screen.OpenWillForCapture(will == 2);
                }

                if (lifeLineYear >= -1)
                {
                    screen.OpenLifeLineForCapture(lifeLineYear == -1 ? (int?)null : lifeLineYear);
                }

                if (monthSheet)
                {
                    screen.ShowMonthSheetForCapture();
                }

                if (yearSheet)
                {
                    screen.ShowYearForCapture();
                }

                if (cards)
                {
                    screen.ShowCardsForCapture();
                }

                if (habitYear)
                {
                    screen.ShowHabitYearForCapture();
                }

                // La tanda de momentos (P4g-2): 1 la hoja antes de vivirlos, 2 la cartola del cierre.
                if (batch == 1)
                {
                    screen.ShowBatchSheetForCapture();
                }
                else if (batch == 2)
                {
                    screen.ShowBatchClosingForCapture();
                }

                if (person >= 0)
                {
                    screen.OpenPersonForCapture(person);
                }

                if (habits)
                {
                    screen.OpenHabitsForCapture();
                }

                if (settings != null)
                {
                    screen.OpenSettingsForCapture(settings.Value);
                }

                if (homePerson)
                {
                    screen.OpenHomePersonForCapture();
                }

                if (stat != null)
                {
                    screen.OpenStatForCapture(stat);
                }

                if (pause)
                {
                    screen.OpenPauseForCapture();
                }

                if (pauseEnd)
                {
                    screen.OpenPauseEndForCapture();
                }

                if (guide != null)
                {
                    screen.OpenGuideForCapture(guide);
                }

                if (bar == "plata")
                {
                    screen.OpenMoneyWhyForCapture();
                }
                else if (bar != null)
                {
                    screen.OpenBarForCapture(bar);
                }

                if (story)
                {
                    screen.OpenStoryForCapture();
                }

                if (childhood != null)
                {
                    screen.OpenChildhoodForCapture(childhood);
                }

                if (store != null)
                {
                    screen.OpenStoreForCapture(store.Value, storeProduct);
                }

                if (firstTime > 0)
                {
                    screen.OpenFirstTimeForCapture(firstTime);
                }

                if (studies >= 0)
                {
                    screen.OpenStudiesForCapture(studies);
                }

                if (study >= 0 && !screen.OpenStudyForCapture(study))
                {
                    Debug.LogWarning($"Capturas: la vida no tiene ramo que estudiar; {Path.GetFileName(file)} sale sin él.");
                }

                if (team >= 0)
                {
                    screen.OpenTeamForCapture(team);
                }

                if (actions != null)
                {
                    screen.OpenActionsForCapture(actions);
                }

                if (people >= 0)
                {
                    screen.OpenPeopleForCapture(people == 1);
                }

                if (daily)
                {
                    screen.OpenDailyForCapture();
                }

                if (peoplePage != null)
                {
                    screen.OpenPeoplePageForCapture(peoplePage);
                }

                if (family != null)
                {
                    screen.OpenFamilyForCapture(family);
                }

                if (place != null && !screen.OpenPlaceForCapture(place, placePerson))
                {
                    Debug.LogWarning($"Capturas: la vida no tiene lugar de '{place}'; {Path.GetFileName(file)} sale sin él.");
                }

                if (monthWeeks > 0)
                {
                    screen.ShowMonthForCapture(monthWeeks);
                }

                if (map && !screen.OpenMapForCapture(mapPlace, mapChoose, mapGo))
                {
                    Debug.LogWarning($"Capturas: la vida no tiene mapa del barrio (o '{mapPlace}'); {Path.GetFileName(file)} sale sin él.");
                }

                File.WriteAllBytes(file, RenderInterface(1080, height));
                return 1;
            }
            finally
            {
                // La pantalla crea su lienzo y su escena 3D en la raíz: se borra todo lo nuevo.
                foreach (GameObject item in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                {
                    if (item != null && item.transform.parent == null && item.GetComponent<Camera>() == null)
                    {
                        UnityEngine.Object.DestroyImmediate(item);
                    }
                }
            }
        }

        /// <summary>Acomoda todos los lienzos en dos pasadas: la primera mide los textos y la segunda ordena las columnas con esas medidas.</summary>
        private static void SettleLayout()
        {
            for (int pass = 0; pass < 2; pass++)
            {
                Canvas.ForceUpdateCanvases();
                foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                {
                    UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)canvas.transform);
                }
            }
        }

        /// <summary>
        /// Dibuja la pantalla como en el celular y devuelve el PNG: todos los lienzos de la
        /// interfaz con una cámara propia, y la casa 3D como imagen dentro de su ventana.
        /// Esa cámara se pone lejos de la maqueta para que los muebles no tapen la interfaz.
        /// </summary>
        private static byte[] RenderInterface(int width, int height)
        {
            var target = new RenderTexture(width, height, 24);
            Camera camera = new GameObject("Camara de la captura").AddComponent<Camera>();
            camera.transform.position = new Vector3(0f, 10000f, 0f);
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 20f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Theme.Background;
            camera.targetTexture = target;
            var pictures = new List<Texture2D>();
            try
            {
                // Las listas que la pantalla bajó (por ejemplo, la conversación de una llamada hasta
                // la pregunta) se vuelven a bajar después de acomodar todo al tamaño de la captura:
                // al cambiar el tamaño, el scroll quedaba corrido (en el juego, Unity lo corrige solo
                // en cada cuadro).
                var scrolled = new List<(UnityEngine.UI.ScrollRect Scroll, float Position)>();
                foreach (UnityEngine.UI.ScrollRect scroll in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.ScrollRect>(FindObjectsSortMode.None))
                {
                    // Una lista recién armada todavía no tiene medidas y dice estar "abajo": solo cuenta la que de verdad se puede bajar.
                    bool longer = scroll.content != null && scroll.viewport != null && scroll.content.rect.height > scroll.viewport.rect.height;
                    if (scroll.vertical && longer && scroll.verticalNormalizedPosition < 0.999f)
                    {
                        scrolled.Add((scroll, scroll.verticalNormalizedPosition));
                    }
                }

                foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = 10f;
                }

                SettleLayout();

                // Lo que mide una parte de la pantalla (el bloque de Tus 17 años) se vuelve a medir con el alto del celular.
                foreach (ShareOfHeight part in UnityEngine.Object.FindObjectsByType<ShareOfHeight>(FindObjectsSortMode.None))
                {
                    UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)part.transform);
                }

                // La carta se armó antes de tener el tamaño del celular: con el tamaño ya puesto, vuelve a
                // medir si cabe la foto del lugar (en el juego el tamaño es el de verdad desde el principio).
                bool refitted = false;
                foreach (LifeScreen screen in UnityEngine.Object.FindObjectsByType<LifeScreen>(FindObjectsSortMode.None))
                {
                    refitted |= screen.RefitMomentCardForCapture();
                }

                if (refitted)
                {
                    SettleLayout();
                }

                foreach ((UnityEngine.UI.ScrollRect scroll, float position) in scrolled)
                {
                    if (scroll != null)
                    {
                        scroll.verticalNormalizedPosition = position;
                    }
                }

                // La casa se dibuja aparte, del tamaño de su ventana, y se pone como imagen al fondo
                // de esa ventana: así queda bajo los botones "Casa" y "Barrio", como en el celular.
                foreach (HomeScene home in UnityEngine.Object.FindObjectsByType<HomeScene>(FindObjectsSortMode.None))
                {
                    RectTransform? window = home.Viewport;
                    if (window == null || !window.gameObject.activeInHierarchy)
                    {
                        continue;
                    }

                    var corners = new Vector3[4];
                    window.GetWorldCorners(corners);
                    Vector3 min = camera.WorldToScreenPoint(corners[0]);
                    Vector3 max = camera.WorldToScreenPoint(corners[2]);
                    int w = Mathf.Max(1, Mathf.RoundToInt(max.x - min.x));
                    int h = Mathf.Max(1, Mathf.RoundToInt(max.y - min.y));
                    // La casa se centra en el hueco libre entre la barra de arriba y la hoja de abajo.
                    float shift = 0f;
                    if (home.Focus != null)
                    {
                        var focus = new Vector3[4];
                        home.Focus.GetWorldCorners(focus);
                        float center = (camera.WorldToScreenPoint(focus[0]).y + camera.WorldToScreenPoint(focus[2]).y) / 2f;
                        shift = (((center - min.y) / h) * 2f) - 1f;
                    }

                    Texture2D picture = home.RenderToTexture(w, h, shift);
                    pictures.Add(picture);

                    RectTransform holder = UiFactory.Child(window, "Casa capturada");
                    UiFactory.Stretch(holder);
                    holder.SetAsFirstSibling();
                    holder.gameObject.AddComponent<UnityEngine.UI.RawImage>().texture = picture;
                }

                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                RenderTexture.active = null;
                byte[] png = image.EncodeToPNG();
                UnityEngine.Object.DestroyImmediate(image);
                return png;
            }
            finally
            {
                foreach (Texture2D picture in pictures)
                {
                    UnityEngine.Object.DestroyImmediate(picture);
                }

                camera.targetTexture = null;
                UnityEngine.Object.DestroyImmediate(camera.gameObject);
                target.Release();
                UnityEngine.Object.DestroyImmediate(target);
            }
        }

        private static void Finish(bool ok)
        {
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(ok ? 0 : 1);
            }
        }
    }
}
